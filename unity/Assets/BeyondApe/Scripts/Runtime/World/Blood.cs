using System.Runtime.InteropServices;
using BeyondApe.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace BeyondApe
{
    /// <summary>
    /// All the blood in the game. Drops fly, fall and land on whatever is really there: they spread on a floor, run down a wall, streak where they
    /// come in at a slant, and turn to a red cloud in water. Stains are wet at first and dry dark. Everything is two meshes and one texture, so a
    /// whole room of it costs the headset two draw calls.
    /// </summary>
    public sealed class Blood : MonoBehaviour
    {
        public static Blood Instance { get; private set; }
        [Tooltip("Stains, four across and four down. Uses the Beyond Ape/Splat shader.")] public Material stain;
        [Tooltip("Drops in the air. Uses the Beyond Ape/Particle shader.")] public Material drop;

        // The sixteen shapes, in the order they were drawn.
        private const int Round = 0, Streak = 4, Running = 8, Specks = 12, Hand = 14, Smear = 15;
        private const int Stains = 176, Side = 4, Corners = Side * Side, Strings = 12, Links = 5;

        private struct Bead { public Vector3 at, from, way; public float size, age; public bool live; }
        private struct Thread { public Transform a, b; public Vector3 pa, pb; public float age, life, thick; }
        [StructLayout(LayoutKind.Sequential)] private struct Spot { public Vector3 at, normal; public Color32 tone; public Vector4 map, time; }
        [StructLayout(LayoutKind.Sequential)] private struct Point { public Vector3 at; public Color32 tone; public Vector2 map; }
        private struct Mark { public Vector3 at, normal; public float size, born, wet; public bool on, keep; }

        private Bead[] beads; private readonly Thread[] threads = new Thread[Strings]; private Point[] points; private Mesh air, ground; private MeshRenderer airShow, groundShow; private int nextBead, nextMark, budget, turn, shown; private float splatAt, dripAt;
        private readonly Mark[] marks = new Mark[Stains]; private readonly Spot[] spots = new Spot[Corners]; private Bounds area; private bool any;
        private static readonly int Clock = Shader.PropertyToID("_BloodTime");
        private static bool Soft => Settings.Data.softScares;

        private void Awake()
        {
            Instance = this; int n = Application.isMobilePlatform ? 160 : 320, quads = n + Strings * Links; beads = new Bead[n]; points = new Point[quads * 4];
            air = New("Drops", drop, 3050, out airShow); air.SetVertexBufferParams(quads * 4, new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3), new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4), new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 2));
            var index = new ushort[quads * 6]; for (int i = 0; i < quads; i++) { int v = i * 4, k = i * 6; index[k] = (ushort)v; index[k + 1] = (ushort)(v + 2); index[k + 2] = (ushort)(v + 1); index[k + 3] = (ushort)(v + 1); index[k + 4] = (ushort)(v + 2); index[k + 5] = (ushort)(v + 3); } Triangles(air, index);
            ground = New("Stains", stain, 0, out groundShow); ground.SetVertexBufferParams(Stains * Corners, new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3), new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.Float32, 3), new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4), new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 4), new VertexAttributeDescriptor(VertexAttribute.TexCoord1, VertexAttributeFormat.Float32, 4));
            index = new ushort[Stains * (Side - 1) * (Side - 1) * 6]; int q = 0; for (int s = 0; s < Stains; s++) for (int y = 0; y < Side - 1; y++) for (int x = 0; x < Side - 1; x++) { int v = s * Corners + y * Side + x; index[q++] = (ushort)v; index[q++] = (ushort)(v + Side); index[q++] = (ushort)(v + 1); index[q++] = (ushort)(v + 1); index[q++] = (ushort)(v + Side); index[q++] = (ushort)(v + Side + 1); } Triangles(ground, index); ClearAll();
        }
        private void OnDestroy() { if (Instance == this) Instance = null; if (air) Destroy(air); if (ground) Destroy(ground); }
        private Mesh New(string n, Material m, int order, out MeshRenderer r)
        {
            var g = new GameObject(n, typeof(MeshFilter), typeof(MeshRenderer)); g.transform.SetParent(transform, false); g.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity); var mesh = new Mesh { name = n }; mesh.MarkDynamic(); g.GetComponent<MeshFilter>().sharedMesh = mesh;
            r = g.GetComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; r.lightProbeUsage = LightProbeUsage.Off; r.enabled = false; return mesh;
        }
        private static void Triangles(Mesh m, ushort[] index) { m.SetIndexBufferParams(index.Length, IndexFormat.UInt16); m.SetIndexBufferData(index, 0, 0, index.Length, Quiet); m.subMeshCount = 1; m.SetSubMesh(0, new SubMeshDescriptor(0, index.Length), Quiet); }
        private const MeshUpdateFlags Quiet = MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontNotifyMeshUsers;

        // ================================================================================================ blood in the air
        /// <summary>One drop on its way.</summary>
        public void Drop(Vector3 at, Vector3 way, float size) { for (int i = 0; i < beads.Length; i++) { nextBead = (nextBead + 1) % beads.Length; if (!beads[nextBead].live) break; } beads[nextBead] = new Bead { at = at, from = at, way = way, size = size, live = true }; }
        /// <summary>A spray of it, with a little mist around it.</summary>
        /// <param name="way">Which way it goes and how fast, in metres a second.</param><param name="wide">How far it spreads to the sides.</param>
        public void Burst(Vector3 at, Vector3 way, int n, float wide)
        {
            if (Soft) n = (n + 4) / 6; for (int i = 0; i < n; i++) { float big = Random.value; big *= big; Drop(at + Random.insideUnitSphere * 0.05f, way * (0.35f + Random.value * 0.85f) + Random.insideUnitSphere * wide * (1.15f - big * 0.5f), 0.007f + big * 0.030f); }
            if (Effects.Instance && n > 3) Effects.Instance.RedMist(at, way * 0.25f, Mathf.Min(4, 1 + n / 7), 0.10f + Mathf.Min(0.2f, n * 0.010f));
        }
        /// <summary>Thrown hard enough to reach the nearest wall or floor at once.</summary>
        public void Splash(Vector3 at, Vector3 way, int n, float size)
        {
            if (Soft) return; for (int i = 0; i < n; i++) { Vector3 d = (way.normalized + Random.insideUnitSphere * 0.75f).normalized; if (!PhysicsWorld.Instance.Sweep(at, 0, d * 2.6f, 0, out SweepHit h) || h.body) continue; Land(h, d * (6 - h.distance), (0.030f + Random.value * 0.022f) * size); }
        }
        /// <summary>A red cloud in water.</summary>
        public void Cloud(Vector3 at, float size) { if (Effects.Instance) Effects.Instance.RedMist(at, Vector3.up * 0.05f, 2 + (int)(size * 3), 0.25f + size * 0.4f, 2.6f); }
        /// <summary>Threads between two things that are being pulled apart.</summary>
        public void Strands(Transform a, Transform b, int n)
        {
            if (Soft) return; for (int i = 0, k = 0; i < Strings && k < n; i++) { if (threads[i].life > 0) continue; k++; Vector3 o = Random.insideUnitSphere * 0.055f; threads[i] = new Thread { a = a, b = b, pa = o, pb = o + Random.insideUnitSphere * 0.02f, life = 0.16f + Random.value * 0.22f, thick = 0.004f + Random.value * 0.005f }; }
        }

        private void LateUpdate()
        {
            Shader.SetGlobalFloat(Clock, Time.time); float dt = Mathf.Min(0.05f, Time.deltaTime); budget = 5; turn ^= 1; int q = 0; Vector3 eye = PlayerRig.Instance ? PlayerRig.Instance.Head : Vector3.zero;
            for (int i = 0; i < beads.Length; i++)
            {
                if (!beads[i].live) continue; Bead b = beads[i]; b.age += dt; b.way.y -= 9.81f * dt; b.way *= 1 - 0.35f * dt; b.at += b.way * dt; if (b.age > 2.4f) { beads[i].live = false; continue; }
                if ((i & 1) == turn && budget > 0)
                {
                    Vector3 m = b.at - b.from; if (WaterVolume.Any && WaterVolume.HeightAt(b.at) > b.at.y) { if (b.size > 0.016f || Random.value < 0.25f) Cloud(b.at, b.size * 9); beads[i].live = false; continue; }
                    if (m.sqrMagnitude > 1e-6f && PhysicsWorld.Instance.Sweep(b.from, 0, m, 0, out SweepHit h)) { if (!h.body) { Land(h, b.way, b.size); budget--; } beads[i].live = false; continue; } b.from = b.at;
                }
                beads[i] = b; float r = b.size * 0.5f; Vector3 to = (eye - b.at).normalized, side = Vector3.Cross(to, b.way); side = side.sqrMagnitude > 1e-6f ? side.normalized * r : Vector3.right * r; Vector3 up = Vector3.Cross(side, to).normalized * (r * (1 + Mathf.Min(2.2f, b.way.magnitude * 0.28f))); Quad(ref q, b.at - up, b.at + up, side, side, Tone(b.at, 1));
            }
            for (int i = 0; i < Strings; i++) if (threads[i].life > 0) Pull(ref threads[i], ref q, eye, dt);
            if (q > 0) { air.SetVertexBufferData(points, 0, 0, q * 4, 0, Quiet); air.SetSubMesh(0, new SubMeshDescriptor(0, q * 6), Quiet); air.bounds = new Bounds(eye, Vector3.one * 60); } if (q > 0 != shown > 0) airShow.enabled = q > 0; shown = q;
        }
        private static Color32 Tone(Vector3 at, float k) { float l = Effects.Lit(at) * k; return new Color32((byte)Mathf.Clamp(l * 74, 4, 255), (byte)(l * 3), (byte)(l * 2.4f), 250); }
        private void Quad(ref int q, Vector3 a, Vector3 b, Vector3 sa, Vector3 sb, Color32 c) { if (q * 4 + 4 > points.Length) return; int v = q++ * 4; points[v] = new Point { at = a - sa, tone = c, map = new Vector2(0, 0) }; points[v + 1] = new Point { at = a + sa, tone = c, map = new Vector2(1, 0) }; points[v + 2] = new Point { at = b - sb, tone = c, map = new Vector2(0, 1) }; points[v + 3] = new Point { at = b + sb, tone = c, map = new Vector2(1, 1) }; }
        private void Pull(ref Thread t, ref int q, Vector3 eye, float dt)
        {
            t.age += dt; if (!t.a || !t.b || !t.a.gameObject.activeInHierarchy || !t.b.gameObject.activeInHierarchy) { t.life = 0; return; } Vector3 a = t.a.TransformPoint(t.pa), b = t.b.TransformPoint(t.pb); float len = (b - a).magnitude, k = t.age / t.life; if (k > 1 || len > 0.65f) { t.life = 0; for (int i = 1; i < 4; i++) Drop(Vector3.Lerp(a, b, i / 4f), Random.insideUnitSphere * 0.6f, t.thick * (1.2f + Random.value)); return; }
            float sag = 0.02f + len * 0.10f, thin = t.thick * (1 - 0.6f * k); Vector3 last = a, s0 = default; for (int i = 0; i <= Links; i++) { float u = (float)i / Links; Vector3 p = Vector3.Lerp(a, b, u) + Vector3.down * (sag * 4 * u * (1 - u)); Vector3 s = Vector3.Cross(eye - p, b - a).normalized * (thin * (0.35f + 1.3f * Mathf.Abs(u - 0.5f))); if (i > 0) { int v = q * 4; Quad(ref q, last, p, s0, s, Tone(p, 0.8f)); if (v + 4 <= points.Length) for (int j = 0; j < 4; j++) points[v + j].map.y = 0.5f; } last = p; s0 = s; }
        }

        // ================================================================================================ blood on things
        /// <summary>A drop has reached something. What it leaves depends on how it came in and what it hit.</summary>
        private void Land(in SweepHit h, Vector3 way, float size)
        {
            float speed = way.magnitude, into = speed > 0.01f ? -Vector3.Dot(way, h.normal) / speed : 1; bool wall = Mathf.Abs(h.normal.y) < 0.5f; float w = 0.08f + size * 9; if (h.surface is Surface.Carpet or Surface.Fabric) w *= 0.85f; if (size > 0.02f && Time.time - splatAt > 0.07f) { splatAt = Time.time; Sound.Play("splat" + Random.Range(0, 4), h.point, Mathf.Clamp(size * 14, 0.15f, 0.7f), 0.9f + Random.value * 0.25f, 0.8f, 12); }
            else if (size > 0.009f && speed < 4.5f && Time.time - dripAt > 0.16f) { dripAt = Time.time; Sound.Play("drip" + Random.Range(0, 3), h.point, 0.16f + size * 8, 0.9f + Random.value * 0.3f, 0.5f, 7); }
            Vector3 along = way - h.normal * Vector3.Dot(way, h.normal); if (!wall && into < 0.62f && speed > 1.5f) { Put(h.point, h.normal, Vector3.Cross(along, h.normal).normalized, w * 1.7f, w * 1.1f, Streak + Random.Range(0, 4), 0.12f, 1, 1, false); return; }
            if (wall && size > 0.019f) { Put(h.point + Vector3.down * w * 0.35f, h.normal, Vector3.up, w * 1.25f, w * 1.5f, Running + Random.Range(0, 4), 0.2f, 1, 1, true); return; }
            Vector3 up = wall ? Vector3.up : Quaternion.Euler(0, Random.value * 360, 0) * Vector3.forward; Put(h.point, h.normal, up, w, w, size > 0.013f ? Round + Random.Range(0, 3) : Specks + Random.Range(0, 2), 0.25f, 1, 0.9f, false);
        }
        /// <summary>A pool that slowly spreads from a spot and stays there. Give the number back to Drain when it should go.</summary>
        public int Pool(Vector3 at, float size, bool fresh) => PhysicsWorld.Instance.Sweep(at + Vector3.up * 0.3f, 0, Vector3.down * 0.8f, 0, out SweepHit h) && !(WaterVolume.HeightAt(h.point) > h.point.y + 0.05f) ? Put(h.point, h.normal, Quaternion.Euler(0, at.x * 77 + at.z * 131, 0) * Vector3.forward, size, size, Round + 3, 9, fresh ? 1 : 0.35f, 1, false, true, fresh) : -1;
        public void Drain(int i) { if (i >= 0 && i < Stains && marks[i].keep) Wipe(i); }
        /// <summary>Something heavy has slid across the floor.</summary>
        public void Smeared(Vector3 at, Vector3 way, float size) { way.y = 0; if (Soft || way.sqrMagnitude < 0.01f || !PhysicsWorld.Instance.Sweep(at + Vector3.up * 0.3f, 0, Vector3.down * 0.8f, 0, out SweepHit h) || h.body || WaterVolume.HeightAt(h.point) > h.point.y) return; Put(h.point, h.normal, Vector3.Cross(way, h.normal).normalized, size, size * 0.62f, Smear, 0.25f, 1, 0.9f, false); }
        /// <summary>Is there blood here that is still wet? Hands that touch it carry it on.</summary>
        public bool Wet(Vector3 p) { foreach (Mark m in marks) if (m.on && m.size > 0.2f && Time.time - m.born < 50 * m.wet && (m.at - p).sqrMagnitude < m.size * m.size * 0.10f) return true; return false; }
        /// <summary>A hand has come down. If there is blood on it, it leaves a print, a fainter one each time.</summary>
        /// <param name="ink">How much is left on that hand.</param><param name="fingers">Where the fingers point.</param>
        public static void Step(ref float ink, int hand, Vector3 at, Vector3 normal, Vector3 fingers, float size)
        {
            if (!Instance || Soft) return; if (WaterVolume.Any && WaterVolume.HeightAt(at) > at.y) { ink = 0; return; } if (Instance.Wet(at)) { ink = 1; if (Time.time - Instance.splatAt > 0.1f) { Instance.splatAt = Time.time; Sound.Play("print" + Random.Range(0, 2), at, 0.5f, 1, 0.8f, 10); } }
            if (ink < 0.12f) return; Vector3 f = fingers - normal * Vector3.Dot(fingers, normal); if (f.sqrMagnitude < 0.01f) f = Vector3.Cross(normal, Vector3.right); Instance.Put(at, normal, f.normalized, 0.21f * size * (hand == 0 ? 1 : -1), 0.24f * size, Hand, 0.04f, 0.5f, ink, false); ink -= 0.13f;
        }

        private int Put(Vector3 at, Vector3 n, Vector3 up, float w, float h, int shape, float grow, float wet, float strength, bool runs, bool keep = false, bool fresh = true)
        {
            float size = Mathf.Max(Mathf.Abs(w), h), now = Time.time; if (!keep && shape != Hand) { int near = 0; foreach (Mark m in marks) if (m.on && (m.at - at).sqrMagnitude < size * size * 0.05f && m.size > size * 0.7f && Vector3.Dot(m.normal, n) > 0.8f && ++near > 1) return -1; }
            int k = nextMark; for (int i = 0; i < Stains; i++) { k = (nextMark + i) % Stains; if (!marks[k].keep) break; } nextMark = (k + 1) % Stains; if (marks[k].keep) return -1; Vector3 right = Vector3.Cross(n, up).normalized; up = Vector3.Cross(right, n).normalized; float tu = shape % 4 * 0.25f, tv = 0.75f - shape / 4 * 0.25f, born = fresh ? now : now - 999, lift = 0.0035f + k % 16 * 0.00022f; Level l = Level.Current; int zone = l && l.Nav != null ? l.Nav.ZoneAt(at + n * 0.1f) : 0; byte bright = (byte)(Mathf.Clamp01(Bright(l, at + n * 0.15f)) * 255); bool fold = size > 0.16f;
            for (int i = 0; i < Corners; i++)
            {
                float x = i % Side / (Side - 1f), y = i / Side / (Side - 1f), full = strength; Vector3 p = at + right * ((x - 0.5f) * w) + up * ((y - 0.5f) * h), normal = n;
                // Lay every corner on whatever is really there, and let it fade out where the surface ends or turns away.
                if (fold) { float deep = Mathf.Min(0.12f, size * 0.3f); if (PhysicsWorld.Instance.Sweep(p + n * deep, 0, n * (-2 * deep), 0, out SweepHit s) && !s.body && Vector3.Dot(s.normal, n) > 0.55f) { p = s.point; normal = s.normal; } else full = 0; }
                spots[i] = new Spot { at = p + normal * lift, normal = normal, tone = new Color32(bright, (byte)(runs ? 255 : 0), 0, (byte)(Mathf.Clamp01(full) * 255)), map = new Vector4(tu + x * 0.25f, tv + y * 0.25f, x, y), time = new Vector4(born, grow, zone, wet) }; Vector3 e = spots[i].at; if (any) area.Encapsulate(e); else { area = new Bounds(e, Vector3.one * 0.1f); any = true; }
            }
            ground.SetVertexBufferData(spots, 0, k * Corners, Corners, 0, Quiet); ground.bounds = area; groundShow.enabled = true; marks[k] = new Mark { at = at, normal = n, size = size, born = born, wet = wet, on = true, keep = keep }; return k;
        }
        private static readonly Color[] cube = new Color[6];
        private static float Bright(Level l, Vector3 p) { if (!l || l.Nav == null) return 0.6f; l.Light(p, cube); float b = 0; for (int i = 0; i < 6; i++) b += cube[i].r * 0.3f + cube[i].g * 0.59f + cube[i].b * 0.11f; return b / 3; }
        private void Wipe(int k) { for (int i = 0; i < Corners; i++) spots[i] = default; ground.SetVertexBufferData(spots, 0, k * Corners, Corners, 0, Quiet); marks[k] = default; }
        /// <summary>Another place, or another round.</summary>
        public void ClearAll() { for (int i = 0; i < Stains; i++) Wipe(i); for (int i = 0; i < beads.Length; i++) beads[i].live = false; for (int i = 0; i < Strings; i++) threads[i].life = 0; any = false; groundShow.enabled = airShow.enabled = false; shown = 0; }
    }
}
