using System.Collections.Generic;
using UnityEngine;

namespace BeyondApe.Core
{
    /// <summary>Things worth telling a player they did.</summary>
    public enum Feat : byte { Throw, Splat, Bowling, Double, Parts, Rescue, Punch, Cut }

    public sealed partial class GamePlayer
    {
        /// <summary>The flight this player is on, after a monster threw them. Null on the ground.</summary>
        public Toss toss; internal float tossAt, killedAt = -99; internal Beast thrower; internal int bowled, sender;
        /// <summary>Nobody is playing this one.</summary>
        public bool stray;
        /// <summary>Points for doing it well.</summary>
        public int style;
        internal readonly List<int> hits = new List<int>();
    }

    /// <summary>What happens to people who are thrown, and to what is left of people. Only the host runs it.</summary>
    public sealed partial class Game
    {
        /// <summary>How long a player who is the monster can play with somebody before it is over by itself, and the soonest they can be pulled apart. Nobody gets out of its hands unless it lets go of them.</summary>
        public const float Keeps = 8, Early = 1.1f;
        /// <summary>The most pieces of people that lie about at once.</summary>
        public const int MostBodies = 32;

        private float Holds(GamePlayer p) => Contest ? 1.3f : !Hunt ? HoldFor : p.heldBy is Beast b && !b.me.stray ? Keeps : 1.7f;
        /// <summary>From coming apart until the round goes on. Somebody who does it with their own hands does not have to stand there and watch.</summary>
        private float Aftermath(GamePlayer p) => p.thrower != null ? 0.6f : p.heldBy is Beast b && !b.me.stray ? 0.3f : Takedowns.After;

