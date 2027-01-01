using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BeyondApe
{
    /// <summary>The lift's keypad. Real keys that sink under a fingertip.</summary>
    public sealed class KeypadPart : PuzzlePart
    {
        [Tooltip("The keys for 0 to 9.")] public Transform[] keys = new Transform[10]; public Image screen; public TMP_Text[] digits = new TMP_Text[4]; public TMP_Text word; public HandSpot spot;
        private const float Face = -0.046f; private readonly Vector3[] home = new Vector3[10]; private readonly float[] press = new float[10]; private readonly bool[] down = new bool[2]; private readonly List<int> typed = new List<int>(); private int count;
        private static readonly Color Lit = new Color(0.49f, 1, 0.69f), Dim = new Color(0.17f, 0.35f, 0.25f), Bad = new Color(1, 0.42f, 0.29f);

        protected override void Begin() { for (int i = 0; i < 10; i++) home[i] = keys[i].localPosition; spot.Open = () => E.state != 2; spot.Prompt = () => Stage == 1 ? "Type the four digits" : "No signal yet"; }
        protected override void Changed(EntityNet was, bool first) { count = Mathf.Clamp(E.value, 0, 4); if (count < typed.Count || E.state == 1) typed.RemoveRange(Mathf.Min(count, typed.Count), Mathf.Max(0, typed.Count - count)); Draw(); }
        /// <summary>Somebody pressed a digit; the count follows a moment later.</summary>
        public void Keyed(int n) { while (typed.Count > count) typed.RemoveAt(typed.Count - 1); while (typed.Count < count) typed.Add(-1); typed.Add(n); }
        private void Draw()
        {
            screen.color = E.state == 1 ? new Color(0.165f, 0.03f, 0.024f) : E.state == 2 ? new Color(0.024f, 0.14f, 0.06f) : new Color(0.04f, 0.114f, 0.07f); word.gameObject.SetActive(E.state != 0); word.text = E.state == 1 ? "WRONG" : "ACCEPTED"; word.color = E.state == 1 ? Bad : Lit;
            for (int i = 0; i < 4; i++) { digits[i].gameObject.SetActive(E.state == 0); bool on = i < count; digits[i].text = on ? i < typed.Count && typed[i] >= 0 ? typed[i].ToString() : "\u2022" : "\u2013"; digits[i].color = on ? Lit : Dim; }
        }
        private void Press(int k, int hand) { press[k] = 1; Use(k); P.Buzz(hand, 0.45f, 0.025f); }
        private void LateUpdate()
        {
            for (int k = 0; k < 10; k++) { press[k] = Mathf.Max(0, press[k] - Time.deltaTime * 7); keys[k].localPosition = home[k] + new Vector3(0, 0, press[k] * 0.004f); } if (!P || !d || (P.Head - transform.position).sqrMagnitude > 2.56f || Stage != 1 || E.state != 0) return;
            if (P.InHeadset)
            {
                // The nearest key to the finger you can see, once for every time it comes up to the plate.
                for (int h = 0; h < 2; h++) { Vector3 tip = transform.InverseTransformPoint(P.points[h]); float deep = tip.z - Face; if (deep < -0.026f || deep > 0.10f) { down[h] = false; continue; } if (down[h] || deep < -0.014f) continue; int best = -1; float bd = 0.040f; for (int k = 0; k < 10; k++) { float away = Vector2.Distance(tip, home[k]); if (away < bd) { bd = away; best = k; } } if (best < 0) continue; down[h] = true; Press(best, h); }
                return;
            }
            Vector3 o = transform.InverseTransformPoint(P.Head), dir = transform.InverseTransformDirection(P.Forward); if (dir.z <= 0.01f) return; float t = (Face - o.z) / dir.z; Vector3 at = o + dir * t; for (int k = 0; k < 10; k++) if (Mathf.Abs(at.x - home[k].x) < 0.03f && Mathf.Abs(at.y - home[k].y) < 0.025f) { press[k] = Mathf.Max(press[k], 0.3f); if (P.controls[1].triggerDown) Press(k, 1); }
        }
    }
}
