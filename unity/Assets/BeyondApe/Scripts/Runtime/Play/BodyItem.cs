using System.Collections.Generic;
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
        private TornPiece torn; private float tried, squeezed; private bool wasTight;
        /// <summary>Every one of them, for a blade to look through.</summary>
        public static readonly List<BodyItem> All = new List<BodyItem>(); private void OnEnable() => All.Add(this); private void OnDisable() => All.Remove(this); [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Fresh() { All.Clear(); gone.Clear(); }
        public TornPiece Torn => torn;
        /// <summary>The blade has left it since the last cut. One swing makes one cut, however long the steel stays in there.</summary>
        public bool Clear { get; set; } = true; /// <summary>Since when it has had this shape. The swing that made it does not cut it again.</summary>
        public float Since { get; private set; } = -9; private float cutAt = -9, metAt = -9; private Vector3 met; private int pool = -1; private bool pooled = true;
        /// <summary>It is there, nobody else has it, and it was not cut only just now.</summary>
        public bool Cuttable => torn && torn.Ready && Net.kind == ItemKind.Body && (Net.state == ItemState.Rest || Net.state == ItemState.Air || Mine == 0) && Time.time - cutAt > 0.3f && !Settings.Data.softScares;
        /// <summary>This player has just cut it. It is felt and heard now; it comes apart when the host says so.</summary>
        public void Met(Vector3 at, Vector3 way) { cutAt = metAt = Time.time; met = way; Clear = false; Sound.Play("cut_off" + Random.Range(0, 3), at, 0.95f, 0.96f + Random.value * 0.1f, 1.8f, 34); if (Blood.Instance) Blood.Instance.Burst(at, way.normalized * 1.8f + Vector3.up * 0.4f, 9, 0.9f); }
        /// <summary>The nearest one somebody is looking at.</summary>
        public static bool Ahead(Vector3 eye, Vector3 way, float reach, out BodyItem best) { best = null; float bd = 99; foreach (BodyItem b in All) { if (!b.Cuttable) continue; Vector3 d = b.At - eye; float l = d.magnitude; if (l > reach + 0.4f || Vector3.Dot(d, way) < 0.72f * l || l >= bd) continue; bd = l; best = b; } return best; }
        /// <summary>What has just stopped being one piece, for the parts of it that the host has not told us about yet.</summary>
        private static readonly List<(TornPiece torn, int whose, int remains, ulong[] code, float at, Vector3 way)> gone = new List<(TornPiece, int, int, ulong[], float, Vector3)>();
        public override bool Free => base.Free && torn; public override Vector3 At => torn ? torn.Middle : Net.pos;

        public override void Apply(ItemNet n, bool first = false)
        {
            ItemNet was = Net; bool fresh = first || !torn || was.state == ItemState.Used || was.remains != n.remains || was.piece != n.piece || was.whose != n.whose || !Slicing.Same(was.Code(), n.Code()); Net = n; kind = ItemKind.Body; Dropped = false; bool mine = n.by == RoomState.Instance.MySeat; if (n.state != ItemState.Held || !mine) Mine = -1;
            if (n.state == ItemState.Used) { flying = false; Dry(); if (torn) torn.Mend(Expedition.Props && Expedition.Props.Find(n.remains, out Vector3 to) && (to - torn.Middle).sqrMagnitude < 36 ? to + Vector3.up * 0.45f : torn.Middle + Vector3.up * 0.3f); torn = null; return; }
            bool seen = false; if (fresh) { Since = Time.time; seen = Find(n, !first && was.state != ItemState.Used && was.whose == n.whose && was.remains == n.remains ? was : default); } if (!torn) return; torn.Struck = Shoved;
            if (n.state == ItemState.Held) { flying = false; if (mine) Mine = n.hand; Hang(n.by, n.hand, n.part == Item.Anywhere ? -1 : n.part); }
            else if (n.state == ItemState.Air) { if (!(flying && Time.time - t0 < 0.5f)) Fly(n.from, n.vel); }
            else if (seen && ((torn.Middle - n.pos).sqrMagnitude > 0.25f || torn.Held)) torn.Throw(n.pos, 1.7f); // it has just come off, so it falls to where the host says it lies
            else { if (!torn.Flying) flying = false; torn.Land(n.pos); }
        }
        /// <summary>The very piece that came off a moment ago if this device saw it happen, or one like it.</summary>
        private bool Find(ItemNet n, ItemNet was)
        {
            bool soft = Settings.Data.softScares, cut = n.piece == Piece.Sliced, main = cut ? n.main : Takedowns.Main(n.piece); ulong[] code = cut ? n.Code() : null; if (cut && !soft && Parted(n, was, code)) return true; if (soft && cut && torn && main) return true; /* still the same whole body */ if (torn) torn.Give(); pooled = !cut; if (cut) Dry();
            torn = soft && !main ? null : Killing.Claim(n.whose, soft ? Piece.Whole : n.piece, soft ? null : code); if (torn) return true; if (soft && !main) return false; // nobody who asked for that sees people in pieces
            torn = TornPiece.Take(soft ? Piece.Whole : n.piece, cut ? Fragment.Of(code) : null); if (!torn) return false; Look look = RoomState.Instance.Seat(n.whose, out PlayerRow row) ? Look.Unpack(row.look.ToString()) : new Look { fur = n.fur }; torn.Dress(look, soft); torn.Lay(n.pos, n.yaw); return false;
        }
        /// <summary>A blade went through it, or through what this was a part of. Then it goes on from exactly there.</summary>
        private bool Parted(ItemNet n, ItemNet was, ulong[] code)
        {
            for (int i = gone.Count - 1; i >= 0; i--) if (!gone[i].torn || Time.time - gone[i].at > 1.5f) gone.RemoveAt(i);
            TornPiece old = null; Vector3 way = default; bool mine = was.whose == n.whose && was.state != ItemState.Used && torn && Slicing.Follows(code, was.Shape.code); if (mine) { old = torn; way = Time.time - metAt < 0.8f ? met : Vector3.zero; gone.Add((old, n.whose, n.remains, was.Shape.code, Time.time, way)); }
            else { foreach (var g in gone) if (g.whose == n.whose && g.remains == n.remains && Slicing.Follows(code, g.code)) { old = g.torn; way = g.way; } if (!old) foreach (BodyItem b in All) if (b != this && b.torn && b.Net.state != ItemState.Used && b.Net.whose == n.whose && b.Net.remains == n.remains && Slicing.Follows(code, b.Net.Shape.code)) { old = b.torn; way = Time.time - b.metAt < 0.8f ? b.met : Vector3.zero; } }
            if (!old) return false; TornPiece now = TornPiece.From(old, Fragment.Of(code)); if (!now) return false; if (torn && torn != old) torn.Give(); torn = now; cutAt = Time.time; Clear = false; pooled = false; Dry(); if (mine) old.Leave(); now.Part(way * 0.12f, 1); now.Opened(way, mine && way == Vector3.zero); return true;
        }
        /// <summary>A pool of its own spreads under it, where it comes to lie.</summary>
        private void Pooled() { if (pooled || Net.state != ItemState.Rest || !torn || !torn.Still) return; pooled = true; if (Net.main || !Blood.Instance || Settings.Data.softScares) return; pool = Blood.Instance.Pool(torn.Middle, Mathf.Lerp(0.35f, 1.3f, Mathf.Sqrt(torn.Form.share)) * Gore.Pools, true); }
        private void Dry() { if (pool >= 0 && Blood.Instance) Blood.Instance.Drain(pool); pool = -1; }
        private void Hang(int seat, int hand, int part) { tried = Time.time; NetPlayer p = NetPlayer.BySeat(seat); if (!p || !p.Seen && !p.Local) return; Transform t = p.body.arms[hand * 3 + 2]; if (torn.Hand != t && !Killing.OnBlade(torn, p, hand, torn.behind)) torn.Hold(t, part, p.Palm(hand)); }
        /// <summary>This player hit it where it lies. A light touch only moves an arm; a real one sends it off, for everybody.</summary>
        private bool Shoved(Vector3 v)
        {
            if (Net.state != ItemState.Rest || Mine >= 0 || Dropped || v.sqrMagnitude < 9 || !GameDirector.Instance) return false; v = Vector3.ClampMagnitude(v, Hunter.Shows ? 9 : 5.5f); Vector3 from = torn.Middle + Vector3.up * 0.04f; Fly(from, v); GameDirector.Instance.ShoveRpc(Net.id, from, v); return true;
        }
        private void Fly(Vector3 at, Vector3 vel) { path.Clear(); path.Add(at); Game.ThrowPath(PhysicsWorld.Instance, at, vel, out _, out _, path, Net.piece == Piece.Sliced ? Net.Shape.Girth : Takedowns.Girth(Net.piece), lies: Net.piece == Piece.Sliced ? Net.Shape.Width : Takedowns.Width(Net.piece)); flying = true; t0 = Time.time; torn.Fly(path, t0); }

        public override float Distance(Vector3 palm, Vector3 tip, out int part) { part = 0; if (!torn) return 99; float a = torn.Reach(palm, out int i), b = torn.Reach(tip, out int j); part = a < b ? i : j; return Mathf.Max(0, Mathf.Min(a, b)); }
        public override void Grab(int hand, int part) { Mine = hand; flying = Dropped = false; if (torn && NetPlayer.Mine) Hang(NetPlayer.Mine.Seat, hand, part); }
        public override void Undo() { Mine = -1; if (!torn) return; if (Net.state == ItemState.Held) Hang(Net.by, Net.hand, Net.part == Item.Anywhere ? -1 : Net.part); else torn.Settle(Net.pos); }
        /// <summary>It flies by its middle, not by the bit that was held.</summary>
        public override void Release(Vector3 at, Vector3 vel) { Mine = -1; Dropped = true; if (torn) Fly(at, vel); }

        protected override void Follow(PlayerRig p, float dt)
        {
            if (!torn) return; Pooled(); if (flying && !torn.Flying) flying = false; if (Net.state != ItemState.Held && Mine < 0 || Dropped) return; if (!torn.Hand && Time.time - tried > 0.2f) Hang(Net.by, Net.hand, Net.part == Item.Anywhere ? -1 : Net.part);
            // Whoever has it can wring it out: the more the fingers close, the more there is.
            float tight = 0; if (Mine >= 0) tight = p.InHeadset ? p.controls[Mine].trigger : 0; else { NetPlayer q = NetPlayer.BySeat(Net.by); if (q && q.Seen && (q.Shown.flags & PoseFlags.Desk) == 0) tight = Net.hand == 0 ? q.Shown.c0 : q.Shown.c2; }
            bool now = tight > (wasTight ? 0.55f : 0.8f); if (now && !wasTight && Time.time - squeezed > 0.18f) { squeezed = Time.time; torn.Squeeze(1); if (Mine >= 0) p.Buzz(Mine, 0.7f, 0.06f); } wasTight = now;
        }
        private void OnDestroy() { Dry(); if (torn) torn.Give(); }
    }
}