        // ---- throwing somebody ------------------------------------------------------------------------------------------
        /// <summary>A beast let go of whoever it had. A moving hand throws; an open one drops them.</summary>
        public bool Fling(int pid, Vector3 vel, Vector3? where = null)
        {
            if (!players.TryGetValue(pid, out GamePlayer p) || !p.beast || p.body == null) return false;
            foreach (GamePlayer q in players.Values)
            {
                if (q.heldBy != p.body || q.tornAt > 0 || q.status != PlayerState.Held && q.status != PlayerState.Dying) continue;
                Vector3 a = p.prey.head, from = q.prey.head; if ((from - a).sqrMagnitude > 2.6f * 2.6f || !Nav.Sees(a, from)) from = a + p.prey.fwd * 0.5f; if (where.HasValue && (where.Value - from).sqrMagnitude < 1.7f && Nav.Sees(a, where.Value)) from = where.Value; vel = Vector3.ClampMagnitude(vel, Toss.Fastest);
                q.heldBy = null; q.thrower = p.body; q.sender = 0; q.toss = new Toss(Nav.world, from, vel); q.tossAt = Time; q.hits.Clear(); q.bowled = 0; p.body.Loose(); MakeNoise(from, 0.6f, 0, NoiseKind.Machine); host.Flung(q.pid, pid, from, vel); return true;
            }
            return false;
        }
        /// <summary>In the air. Whoever is in the way goes down too.</summary>
        private void Fly(GamePlayer p)
        {
            Toss f = p.toss; float t = Time - p.tossAt; Vector3 at = f.At(t), v = f.Speed(t); GamePlayer by = Thrower(p);
            if (v.sqrMagnitude > 9)
            {
                foreach (GamePlayer q in players.Values)
                {
                    if (q == p || q == by || q.beast || q.status != PlayerState.Alive || p.hits.Contains(q.pid) || (q.prey.head + Vector3.down * 0.2f - at).sqrMagnitude > 0.8f * 0.8f) continue; p.hits.Add(q.pid); p.bowled++; q.shakenUntil = Time + 1.5f; q.health = Mathf.Max(1, q.health - 20); q.hurtAt = Time;
                    host.Cue(Fx.Shaken, at - v.normalized, 80, 0, q.pid, q.pid); host.Cue(Fx.Bowl, q.prey.head, p.bowled, 0, q.pid); Praise(by, Feat.Bowling, p.bowled, q.prey.head, 15);
                }
                foreach (Monster m in monsters) { if (m == p.thrower || m.gone || m is Beast || p.hits.Contains(-1 - m.id) || (m.pos + Vector3.up * (m.Height * 0.55f) - at).sqrMagnitude > 1) continue; p.hits.Add(-1 - m.id); host.Cue(Fx.Smack, at); if (m.state == MonsterState.Grab) Interrupt(m, 0); else if (m.state != MonsterState.Maul) m.Stun(); }
            }
            if (t >= f.time) Landed(p);
        }
        /// <summary>Whoever is behind somebody's flight: the beast that threw them, or whoever fired the cannon.</summary>
        private GamePlayer Thrower(GamePlayer p) => p.thrower != null ? p.thrower.me : players.TryGetValue(p.sender, out GamePlayer q) ? q : null;
        /// <summary>The end of a flight. Hard enough, and it is the end of them as well.</summary>
        private void Landed(GamePlayer p)
        {
            Toss f = p.toss; GamePlayer by = Thrower(p); if (f.speed > 6) Rams(f.at, 0.5f, by); float harm = Contest || f.speed < Toss.Hurts ? 0 : Mathf.Lerp(50, Whole, Mathf.InverseLerp(Toss.Hurts, Toss.Deadly, f.speed)); if (harm > 0) { p.health = Mathf.Max(0, p.health - harm); p.hurtAt = Time; } bool kills = p.status == PlayerState.Dying || p.health <= 0; int far = Mathf.RoundToInt(f.Far); if (far >= 8) Praise(by, Feat.Throw, far, f.at, far * 2); MakeNoise(f.at, Mathf.Clamp(f.speed * 0.14f, 0.3f, 1.4f), 0, NoiseKind.Machine);
            if (!kills) { p.toss = null; p.thrower = null; p.sender = 0; p.status = PlayerState.Alive; p.safeUntil = Time + 0.25f; p.shakenUntil = Time + 0.6f + Mathf.Clamp01(f.speed / Toss.Deadly); host.Landed(p.pid, f.speed, Mathf.CeilToInt(p.health)); return; }
            p.status = PlayerState.Dying; p.gripL = p.gripR = Grip.None; p.end = f.speed < Toss.Bursts ? Takedown.Slam : (Takedown)(1 + Rand.Range((int)Takedown.Waist)); Praise(by, Feat.Splat, Mathf.RoundToInt(f.speed), f.at, 10 + Mathf.RoundToInt(f.speed)); Tear(p);
        }
        /// <summary>The end of somebody, by nobody in particular: a machine, or whoever runs a test.</summary>
        public void Finish(int pid, Takedown? how = null, Vector3? where = null)
        {
            if (!players.TryGetValue(pid, out GamePlayer p) || p.status > PlayerState.Dying || p.status == PlayerState.Dying && p.tornAt > 0) return; if (p.beast) { host.Cue(Fx.Smack, p.prey.head); LetVictimGo(p.body); p.body.Stun(); return; } if (p.heldBy != null) { if (p.heldBy is Beast b) b.Loose(); else p.heldBy.Stun(); p.heldBy = null; }
            LetGo(pid); p.gripL = p.gripR = Grip.None; p.end = how ?? Takedowns.Any(Rand); if (p.end == Takedown.Cut) { p.cut = Slicing.Check(0, (Grip)(1 + Rand.Range(8)), Rand); p.swing = Angle.Forward(Rand.Next() * 6.28f) * 4; } p.status = PlayerState.Dying; p.toss = null; p.tornAt = 0; p.sender = 0; if (where.HasValue) p.prey.head = where.Value; Tear(p); Die(p);
        }
        /// <summary>Tell somebody they did something well, and remember it for the end of the round.</summary>
        private void Praise(GamePlayer p, Feat what, int n, Vector3 at, int points) { if (p == null || !players.ContainsKey(p.pid)) return; p.style += points; host.Cue(Fx.Feat, at, (int)what * 256 + Mathf.Clamp(n, 0, 255), 0, p.pid, p.pid); }

