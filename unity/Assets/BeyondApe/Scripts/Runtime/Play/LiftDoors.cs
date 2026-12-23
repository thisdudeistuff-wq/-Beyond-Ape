using UnityEngine;

namespace BeyondApe
{
    /// <summary>The way out: two ribbed steel leaves that really block the doorway until the lift arrives. Placed in each map's scene.</summary>
    public sealed class LiftDoors : MonoBehaviour
    {
        [Tooltip("The two halves, left and right.")] public Rigidbody left; public Rigidbody right; [Tooltip("How far each half slides, in metres.")] public float travel = 1.6f; private float k, want; private Vector3 l0, r0;
        /// <summary>Wide enough to climb through.</summary>
        public bool Open => k > 0.5f;
        private void Awake() { l0 = left.transform.localPosition; r0 = right.transform.localPosition; }
        public void Set(bool open, bool now) { want = open ? 1 : 0; if (now) { k = want; Put(); } }
        private void Update() { if (Mathf.Abs(want - k) < 1e-4f) return; k = Mathf.MoveTowards(k, want, Time.deltaTime / 1.6f); Put(); }
        private void Put() { left.transform.localPosition = l0 + Vector3.left * (k * travel); right.transform.localPosition = r0 + Vector3.right * (k * travel); }
    }
}
