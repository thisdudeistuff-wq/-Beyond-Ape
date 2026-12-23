using UnityEngine;

namespace BeyondApe
{
    /// <summary>The main breaker in the Yellow Halls: three fuses, then a heavy arm.</summary>
    public sealed class Breaker : PuzzlePart
    {
        public GameObject[] fuses = new GameObject[3]; public Transform arm; public HandSpot grip; private float angle, want;
        protected override void Begin()
        {
            grip.Open = () => E.state == 0; grip.Prompt = () => E.value < 3 ? $"Needs {3 - E.value} more fuse{(E.value == 2 ? "" : "s")}" : "Grip and throw the breaker";
            grip.Gripped = h => { if (E.value >= 3) { want = 2.5f; Use(); P.Buzz(h, 1, 0.12f); } else { Sound.Play("denied", grip.At, 0.4f); App.Say($"The breaker still needs {3 - E.value} fuse{(E.value == 2 ? "" : "s")}."); } };
        }
        protected override void Changed(EntityNet was, bool first) { for (int i = 0; i < fuses.Length; i++) { bool on = i < E.value; if (on && !fuses[i].activeSelf && !first) Effects.Instance.Sparks(fuses[i].transform.position, 10, false); fuses[i].SetActive(on); } want = E.state == 1 ? 2.5f : 0; if (first) angle = want; }
        private void Update() { angle += (want - angle) * Mathf.Min(1, Time.deltaTime * 14); arm.localRotation = Turn.X(0.35f + angle * 0.62f); }
    }
}