        // ---- what is left ----------------------------------------------------------------------------------------------------
        /// <summary>The pieces of somebody become things that can be picked up. What a player tore off stays in their hand.</summary>
        private void Scatter(GamePlayer p, Monster by, Entity e)
        {
            Fragment half = null, off = null; if (p.end == Takedown.Cut && !Slicing.Halves(p.cut, out half, out off)) p.end = Takedown.Waist; bool cut = off != null; IReadOnlyList<Piece> l = Takedowns.Pieces(p.end); GamePlayer who = by is Beast b && !b.me.stray && p.thrower == null && b.me.status == PlayerState.Alive ? b.me : null; for (int n = 0; n < (cut ? 2 : l.Count); n++)
            {
                Fragment f = n == 0 ? half : off; Item i = Body(cut ? Piece.Sliced : l[n], p.pid, e.id); if (cut) i.code = f.code; int hand = who == null ? -1 : cut ? Slicing.Hand(f, p.gripL, p.gripR) : Takedowns.Hand(p.end, l[n], p.gripL, p.gripR); if (hand >= 0 && Full(who.pid, hand)) hand = -1; i.pos = cut ? Takedowns.Rest(Nav.world, f, n == 0, e.pos, e.turn) : Takedowns.Rest(Nav.world, l[n], e.pos, e.turn); i.yaw = n == 0 ? e.yaw : e.turn; i.main = n == 0; i.lands = Time; i.flight = 0; i.from = i.pos; i.vel = Vector3.zero;
                if (hand >= 0) { i.state = ItemState.Held; i.by = who.pid; i.hand = hand; i.pos = who.hands[hand]; } else i.state = ItemState.Rest; host.ItemChanged(i);
            }
            Warm(e);
        }
        private bool Full(int pid, int hand) { foreach (Item q in items) if (q.state == ItemState.Held && q.by == pid && q.hand == hand) return true; return false; }
        /// <summary>Somebody hit or kicked a piece that was lying there. It flies a little, the same way for everybody.</summary>
        public bool Shove(int pid, int id, Vector3 at, Vector3 vel)
        {
            if (id < 0 || id >= items.Count || !players.TryGetValue(pid, out GamePlayer p) || p.status != PlayerState.Alive) return false; Item i = items[id];
            bool toy = Toys.Is(i.kind); Vector3 now = toy && i.state == ItemState.Air ? OnItsWay(i) : i.pos; if (i.kind != ItemKind.Body && !toy || i.state != ItemState.Rest && !(toy && i.state == ItemState.Air) || !Near(at, now, 1.7f) || !Near(p.hands[0], now, 2.4f) && !Near(p.hands[1], now, 2.4f)) return false; i.hops = 0; if (toy) { if (i.state == ItemState.Rest) Unstack(i.pos); host.Loosen(i); } Send(i, at, Vector3.ClampMagnitude(vel, p.beast && !p.masked ? 9 : toy ? 8 : 5.5f), pid, !toy); return true;
        }
        /// <summary>Where something that is in the air is right now.</summary>
        private Vector3 OnItsWay(Item i) => i.way == null || i.way.Count == 0 ? i.pos : i.way[Mathf.Clamp(Mathf.RoundToInt((Time - (i.lands - i.flight)) * 60), 0, i.way.Count - 1)];
        /// <summary>A free place for a piece. When there are too many, the scrap that has been lying there longest goes. What is left of somebody never does: the biggest part of everybody stays for the whole round.</summary>
        private Item Body(Piece piece, int whose, int remains)
        {
            Item free = null, old = null; int n = 0; foreach (Item q in items) { if (q.kind != ItemKind.Body) continue; if (q.state == ItemState.Used) free = q; else n++; if (q.state == ItemState.Rest && !q.main && (old == null || q.lands < old.lands)) old = q; }
            if (free == null || n >= MostBodies && old != null) { if (n >= MostBodies && old != null) free = old; else items.Add(free = new Item { id = items.Count, kind = ItemKind.Body }); }
            free.piece = piece; free.whose = whose; free.fur = -1; /* the host knows how they were painted */ free.remains = remains; free.by = 0; free.hand = 0; free.part = Item.Anywhere; free.main = false; free.way = null; free.code = null; free.cutAt = -9; return free;
        }
        /// <summary>Somebody who can be called back can only be called back where most of them lies.</summary>
        private void Warm(Entity e)
        {
            Item m = null; foreach (Item q in items) if (q.kind == ItemKind.Body && q.main && q.remains == e.id && q.state != ItemState.Used) m = q; if (m == null || e.state != 0 && e.state != 3) return;
            if (m.state != ItemState.Rest) { if (e.state != 3) Changed(e, 3); return; } if (e.state == 3 || (e.pos - m.pos).sqrMagnitude > 0.01f) { e.pos = m.pos; Changed(e, 0); }
        }
        private void Warm(int id) { if (id >= 0 && id < entities.Count && entities[id].kind == EntityKind.Remains) Warm(entities[id]); }
        /// <summary>All of somebody is needed again.</summary>
        private void Gather(int remains) { foreach (Item q in items) if (q.kind == ItemKind.Body && q.remains == remains && q.state != ItemState.Used) { q.state = ItemState.Used; q.by = 0; host.ItemChanged(q); } }
        /// <summary>Pieces in the air hit whatever they meet. A monster of the maps that is hit lets go of what it has.</summary>
        private void Pelt(Item i)
        {
            float t = Time - (i.lands - i.flight); if (i.way == null || t < 0.06f || i.vel.sqrMagnitude < 16) return; int k = Mathf.Min(Mathf.RoundToInt(t * 60), i.way.Count - 1); if (k < 1 || (i.way[k] - i.way[k - 1]).sqrMagnitude < 0.0045f) return; Vector3 at = i.way[k]; players.TryGetValue(i.last, out GamePlayer by);
            foreach (Monster m in monsters)
            {
                Beast b = m as Beast; if (m.gone || b != null && (b.me.status != PlayerState.Alive || b.me == by)) continue; Vector3 c = m.pos + Vector3.up * (m.Height * 0.6f); if (i.struck == -1 - m.id || (at - c).sqrMagnitude > Mathf.Pow(m.Height * 0.4f + 0.2f, 2)) continue;
                i.struck = -1 - m.id; host.Cue(Fx.Pelt, at, (int)i.piece); if (by != null && !by.beast) Praise(by, Feat.Parts, 0, at, 10); if (b == null && m.state == MonsterState.Grab) Interrupt(m, i.last); return; // it makes a mess of a player who is the monster, and nothing more
            }
            foreach (GamePlayer q in players.Values) { if (q.pid == i.last || q.status != PlayerState.Alive || q.beast && !q.masked || i.struck == q.pid || (at - q.prey.head - Vector3.down * 0.15f).sqrMagnitude > 0.36f) continue; i.struck = q.pid; host.Cue(Fx.Pelt, at, (int)i.piece, 0, q.pid); if (by != null && by.beast) Praise(by, Feat.Parts, 0, at, 5); return; }
        }
        /// <summary>How fast somebody can throw a piece of this kind. A head goes far; a whole ape does not, unless a monster throws it.</summary>
        public static float Reach(ItemKind k, Piece p, bool beast, float share = 1) => Toys.Is(k) ? Toys.Of(k).reach * (beast ? 1.2f : 1) : Gates.Heavy(k) ? beast ? 12.5f : 0 : k != ItemKind.Body ? 14 : beast ? Toss.Fastest : p == Piece.Head || p == Piece.ArmL || p == Piece.ArmR || p == Piece.Sliced && share < 0.25f ? 12 : 7.5f;
    }
}
