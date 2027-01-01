using System.Collections.Generic;
using UnityEngine;

namespace BeyondApe.Core
{
    /// <summary>Where a monster's hand has closed on somebody. The last two are not grips: the blade that hand has turned into went through them, from the front or from behind.</summary>
    public enum Grip : byte { None, Head, ArmL, ArmR, Chest, Waist, Back, HipL, HipR, Steel, SteelBack }
    /// <summary>How somebody is finished. It follows from where they were grabbed, and with how many hands.</summary>
    public enum Takedown : byte { Slam, Head, ArmL, ArmR, Arms, Waist, Split, Open, Through, /* by a blade, at any place and any angle: see Slicing */ Cut }
    /// <summary>A part that comes away, or what stays behind without it.</summary>
    public enum Piece : byte { Whole, Head, ArmL, ArmR, Upper, Lower, Left, Right, NoHead, NoArmL, NoArmR, NoArms, Opened, Pierced, /* what a blade left: which part that is, its code says */ Sliced }

    /// <summary>What every device has to agree on about a takedown: which one it is, which pieces it leaves, whose hand has them, and where each comes to rest.</summary>
    public static class Takedowns
    {
        /// <summary>Seconds a monster can take to pull before it happens by itself, the soonest it can, and how long until the round goes on.</summary>
        public const float Strain = 1.15f, Soonest = 0.3f, After = 1.45f;
        /// <summary>How many different takedowns there are, not counting a blade.</summary>
        public const int Count = 9;

        private static readonly Piece[][] Made =
        {
            new[] { Piece.Whole }, new[] { Piece.NoHead, Piece.Head }, new[] { Piece.NoArmL, Piece.ArmL }, new[] { Piece.NoArmR, Piece.ArmR },
            new[] { Piece.NoArms, Piece.ArmL, Piece.ArmR }, new[] { Piece.Upper, Piece.Lower }, new[] { Piece.Right, Piece.Left }, new[] { Piece.Opened }, new[] { Piece.Pierced }
        };
        /// <summary>The pieces a takedown leaves. The first one lies where they fell.</summary>
        public static IReadOnlyList<Piece> Pieces(Takedown t) => Made[(int)t < Count ? (int)t : 0];

