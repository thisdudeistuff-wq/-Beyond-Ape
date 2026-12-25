using System.Collections.Generic;
using BeyondApe.Core;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>
    /// The place where somebody can be called back: a faint warmth over the biggest part of them, which goes wherever that is carried. A hand held in it
    /// brings them back, and then everything flows together again. The pieces themselves are things to pick up, and look after themselves.
    /// </summary>
    public sealed class RemainsPart : PuzzlePart
    {
        [Tooltip("Shown while a friend can still call them back.")] public GameObject warmth;
        public HandSpot spot;
        /// <summary>How long a hand has to stay, in seconds, so that picking somebody up is not the same as calling them.</summary>
        private const float Takes = 0.7f;
        private readonly List<int> pools = new List<int>(); private float ask = -9, born, poolAt, warm, felt = -1, hummed; private bool poured; private Loop buzz; private string who = "them"; private int seat;
        // How wide the blood under each piece gets, in metres.
        private static readonly float[] Wide = { 1.1f, 0.55f, 0.5f, 0.5f, 1.7f, 1.2f, 1.4f, 1.8f, 1.7f, 1.4f, 1.4f, 1.6f, 1.9f, 1.2f };

        protected override void Begin()
        {
            spot.repeats = true; spot.Open = () => E.state == 0 && RoomState.Instance && RoomState.Instance.Me(out PlayerRow me) && me.status == Status.Alive && !me.beast; spot.Prompt = () => warm > 0.05f ? $"Calling {who} back" : $"Hold a hand here to call {who} back"; spot.Touched = (h, _) => Feel(h); spot.Gripped = null;
        }
        /// <summary>A hand is in it.</summary>
        private void Feel(int h)
        {
            if (felt == Time.time) return; felt = Time.time; warm += Time.deltaTime; P.Buzz(h, 0.2f + 0.7f * warm / Takes, 0.03f); if (Time.time > hummed) { hummed = Time.time + 0.4f; Sound.Play("warm", transform.position + Vector3.up * 0.3f, 0.5f, 0.8f + 0.5f * warm, 1, 14); } if (warm < Takes || Time.time - ask < 0.8f) return; ask = Time.time; warm = 0; Use(); P.Buzz(h, 1, 0.2f);
        }
        /// <summary>The place may be used again for somebody else once it is empty.</summary>
        private void Fresh(bool first)
        {
            seat = E.value / 10000; RoomState r = RoomState.Instance; who = r && r.Seat(seat, out PlayerRow row) ? row.name.ToString() : "them"; Dry(); poured = false; warm = 0; bool now = E.state is 0 or 3 && !first || first && E.state == 0; born = now ? Time.time : -99; poolAt = Time.time + (now ? 0.7f : 0);
        }
        protected override void Changed(EntityNet was, bool first)
        {
            transform.position = E.pos; bool fresh = first || E.value != was.value || was.state == 2 && E.state != 2; if (fresh) Fresh(first); if (gameObject.activeSelf != (E.state != 2)) gameObject.SetActive(E.state != 2); warmth.SetActive(E.state == 0); if (fresh || E.state == was.state) return;
            Vector3 mid = transform.position + Vector3.up * 0.45f; if (E.state is 1 or 2 && was.state is 0 or 3) { Sound.Play("return", mid, 0.9f, 1, 2, 30); if (Effects.Instance) Effects.Instance.Sparkle(mid, new Color(1, 0.62f, 0.25f), 26); }
            if (E.state != 2) return; if (Effects.Instance) Effects.Instance.Smoke(mid, 14, 1.1f); Dry();
        }
        private void Dry() { if (Blood.Instance) foreach (int i in pools) Blood.Instance.Drain(i); pools.Clear(); }
        private void Update()
        {
            if (!poured && Time.time > poolAt && E.state != 2) { poured = true; bool soft = Settings.Data.softScares; if (Blood.Instance && !soft && E.index == (int)Takedown.Cut) pools.Add(Blood.Instance.Pool(E.pos, 1.5f * Gore.Pools, born > 0)); /* the rest of it bleeds where it lies, see BodyItem */ else if (Blood.Instance && !soft) foreach (Piece k in Takedowns.Pieces((Takedown)Mathf.Clamp(E.index, 0, Takedowns.Count - 1))) pools.Add(Blood.Instance.Pool(Takedowns.Rest(PhysicsWorld.Instance, k, E.pos, E.turn), Wide[(int)k] * Gore.Pools, born > 0)); }
            if (!P) return; if (Time.time - felt > 0.15f) warm = Mathf.Max(0, warm - Time.deltaTime * 2); float age = Time.time - born; bool near = (P.Head - transform.position).sqrMagnitude < 100; if (near && E.state == 0 && Effects.Instance && Random.value < Time.deltaTime * (7 + 60 * warm)) Effects.Instance.Ember(transform.position + new Vector3(Random.Range(-0.5f, 0.5f), 0.08f, Random.Range(-0.5f, 0.5f)));
            bool flies = near && age > 20 && E.state != 3; if (flies && buzz == null) buzz = Sound.Loop("flies", transform.position + Vector3.up * 0.35f, 0.35f, 0.6f, 8); else if (!flies && buzz != null) { buzz.Stop(0.5f); buzz = null; }
        }
        private void OnDisable() { buzz?.Stop(0.1f); buzz = null; }
        private void OnDestroy() => Dry();
    }
}
