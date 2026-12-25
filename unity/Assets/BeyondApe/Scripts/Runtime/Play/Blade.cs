using BeyondApe.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace BeyondApe
{
    /// <summary>
    /// What the Skulk has where its right hand should be. The steel is part of the arm and goes where the arm goes. What it cuts is worked out by whoever
    /// swings it, in <see cref="Hunter"/>. Here it only leaves a streak in the air, carries blood, and is kept from standing in the floor.
    /// </summary>
    [DefaultExecutionOrder(22)]
    public sealed class Blade : MonoBehaviour
    {
        public ApeBody body; public NetPlayer owner; public Renderer steel; [Tooltip("The streak it leaves in the air.")] public Material streak;
        /// <summary>From the middle of where the hand would be to where the edge begins and to the point, for a body the size of an ape.</summary>
        public const float Guard = 0.10f, Point = 0.92f; /// <summary>Always the right arm.</summary>
        public const int Arm = 1; private const int Steps = 9;
        // Straight on from the arm, a little towards the back of the hand, with the edge on the side of the little finger.
        private static readonly Vector3 Lean = new Vector3(0.0998f, 0, 0.995f); private static readonly int Base = Shader.PropertyToID("_BaseColor");
        private readonly Vector3[] low = new Vector3[Steps], tip = new Vector3[Steps]; private readonly float[] fast = new float[Steps]; private Mesh ribbon; private GameObject air; private readonly Vector3[] verts = new Vector3[Steps * 2]; private readonly Color[] tones = new Color[Steps * 2]; private float wet, shownWet = -1, next; private MaterialPropertyBlock block;

        /// <summary>Where the edge begins and ends when an arm is held like this.</summary>
        public static void Ends(Vector3 hand, Quaternion rot, float size, out Vector3 guard, out Vector3 point) { Vector3 d = rot * Lean; guard = hand + d * (Guard * size); point = hand + d * (Point * size); }
        /// <summary>How the arm is turned when its blade points this way. side: where the back of the hand should face.</summary>
        public static Quaternion Along(Vector3 way, Vector3 side) { Vector3 up = Vector3.Cross(way, side); return Quaternion.LookRotation(way, up.sqrMagnitude > 1e-4f ? up : Vector3.up) * Quaternion.Inverse(Quaternion.FromToRotation(Vector3.forward, Lean)); }
        /// <summary>
        /// The same arm with its blade laid along whatever it would stick through: the floor it runs on, or a wall it holds on to. It turns only as far as it
        /// has to, so it comes down on the stone and slides rather than jumping. Driven straight at a wall it goes in instead, which is how somebody gets pinned to one.
        /// </summary>
        public static Quaternion Rest(Vector3 hand, Quaternion rot, float size)
        {
            PhysicsWorld w = PhysicsWorld.Instance; if (!w) return rot; float reach = Point * size; for (int k = 0; k < 2; k++)
            {
                Vector3 d = rot * Lean; if (!w.Sweep(hand, 0, d * reach, 0, out SweepHit hit)) return rot; Vector3 n = hit.normal; float high = Vector3.Dot(hand - hit.point, n); if (high < 0) return rot; float square = -Vector3.Dot(d, n), sinks = n.y > 0.6f ? 0 : Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.55f, 0.8f, square)); if (sinks >= 1) return rot;
                // Straight down there is no telling which way it should lie, so there it follows the back of the hand.
                Vector3 flat = d + n * square, back = rot * Vector3.up; back -= n * Vector3.Dot(back, n); flat += back * Mathf.Clamp01(1 - flat.magnitude / 0.4f); if (flat.sqrMagnitude < 1e-3f) return rot;
                float down = Mathf.Clamp((high - 0.025f * size) / reach, -0.2f, 1); rot = Quaternion.Slerp(Quaternion.FromToRotation(d, flat.normalized * Mathf.Sqrt(1 - down * down) - n * down), Quaternion.identity, sinks) * rot;
            }
            return rot;
        }
        /// <summary>It went through somebody.</summary>
        public void Wet(float k) => wet = Mathf.Clamp01(wet + k);

        private void Awake()
        {
            air = new GameObject("Streak", typeof(MeshFilter), typeof(MeshRenderer)); air.transform.SetParent(transform, false); ribbon = new Mesh { name = "Streak" }; ribbon.MarkDynamic(); var map = new Vector2[Steps * 2]; var tri = new int[(Steps - 1) * 6];
            for (int i = 0; i < Steps; i++) { map[i * 2] = new Vector2(0.5f, 0.12f); map[i * 2 + 1] = new Vector2(0.5f, 0.5f); if (i == Steps - 1) break; int o = i * 6, v = i * 2; tri[o] = v; tri[o + 1] = v + 1; tri[o + 2] = v + 2; tri[o + 3] = v + 1; tri[o + 4] = v + 3; tri[o + 5] = v + 2; }
            ribbon.vertices = verts; ribbon.uv = map; ribbon.colors = tones; ribbon.triangles = tri; air.GetComponent<MeshFilter>().sharedMesh = ribbon; MeshRenderer r = air.GetComponent<MeshRenderer>(); r.sharedMaterial = streak; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; r.enabled = false; block = new MaterialPropertyBlock();
        }
        private void OnDestroy() { if (ribbon) Destroy(ribbon); }
        private void OnEnable() { wet = 0; for (int i = 0; i < Steps; i++) fast[i] = 0; }

        private void LateUpdate()
        {
            float dt = PlayerRig.Tick; bool shown = body.Shown; wet = Mathf.Max(0, wet - dt * (body.InWater ? 0.8f : 0.02f)); if (Mathf.Abs(wet - shownWet) > 0.02f) { shownWet = wet; float w = wet * Gore.Coat; steel.GetPropertyBlock(block); block.SetColor(Base, Color.Lerp(Color.white, new Color(0.62f, 0.035f, 0.03f), w * 0.85f)); steel.SetPropertyBlock(block); }
            Ends(body.hands[Arm], body.handRots[Arm], body.size, out Vector3 g, out Vector3 p); if (wet > 0.35f && shown && Time.time > next && Blood.Instance) { next = Time.time + 0.25f / wet; Blood.Instance.Drop(Vector3.Lerp(g, p, Random.Range(0.4f, 1)), Vector3.down * 0.2f, 0.012f); } Trail(g, p, shown, dt);
        }
        private void Trail(Vector3 g, Vector3 p, bool shown, float dt)
        {
            bool on = false; if (shown && dt > 0)
            {
                // Only an arm that swings leaves a streak, not one that is carried along by a running body.
                for (int i = Steps - 1; i > 0; i--) { low[i] = low[i - 1]; tip[i] = tip[i - 1]; fast[i] = fast[i - 1] * Mathf.Exp(-dt * 9); } float v = ((p - tip[1]) / dt - body.velocity).magnitude; low[0] = Vector3.Lerp(g, p, 0.35f); tip[0] = p; fast[0] = v > 40 || (body.flags & PoseFlags.TouchR) != 0 ? 0 : Mathf.InverseLerp(4.5f, 13, v); foreach (float f in fast) on |= f > 0.02f;
                if (on) { Transform t = air.transform; for (int i = 0; i < Steps; i++) { verts[i * 2] = t.InverseTransformPoint(low[i]); verts[i * 2 + 1] = t.InverseTransformPoint(tip[i]); float a = fast[i] * (1 - i / (Steps - 1f)); tones[i * 2] = new Color(0.65f, 0.7f, 0.8f, a * 0.06f); tones[i * 2 + 1] = new Color(0.9f, 0.95f, 1, a * 0.5f); } ribbon.vertices = verts; ribbon.colors = tones; ribbon.RecalculateBounds(); }
            }
            Renderer r = air.GetComponent<Renderer>(); if (r.enabled != on) r.enabled = on;
        }
    }
}