        private static bool Arm(Grip g) => g == Grip.ArmL || g == Grip.ArmR;
        /// <summary>Is this a blade that went through them, rather than a hand?</summary>
        public static bool Steel(Grip g) => g == Grip.Steel || g == Grip.SteelBack;
        /// <summary>The part of the skeleton a grip pulls on: a back is the other side of a chest, and either hip is the waist.</summary>
        public static Grip Part(Grip g) => g == Grip.Back || Steel(g) ? Grip.Chest : g == Grip.HipL || g == Grip.HipR ? Grip.Waist : g;
        /// <summary>What two hands, or one, are about to do.</summary>
        public static Takedown From(Grip left, Grip right)
        {
            // A chest that is held by the front opens, whether the other side of it is in a hand or on a blade. From the back it gives down the middle.
            if (left == Grip.Chest && (right == Grip.Chest || right == Grip.Steel) || left == Grip.Steel && right == Grip.Chest) return Takedown.Open; if (left == Grip.None && Steel(right) || right == Grip.None && Steel(left)) return Takedown.Through;
            left = Part(left); right = Part(right); if (left == Grip.Head || right == Grip.Head) return Takedown.Head;
            if (Arm(left) && Arm(right) && left != right) return Takedown.Arms;
            if (Arm(left) || Arm(right)) return (Arm(right) ? right : left) == Grip.ArmL ? Takedown.ArmL : Takedown.ArmR;
            if (left == Grip.Waist || right == Grip.Waist) return Takedown.Waist;
            return left == Grip.Chest && right == Grip.Chest ? Takedown.Split : Takedown.Slam;
        }
        /// <summary>How something would hold somebody to do this. Face to face, its right hand is on their left.</summary>
        public static void Grips(Takedown t, out Grip left, out Grip right)
        {
            left = right = Grip.None; switch (t)
            {
                case Takedown.Head: left = Grip.Chest; right = Grip.Head; break; case Takedown.ArmL: left = Grip.Chest; right = Grip.ArmL; break; case Takedown.ArmR: left = Grip.ArmR; right = Grip.Chest; break;
                case Takedown.Arms: left = Grip.ArmR; right = Grip.ArmL; break; case Takedown.Waist: left = Grip.Chest; right = Grip.Waist; break; case Takedown.Split: left = right = Grip.Back; break; case Takedown.Open: left = right = Grip.Chest; break; case Takedown.Through: right = Grip.Steel; break; default: right = Grip.Chest; break;
            }
        }
        /// <summary>The same for something whose right arm is a blade: it takes hold with its left, and the blade does what the other hand would have done.</summary>
        public static void Armed(ref Grip left, ref Grip right)
        {
            if (Steel(right)) return; bool one = left == Grip.None != (right == Grip.None); Grip g = left != Grip.None && Part(left) != Grip.Chest || right == Grip.None ? left : Part(right) != Grip.Chest || left == Grip.None ? right : left;
            left = g; right = g == Grip.None || one ? Grip.None : g == Grip.Back ? Grip.SteelBack : Grip.Steel;
        }
        /// <summary>The hand a piece stays in once it has come away: 0 left, 1 right, or -1 when it simply falls. Only somebody who is on a blade stays on it; pieces slide off.</summary>
        public static int Hand(Takedown t, Piece p, Grip left, Grip right)
        {
            if (p == Piece.Pierced) return Steel(right) ? 1 : Steel(left) ? 0 : -1; int h = Palm(p, left, right); return h == 0 && Steel(left) || h == 1 && Steel(right) ? -1 : h;
        }
        private static int Palm(Piece p, Grip left, Grip right)
        {
            left = Part(left); right = Part(right); switch (p)
            {
                case Piece.Whole: return right != Grip.None ? 1 : left != Grip.None ? 0 : -1; case Piece.Head: return right == Grip.Head ? 1 : 0; case Piece.ArmL: return right == Grip.ArmL ? 1 : 0; case Piece.ArmR: return left == Grip.ArmR && right != Grip.ArmR ? 0 : 1;
                case Piece.Lower: return right == Grip.Waist ? 1 : 0; case Piece.Upper: return right == Grip.Waist ? left == Grip.None ? -1 : 0 : right == Grip.None ? -1 : 1;
                case Piece.Left: return 1; case Piece.Right: return 0; case Piece.Opened: return left == Grip.None ? right == Grip.None ? -1 : 1 : 0; default: return -1;
            }
        }
        /// <summary>Things that are not players make up their own mind. Each kind has its habits.</summary>
        public static Takedown Habit(MonsterKind k, Rng dice)
        {
            float r = dice.Next(); switch (k)
            {
                case MonsterKind.Lank: return r < 0.24f ? Takedown.Head : r < 0.36f ? Takedown.ArmL : r < 0.48f ? Takedown.ArmR : r < 0.62f ? Takedown.Split : r < 0.74f ? Takedown.Arms : Takedown.Open;
                case MonsterKind.Hark: return r < 0.46f ? Takedown.Head : r < 0.60f ? Takedown.Slam : r < 0.76f ? Takedown.Waist : r < 0.82f ? Takedown.ArmL : r < 0.88f ? Takedown.ArmR : Takedown.Open; // the face closes over whatever is nearest
                case MonsterKind.Husk: return r < 0.24f ? Takedown.Arms : r < 0.46f ? Takedown.Split : r < 0.68f ? Takedown.Open : r < 0.82f ? Takedown.Waist : Takedown.Head; // it wants to know what you are stuffed with
                case MonsterKind.Bather: return r < 0.28f ? Takedown.Waist : r < 0.50f ? Takedown.Head : r < 0.64f ? Takedown.Arms : r < 0.76f ? Takedown.Slam : Takedown.Open;
                default: return Any(dice);
            }
        }

        /// <summary>Any of them that needs no blade.</summary>
        public static Takedown Any(Rng dice) => (Takedown)dice.Range(Count - 1);

