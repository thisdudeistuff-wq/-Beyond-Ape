using System.Collections.Generic;
using BeyondApe.Core;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>
    /// One place: its rooms, its markers, what can be seen from where, its baked light, and whether its power is on.
    /// Drives the shader globals every Beyond Ape material reads.
    /// </summary>
    [DefaultExecutionOrder(-90)]
    public sealed class Level : MonoBehaviour
    {
        public static Level Current { get; private set; }

        public bool lobby;
        public MapId map;
        [Tooltip("Walk grid, room grid, visibility and baked light probes.")] public TextAsset grids;
        [Tooltip("The faint light of the night sky that reaches every corner. Black for places without a sky.")] public Color night = Color.clear;
        [Tooltip("Strength of the baked light, the same number the materials use.")] public float lightScale = 1;
        [Tooltip("How much mist lies on the floor.")] public float mist;
        public Zone[] zones = new Zone[0];
        public Transform markerRoot;
        [Header("Visibility: what is drawn depends on where you stand")]
        public Renderer[] pieces = new Renderer[0];
        [Tooltip("For each piece, which square of the map it belongs to. -1 is always drawn.")] public int[] squares = new int[0];
        [Tooltip("Groups of things that stay where they are: ore, stalls, scarecrows. They are hidden when their square of the map cannot be seen.")] public Transform[] things = new Transform[0];
        public ReflectionProbe probe;

        public LevelFile File { get; private set; }
        public LevelNav Nav { get; private set; }
        private ReflectionCapture shine;
        public Zone Here { get; private set; }
        public event System.Action<Zone> ZoneChanged;

        private const int Zones = 24;
        private static readonly int ZoneDim = Shader.PropertyToID("_ZoneDim"), AirColor = Shader.PropertyToID("_AirColor"), Night = Shader.PropertyToID("_Night"), MistId = Shader.PropertyToID("_Mist"), DarkX = Shader.PropertyToID("_DarkX"), DarkY = Shader.PropertyToID("_DarkY"), DarkZ = Shader.PropertyToID("_DarkZ"), DarkI = Shader.PropertyToID("_DarkI"), DarkA = Shader.PropertyToID("_DarkA"), TvFace = Shader.PropertyToID("_TvFace"), Exposure = Shader.PropertyToID("_ExposureOffset");
        private readonly float[] power = new float[Zones], shown = new float[Zones], until = new float[Zones], seed = new float[Zones];
        private readonly Vector4[] dim = new Vector4[Zones];
        private readonly Vector3[] tint = new Vector3[Zones];
        private readonly Dictionary<string, List<LevelMarker>> markers = new Dictionary<string, List<LevelMarker>>();
        private static readonly List<LevelMarker> None = new List<LevelMarker>();
        private readonly HashSet<int> seen = new HashSet<int>();
        private int cell = -2;
        private Color air; private float thick, dripping;

        private void Awake()
        {
            Current = this; if (Settle(transform)) { Physics.SyncTransforms(); Debug.Log($"Beyond Ape: {name} had been moved in the Scene view. The game has put it back for playing; your scene is not changed."); }
            PhysicsWorld.Learn(this); File = new LevelFile(grids.bytes); Nav = File.Nav(PhysicsWorld.Instance);
            foreach (LevelMarker m in markerRoot.GetComponentsInChildren<LevelMarker>(true)) { if (!markers.TryGetValue(m.kind, out var l)) markers[m.kind] = l = new List<LevelMarker>(); l.Add(m); }
            Gather();
            for (int i = 0; i < Zones; i++) { power[i] = shown[i] = 1; tint[i] = Vector3.one; }
            foreach (Zone z in zones) if (z.dark && !lobby) power[z.id] = shown[z.id] = map == MapId.Yellow ? 0.03f : 0.06f;
            if (zones.Length > 0) Here = zones[0];
            Push();
        }
        /// <summary>
        /// The walk grid, the baked light, the monsters' paths and the edges of the map are all counted from one corner, so a map has to stand where it was built.
        /// Whoever opens several maps at once finds them on top of each other and drags them apart. That is fine for looking, and is undone here before
        /// anything has read a position. True when something had to be put back.
        /// </summary>
        public static bool Settle(Transform map)
        {
            if (map.position.sqrMagnitude < 1e-8f && Quaternion.Angle(map.rotation, Quaternion.identity) < 0.001f && (map.lossyScale - Vector3.one).sqrMagnitude < 1e-8f) return false;
            if (map.parent) map.SetParent(null, false); map.SetPositionAndRotation(Vector3.zero, Quaternion.identity); map.localScale = Vector3.one; return true;
        }
        private void OnDestroy()
        {
            if (Current != this) return;
            Current = null; Shader.SetGlobalVectorArray(ZoneDim, new Vector4[Zones]); Shader.SetGlobalVector(AirColor, Vector4.zero); Shader.SetGlobalFloat(Exposure, 0); Shader.SetGlobalVector(DarkA, Vector4.zero); Shader.SetGlobalVector(MistId, Vector4.zero); Shader.SetGlobalVector(Night, Vector4.zero); Shader.SetGlobalFloat(TvFace, 0); Sight = 0; Torch(false, default, default);
        }

        public IReadOnlyList<LevelMarker> Markers(string kind) => markers.TryGetValue(kind, out var l) ? l : None;
        public LevelMarker One(string kind) { IReadOnlyList<LevelMarker> l = Markers(kind); return l.Count > 0 ? l[0] : null; }
        public IEnumerable<Marker> AllMarkers() { foreach (List<LevelMarker> l in markers.Values) foreach (LevelMarker m in l) yield return m.Data; }

        // ---- power -----------------------------------------------------------------------------------------------------
        public float Power(int zone) => zone >= 0 && zone < Zones ? power[zone] : 1;
        public float Shown(int zone) => zone >= 0 && zone < Zones ? shown[zone] : 1;
        /// <summary>One number for how strongly a spot is lit right now, to notice when something that stands still has to be lit again.</summary>
        public float Strength(int zone, Vector3 p) { Vector3 t = zone >= 0 && zone < Zones ? tint[zone] : Vector3.one; return (t.x * 0.7f + t.y * 0.3f) * Gloom(p); }
        public void SetPower(int zone, float v, bool now = false)
        {
            if (zone < 0 || zone >= Zones) return;
            if (now) shown[zone] = v; else if (v > power[zone]) Flicker(zone, 0.9f);
            power[zone] = v;
        }
        public void Flicker(int zone, float seconds) { if (zone >= 0 && zone < Zones) { until[zone] = Time.time + seconds; seed[zone] = Random.value * 99; } }

        // ---- baked light for moving things -----------------------------------------------------------------------------
        /// <summary>Six colours of light arriving at a point, already dimmed by the room's power.</summary>
        public void Light(Vector3 p, Color[] cube)
        {
            File.Light(p, cube); int z = Nav.ZoneAt(p); Vector3 t = z >= 0 && z < Zones ? tint[z] : Vector3.one; float k = lightScale * Gloom(p);
            for (int i = 0; i < 6; i++) { Color c = cube[i]; cube[i] = new Color(c.r * k * t.x, c.g * k * t.y, c.b * k * t.z, c.a); }
        }
        /// <summary>What kind of air a place has: the name of its background sound.</summary>
        public string AmbienceAt(Vector3 p) { int id = Nav.ZoneAt(p); foreach (Zone z in zones) if (z.id == id) return z.ambience; return ""; }
        public bool Dark(int zone) { foreach (Zone z in zones) if (z.id == zone) return z.dark; return false; }

        // ---- every frame -----------------------------------------------------------------------------------------------
        /// <summary>Follow the player's head: rooms, air, lights and what is worth drawing.</summary>
        public void Follow(Vector3 head, float dt)
        {
            float t = Time.time; int id = Nav.ZoneAt(head); if (!shine && probe) shine = probe.GetComponent<ReflectionCapture>(); if (shine && !lobby) shine.Follow(head);
            if (id != Here.id) foreach (Zone z in zones) if (z.id == id) { Here = z; ZoneChanged?.Invoke(z); break; }
            for (int i = 0; i < Zones; i++)
            {
                float v = power[i]; bool f = t < until[i];
                if (f) { float n = Mathf.Sin(t * 37 + seed[i]) + Mathf.Sin(t * 61 + seed[i] * 2) + Mathf.Sin(t * 23); v *= n > 0.1f ? 1 : n > -0.8f ? 0.35f : 0.04f; }
                shown[i] += (v - shown[i]) * Mathf.Min(1, dt * (f ? 40 : 9));
            }
            spirit = Mathf.MoveTowards(spirit, spirits, dt * 0.08f); siren = Mathf.MoveTowards(siren, sirens, dt * 0.7f); cut = Mathf.MoveTowards(cut, cuts, dt * 0.25f); Lamps(head, t, dt); Tint(t);
            bool wet = WaterVolume.Under(head, out Color sea, out float murk); if (wet) dripping = 0.4f; else dripping -= dt; float r = 1 - Mathf.Exp(-dt * (wet || dripping > 0 ? 14 : 2.4f)); air = Color.Lerp(air, wet ? sea : Air(head), r); thick += ((wet ? murk : Thick) - thick) * r; // under water the air is water
            Push(); Cull(head);
        }
        /// <summary>Arrive somewhere at once, without the air drifting over from the last place.</summary>
        public void Jump(Vector3 head)
        {
            int id = Nav.ZoneAt(head); foreach (Zone z in zones) if (z.id == id) Here = z;
            Tint(Time.time); air = Air(head); thick = Thick; cell = -2; Push(); Cull(head); ZoneChanged?.Invoke(Here);
        }
        private void Push()
        {
            for (int i = 0; i < Zones; i++) dim[i] = new Vector4(1 - tint[i].x, 1 - tint[i].y, 1 - tint[i].z, 0);
            Shader.SetGlobalVectorArray(ZoneDim, dim); Shader.SetGlobalVector(MistId, mist > 0 ? new Vector4(mist, 0, 1.9f, 1.4f) : Vector4.zero); Shader.SetGlobalVector(Night, night); Shader.SetGlobalVector(DarkX, dx); Shader.SetGlobalVector(DarkY, dy); Shader.SetGlobalVector(DarkZ, dz); Shader.SetGlobalVector(DarkI, di); Shader.SetGlobalVector(DarkA, da); Shader.SetGlobalVector(AirColor, new Vector4(air.r, air.g, air.b, thick)); Shader.SetGlobalFloat(Exposure, Settings.Data.brightness - 1 + Sight);
        }
        /// <summary>Extra brightness for eyes that are used to the dark.</summary>
        public static float Sight;
        private static readonly float[] Speck = { 0.022f, 0.014f, 0 }; private const float Across = 44; private Bounds[] boxes; private float[] big; private bool[] small; private int tier = -1;
        /// <summary>While the pools have their picture taken, from places where nobody stands, the whole map is there.</summary>
        public static bool ShowAll;
        /// <summary>Draw what can be seen from this square. On standalone headsets, leave out what would only be a speck; anything that glows always stays. At the lowest detail, loose furniture on the far side of a park is left to the fog.</summary>
        private void Cull(Vector3 head)
        {
            int c = ShowAll ? -9 : File.Cell(head); if (c == cell && tier == Quality.Level) return; cell = c; tier = Quality.Level; float k = Speck[Mathf.Clamp(tier, 0, 2)]; k *= k; float far = tier == 0 ? Across * Across : float.PositiveInfinity;
            if (boxes == null) { boxes = new Bounds[pieces.Length]; big = new float[pieces.Length]; small = new bool[pieces.Length]; for (int i = 0; i < pieces.Length; i++) { boxes[i] = pieces[i].bounds; Material m = pieces[i].sharedMaterial; small[i] = m && squares[i] >= 0 && squares[i] < 65536 && m.name.StartsWith("Props", System.StringComparison.Ordinal); big[i] = m && m.shader && m.shader.name.EndsWith("World") ? boxes[i].extents.sqrMagnitude : float.PositiveInfinity; } }
            for (int i = 0; i < pieces.Length; i++) { bool on = c == -9 || squares[i] < 0 || File.Visible(c, squares[i]); if (on && c != -9) { float d = Off(boxes[i], head); on = big[i] >= k * d && (!small[i] || d < far); } if (pieces[i].forceRenderingOff == on) pieces[i].forceRenderingOff = !on; }
            for (int i = 0; i < loose.Count; i++) { Renderer r = loose[i]; if (!r) continue; bool on = c < 0 || Any(c, spots[i]); if (r.forceRenderingOff == on) r.forceRenderingOff = !on; }
        }

        private readonly List<Renderer> loose = new List<Renderer>(); private readonly List<int[]> spots = new List<int[]>();
        /// <summary>The squares of the map, 8 m wide, that a box reaches into.</summary>
        private int[] Squares(Bounds b)
        {
            var l = new List<int>(); int At(float v, int n) => Mathf.Clamp(Mathf.FloorToInt(v / 8), 0, n - 1); float z = 8 * File.chunksZ - File.sizeZ;
            for (int j = At(b.min.z - 0.3f + z, File.chunksZ); j <= At(b.max.z + 0.3f + z, File.chunksZ); j++) for (int i = At(b.min.x - 0.3f, File.chunksX); i <= At(b.max.x + 0.3f, File.chunksX); i++) l.Add(j * File.chunksX + i);
            return l.ToArray();
        }
        private void Gather()
        {
            foreach (Transform t in things) if (t) foreach (Renderer r in t.GetComponentsInChildren<Renderer>(true))
            {
                if (r is ParticleSystemRenderer) continue;
                Bounds b = r.bounds; if (!r.gameObject.activeInHierarchy || b.size.sqrMagnitude < 1e-6f) b = new Bounds(r.transform.position, Vector3.one * 1.5f); loose.Add(r); spots.Add(Squares(b));
            }
        }
        /// <summary>Whether any of these squares can be seen from a cell, indoors or out: a map with a sky keeps a second list for what stands outside.</summary>
        private bool Any(int c, int[] q) { int n = File.chunksX * File.chunksZ; bool two = File.pvsStride * 8 >= 2 * n; foreach (int i in q) if (File.Visible(c, i) || two && File.Visible(c, n + i)) return true; return false; }

        /// <summary>How far a point is outside a box, squared.</summary>
        private static float Off(Bounds b, Vector3 p) { Vector3 c = b.center, e = b.extents; float x = Mathf.Max(0, Mathf.Abs(p.x - c.x) - e.x), y = Mathf.Max(0, Mathf.Abs(p.y - c.y) - e.y), z = Mathf.Max(0, Mathf.Abs(p.z - c.z) - e.z); return x * x + y * y + z * z; }

        // ---- darkness that moves ---------------------------------------------------------------------------------------
        /// <summary>Four pools of darkness: round a monster, rolling down a corridor, and two for the nearest dying lamps.</summary>
        public const int Aura = 0, Tide = 1, Dying = 2;
        private Vector4 dx, dy, dz, di, da; private readonly int[] lamp = { -1, -1 }; private float look;
        public void Dark(int slot, Vector3 p, float radius, float amount) { dx[slot] = p.x; dy[slot] = p.y; dz[slot] = p.z; di[slot] = 1 / Mathf.Max(0.01f, radius * radius); da[slot] = Mathf.Clamp01(amount); }
        /// <summary>What the pools of darkness leave of the light at a point; the same sum the shaders do.</summary>
        public float Gloom(Vector3 p)
        {
            float a = 0; for (int i = 0; i < 4; i++) { if (da[i] <= 0) continue; float x = dx[i] - p.x, y = dy[i] - p.y, z = dz[i] - p.z, k = Mathf.Clamp01(1 - (x * x + y * y + z * z) * di[i]); a += k * k * (3 - 2 * k) * da[i]; }
            return 1 - Mathf.Clamp01(a);
        }
        /// <summary>How dead a dying lamp is at a moment: long steady spells, a stutter, a few seconds of nothing.</summary>
        public static float Dead(int i, float t)
        {
            float len = 9 + i * 2.7f % 6, u = (t + i * 5.3f) % len, off = 1.2f + i * 1.9f % 2.6f; if (u < off) return u < 0.12f ? u / 0.12f : 1; u -= off;
            if (u < 1.1f || u > len - off - 0.8f) return Mathf.Sin(t * 41 + i) + Mathf.Sin(t * 67 + i * 3) > 0.2f ? 0 : 0.85f; return 0;
        }
        private void Lamps(Vector3 head, float t, float dt)
        {
            IReadOnlyList<LevelMarker> all = Markers("broken"); if (all.Count == 0) return; bool pick = (look -= dt) <= 0; if (pick) look = 0.4f;
            for (int s = 0; s < 2; s++)
            {
                int now = lamp[s]; if (pick && (now < 0 || da[Dying + s] < 0.05f))
                {
                    float best = now < 0 ? 900 : (all[now].transform.position - head).sqrMagnitude * 0.7f; int other = lamp[1 - s], to = now; for (int i = 0; i < all.Count; i++) { if (i == other) continue; float d = (all[i].transform.position - head).sqrMagnitude; if (d < best) { best = d; to = i; } } lamp[s] = now = to;
                }
                if (now < 0) continue; float a = Mathf.MoveTowards(da[Dying + s], Dead(now, t) * 0.92f, dt * 14); Dark(Dying + s, all[now].transform.position + Vector3.down * 0.9f, all[now].size.x, a);
            }
        }
        /// <summary>The nearest lamp that is dying, and whether it is out at this moment. False when there is none close by.</summary>
        public bool Buzzing(Vector3 head, out Vector3 at, out float dead)
        {
            at = default; dead = 0; int i = lamp[0]; IReadOnlyList<LevelMarker> all = Markers("broken"); if (i < 0 || i >= all.Count) return false; at = all[i].transform.position; dead = da[Dying]; return (at - head).sqrMagnitude < 81;
        }

        // ---- the air -------------------------------------------------------------------------------------------------------
        private static readonly int TorchAt = Shader.PropertyToID("_TorchAt"), TorchWay = Shader.PropertyToID("_TorchWay"), TorchTint = Shader.PropertyToID("_TorchTint"); private static bool shines;
        /// <summary>Your own lamp lights up the air in front of you, so that a wall it cannot reach is lost in the fog.</summary>
        public static void Torch(bool on, Vector3 at, Vector3 way)
        {
            if (!on && !shines) return; shines = on; if (!on) { Shader.SetGlobalVector(TorchAt, Vector4.zero); return; }
            way.Normalize(); Shader.SetGlobalVector(TorchAt, new Vector4(at.x, at.y, at.z, 1)); Shader.SetGlobalVector(TorchWay, new Vector4(way.x, way.y, way.z, 0.66f)); Shader.SetGlobalVector(TorchTint, new Vector4(0.085f, 0.079f, 0.068f, 0));
        }
        private float cut, cuts;
        /// <summary>The power is out in the whole building. The air grows thicker with it.</summary>
        public void Cut(bool on, bool now = false) { cuts = on ? 1 : 0; if (now) cut = cuts; }
        public bool Out => cuts > 0;
        /// <summary>How far you can still make something out in this air.</summary>
        public float Reach => 2.3f / Mathf.Max(0.01f, Thick);
        private float Thick => Here.fog * (1 + 0.55f * cut);

        // ---- the mood of the whole building ----------------------------------------------------------------------------
        private float spirit = 1, spirits = 1, siren, sirens;
        /// <summary>How much of its light the building still has. Falls with everything the troop gets done.</summary>
        public void Mood(float light, bool now = false) { spirits = Mathf.Clamp01(light); if (now) spirit = spirits; }
        /// <summary>The way out is open and everything in here knows it: red light that comes and goes.</summary>
        public void Alarm(bool on) => sirens = on ? 1 : 0;
        public float Siren => siren;
        /// <summary>Something looks out of the televisions.</summary>
        public static void Face(float f) => Shader.SetGlobalFloat(TvFace, f);
        private void Tint(float t)
        {
            float w = 0.5f + 0.5f * Mathf.Sin(t * 3.4f); w = 0.30f + 0.95f * w * w; for (int i = 0; i < Zones; i++)
            {
                float s = shown[i] * spirit; tint[i] = siren <= 0 ? new Vector3(s, s, s) : Vector3.Lerp(new Vector3(s, s, s), new Vector3(Mathf.Max(s, 0.34f) * w, s * 0.10f, s * 0.07f), siren);
            }
        }
        private Color Air(Vector3 head)
        {
            float k = (0.12f + 0.88f * Mathf.Min(1, Shown(Here.id) * spirit)) * (0.35f + 0.65f * Gloom(head)); Color c = Here.fogColor * k; return siren <= 0 ? c : Color.Lerp(c, new Color(0.075f, 0.006f, 0.004f), siren * 0.8f);
        }
    }
}
