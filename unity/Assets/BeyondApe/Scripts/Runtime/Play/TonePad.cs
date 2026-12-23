using UnityEngine;

namespace BeyondApe
{
    /// <summary>A singing floor tile in the Drowned Baths. Colour, pitch and the number of dots all say which it is.</summary>
    public sealed class TonePad : PuzzlePart
    {
        public Renderer ring; public HandSpot spot; public Color[] colors = { new Color(1, 0.1f, 0.07f), new Color(0.07f, 0.39f, 1), new Color(0.14f, 0.75f, 0.2f), new Color(1, 0.63f, 0.07f) }; private Material m; private float glow, at; private static readonly int Tint = Shader.PropertyToID("_Tint"), Amount = Shader.PropertyToID("_Glow"), Dots = Shader.PropertyToID("_Dots");
        protected override void Begin()
        {
            m = ring.material; m.SetColor(Tint, colors[E.index % 4]); m.SetFloat(Dots, E.index + 1); spot.Open = () => Stage == 1; spot.Touched = (h, speed) => { if (!P.Solver.hands[h].touching || speed < 0.5f || Time.time - at < 0.28f) return; at = Time.time; Use(); P.Buzz(h, 0.7f, 0.06f); };
        }
        private void OnDestroy() { if (m) Destroy(m); }
        protected override void Changed(EntityNet was, bool first) { }
        public void Glow() => glow = 1;
        private void Update() { glow = Mathf.Max(0, glow - Time.deltaTime * 1.7f); bool on = Stage == 1; m.SetFloat(Amount, glow + (on ? 0.1f + Mathf.Sin(Time.time * 2 + E.index) * 0.03f : 0)); ring.enabled = on || glow > 0; }
    }
}
