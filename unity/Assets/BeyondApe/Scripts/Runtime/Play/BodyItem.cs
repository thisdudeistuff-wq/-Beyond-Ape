using BeyondApe.Core;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>
    /// What is left of somebody, as a thing to pick up. The host knows who has which piece and where it lies; the piece itself is a ragdoll that hangs
    /// from the hand, follows the path of the throw, and flops down at the end of it.
    /// </summary>
    public sealed class BodyItem : Carryable
    {
        private TornPiece torn; private float tried, squeezed; private bool wasTight; private readonly float[] curl = new float[2];
        public override bool Free => base.Free && torn; public override Vector3 At => torn ? torn.Middle : Net.pos;

        public override void Apply(ItemNet n, bool first = false)
        {
            ItemNet was = Net; bool fresh = first || !torn || was.state == ItemState.Used || was.remains != n.remains || was.piece != n.piece || was.whose != n.whose; Net = n; kind = ItemKind.Body; Dropped = false; bool mine = n.by == RoomState.Instance.MySeat; if (n.state != ItemState.Held || !mine) Mine = -1;
            if (n.state == ItemState.Used) { flying = false; if (torn) torn.Mend(Expedition.Props && Expedition.Props.Find(n.remains, out Vector3 to) && (to - torn.Middle).sqrMagnitude < 36 ? to + Vector3.up * 0.45f : torn.Middle + Vector3.up * 0.3f); torn = null; return; }
            bool seen = false; if (fresh) seen = Find(n); if (!torn) return; torn.Struck = Shoved;
            if (n.state == ItemState.Held) { flying = false; if (mine) Mine = n.hand; Hang(n.by, n.hand, n.part == Item.Anywhere ? -1 : n.part); }
            else if (n.state == ItemState.Air) { if (!(flying && Time.time - t0 < 0.5f)) Fly(n.from, n.vel); }
            else if (seen && ((torn.Middle - n.pos).sqrMagnitude > 0.25f || torn.Held)) torn.Throw(n.pos, 1.7f); // it has just come off, so it falls to where the host says it lies
            else { if (!torn.Flying) flying = false; torn.Land(n.pos); }
        }
        /// <summary>The very piece that came off a moment ago if this device saw it happen, or one like it.</summary>
        private bool Find(ItemNet n)
        {
            if (torn) torn.Give(); bool soft = Settings.Data.softScares, main = Takedowns.Main(n.piece); torn = soft && !main ? null : Killing.Claim(n.whose, soft ? Piece.Whole : n.piece); if (torn) return true; if (soft && !main) return false; // nobody who asked for that sees people in pieces
            torn = TornPiece.Take(soft ? Piece.Whole : n.piece); if (!torn) return false; Look look = RoomState.Instance.Seat(n.whose, out PlayerRow row) ? Look.Unpack(row.look.ToString()) : new Look { fur = n.fur }; torn.Dress(look, soft); torn.Lay(n.pos, n.yaw); return false;
        }
        private void Hang(int seat, int hand, int part) { tried = Time.time; NetPlayer p = NetPlayer.BySeat(seat); if (!p || !p.Seen && !p.Local) return; Transform t = p.body.arms[hand * 3 + 2]; if (torn.Hand != t && !Killing.OnBlade(torn, p, hand, torn.behind)) torn.Hold(t, part, p.Palm(hand)); }
        /// <summary>This player hit it where it lies. A light touch only moves an arm; a real one sends it off, for everybody.</summary>
        private bool Shoved(Vector3 v)
        {
            if (Net.state != ItemState.Rest || Mine >= 0 || Dropped || v.sqrMagnitude < 9 || !GameDirector.Instance) return false; v = Vector3.ClampMagnitude(v, Hunter.Shows ? 9 : 5.5f); Vector3 from = torn.Middle + Vector3.up * 0.04f; Fly(from, v); GameDirector.Instance.ShoveRpc(Net.id, from, v); return true;
        }
        private void Fly(Vector3 at, Vector3 vel) { path.Clear(); path.Add(at); Game.ThrowPath(PhysicsWorld.Instance, at, vel, out _, out _, path, Takedowns.Girth(Net.piece), lies: Takedowns.Width(Net.piece)); flying = true; t0 = Time.time; torn.Fly(path, t0); }

        public override float Distance(Vector3 palm, Vector3 tip, out int part) { part = 0; if (!torn) return 99; float a = torn.Reach(palm, out int i), b = torn.Reach(tip, out int j); part = a < b ? i : j; return Mathf.Max(0, Mathf.Min(a, b)); }
        public override void Grab(int hand, int part) { Mine = hand; flying = Dropped = false; if (torn && NetPlayer.Mine) Hang(NetPlayer.Mine.Seat, hand, part); }
        public override void Undo() { Mine = -1; if (!torn) return; if (Net.state == ItemState.Held) Hang(Net.by, Net.hand, Net.part == Item.Anywhere ? -1 : Net.part); else torn.Settle(Net.pos); }
        /// <summary>It flies by its middle, not by the bit that was held.</summary>
        public override void Release(Vector3 at, Vector3 vel) { Mine = -1; Dropped = true; if (torn) Fly(at, vel); }

        protected override void Follow(PlayerRig p, float dt)
        {
            if (!torn) return; if (flying && !torn.Flying) flying = false; if (Net.state != ItemState.Held && Mine < 0 || Dropped) return; if (!torn.Hand && Time.time - tried > 0.2f) Hang(Net.by, Net.hand, Net.part == Item.Anywhere ? -1 : Net.part);
            // Whoever has it can wring it out: the more the fingers close, the more there is.
            float tight = 0; if (Mine >= 0) tight = p.InHeadset ? p.controls[Mine].trigger : 0; else { NetPlayer q = NetPlayer.BySeat(Net.by); if (q && q.Seen && (q.Shown.flags & PoseFlags.Desk) == 0) tight = Net.hand == 0 ? q.Shown.c0 : q.Shown.c2; }
            bool now = tight > (wasTight ? 0.55f : 0.8f); if (now && !wasTight && Time.time - squeezed > 0.18f) { squeezed = Time.time; torn.Squeeze(1); if (Mine >= 0) p.Buzz(Mine, 0.7f, 0.06f); } wasTight = now;
        }
        private void OnDestroy() { if (torn) torn.Give(); }
    }
}
