using BeyondApe.Core;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>
    /// What a monster leaves behind. While the one it belonged to can still come back, there is a faint warmth over it that a friend can reach into.
    /// Afterwards it stays where it is, as a warning.
    /// </summary>
    public sealed class RemainsPart : PuzzlePart
    {
        [Tooltip("Parts that take the colour of the ape it was.")] public Renderer[] fur = new Renderer[0];
        [Tooltip("Shown while a friend can still call them back.")] public GameObject warmth;
        public HandSpot spot; public Transform pool;
        private float ask = -9, born; private Loop buzz; private string who = "them"; private int seat;
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        protected override void Begin()
        {
            seat = E.value / 10000; RoomState r = RoomState.Instance; if (r && r.Seat(seat, out PlayerRow row)) { who = row.name.ToString(); Color c = (Catalog.FurColor(Look.Unpack(row.look.ToString()).fur) * 0.7f).gamma; c.a = 1; foreach (Renderer f in fur) foreach (Material m in f.materials) m.SetColor(BaseColor, c); }
            spot.repeats = true; spot.Open = () => E.state == 0 && r && r.Me(out PlayerRow me) && me.status == Status.Alive && !me.beast; spot.Prompt = () => $"Call {who} back"; spot.Touched = (h, _) => Call(h); spot.Gripped = Call;
        }
        private void Call(int h) { if (Time.time - ask < 0.6f) return; ask = Time.time; Use(); P.Buzz(h, 1, 0.2f); }
        protected override void Changed(EntityNet was, bool first)
        {
            if (first) { born = E.state == 0 ? Time.time : -99; pool.localScale = Vector3.one * (E.state == 0 ? 0.2f : 1); } warmth.SetActive(E.state == 0); if (!first && was.state == 0 && E.state == 1) { Sound.Play("return", transform.position + Vector3.up * 0.4f, 0.9f, 1, 2, 30); if (Effects.Instance) Effects.Instance.Sparkle(transform.position + Vector3.up * 0.4f, new Color(1, 0.62f, 0.25f), 26); } if (E.state == 2) gameObject.SetActive(false);
        }
        private void Update()
        {
            float age = Time.time - born, k = Mathf.Clamp01(age / 7); pool.localScale = Vector3.one * Mathf.Lerp(0.2f, 1, 1 - (1 - k) * (1 - k)); if (!P) return; bool near = (P.Head - transform.position).sqrMagnitude < 100; if (near && E.state == 0 && Effects.Instance && Random.value < Time.deltaTime * 7) Effects.Instance.Ember(transform.position + new Vector3(Random.Range(-0.5f, 0.5f), 0.08f, Random.Range(-0.5f, 0.5f)));
            if (near && buzz == null && age > 20) buzz = Sound.Loop("flies", transform.position + Vector3.up * 0.35f, 0.35f, 0.6f, 8); else if (!near && buzz != null) { buzz.Stop(0.5f); buzz = null; }
        }
        private void OnDestroy() { buzz?.Stop(0.1f); foreach (Renderer f in fur) if (f) foreach (Material m in f.materials) Destroy(m); }
    }
}
