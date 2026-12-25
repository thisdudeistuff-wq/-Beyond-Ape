using System.Collections.Generic;
using UnityEngine;

namespace BeyondApe.Core
{
    /// <summary>Where a blade goes through somebody, and what is left on either side.</summary>
    public static class Slicing
    {
        /// <summary>The middle of what a hand has hold of, on the model.</summary>
        public static Vector3 Place(Grip g) => g switch { Grip.Head => new Vector3(0, 0.05f, -0.05f), Grip.ArmL => Slice.On(Slice.ArmL, 0.34f), Grip.ArmR => Slice.On(Slice.ArmR, 0.34f), Grip.Back => new Vector3(0, -0.22f, -0.14f), Grip.Waist => new Vector3(0, -0.42f, -0.05f), Grip.HipL => new Vector3(-0.08f, -0.43f, -0.05f), Grip.HipR => new Vector3(0.08f, -0.43f, -0.05f), _ => new Vector3(0, -0.21f, 0.03f) };
        /// <summary>Straight through this place on the model, in this direction.</summary>
        public static Slice At(Vector3 p, Vector3 n)
        {
            n = n.sqrMagnitude > 1e-6f ? n.normalized : Vector3.up; int r = Slice.Region(p); if (r != Slice.Trunk && Vector3.Dot(p - Slice.Shoulder(r), Slice.Along(r)) < Slice.Join + 0.05f) r = Slice.Trunk; /* right at the shoulder it takes some of the body with it */ return Slice.Clean(new Slice(r, n, Vector3.Dot(n, p)));
        }
        /// <summary>For whoever does not swing a real arm: somewhere around there, at any angle.</summary>
        public static Slice Any(Grip g, System.Func<float> dice)
        {
            float R() => dice() * 2 - 1; switch (g)
            {
                case Grip.Head: return At(new Vector3(R() * 0.03f, -0.10f + dice() * 0.19f, -0.05f + R() * 0.03f), new Vector3(R() * 1.1f, 1, R() * 0.6f));
                case Grip.ArmL: case Grip.ArmR: { int a = g == Grip.ArmL ? Slice.ArmL : Slice.ArmR; return At(Slice.On(a, 0.16f + dice() * 0.42f), Slice.Along(a) + new Vector3(R(), R(), R()) * 0.7f); }
                case Grip.Chest: case Grip.Back: return At(new Vector3(R() * 0.07f, -0.23f + R() * 0.09f, -0.06f), new Vector3(R() * 1.7f, 1, R() * 0.7f));
                default: return At(new Vector3(R() * 0.05f, -0.41f + R() * 0.05f, -0.05f), new Vector3(R() * 1.0f, 1, R() * 0.5f));
            }
        }
        /// <summary>What somebody sent, made sensible. Nothing, or nonsense, becomes a cut through where they were hit.</summary>
        public static ulong Check(ulong cut, Grip g, Rng dice)
        {
            Slice s = cut == 0 || (cut & 3) == Slice.Note ? Any(g, dice.Next) : Slice.Clean(Slice.Unpack(cut)); if (!Fragment.Of((ulong[])null).Split(s, out _, out _)) s = new Slice(Slice.Trunk, Vector3.up, -0.385f); return s.Pack();
        }
        /// <summary>The two halves of a whole body. The first one is the heavier, and stays where they fell.</summary>
        public static bool Halves(ulong cut, out Fragment a, out Fragment b) => Fragment.Of((ulong[])null).Split(Slice.Unpack(cut), out a, out b);
        /// <summary>The hand that still has this half after the cut, or -1. Steel holds nothing.</summary>
        public static int Hand(Fragment f, Grip left, Grip right) => left != Grip.None && !Takedowns.Steel(left) ? f.Has(Place(left)) ? 0 : -1 : right != Grip.None && !Takedowns.Steel(right) && f.Has(Place(right)) ? 1 : -1;
        /// <summary>One code belongs to another when it is the same, with one more cut at the end.</summary>
        public static bool Follows(ulong[] now, ulong[] before) { if (now == null || before == null || now.Length != before.Length + 1) return false; for (int i = 0; i < before.Length; i++) if (now[i] != before[i]) return false; return true; }
        public static bool Same(ulong[] a, ulong[] b) { int n = a?.Length ?? 0; if (n != (b?.Length ?? 0)) return false; for (int i = 0; i < n; i++) if (a[i] != b[i]) return false; return true; }
    }

