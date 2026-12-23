using UnityEngine;

namespace BeyondApe
{
    /// <summary>Where the monsters put people. Solid bars, climbable from both sides, and a latch that only gives from outside.</summary>
    public sealed class CagePart : PuzzlePart
    {
        public Transform hinge; public Collider gate; public HandSpot latch; private float angle, want, ask;
        private static bool Someone() { RoomState r = RoomState.Instance; for (int i = 0; r && i < r.Count; i++) if (r.Row(i).status == Status.Caught) return true; return false; }
        protected override void Begin()
        {
            latch.Open = () => E.state == 0 && Someone(); void Try(int h) { if (!Someone() || Time.time - ask < 0.7f) return; ask = Time.time; Use(); P.Buzz(h, 0.9f, 0.12f); } latch.Touched = (h, _) => Try(h); latch.Gripped = Try;
        }
        protected override void Changed(EntityNet was, bool first) { if (!first && was.state != E.state) Sound.Play(E.state == 1 ? "cage_open" : "cage_shut", latch.At, E.state == 1 ? 1 : 0.5f); want = E.state == 1 ? 1.9f : 0; gate.enabled = E.state == 0; if (first) angle = want; }
        private void Update() { angle += (want - angle) * Mathf.Min(1, Time.deltaTime * 4); hinge.localRotation = Turn.Y(-angle); }
    }
}
