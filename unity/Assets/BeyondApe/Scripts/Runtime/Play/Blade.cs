using BeyondApe.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace BeyondApe
{
    /// <summary>
    /// The Skulk's blade as everybody sees it: on its back until a hand takes it, and in that hand until it lets go. What it cuts is worked out by
    /// whoever holds it, in <see cref="Hunter"/>. Here it only has weight, a streak behind it, and blood on it.
    /// </summary>
    [DefaultExecutionOrder(22)]
    public sealed class Blade : MonoBehaviour
    {
        public ApeBody body; public NetPlayer owner; [Tooltip("The whole thing, with its grip at zero, its edge along up and its flat side to the side.")] public Transform blade; [Tooltip("Where it hangs on the back.")] public Transform rest;
        public Renderer steel; [Tooltip("The streak it leaves in the air.")] public Material streak;
        /// <summary>From the middle of the fist to the guard and to the point, for a body the size of an ape.</summary>
        public const float Guard = 0.09f, Point = 0.86f; private const int Steps = 9;
        private static readonly Vector3 Lean = new Vector3(0, 0.955f, 0.297f); private static readonly int Base = Shader.PropertyToID("_BaseColor");
        private readonly Vector3[] low = new Vector3[Steps], tip = new Vector3[Steps]; private readonly float[] fast = new float[Steps]; private Mesh ribbon; private GameObject air; private readonly Vector3[] verts = new Vector3[Steps * 2]; private readonly Color[] tones = new Color[Steps * 2]; private float held, wet, shownWet = -1, next; private int hand = -1, had; private MaterialPropertyBlock block; private bool was;

        /// <summary>Where the edge begins and ends when a hand like this has it.</summary>
        public static void Ends(Vector3 hand, Quaternion rot, float size, out Vector3 guard, out Vector3 point) { Vector3 d = rot * Lean; guard = hand + d * (Guard * size); point = hand + d * (Point * size); }
        /// <summary>How a hand is turned when its blade points this way.</summary>
        public static Quaternion Along(Vector3 way, Vector3 side) { Quaternion q = Quaternion.LookRotation(way, Vector3.Cross(way, side).sqrMagnitude > 1e-4f ? Vector3.Cross(side, way) : Vector3.up); return q * Quaternion.Inverse(Quaternion.FromToRotation(Vector3.forward, Lean)); }
        /// <summary>It went through somebody.</summary>
        public void Wet(float k) => wet = Mathf.Clamp01(wet + k);

        private void Awake()
        {
            air = new GameObject("Streak", typeof(MeshFilter), typeof(MeshRenderer)); air.transform.SetParent(transform, false); ribbon = new Mesh { name = "Streak" }; ribbon.MarkDynamic(); var map = new Vector2[Steps * 2]; var tri = new int[(Steps - 1) * 6];
            for (int i = 0; i < Steps; i++) { map[i * 2] = new Vector2(0.5f, 0.12f); map[i * 2 + 1] = new Vector2(0.5f, 0.5f); if (i == Steps - 1) break; int o = i * 6, v = i * 2; tri[o] = v; tri[o + 1] = v + 1; tri[o + 2] = v + 2; tri[o + 3] = v + 1; tri[o + 4] = v + 3; tri[o + 5] = v + 2; }
            ribbon.vertices = verts; ribbon.uv = map; ribbon.colors = tones; ribbon.triangles = tri; air.GetComponent<MeshFilter>().sharedMesh = ribbon; MeshRenderer r = air.GetComponent<MeshRenderer>(); r.sharedMaterial = streak; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; r.enabled = false; block = new MaterialPropertyBlock();
        }
        private void OnDestroy() { if (ribbon) Destroy(ribbon); }
        private void OnEnable() { hand = -1; held = 0; wet = 0; was = false; }

        private void LateUpdate()
        {
            float dt = PlayerRig.Tick; int h = (body.flags & PoseFlags.ArmL) != 0 ? 0 : (body.flags & PoseFlags.ArmR) != 0 ? 1 : -1; bool shown = body.Shown; if (h != hand) { if (h >= 0) had = h; if (hand < 0 && was && shown && !owner.Local) Sound.Play("draw", blade.position, 0.8f, 1, 1.4f, 20); hand = h; for (int i = 0; i < Steps; i++) fast[i] = 0; } was = true;
            held = Mathf.MoveTowards(held, h >= 0 ? 1 : 0, dt * (h >= 0 ? 9 : 5)); Vector3 at = rest.position; Quaternion turn = rest.rotation; if (held > 0) { float k = held * held * (3 - 2 * held); Quaternion q = body.handRots[had] * Quaternion.FromToRotation(Vector3.up, Lean); at = Vector3.Lerp(at, body.hands[had], k); turn = Quaternion.Slerp(turn, q, k); }
            blade.SetPositionAndRotation(at, turn); wet = Mathf.Max(0, wet - dt * (body.InWater ? 0.8f : 0.02f)); if (Mathf.Abs(wet - shownWet) > 0.02f) { shownWet = wet; float w = wet * Gore.Coat; steel.GetPropertyBlock(block); block.SetColor(Base, Color.Lerp(Color.white, new Color(0.62f, 0.035f, 0.03f), w * 0.85f)); steel.SetPropertyBlock(block); }
            if (wet > 0.35f && h >= 0 && shown && Time.time > next && Blood.Instance) { next = Time.time + 0.25f / wet; Ends(body.hands[h], body.handRots[h], body.size, out Vector3 g, out Vector3 p); Blood.Instance.Drop(Vector3.Lerp(g, p, Random.Range(0.4f, 1)), Vector3.down * 0.2f, 0.012f); } Trail(h, shown, dt);
        }
        private void Trail(int h, bool shown, float dt)
        {
            bool on = false; if (h >= 0 && shown && dt > 0)
            {
                Ends(body.hands[h], body.handRots[h], body.size, out Vector3 g, out Vector3 p); for (int i = Steps - 1; i > 0; i--) { low[i] = low[i - 1]; tip[i] = tip[i - 1]; fast[i] = fast[i - 1] * Mathf.Exp(-dt * 9); } float v = (p - tip[1]).magnitude / dt; low[0] = Vector3.Lerp(g, p, 0.35f); tip[0] = p; fast[0] = v > 40 ? 0 : Mathf.InverseLerp(4.5f, 13, v); foreach (float f in fast) on |= f > 0.02f;
                if (on) { Transform t = air.transform; for (int i = 0; i < Steps; i++) { verts[i * 2] = t.InverseTransformPoint(low[i]); verts[i * 2 + 1] = t.InverseTransformPoint(tip[i]); float a = fast[i] * (1 - i / (Steps - 1f)); tones[i * 2] = new Color(0.65f, 0.7f, 0.8f, a * 0.06f); tones[i * 2 + 1] = new Color(0.9f, 0.95f, 1, a * 0.5f); } ribbon.vertices = verts; ribbon.colors = tones; ribbon.RecalculateBounds(); }
            }
            Renderer r = air.GetComponent<Renderer>(); if (r.enabled != on) r.enabled = on;
        }
    }
}
