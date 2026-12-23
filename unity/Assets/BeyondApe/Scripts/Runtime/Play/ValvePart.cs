using BeyondApe.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BeyondApe
{
    /// <summary>The four valve colours. Each also has its own shape, so nobody needs colour vision to read the board.</summary>
    [System.Serializable] public struct ValveStyle { public string name; public Color color; public Sprite shape; }

    /// <summary>A valve wheel you really turn: one and a half times round, as fast as you like.</summary>
    public sealed class ValvePart : PuzzlePart
    {
        public ValveStyle[] styles = new ValveStyle[4]; public Transform wheel; public Renderer wheelPaint; public Image shape; public TMP_Text label; public HandSpot spot; private static readonly int Tint = Shader.PropertyToID("_BaseColor");
        private const float Whole = Mathf.PI * 3; private readonly float[] last = new float[2]; private float mine, mineAt = -9, shown, sent, click;

        protected override void Begin()
        {
            ValveStyle s = styles[Mathf.Clamp(E.value, 0, 3)]; shape.sprite = s.shape; shape.color = s.color; label.text = s.name; shown = mine = E.turn; spot.Open = () => E.state == 0 && Stage == 0; spot.Prompt = () => $"Grip and turn the {s.name.ToLowerInvariant()} valve"; spot.Gripped = h => { last[h] = At(h); mine = E.turn; Sound.Play("grab", spot.At, 0.6f); }; spot.Held = Work;
        }
        private void Start() => wheelPaint.sharedMaterial.SetColor(Tint, styles[Mathf.Clamp(E.value, 0, 3)].color); // ProbeLit has given this wheel its own copy by now
        protected override void Changed(EntityNet was, bool first) { if (E.turn < mine - 0.3f) mine = E.turn; }
        private float At(int h) { Vector3 p = transform.InverseTransformPoint(P.hands[h]); return Mathf.Atan2(p.y, p.x); }
        private void Work(int h, float dt)
        {
            float a = At(h), turned = P.InHeadset ? Mathf.Abs(Angle.Wrap(a - last[h])) : dt * 5.2f; last[h] = a; if (turned > 1.2f) turned = 0; mine = Mathf.Min(1, mine + turned / Whole); mineAt = Time.time; sent += turned / Whole; click -= turned;
            if (click < 0) { click = 0.8f; Sound.Play("valve_turn", spot.At, 0.6f); P.Buzz(h, 0.25f, 0.03f); } if (sent > 0.055f || mine >= 1 && sent > 0) { float s = Mathf.Min(0.12f, sent); Use(s); sent = Mathf.Max(0, sent - 0.12f); }
        }
        private void Update()
        {
            float dt = Time.deltaTime, want = Mathf.Max(E.turn, Time.time - mineAt < 0.6f ? mine : 0); shown += (want - shown) * Mathf.Min(1, dt * 12); wheel.localRotation = Turn.Z(-shown * Whole); if (E.state == 1 && Random.value < dt * 3 && P && (P.Head - transform.position).sqrMagnitude < 81) Effects.Instance.Steam(Near(0, 0.02f, -0.05f), Vector3.up, 0.05f, 0.3f);
        }
    }
}
