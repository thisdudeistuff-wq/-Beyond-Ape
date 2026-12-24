using System.Collections.Generic;
using BeyondApe.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace BeyondApe
{
    /// <summary>
    /// The Goliath's hook and the chain it hangs on. The host says when it was thrown, whom it caught and when it comes back; from that every device draws the same
    /// thing. At rest it hangs at the hip, and before a throw it swings from the hand.
    /// </summary>
    [DefaultExecutionOrder(23)]
    public sealed class Chain : MonoBehaviour
    {
        private sealed class Line { public int hand, who; public HookFlight way; public float at, caughtAt = -1, backAt = -1; public Vector3 tip; public bool landed; public Loop rattle; }
        private static readonly Dictionary<int, Line> lines = new Dictionary<int, Line>();

        public ApeBody body; public NetPlayer owner; public Transform hook; [Tooltip("Where the hook hangs when nobody needs it.")] public Transform rest; [Tooltip("One link, along its own up.")] public Mesh link; public Material metal; [Tooltip("The fire in its chest.")] public Light furnace;
        private const int Most = 116; private const float Pitch = 0.135f, Hang = 0.62f, Home = 0.32f; /// <summary>The eye of the hook, back from where it bites.</summary>
        private const float Eye = 0.315f;
        private Mesh chain; private MeshRenderer show; private Vector3[] shape, bent, verts, normals; private int shown = -1; private Vector3 tip, tipVel; private readonly Vector3[] points = new Vector3[Most + 1]; private bool fresh = true, tense; private float glow;

        // ---- what the host says -------------------------------------------------------------------------------------------------
        public static void Cast(int seat, int hand, Vector3 from, Vector3 dir) { Gone(seat); var l = new Line { hand = hand, way = new HookFlight(PhysicsWorld.Instance, from, dir), at = Time.time, tip = from }; lines[seat] = l; Sound.Play("hook_throw", from, 1, 1, 2.4f, 40); l.rattle = Sound.Loop("chain_run", from, 0.8f, 1.6f, 26); }
        public static void Caught(int seat, int who)
        {
            if (!lines.TryGetValue(seat, out Line l)) return; l.who = who; l.caughtAt = Time.time; l.rattle?.Stop(); NetPlayer v = NetPlayer.BySeat(who); if (v && v.HasShown) l.tip = v.Shown.head + Vector3.down * 0.28f; Sound.Play("hook_hit", l.tip, 1, 1, 2, 40); if (Mine(who)) { App.Say("You are on its hook. Get something between you and it!", Tone.Bad); PlayerRig.Instance.Buzz(1, 0.4f); } else if (Mine(seat)) App.Say("Hooked. Pull!", Tone.Good);
        }
        public static void Back(int seat) { if (!lines.TryGetValue(seat, out Line l) || l.backAt >= 0) return; l.backAt = Time.time; l.who = 0; l.rattle?.Stop(); Sound.Play("chain_back", l.tip, 0.8f, 1, 1.8f, 30); }
        private static void Gone(int seat) { if (lines.TryGetValue(seat, out Line l)) l.rattle?.Stop(); lines.Remove(seat); }
        public static void Clear() { foreach (Line l in lines.Values) l.rattle?.Stop(); lines.Clear(); }

        // ---- what others ask -----------------------------------------------------------------------------------------------------
        public static bool Out(int seat) => lines.TryGetValue(seat, out Line l) && l.backAt < 0;
        /// <summary>Is the hook out? Is somebody on it, or has it bitten into a wall, and where?</summary>
        public static bool State(int seat, out bool caught, out bool stuck, out Vector3 end, out int hand)
        {
            caught = stuck = false; end = default; hand = 0; if (!lines.TryGetValue(seat, out Line l) || l.backAt >= 0) return false; caught = l.who != 0; stuck = !caught && l.way.stuck && Time.time - l.at >= l.way.time; end = l.tip; hand = l.hand; return true;
        }
        /// <summary>Whose hook this player is on, or 0.</summary>
        public static int On(int seat) { foreach (KeyValuePair<int, Line> l in lines) if (l.Value.who == seat && seat != 0) return l.Key; return 0; }
        private static bool Mine(int seat) => RoomState.Instance && RoomState.Instance.MySeat == seat;

        /// <summary>Whoever is on a hook does not get further away than its chain, and moves as if through mud. Called for the player at this device.</summary>
        public static void Hold(PlayerRig rig, int seat, float dt)
        {
            int by = On(seat); if (by == 0) return; NetPlayer b = NetPlayer.BySeat(by); if (!b || !b.HasShown) return; Vector3 d = rig.Head - b.Shown.head; float far = d.magnitude; Vector3 away = d / Mathf.Max(far, 0.1f); float v = Vector3.Dot(rig.Velocity, away); if (v > 0.9f) rig.Slow(away * ((v - 0.9f) * Mathf.Min(1, dt * 9))); if (Random.value < dt * 7) rig.Buzz(0.35f, 0.04f);
        }

        // ---- how it looks --------------------------------------------------------------------------------------------------------
        private void Awake()
        {
            var g = new GameObject("Chain", typeof(MeshFilter), typeof(MeshRenderer)); g.transform.SetParent(transform, false); show = g.GetComponent<MeshRenderer>(); show.sharedMaterial = metal; show.shadowCastingMode = ShadowCastingMode.Off; show.lightProbeUsage = LightProbeUsage.Off; body.lighting.Take(show);
            shape = link.vertices; bent = link.normals; int[] tri = link.triangles; Vector2[] map = link.uv; int n = shape.Length; verts = new Vector3[n * Most]; normals = new Vector3[n * Most]; var maps = new Vector2[n * Most]; var all = new int[tri.Length * Most]; for (int i = 0; i < Most; i++) { for (int j = 0; j < n; j++) maps[i * n + j] = map[j]; for (int j = 0; j < tri.Length; j++) all[i * tri.Length + j] = tri[j] + i * n; }
            chain = new Mesh { name = "Chain" }; chain.MarkDynamic(); chain.vertices = verts; chain.normals = normals; chain.uv = maps; chain.triangles = all; g.GetComponent<MeshFilter>().sharedMesh = chain;
        }
        private void OnDestroy() { if (chain) Destroy(chain); }
        private void OnEnable() { fresh = true; glow = 0; }
        private void OnDisable() { if (owner) Gone(owner.Seat); }

        private void LateUpdate()
        {
            float dt = PlayerRig.Tick; Vector3 from = rest.position, to; Quaternion turn = rest.rotation; float sag = 0; int seat = owner.Seat, swing = (body.flags & PoseFlags.ArmL) != 0 ? 0 : (body.flags & PoseFlags.ArmR) != 0 ? 1 : -1; bool draw = true; tense = false; float S = body.size; if (lines.TryGetValue(seat, out Line l))
            {
                from = Palm(l.hand); float t = Time.time - l.at; if (l.backAt >= 0)
                {
                    float k = (Time.time - l.backAt) / Home; if (k >= 1) { Gone(seat); fresh = true; to = rest.position; draw = false; } else { to = Vector3.Lerp(l.tip, from, k * k); sag = 0.5f * (1 - k); }
                }
                else if (l.who != 0) { NetPlayer v = NetPlayer.BySeat(l.who); if (v && v.HasShown) l.tip = Vector3.Lerp(l.tip, (v.Local ? PlayerRig.Instance.Head : v.Shown.head) + Vector3.down * 0.28f, Turn.Ease(dt, 30)); to = l.tip; tense = true; sag = 0.03f; }
                else { to = l.tip = l.way.At(t); if (l.rattle != null) { l.rattle.pos = from; if (t >= l.way.time) { l.rattle.Stop(); l.rattle = null; } } sag = t < l.way.time ? 0.35f : l.way.stuck ? 0.12f : 0.8f; if (t >= l.way.time && !l.landed) { l.landed = true; if (l.way.stuck) { Sound.Play("hook_stick", to, 1, 1, 2, 40); Effects.Instance?.Impact(to, l.way.normal, l.way.surface, 0.7f); Effects.Instance?.Sparks(to, 10); } } tense = l.way.stuck && t >= l.way.time; }
                if (draw) { Vector3 d = to - from; if (d.sqrMagnitude > 1e-4f) turn = Quaternion.LookRotation(d) * Quaternion.Euler(90, 0, 0); }
            }
            else if (swing >= 0)
            {
                // A weight on a short chain: it goes round as fast as the hand makes it.
                from = Palm(swing); float len = Hang * S; if (fresh || (tip - from).sqrMagnitude > 9) { tip = from + Vector3.down * len; tipVel = Vector3.zero; } float left = Mathf.Min(dt, 0.05f); while (left > 0) { float h = Mathf.Min(left, 0.012f); left -= h; tipVel += Vector3.down * (Weight.Pull * h); tipVel *= Mathf.Exp(-0.7f * h); Vector3 was = tip; tip += tipVel * h; Vector3 d = tip - from; if (d.magnitude > len) tip = from + d.normalized * len; tipVel = (tip - was) / h; tipVel = Vector3.ClampMagnitude(tipVel, 22); }
                to = tip; Vector3 a = to - from; if (a.sqrMagnitude > 1e-4f) turn = Quaternion.LookRotation(a, body.handRots[swing] * Vector3.forward) * Quaternion.Euler(90, 0, 0);
            }
            else { to = rest.position; draw = false; }
            fresh = !lines.ContainsKey(seat) && swing < 0; hook.SetPositionAndRotation(to, turn); Links(from, to - turn * Vector3.up * Mathf.Min(Eye * S / 1.86f, (to - from).magnitude * 0.9f), sag, draw && body.Shown); Fire(dt);
        }
        private Vector3 Palm(int i) => body.hands[i] + body.handRots[i] * ((i == 0 ? Vector3.right : Vector3.left) * (0.045f * body.size));

        /// <summary>Links from the hand to the hook, every other one turned a quarter, hanging as much as it is slack.</summary>
        private void Links(Vector3 a, Vector3 b, float sag, bool on)
        {
            float len = (b - a).magnitude, S = body.size / 1.86f, pitch = Pitch * S; int n = on ? Mathf.Clamp(Mathf.CeilToInt(len * (1 + sag * 0.15f) / pitch), 1, Most) : 0; if (show.enabled != n > 0) show.enabled = n > 0; if (n == 0) return; Vector3 way = (b - a) / Mathf.Max(len, 1e-3f), side = Vector3.Cross(way, Vector3.up); side = side.sqrMagnitude > 1e-3f ? side.normalized : Vector3.right; float drop = sag * Mathf.Min(1.4f, len * 0.22f), now = Time.time;
            for (int i = 0; i <= n; i++) { float u = i / (float)n, w = 4 * u * (1 - u); points[i] = Vector3.Lerp(a, b, u) + Vector3.down * (drop * w) + side * (Mathf.Sin(u * 11 - now * 26) * 0.09f * sag * w) + (tense ? side * (Mathf.Sin(now * 70 + u * 20) * 0.004f * w) : Vector3.zero); }
            Transform t = show.transform; Quaternion inv = Quaternion.Inverse(t.rotation); int k = shape.Length; for (int i = 0; i < Most; i++)
            {
                if (i >= n) { if (i >= shown && shown >= 0) break; for (int j = 0; j < k; j++) verts[i * k + j] = Vector3.zero; continue; } Vector3 d = points[i + 1] - points[i]; Quaternion q = inv * Quaternion.LookRotation(d.sqrMagnitude > 1e-6f ? d : way, side) * Quaternion.Euler(90, i % 2 * 90, 0); Vector3 c = t.InverseTransformPoint((points[i] + points[i + 1]) / 2); for (int j = 0; j < k; j++) { verts[i * k + j] = c + q * (shape[j] * S); normals[i * k + j] = q * bent[j]; }
            }
            shown = n; chain.vertices = verts; chain.normals = normals; chain.RecalculateBounds();
        }
        /// <summary>It burns harder the harder it works.</summary>
        private void Fire(float dt)
        {
            float work = Mathf.Max(tense ? 1 : 0, owner.Busy); glow = Mathf.Lerp(glow, 0.35f + 0.65f * work, Turn.Ease(dt, 4)); body.heat = glow * 0.8f; if (!furnace) return; furnace.enabled = body.Shown; furnace.intensity = (1.1f + 2.2f * glow) * (0.88f + 0.12f * Mathf.PerlinNoise(Time.time * 7, owner.Seat)); if (body.Shown && Effects.Instance && Random.value < dt * (2 + 12 * work)) Effects.Instance.Ember(furnace.transform.position + Random.insideUnitSphere * 0.12f, new Vector3(Random.Range(-0.4f, 0.4f), Random.Range(0.5f, 1.5f), Random.Range(-0.4f, 0.4f)), new Color(1.4f, 0.4f, 0.06f));
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Fresh() => lines.Clear();
    }
}
