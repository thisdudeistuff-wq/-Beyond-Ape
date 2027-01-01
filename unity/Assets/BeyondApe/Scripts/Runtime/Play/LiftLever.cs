using UnityEngine;

namespace BeyondApe
{
    /// <summary>One of the two release levers. Both have to come down within a few seconds of each other.</summary>
    public sealed class LiftLever : PuzzlePart
    {
        public Transform arm; public HandSpot spot; [Tooltip("A bell rope comes straight down instead of swinging over.")] public bool rope; private float hangs; private float angle, want, pull, y0;
        protected override void Begin()
        {
            spot.Open = () => E.state == 0 && Stage == 2; spot.Gripped = h => { y0 = P.hands[h].y; Sound.Play(rope ? "strain" : "valve_turn", spot.At, 0.4f); }; spot.Freed = _ => pull = 0;
            spot.Held = (h, dt) => { pull = P.InHeadset ? Mathf.Clamp01((y0 - P.hands[h].y) / 0.24f) : Mathf.Min(1, pull + dt * 2.2f); if (pull < 0.96f) return; want = -0.75f; pull = 0; Use(); P.Buzz(h, 1, 0.14f); HandsOn.Instance.LetGo(h); };
        }
        protected override void Changed(EntityNet was, bool first) { want = E.state == 1 ? -0.75f : 0.75f; if (E.state == 0) pull = 0; if (first) angle = want; }
        private void Update() { angle += (want - (want > 0 ? pull * 1.5f : 0) - angle) * Mathf.Min(1, Time.deltaTime * 16); if (rope) { hangs += (Mathf.Clamp01((0.75f - angle) / 1.5f) * -0.32f - hangs) * Mathf.Min(1, Time.deltaTime * 9); arm.localPosition = new Vector3(0, hangs, arm.localPosition.z); spot.transform.localPosition = new Vector3(0, hangs, arm.localPosition.z); return; } arm.localRotation = Turn.X(-angle); spot.transform.localPosition = new Vector3(0, Mathf.Sin(angle) * 0.24f, -0.045f - Mathf.Cos(angle) * 0.24f); }
    }
}