    public sealed partial class GamePlayer
    {
        /// <summary>The cut that ended it, and which way the blade was going.</summary>
        public ulong cut; public Vector3 swing; internal float carvedAt = -9;
    }

    /// <summary>What is already in pieces can be cut again: on the floor, in the air, or in the monster's own hand.</summary>
    public sealed partial class Game
    {
        /// <summary>The shape of a piece that lies about.</summary>
        public static Fragment Shape(Item i) => i.piece == Piece.Sliced ? Fragment.Of(i.code) : Fragment.Of(i.piece);

        /// <summary>A blade went through something that was somebody.</summary>
        public bool Carve(int pid, int id, ulong cut, Vector3 at, Vector3 way)
        {
            if (id < 0 || id >= items.Count || !Swinging(pid, out GamePlayer p) || !Bladed(p) || Time < p.carvedAt || (cut & 3) == Slice.Note) return false; Item i = items[id]; if (i.kind != ItemKind.Body || i.state == ItemState.Used || i.state == ItemState.Held && (i.by != pid || i.hand != 0) || Time < i.cutAt + 0.28f) return false;
            float speed = Mathf.Min(way.magnitude, 9); if (speed < CutFrom * 0.95f) return false; Vector3 now = i.state == ItemState.Air ? OnItsWay(i) : i.state == ItemState.Held ? p.hands[0] : i.pos + Vector3.up * 0.1f, eye = p.prey.head; float reach = p.body.Info.size * 1.35f + 1.2f; if (!Near(at, now, i.state == ItemState.Air ? 2.6f : 1.7f) || !Near(at, eye, reach) || !Nav.Sees(eye, at + Vector3.up * 0.06f)) return false;
            Fragment f = Shape(i); if (!f.Split(Slice.Clean(Slice.Unpack(cut)), out Fragment a, out Fragment b)) return false; way = way.normalized * speed; p.carvedAt = Time + 0.05f; i.cutAt = Time; bool held = i.state == ItemState.Held, air = i.state == ItemState.Air; int part = Item.Anywhere;
            if (held)
            {
                // The hand keeps the side it has hold of.
                var was = new Ragdoll(f); Vector3 grip = was.bind[i.part < was.Count ? i.part : was.core]; if (!a.Has(grip) && b.Has(grip)) (a, b) = (b, a); var next = new Ragdoll(a); float bd = 99; for (int k = 0; k < next.Count; k++) { float d = (next.bind[k] - grip).sqrMagnitude; if (d < bd) { bd = d; part = k; } }
            }
            Vector3 v = Vector3.zero; if (air && i.way != null && i.way.Count > 1) { int k = Mathf.Clamp(Mathf.RoundToInt((Time - (i.lands - i.flight)) * 60), 1, i.way.Count - 1); v = (i.way[k] - i.way[k - 1]) * 60; }
            bool main = i.main; i.piece = Piece.Sliced; i.code = a.code; i.part = part; i.lands = Time; Item j = Body(Piece.Sliced, i.whose, i.remains); if (j == i) return false; j.fur = i.fur; j.code = b.code; j.cutAt = Time; j.pos = now; i.main = main && a.share >= b.share; j.main = main && !i.main;
            // Apart they go: the lighter one further, with the blade.
            Vector3 push = way * 0.32f; push.y = Mathf.Clamp(push.y, -0.4f, 1.2f) + 1.3f; float Light(Fragment q) => 1.15f - q.Weight * 0.75f; if (air) Send(i, now, v + push * (0.4f * Light(a)), pid); else host.ItemChanged(i); Send(j, now + Vector3.up * 0.05f, v + push * Light(b), pid); MakeNoise(at, 0.6f, 0, NoiseKind.Machine); if (main) Warm(i.remains); return true;
        }
    }
}
