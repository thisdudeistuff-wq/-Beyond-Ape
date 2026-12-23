using UnityEngine;

namespace BeyondApe
{
    /// <summary>Amber: the money of this place. Sweep a hand through it.</summary>
    public sealed class ShardPart : PuzzlePart
    {
        public Renderer body; private float ask = -9; private Vector3 home;
        protected override void Begin() => home = transform.position;
        protected override void Changed(EntityNet was, bool first) { if (!first && was.state == 0 && E.state == 1) { Effects.Instance.Sparkle(home, new Color(1, 0.55f, 0.12f), 16); Sound.Play("shard", home, 0.8f); } gameObject.SetActive(E.state == 0); }
        private void Update()
        {
            if (!P) return; float t = Time.time, r = (P.Head - home).sqrMagnitude; bool near = r < 256; if (body.enabled != near) body.enabled = near; if (!near) return; transform.SetPositionAndRotation(home + Vector3.up * (Mathf.Sin(t * 1.6f + home.x) * 0.012f + 0.03f), Quaternion.Euler(0, (t * 0.9f + home.z) * -Mathf.Rad2Deg, 0));
            if (r > 9 || t - ask < 1) return; for (int h = 0; h < 2; h++) if ((P.hands[h] - home).magnitude < (P.InHeadset ? 0.19f : 0.34f)) { ask = t; Use(); P.Buzz(h, 0.5f, 0.04f); return; } if (!P.InHeadset && r < 0.384f) { ask = t; Use(); }
        }
    }
}
