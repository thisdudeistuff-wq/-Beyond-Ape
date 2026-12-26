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
    [DefaultExecutionOrder(35)] // after bodies and pieces have moved, so that what pours from them starts where they are
    public sealed class Blood : MonoBehaviour
    {
        public static Blood Instance { get; private set; }
        [Tooltip("Stains, four across and four down. Uses the Beyond Ape/Splat shader.")] public Material stain;
        [Tooltip("Drops in the air. Uses the Beyond Ape/Particle shader.")] public Material drop;

        // The sixteen shapes, in the order they were drawn.
        private const int Round = 0, Streak = 4, Running = 8, Specks = 12, Hand = 14, Smear = 15;
        private const int Stains = 240, Side = 4, Corners = Side * Side, Strings = 12, Links = 5, Streams = 18, Nodes = 15; private const float Every = 0.03f;

        private struct Bead { public Vector3 at, from, way; public float size, age, lit; public bool live; }
        private struct Thread { public Transform a, b; public Vector3 pa, pb; public float age, life, thick; }
        /// <summary>Blood that pours without a break: a line of points that each fall by themselves, drawn as one ribbon down to the floor.</summary>
        private struct Stream { public bool on, found, water, pooled, ended; public int key, count; public float fed, next, look, floor, thick, lit; public Vector3 at, way, end, pool; public SweepHit hit; }
        private struct Node { public Vector3 at, way; public float thick, gleam, swell; }
        [StructLayout(LayoutKind.Sequential)] private struct Spot { public Vector3 at, normal; public Color32 tone; public Vector4 map, time; }
        [StructLayout(LayoutKind.Sequential)] private struct Point { public Vector3 at; public Color32 tone; public Vector2 map; }
        private struct Mark { public Vector3 at, normal; public float size, born, wet; public bool on, keep; }

        private Bead[] beads; private readonly Thread[] threads = new Thread[Strings]; private readonly Stream[] streams = new Stream[Streams]; private readonly Node[] nodes = new Node[Streams * Nodes]; private Point[] points; private Mesh air, ground; private MeshRenderer airShow, groundShow; private int nextBead, nextMark, budget, turn, shown; private float splatAt, dripAt;
        private readonly Mark[] marks = new Mark[Stains]; private readonly Spot[] spots = new Spot[Corners]; private Bounds area; private bool any;
        private static readonly int Clock = Shader.PropertyToID("_BloodTime");

        private void Awake()
        {
            Instance = this; int n = Application.isMobilePlatform ? 200 : 420, quads = n + Strings * Links + Streams * (Nodes + 4); beads = new Bead[n]; points = new Point[quads * 4];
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
        public void Drop(Vector3 at, Vector3 way, float size) { if (Gore.Blood < 0.01f) return; for (int i = 0; i < beads.Length; i++) { nextBead = (nextBead + 1) % beads.Length; if (!beads[nextBead].live) break; } beads[nextBead] = new Bead { at = at, from = at, way = way, size = size, lit = Effects.Lit(at), live = true }; }
        /// <summary>A spray of it, with a little mist around it. Most of it leaves in a few ropes: drops one behind the other on the same path, big ones first, which draw arcs in the air and lines on the floor. The rest is fine and goes everywhere.</summary>
        /// <param name="way">Which way it goes and how fast, in metres a second.</param><param name="wide">How far it spreads to the sides.</param>
        public void Burst(Vector3 at, Vector3 way, int n, float wide)
        {
            n = Quality.Some(Gore.Some(n * Gore.Blood)); if (n <= 0) return; int k = 0; while (k < n * 0.65f)
            {
                int links = Mathf.Min(n - k, Random.Range(4, 9)); Vector3 rope = way * (0.75f + Random.value * 0.55f) + Random.insideUnitSphere * wide, bend = Random.insideUnitSphere * (wide * 0.22f), o = at + Random.insideUnitSphere * 0.03f; float fat = 0.6f + Random.value * 0.8f;
                for (int i = 0; i < links; i++, k++) { float u = i / (float)links; Drop(o, rope * (1.12f - 0.62f * u) + bend * u + Random.insideUnitSphere * (0.10f + wide * 0.05f), Mathf.Lerp(0.024f, 0.005f, Mathf.Sqrt(u)) * fat * Gore.Drops); }
            }
            for (; k < n; k++) { float big = Random.value; big *= big; Drop(at + Random.insideUnitSphere * 0.05f, way * (0.3f + Random.value * 0.7f) + Random.insideUnitSphere * wide * 1.3f, (0.005f + big * 0.011f) * Gore.Drops); }
            if (Effects.Instance && n > 3) Effects.Instance.RedMist(at, way * 0.25f, Mathf.Min(4, 1 + n / 7), 0.10f + Mathf.Min(0.2f, n * 0.010f));
        }
        /// <summary>Thrown hard enough to reach the nearest wall or floor at once.</summary>
        public void Splash(Vector3 at, Vector3 way, int n, float size)
        {
            n = Quality.Some(Gore.Some(n * Gore.Blood)); for (int i = 0; i < n; i++) { Vector3 d = (way.normalized + Random.insideUnitSphere * 0.75f).normalized; if (!PhysicsWorld.Instance.Sweep(at, 0, d * 2.6f, 0, out SweepHit h) || h.body) continue; Land(h, d * (6 - h.distance), (0.030f + Random.value * 0.022f) * size * Gore.Drops); }
        }
        /// <summary>Somebody hit this wall or this floor at full speed: one big mark in the middle, streaks flung out of it on every side, and on a wall all of it runs down.</summary>
        /// <param name="at">Close to where it happened.</param><param name="n">Away from the surface.</param><param name="size">How wide the middle is, in metres.</param>
        public void Smash(Vector3 at, Vector3 n, float size)
        {
            float much = Mathf.Min(1.5f, Gore.Blood * Gore.Drops); if (much < 0.05f || !PhysicsWorld.Instance.Sweep(at + n * 0.08f, 0, n * -1.1f, 0, out SweepHit h) || h.body || WaterVolume.Any && WaterVolume.HeightAt(h.point) > h.point.y) return;
            n = h.normal; size *= 0.45f + 0.5f * much; bool wall = Mathf.Abs(n.y) < 0.5f; Vector3 up = wall ? Vector3.up : Quaternion.Euler(0, Random.value * 360, 0) * Vector3.forward, right = Vector3.Cross(n, up).normalized; up = Vector3.Cross(right, n);
            Put(h.point - (wall ? up * (size * 0.12f) : Vector3.zero), n, up, size, size * (wall ? 1.25f : 1), wall ? Running + Random.Range(0, 4) : Round + Random.Range(0, 3), 0.09f, 1, 1, wall);
            int k = 5 + (int)(7 * much); for (int i = 0; i < k; i++)
            {
                float a = (i + Random.value * 0.7f) / k * Mathf.PI * 2, far = size * (0.52f + Random.value * 0.4f), len = size * (0.26f + Random.value * 0.3f); Vector3 way = right * Mathf.Cos(a) + up * Mathf.Sin(a); Put(h.point + way * far, n, Vector3.Cross(way, n), len * 1.6f, len, Streak + Random.Range(0, 4), 0.07f, 1, 1, false);
                if (i % 2 == 0) { float dot = size * (0.14f + Random.value * 0.12f); Put(h.point + (right * Mathf.Cos(a + 0.5f) + up * Mathf.Sin(a + 0.5f)) * (size * (0.95f + Random.value * 0.6f)), n, up, dot, dot, Specks + Random.Range(0, 2), 0.12f, 1, 0.95f, false); }
            }
        }
        /// <summary>A red cloud in water.</summary>
        public void Cloud(Vector3 at, float size) { if (Effects.Instance && Gore.Blood > 0.05f) Effects.Instance.RedMist(at, Vector3.up * 0.05f, 2 + (int)(size * 3), 0.25f + size * 0.4f, 2.6f); }
        /// <summary>Threads between two things that are being pulled apart.</summary>
        public void Strands(Transform a, Transform b, int n)
        {
            if (!Gore.Runs) return; n = Gore.Some(n * Gore.Force); for (int i = 0, k = 0; i < Strings && k < n; i++) { if (threads[i].life > 0) continue; k++; Vector3 o = Random.insideUnitSphere * 0.055f; threads[i] = new Thread { a = a, b = b, pa = o, pb = o + Random.insideUnitSphere * 0.02f, life = 0.16f + Random.value * 0.22f, thick = 0.004f + Random.value * 0.005f }; }
        }

        /// <summary>Keep pouring. Call it every frame for as long as it runs; when the calls stop, the stream breaks off and what is left of it falls.</summary>
        /// <param name="key">Which opening this is, so that each has a stream of its own.</param><param name="thick">How thick it is where it comes out, in metres.</param>
        public void Pour(int key, Vector3 at, Vector3 way, float thick)
        {
            int k = -1; for (int i = 0; i < Streams; i++) { if (streams[i].on && streams[i].key == key) { k = i; break; } if (!streams[i].on && k < 0) k = i; } if (k < 0) { for (int i = 0; i < Streams; i++) if (streams[i].thick < thick * 0.6f && (k < 0 || streams[i].thick < streams[k].thick)) k = i; if (k < 0) return; streams[k].on = false; } if (!streams[k].on || streams[k].key != key) streams[k] = new Stream { on = true, key = key, floor = -999 };
            streams[k].at = at; streams[k].way = way; streams[k].thick = thick; streams[k].fed = Time.time;
        }

        private void LateUpdate()
        {
            Shader.SetGlobalFloat(Clock, Time.time); float dt = Mathf.Min(0.05f, Time.deltaTime); budget = 5; turn ^= 1; int q = 0; Vector3 eye = PlayerRig.Instance ? PlayerRig.Instance.Head : Vector3.zero;
            for (int i = 0; i < beads.Length; i++)
            {
                if (!beads[i].live) continue; Bead b = beads[i]; b.age += dt; b.way.y -= Weight.Pull * dt; b.way *= 1 - 0.35f * dt; b.at += b.way * dt; if (b.age > 2.4f) { beads[i].live = false; continue; }
                if ((i & 1) == turn && budget > 0)
                {
                    Vector3 m = b.at - b.from; if (WaterVolume.Any && WaterVolume.HeightAt(b.at) > b.at.y) { if (b.size > 0.016f || Random.value < 0.25f) Cloud(b.at, b.size * 9); beads[i].live = false; continue; }
                    if (m.sqrMagnitude > 1e-6f && PhysicsWorld.Instance.Sweep(b.from, 0, m, 0, out SweepHit h)) { if (!h.body) { Land(h, b.way, b.size); budget--; } beads[i].live = false; continue; } b.from = b.at;
                }
                beads[i] = b; float r = b.size * 0.5f; Vector3 to = (eye - b.at).normalized, side = Vector3.Cross(to, b.way); side = side.sqrMagnitude > 1e-6f ? side.normalized * r : Vector3.right * r; Vector3 up = Vector3.Cross(side, to).normalized * (r * (1 + Mathf.Min(2.2f, b.way.magnitude * 0.28f))); Quad(ref q, b.at - up, b.at + up, side, side, Tone(b.lit));
            }
            for (int i = 0; i < Strings; i++) if (threads[i].life > 0) Pull(ref threads[i], ref q, eye, dt); for (int i = 0; i < Streams; i++) if (streams[i].on) Run(ref streams[i], i * Nodes, ref q, eye, dt);
            if (q > 0) { air.SetVertexBufferData(points, 0, 0, q * 4, 0, Quiet); air.SetSubMesh(0, new SubMeshDescriptor(0, q * 6), Quiet); air.bounds = new Bounds(eye, Vector3.one * 60); } if (q > 0 != shown > 0) airShow.enabled = q > 0; shown = q;
        }
        private static Color32 Tone(float l) { return new Color32((byte)Mathf.Clamp(l * 62, 3, 255), (byte)(l * 2.4f), (byte)(l * 1.9f), 250); }
        private void Quad(ref int q, Vector3 a, Vector3 b, Vector3 sa, Vector3 sb, Color32 c) { if (q * 4 + 4 > points.Length) return; int v = q++ * 4; points[v] = new Point { at = a - sa, tone = c, map = new Vector2(0, 0) }; points[v + 1] = new Point { at = a + sa, tone = c, map = new Vector2(1, 0) }; points[v + 2] = new Point { at = b - sb, tone = c, map = new Vector2(0, 1) }; points[v + 3] = new Point { at = b + sb, tone = c, map = new Vector2(1, 1) }; }
        private void Pull(ref Thread t, ref int q, Vector3 eye, float dt)
        {
            t.age += dt; if (!t.a || !t.b || !t.a.gameObject.activeInHierarchy || !t.b.gameObject.activeInHierarchy) { t.life = 0; return; } Vector3 a = t.a.TransformPoint(t.pa), b = t.b.TransformPoint(t.pb); float len = (b - a).magnitude, k = t.age / t.life; if (k > 1 || len > 0.65f) { t.life = 0; for (int i = 1; i < 4; i++) Drop(Vector3.Lerp(a, b, i / 4f), Random.insideUnitSphere * 0.6f, t.thick * (1.2f + Random.value)); return; }
            float sag = 0.02f + len * 0.10f, thin = t.thick * (1 - 0.6f * k); Vector3 last = a, s0 = default; float lit = Effects.Lit(a) * 0.9f; for (int i = 0; i <= Links; i++) { float u = (float)i / Links; Vector3 p = Vector3.Lerp(a, b, u) + Vector3.down * (sag * 4 * u * (1 - u)); Vector3 s = Vector3.Cross(eye - p, b - a).normalized * (thin * (0.35f + 1.3f * Mathf.Abs(u - 0.5f))); if (i > 0) { int v = q * 4; Quad(ref q, last, p, s0, s, Tone(lit)); if (v + 4 <= points.Length) for (int j = 0; j < 4; j++) points[v + j].map.y = 0.5f; } last = p; s0 = s; }
        }

        private void Run(ref Stream s, int o, ref int q, Vector3 eye, float dt)
        {
            if ((s.look -= dt) <= 0) // what is under it now?
            {
                s.look = 0.12f; s.lit = Effects.Lit(s.at); s.found = PhysicsWorld.Instance.Sweep(s.at + Vector3.up * 0.02f, 0, Vector3.down * 3.5f, 0, out s.hit) && !s.hit.body; float y = s.found ? s.hit.point.y : -999; s.water = false; if (WaterVolume.Any) { float w = WaterVolume.HeightAt(s.at); if (w > y) { y = w; s.water = true; } } if (Mathf.Abs(y - s.floor) > 0.15f) s.ended = s.pooled = false; s.floor = y;
            }
            bool fed = Time.time - s.fed < 0.08f; if (!fed) { for (int i = 0; i < s.count; i++) if (nodes[o + i].at.y > s.floor) Drop(nodes[o + i].at, nodes[o + i].way, nodes[o + i].thick * 1.3f); s.on = false; return; }
            for (int i = 0; i < s.count; i++) { nodes[o + i].way.y -= Weight.Pull * dt; nodes[o + i].at += nodes[o + i].way * dt; }
            while (s.count > 0 && nodes[o + s.count - 1].at.y <= s.floor) { Node n = nodes[o + --s.count]; s.end = new Vector3(n.at.x, s.floor + 0.004f, n.at.z); s.ended = true; Poured(ref s, n); }
            if ((s.next -= dt) <= 0)
            {
                s.next = Every; if (s.count > 0) { Vector3 g = s.at - nodes[o].at; if (g.x * g.x + g.z * g.z > 0.0016f) { for (int i = 0; i < s.count; i++) Drop(nodes[o + i].at, nodes[o + i].way, nodes[o + i].thick * 1.3f); s.count = 0; s.ended = false; } } // moved too fast: it is flung off
                if (s.count == Nodes) { Node n = nodes[o + --s.count]; Drop(n.at, n.way, n.thick * 1.3f); s.ended = false; }
                for (int i = s.count; i > 0; i--) nodes[o + i] = nodes[o + i - 1]; nodes[o] = new Node { at = s.at, way = s.way + Random.insideUnitSphere * 0.09f, thick = s.thick * (0.6f + Random.value * 0.8f), gleam = 0.44f + Random.value * 0.13f, swell = Random.value < 0.42f ? 0.05f + Random.value * 0.2f : 1 + Random.value * 0.7f }; s.count++;
            }
            // The further it has fallen the thinner it gets, until it breaks up into drops. A drop in the picture is only a little more than half as wide as the picture.
            const float full = 0.85f; Vector3 last = s.at, side = default; float wide = s.thick * full, shine = 0.52f; bool begun = false; for (int i = 0; i <= s.count; i++)
            {
                bool foot = i == s.count; if (foot && !s.ended) break; Vector3 p = foot ? s.end : nodes[o + i].at, d = p - last; if (d.sqrMagnitude < 1e-7f) continue; if (d.sqrMagnitude > 0.04f) { last = p; begun = false; continue; } float gleam = foot ? 0.5f : nodes[o + i].gleam, w = foot ? wide * 1.35f : nodes[o + i].thick * full / Mathf.Sqrt(1 + nodes[o + i].way.magnitude * 0.55f) * Mathf.Lerp(1, nodes[o + i].swell, (s.at.y - p.y - 0.10f) * 3.5f); w = Mathf.Min(w, 0.019f); Vector3 across = Vector3.Cross(eye - p, d).normalized;
                if (!begun) { begun = true; side = across * wide; } int v = q * 4; Quad(ref q, last, p, side, across * w, Tone(s.lit)); if (v + 4 <= points.Length) for (int j = 0; j < 4; j++) points[v + j].map.y = j < 2 ? shine : gleam; shine = gleam; last = p; side = across * w; wide = w;
                if (foot) Foot(ref q, p, side, eye, s.lit);
            }
        }
        /// <summary>Where a stream comes down it runs out into its puddle: rounded off, and as dark as the puddle is.</summary>
        private void Foot(ref int q, Vector3 at, Vector3 side, Vector3 eye, float lit)
        {
            Vector3 on = eye - at; on.y = 0; on = on.sqrMagnitude > 1e-4f ? on.normalized : Vector3.forward; float w = side.magnitude; Color32 light = Tone(lit), dark = Tone(lit * 0.3f); int v = q * 4; if (v + 12 > points.Length) return;
            Quad(ref q, at, at + on * w * 0.55f, side, side * 0.86f, dark); points[v].tone = points[v + 1].tone = light; Quad(ref q, at + on * w * 0.55f, at + on * w, side * 0.86f, side * 0.5f, dark); Quad(ref q, at + on * w, at + on * w * 1.2f, side * 0.5f, side * 0.12f, dark); for (int i = v; i < v + 12; i++) points[i].map.y = 0.5f;
        }
        /// <summary>One more bit of a stream has come down: a puddle that grows under it, and drops that jump up out of it.</summary>
        private void Poured(ref Stream s, in Node n)
        {
            Vector3 p = new Vector3(n.at.x, s.floor, n.at.z); if (s.water) { if (Random.value < 0.12f) Cloud(p, 0.15f); return; } if (!s.found) return;
            if (!s.pooled || (p - s.pool).sqrMagnitude > 0.05f) { s.pooled = true; s.pool = p; float w = (0.22f + s.thick * 11) * Gore.Pools; Put(p, s.hit.normal, Quaternion.Euler(0, Random.value * 360, 0) * Vector3.forward, w, w, Round + 3, 4, 1, 1, false); }
            else if (Random.value < 0.25f) Drop(p + s.hit.normal * 0.02f, s.hit.normal * (0.5f + Random.value * 0.8f) + Random.insideUnitSphere * 0.7f, 0.005f + Random.value * 0.006f);
            if (Time.time - dripAt > 0.13f) { dripAt = Time.time; Sound.Play("drip" + Random.Range(0, 3), p, 0.20f + s.thick * 8, 0.85f + Random.value * 0.35f, 0.6f, 9); }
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
        public int Pool(Vector3 at, float size, bool fresh) => size > 0.05f && PhysicsWorld.Instance.Sweep(at + Vector3.up * 0.3f, 0, Vector3.down * 0.8f, 0, out SweepHit h) && !(WaterVolume.HeightAt(h.point) > h.point.y + 0.05f) ? Put(h.point, h.normal, Quaternion.Euler(0, at.x * 77 + at.z * 131, 0) * Vector3.forward, size, size, Round + 3, 9, fresh ? 1 : 0.35f, 1, false, true, fresh) : -1;
        public void Drain(int i) { if (i >= 0 && i < Stains && marks[i].keep) Wipe(i); }
        /// <summary>Something heavy has slid across the floor.</summary>
        public void Smeared(Vector3 at, Vector3 way, float size) { way.y = 0; if (Gore.Blood < 0.25f || way.sqrMagnitude < 0.01f || !PhysicsWorld.Instance.Sweep(at + Vector3.up * 0.3f, 0, Vector3.down * 0.8f, 0, out SweepHit h) || h.body || WaterVolume.HeightAt(h.point) > h.point.y) return; Put(h.point, h.normal, Vector3.Cross(way, h.normal).normalized, size, size * 0.62f, Smear, 0.25f, 1, 0.9f, false); }
        /// <summary>Is there blood here that is still wet? Hands that touch it carry it on.</summary>
        public bool Wet(Vector3 p) { foreach (Mark m in marks) if (m.on && m.size > 0.2f && Time.time - m.born < 50 * m.wet && (m.at - p).sqrMagnitude < m.size * m.size * 0.10f) return true; return false; }
        /// <summary>A hand has come down. If there is blood on it, it leaves a print, a fainter one each time.</summary>
        /// <param name="ink">How much is left on that hand.</param><param name="fingers">Where the fingers point.</param>
        public static void Step(ref float ink, int hand, Vector3 at, Vector3 normal, Vector3 fingers, float size)
        {
            if (!Instance || Gore.Blood < 0.2f) return; if (WaterVolume.Any && WaterVolume.HeightAt(at) > at.y) { ink = 0; return; } if (Instance.Wet(at)) { ink = 1; if (Time.time - Instance.splatAt > 0.1f) { Instance.splatAt = Time.time; Sound.Play("print" + Random.Range(0, 2), at, 0.5f, 1, 0.8f, 10); } }
            if (ink < 0.12f) return; Vector3 f = fingers - normal * Vector3.Dot(fingers, normal); if (f.sqrMagnitude < 0.01f) f = Vector3.Cross(normal, Vector3.right); Instance.Put(at, normal, f.normalized, 0.21f * size * (hand == 0 ? 1 : -1), 0.24f * size, Hand, 0.04f, 0.5f, ink, false); ink -= 0.13f;
        }

        /// <summary>A wet handprint where no hand is.</summary>
        public static bool Print(Vector3 at, Vector3 normal, Vector3 fingers, bool left, float size)
        {
            if (!Instance || Gore.Blood < 0.2f || WaterVolume.Any && WaterVolume.HeightAt(at) > at.y) return false; Vector3 f = fingers - normal * Vector3.Dot(fingers, normal); return f.sqrMagnitude > 0.01f && Instance.Put(at, normal, f.normalized, 0.24f * size * (left ? 1 : -1), 0.28f * size, Hand, 0.04f, 0.8f, 0.95f, false) >= 0;
        }

        /// <summary>One more mark. When there is no room left, whatever is small and old makes way for it.</summary>
        private int Put(Vector3 at, Vector3 n, Vector3 up, float w, float h, int shape, float grow, float wet, float strength, bool runs, bool keep = false, bool fresh = true)
        {
            float size = Mathf.Max(Mathf.Abs(w), h), now = Time.time; if (!keep && shape != Hand) { int near = 0; foreach (Mark m in marks) if (m.on && Vector3.Dot(m.normal, n) > 0.8f) { float d = (m.at - at).sqrMagnitude; if (m.size > size * 1.7f && d < m.size * m.size * 0.07f) return -1; if (d < size * size * 0.05f && m.size > size * 0.7f && ++near > 1) return -1; } } // blood on blood does not show
            int k = -1; float least = float.MaxValue; for (int i = 0; i < Stains; i++) { int j = (nextMark + i) % Stains; Mark m = marks[j]; if (!m.on) { k = j; break; } if (m.keep) continue; float worth = m.size / (1 + (now - m.born) * 0.02f); if (worth < least) { least = worth; k = j; } } if (k < 0) return -1; nextMark = (k + 1) % Stains; Vector3 right = Vector3.Cross(n, up).normalized; up = Vector3.Cross(right, n).normalized; float tu = shape % 4 * 0.25f, tv = 0.75f - shape / 4 * 0.25f, born = fresh ? now : now - 999, lift = 0.0035f + k % 16 * 0.00022f; Level l = Level.Current; int zone = l && l.Nav != null ? l.Nav.ZoneAt(at + n * 0.1f) : 0; byte bright = (byte)(Mathf.Clamp01(Bright(l, at + n * 0.15f)) * 255); bool fold = size > 0.16f;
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
        public void ClearAll() { for (int i = 0; i < Stains; i++) Wipe(i); for (int i = 0; i < beads.Length; i++) beads[i].live = false; for (int i = 0; i < Strings; i++) threads[i].life = 0; for (int i = 0; i < Streams; i++) streams[i].on = false; any = false; groundShow.enabled = airShow.enabled = false; shown = 0; }
    }
}
