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
        [Tooltip("Strength of the baked light, the same number the materials use.")] public float lightScale = 1;
        public Zone[] zones = new Zone[0];
        public Transform markerRoot;
        [Header("Visibility: what is drawn depends on where you stand")]
        public Renderer[] pieces = new Renderer[0];
        [Tooltip("For each piece, which square of the map it belongs to. -1 is always drawn.")] public int[] squares = new int[0];
        public ReflectionProbe probe;

        public LevelFile File { get; private set; }
        public LevelNav Nav { get; private set; }
        public Zone Here { get; private set; }
        public event System.Action<Zone> ZoneChanged;

        private const int Zones = 24;
        private static readonly int ZoneDim = Shader.PropertyToID("_ZoneDim"), AirColor = Shader.PropertyToID("_AirColor"), Exposure = Shader.PropertyToID("_ExposureOffset");
        private readonly float[] power = new float[Zones], shown = new float[Zones], until = new float[Zones], seed = new float[Zones];
        private readonly Vector4[] dim = new Vector4[Zones];
        private readonly Dictionary<string, List<LevelMarker>> markers = new Dictionary<string, List<LevelMarker>>();
        private static readonly List<LevelMarker> None = new List<LevelMarker>();
        private readonly HashSet<int> seen = new HashSet<int>();
        private int cell = -2;
        private Color air; private float thick;

        private void Awake()
        {
            Current = this; if (Settle(transform)) { Physics.SyncTransforms(); Debug.Log($"Beyond Ape: {name} had been moved in the Scene view. The game has put it back for playing; your scene is not changed."); }
            PhysicsWorld.Learn(this); File = new LevelFile(grids.bytes); Nav = File.Nav(PhysicsWorld.Instance);
            foreach (LevelMarker m in markerRoot.GetComponentsInChildren<LevelMarker>(true)) { if (!markers.TryGetValue(m.kind, out var l)) markers[m.kind] = l = new List<LevelMarker>(); l.Add(m); }
            for (int i = 0; i < Zones; i++) power[i] = shown[i] = 1;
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
            Current = null; Shader.SetGlobalVectorArray(ZoneDim, new Vector4[Zones]); Shader.SetGlobalVector(AirColor, Vector4.zero); Shader.SetGlobalFloat(Exposure, 0); Sight = 0;
        }

        public IReadOnlyList<LevelMarker> Markers(string kind) => markers.TryGetValue(kind, out var l) ? l : None;
        public LevelMarker One(string kind) { IReadOnlyList<LevelMarker> l = Markers(kind); return l.Count > 0 ? l[0] : null; }
        public IEnumerable<Marker> AllMarkers() { foreach (List<LevelMarker> l in markers.Values) foreach (LevelMarker m in l) yield return m.Data; }

        // ---- power -----------------------------------------------------------------------------------------------------
        public float Power(int zone) => zone >= 0 && zone < Zones ? power[zone] : 1;
        public float Shown(int zone) => zone >= 0 && zone < Zones ? shown[zone] : 1;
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
            File.Light(p, cube); float k = lightScale * Shown(Nav.ZoneAt(p));
            for (int i = 0; i < 6; i++) cube[i] *= k;
        }
        public bool Dark(int zone) { foreach (Zone z in zones) if (z.id == zone) return z.dark; return false; }

        // ---- every frame -----------------------------------------------------------------------------------------------
        /// <summary>Follow the player's head: rooms, air, lights and what is worth drawing.</summary>
        public void Follow(Vector3 head, float dt)
        {
            float t = Time.time; int id = Nav.ZoneAt(head);
            if (id != Here.id) foreach (Zone z in zones) if (z.id == id) { Here = z; ZoneChanged?.Invoke(z); break; }
            for (int i = 0; i < Zones; i++)
            {
                float v = power[i]; bool f = t < until[i];
                if (f) { float n = Mathf.Sin(t * 37 + seed[i]) + Mathf.Sin(t * 61 + seed[i] * 2) + Mathf.Sin(t * 23); v *= n > 0.1f ? 1 : n > -0.8f ? 0.35f : 0.04f; }
                shown[i] += (v - shown[i]) * Mathf.Min(1, dt * (f ? 40 : 9));
            }
            float pw = 0.12f + 0.88f * Mathf.Min(1, Shown(Here.id)), r = 1 - Mathf.Exp(-dt * 2.4f);
            air = Color.Lerp(air, Here.fogColor * pw, r); thick += (Here.fog - thick) * r;
            Push(); Cull(head);
        }
        /// <summary>Arrive somewhere at once, without the air drifting over from the last place.</summary>
        public void Jump(Vector3 head)
        {
            int id = Nav.ZoneAt(head); foreach (Zone z in zones) if (z.id == id) Here = z;
            air = Here.fogColor * (0.12f + 0.88f * Mathf.Min(1, Shown(Here.id))); thick = Here.fog; cell = -2; Push(); Cull(head); ZoneChanged?.Invoke(Here);
        }
        private void Push()
        {
            for (int i = 0; i < Zones; i++) { float d = 1 - shown[i]; dim[i] = new Vector4(d, d, d, 0); }
            Shader.SetGlobalVectorArray(ZoneDim, dim); Shader.SetGlobalVector(AirColor, new Vector4(air.r, air.g, air.b, thick)); Shader.SetGlobalFloat(Exposure, Settings.Data.brightness - 1 + Sight);
        }
        /// <summary>Extra brightness for eyes that are used to the dark.</summary>
        public static float Sight;
        private void Cull(Vector3 head)
        {
            int c = File.Cell(head); if (c == cell) return; cell = c;
            for (int i = 0; i < pieces.Length; i++) { bool on = squares[i] < 0 || File.Visible(c, squares[i]); if (pieces[i].forceRenderingOff == on) pieces[i].forceRenderingOff = !on; }
        }
        /// <summary>Colour and density of the air right now.</summary>
        public Color Air => air;
    }
}