        /// <summary>The piece that stays where they fell, whichever way they came apart.</summary>
        public static bool Main(Piece p) => p == Piece.Whole || p == Piece.Upper || p == Piece.Right || p >= Piece.NoHead && p != Piece.Sliced;
        /// <summary>How much floor a piece needs on every side of its middle to stay where it is.</summary>
        public static float Width(Piece p) => p == Piece.Head ? 0.1f : 0.26f;
        /// <summary>
        /// Would something this wide slide off here? A rim or a rail holds the middle of a body, but not the rest of it, and then every device sees it
        /// slump off to a side of its own.
        /// </summary>
        /// <param name="p">The middle of it, just above what holds it.</param><param name="going">Which way it was going, for when it could go either way.</param><param name="over">The way it goes.</param>
        public static bool Tips(IWorldQuery w, Vector3 p, float girth, float width, Vector3 going, out Vector3 over)
        {
            over = Vector3.zero; int none = 0; Vector3 best = Vector3.zero; float most = -99; going.y = 0; for (int k = 0; k < 8; k++)
            {
                Vector3 d = Angle.Forward(k * Mathf.PI / 4); if (w.Sweep(p, 0.03f, d * width, 0, out _) || w.Sweep(p + d * width, 0.03f, Vector3.down * (girth + 0.2f), 0, out _)) continue; none++; over += d; float like = Vector3.Dot(d, going); if (like > most) { most = like; best = d; }
            }
            if (none < 3) return false; if (over.sqrMagnitude < 0.5f) over = best; over = over.normalized; return true;
        }
        public static float Width(Item i) => i.piece == Piece.Sliced ? Fragment.Of(i.code).Width : Width(i.piece); public static float Girth(Item i) => i.piece == Piece.Sliced ? Fragment.Of(i.code).Girth : Girth(i.piece);
        /// <summary>How thick a piece is when it flies and rolls.</summary>
        public static float Girth(Piece p) => p == Piece.ArmL || p == Piece.ArmR ? 0.07f : p == Piece.Head ? 0.12f : 0.15f;

        /// <summary>
        /// Where a piece comes to rest. It only depends on what the host said and on the map, so it is the same spot for everybody, including people who arrive later.
        /// </summary>
        /// <param name="at">Where they fell, on the floor.</param><param name="turn">Which way loose pieces go, in radians.</param>
        public static Vector3 Rest(IWorldQuery w, Piece p, Vector3 at, float turn)
        {
            int n = (int)p; if (n == (int)Piece.Whole || n == (int)Piece.Upper || n == (int)Piece.Right || n >= (int)Piece.NoHead) return at;
            float side = p == Piece.ArmR ? 0.95f : p == Piece.ArmL ? -0.95f : p == Piece.Left ? 0.35f : 0, far = p == Piece.Left || p == Piece.Lower ? 0.95f : p == Piece.Head ? 1.7f : 1.35f; return Place(w, at, turn + side, far, Width(p));
        }
        /// <summary>The same for what a blade cut off: the lighter it is, the further it goes.</summary>
        public static Vector3 Rest(IWorldQuery w, Fragment f, bool main, Vector3 at, float turn) => main ? at : Place(w, at, turn, Mathf.Lerp(1.6f, 0.75f, Mathf.Clamp01(f.share * 2)), f.Width);
        private static Vector3 Place(IWorldQuery w, Vector3 at, float turn, float far, float width)
        {
            Vector3 best = at, from = at + Vector3.up * 0.42f; float most = 0;
            for (int k = 0; k < 6; k++)
            {
                // Straight on first, then further and further round, until there is room.
                float a = turn + (k % 2 == 0 ? 1 : -1) * ((k + 1) / 2) * 1.05f; Vector3 way = Angle.Forward(a); float go = w.Sweep(from, 0.15f, way * far, 0.10f, out SweepHit wall) ? Mathf.Max(0, wall.distance - 0.10f) : far; if (go <= most + 0.12f) continue;
                Vector3 over = from + way * go; if (!w.Sweep(over, 0, Vector3.down * 1.5f, 0, out SweepHit floor) || floor.normal.y < 0.6f || Tips(w, floor.point + Vector3.up * 0.16f, 0.15f, width, way, out _)) continue; most = go; best = floor.point; if (go > far * 0.7f) break;
            }
            return best;
        }
    }
}
