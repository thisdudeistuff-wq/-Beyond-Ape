using System.Collections.Generic;
using BeyondApe.Core;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>
    /// What a monster leaves behind: the pieces, where the host says they came to rest. While the one they belonged to can still come back, there is a
    /// faint warmth over them that a friend can reach into, and then everything flows back together. Afterwards they stay, as a warning.
    /// </summary>
    public sealed class RemainsPart : PuzzlePart
    {
        [Tooltip("Shown while a friend can still call them back.")] public GameObject warmth;
        public HandSpot spot;
        private readonly List<TornPiece> pieces = new List<TornPiece>(); private readonly List<int> pools = new List<int>(); private readonly List<Vector3> spots = new List<Vector3>(); private float ask = -9, born, poolAt; private bool poured; private Loop buzz; private string who = "them"; private int seat;
        // How wide the blood under each piece gets, in metres.
        private static readonly float[] Wide = { 1.1f, 0.55f, 0.5f, 0.5f, 1.7f, 1.2f, 1.4f, 1.8f, 1.7f, 1.4f, 1.4f, 1.6f };

        protected override void Begin()
        {
            seat = E.value / 10000; RoomState r = RoomState.Instance; Look look = default; bool known = false; if (r && r.Seat(seat, out PlayerRow row)) { who = row.name.ToString(); look = Look.Unpack(row.look.ToString()); known = true; }
            Shape(look, known); spot.repeats = true; spot.Open = () => E.state == 0 && r && r.Me(out PlayerRow me) && me.status == Status.Alive && !me.beast; spot.Prompt = () => $"Call {who} back"; spot.Touched = (h, _) => Call(h); spot.Gripped = Call;
        }
        /// <summary>Take the pieces out of the monster's hands, or lay them out if this device was not there when it happened.</summary>
        private void Shape(Look look, bool known)
        {
            bool soft = Settings.Data.softScares; Vector3 at = transform.position; List<TornPiece> held = E.state == 0 ? Killing.Claim(seat) : null; if (held != null) { foreach (TornPiece p in held) if (p) { pieces.Add(p); Vector3 to = Takedowns.Rest(PhysicsWorld.Instance, p.piece, at, E.turn); spots.Add(to); if (p.Holding) p.Throw(to, Way(p.piece), 1.3f + Random.value * 0.6f, p.weight > 0.6f ? 130 : 420); } return; }
            if (E.state == 2) return; foreach (Piece k in Takedowns.Pieces(soft ? Takedown.Slam : (Takedown)Mathf.Clamp(E.index, 0, Takedowns.Count - 1))) { TornPiece p = TornPiece.Take(k); if (!p) continue; if (!known) look = new Look { fur = E.value % 10000 }; p.Dress(look, soft); Vector3 to = Takedowns.Rest(PhysicsWorld.Instance, k, at, E.turn); spots.Add(to); p.Lay(to, Way(k)); pieces.Add(p); }
        }
        /// <summary>The first piece lies the way they fell. The rest lie as they come.</summary>
        private float Way(Piece p) => p is Piece.Head or Piece.ArmL or Piece.ArmR or Piece.Lower or Piece.Left ? E.turn + (int)p * 1.3f : E.yaw;
        private void Call(int h) { if (Time.time - ask < 0.6f) return; ask = Time.time; Use(); P.Buzz(h, 1, 0.2f); }
        protected override void Changed(EntityNet was, bool first)
        {
            if (first) { born = E.state == 0 ? Time.time : -99; poolAt = Time.time + (E.state == 0 ? 0.7f : 0); } warmth.SetActive(E.state == 0); if (first || E.state == was.state) { if (first && E.state == 2) gameObject.SetActive(false); return; }
            Vector3 mid = transform.position + Vector3.up * 0.45f; if (was.state == 0) { Sound.Play("return", mid, 0.9f, 1, 2, 30); if (Effects.Instance) Effects.Instance.Sparkle(mid, new Color(1, 0.62f, 0.25f), 26); }
            if (E.state != 2) return; if (Effects.Instance) Effects.Instance.Smoke(mid, 14, 1.1f); foreach (TornPiece p in pieces) if (p) p.Mend(mid); pieces.Clear(); Dry(); gameObject.SetActive(false);
        }
        private void Dry() { if (Blood.Instance) foreach (int i in pools) Blood.Instance.Drain(i); pools.Clear(); }
        private void Update()
        {
            if (!poured && Time.time > poolAt) { poured = true; if (Blood.Instance) for (int i = 0; i < pieces.Count; i++) if (pieces[i]) pools.Add(Blood.Instance.Pool(spots[i], Wide[(int)pieces[i].piece] * (Settings.Data.softScares ? 0.4f : 1), E.state == 0)); }
            if (!P) return; float age = Time.time - born; bool near = (P.Head - transform.position).sqrMagnitude < 100; if (near && E.state == 0 && Effects.Instance && Random.value < Time.deltaTime * 7) Effects.Instance.Ember(transform.position + new Vector3(Random.Range(-0.5f, 0.5f), 0.08f, Random.Range(-0.5f, 0.5f)));
            if (near && buzz == null && age > 20) buzz = Sound.Loop("flies", transform.position + Vector3.up * 0.35f, 0.35f, 0.6f, 8); else if (!near && buzz != null) { buzz.Stop(0.5f); buzz = null; }
        }
        private void OnDisable() { buzz?.Stop(0.1f); buzz = null; }
        private void OnDestroy() { foreach (TornPiece p in pieces) if (p) p.Give(); Dry(); }
    }
}
