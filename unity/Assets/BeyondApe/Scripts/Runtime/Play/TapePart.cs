using UnityEngine;

namespace BeyondApe
{
    /// <summary>A cassette with a voice on it. It glints when you are close.</summary>
    public sealed class TapePart : PuzzlePart
    {
        public HandSpot spot; private float glint, ask;
        protected override void Begin() { void Take(int h) { if (Time.time - ask < 0.8f) return; ask = Time.time; Use(); P.Buzz(h, 0.5f, 0.04f); } spot.Touched = (h, _) => Take(h); spot.Gripped = Take; }
        protected override void Changed(EntityNet was, bool first) => gameObject.SetActive(E.state == 0);
        private void Update() { if ((glint -= Time.deltaTime) > 0 || !P || (P.Head - transform.position).sqrMagnitude > 49) return; glint = 1.1f; Effects.Instance.Sparkle(transform.position + Vector3.up * 0.06f, new Color(1, 0.87f, 0.53f), 2); }
    }
}
