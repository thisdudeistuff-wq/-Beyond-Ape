using System;
using System.Collections.Generic;
using UnityEngine;

namespace BeyondApe.Core
{
    /// <summary>How one kind of toy behaves.</summary>
    public readonly struct ToyInfo
    {
        /// <summary>Half as thick as it is, how much of its speed a surface gives back, how much it keeps along the surface, and how hard anybody can throw it.</summary>
        public readonly float girth, bounce, keep, reach; /// <summary>Things can stand on it, and hands can push off it.</summary>
        public readonly bool solid; public readonly string name;
        public ToyInfo(string n, float g, float b, float k, float r, bool s) { name = n; girth = g; bounce = b; keep = k; reach = r; solid = s; }
    }
    /// <summary>Things that are only there to play with.</summary>
    public static class Toys
    {
        public const int Count = 6;
        private static readonly ToyInfo[] list = { new ToyInfo("Ball", 0.17f, 0.76f, 0.93f, 15, false), new ToyInfo("Duck", 0.12f, 0.52f, 0.74f, 14, false), new ToyInfo("Tyre", 0.17f, 0.55f, 0.78f, 11, false), new ToyInfo("Block", 0.28f, 0.04f, 0.40f, 9, true), new ToyInfo("Keg", 0.27f, 0.18f, 0.60f, 10, true), new ToyInfo("Melon", 0.16f, 0.22f, 0.62f, 14, false), new ToyInfo("Lump", 0.10f, 0.24f, 0.55f, 15, false), new ToyInfo("Bag", 0.18f, 0.10f, 0.42f, 11, false) }; // the last two are not toys of the sandbox (see Loot), they only move like them
        public static bool Is(ItemKind k) => k >= ItemKind.Ball && k <= ItemKind.Melon;
        public static ToyInfo Of(ItemKind k) => list[k - ItemKind.Ball];
        public static ItemKind Kind(int n) => (ItemKind)((int)ItemKind.Ball + n);
        /// <summary>Faster than this into something, and a keg goes up and a melon comes apart.</summary>
        public const float KegGoes = 6.2f, MelonGoes = 5;
        /// <summary>How far a keg reaches: this near it is the end of an ape, and this near it only throws them.</summary>
        public const float Deadly = 1.9f, Blast = 5.2f;
        /// <summary>What a flight looks like. Everything that has to agree about one uses this.</summary>
        public static Vector3 Path(ItemKind k, IWorldQuery w, Vector3 at, Vector3 vel, out float time, out float speed, List<Vector3> each) { ToyInfo i = Of(k); return Game.ThrowPath(w, at, vel, out time, out speed, each, i.girth, i.bounce, i.keep); }
    }

    public sealed partial class Game
    {
        /// <summary>The most toys at once. After that the one that has been lying there longest is used again.</summary>
        public const int MostToys = 32;
        /// <summary>Hidden ducks, and how near a hand has to be to squeeze one.</summary>
        public const int Ducks = 5; private const float Squeeze = 1.1f;
        /// <summary>Which of the hidden ducks have been found, as bits.</summary>
        public int Found { get; private set; }
        private sealed class Lap { public int next; public float from; }
        private readonly Dictionary<int, Lap> laps = new Dictionary<int, Lap>();
        /// <summary>The best time of every seat on the climb, in hundredths of a second. 0 is none.</summary>
        public readonly int[] best = new int[16];
        /// <summary>How near a ring counts, and the slowest climb that still gets a time.</summary>
        public const float RingReach = 1.25f, Slowest = 300;

        private void StartToys()
        {
            foreach (Marker m in Some("toy")) if (Enum.TryParse(m.id, true, out ItemKind k) && Toys.Is(k)) items.Add(new Item { id = items.Count, kind = k, pos = m.pos, home = m.pos, fixture = true, yaw = m.yaw });
            foreach (Marker m in Some("wind")) Weight.Column = new Wind { foot = m.pos, wide = m.size.x, high = m.size.y };
        }
        /// <summary>One more toy, in front of whoever asked. False when there is no room for it.</summary>
        private bool Toy(GamePlayer p, int n)
        {
            if (n < 0 || n >= Toys.Count) return false; Vector3 f = p.prey.fwd; f.y = 0; f = f.sqrMagnitude < 0.01f ? Vector3.forward : f.normalized; Vector3 at = p.prey.head; float r = Toys.Of(Toys.Kind(n)).girth; at += Nav.world.Sweep(at, r, f * 1.15f, 0.02f, out SweepHit h) ? f * Mathf.Max(0, h.distance - 0.02f) : f * 1.15f;
            Item i = Fresh(Toys.Kind(n)); if (i == null) return false; i.yaw = p.prey.fwd.sqrMagnitude > 0 ? Mathf.Atan2(f.x, f.z) : 0; host.Cue(Fx.PopIn, at, 0); Send(i, at, Vector3.up * 1.2f, 0); return true;
        }
        /// <summary>A free place for a toy of this kind.</summary>
        private Item Fresh(ItemKind k)
        {
            Item old = null; int n = 0; foreach (Item q in items) { if (!Toys.Is(q.kind)) continue; if (q.state == ItemState.Used) { if (q.kind == k && !q.fixture) { q.hops = 0; return q; } continue; } n++; if (q.kind == k && !q.fixture && q.state == ItemState.Rest && (old == null || q.lands < old.lands)) old = q; }
            if (n >= MostToys) { if (old != null) { Unstack(old.pos); old.hops = 0; } return old; } var i = new Item { id = items.Count, kind = k }; items.Add(i); return i;
        }
        private void PutBack()
        {
            foreach (Item q in items) if (Toys.Is(q.kind)) { q.by = 0; q.way = null; q.lands = -1; q.state = q.fixture ? ItemState.Rest : ItemState.Used; if (q.fixture) q.pos = q.home; host.ItemChanged(q); }
        }
        /// <summary>What stood on something that is gone comes down.</summary>
        private void Unstack(Vector3 from) => After(0.12f, () =>
        {
            foreach (Item q in items) if (Toys.Is(q.kind) && q.state == ItemState.Rest && q.pos.y > from.y + 0.1f && q.pos.y < from.y + 0.8f && Angle.Flat(q.pos, from) < 0.62f) { Vector3 was = q.pos; host.Loosen(q); Send(q, q.pos + Vector3.up * (Toys.Of(q.kind).girth + 0.01f), Vector3.zero, q.last, false); if ((q.pos - was).sqrMagnitude > 0.01f) Unstack(was); }
        });
        /// <summary>A block that is put down on another one lines up with it.</summary>
        private void Square(Item i, ref Vector3 at, Vector3 vel)
        {
            if (i.kind != ItemKind.Block || vel.sqrMagnitude > 2.2f) return; foreach (Item q in items) if (q != i && q.kind == ItemKind.Block && q.state == ItemState.Rest && Angle.Flat(q.pos, at) < 0.30f && at.y > q.pos.y + 0.45f && at.y < q.pos.y + 1.4f) { at.x = q.pos.x; at.z = q.pos.z; i.yaw = q.yaw; return; }
        }
        /// <summary>It has stopped, or it has hit something too hard. False when there is nothing left of it.</summary>
        private bool Lands(Item i, Vector3 land, float speed)
        {
            players.TryGetValue(i.last, out GamePlayer by); if (speed > 1) MakeNoise(land, Mathf.Clamp(speed * 0.08f, 0.1f, 0.9f), 0, NoiseKind.Item);
            if (i.kind == ItemKind.Keg && speed > Toys.KegGoes) { Boom(i, by); return false; }
            if (i.kind == ItemKind.Melon && speed > Toys.MelonGoes) { host.Cue(Fx.Juice, land + Vector3.up * 0.1f); Gone(i, 6); return false; } return true;
        }
        private void Gone(Item i, float back)
        {
            i.state = ItemState.Used; i.by = 0; i.way = null; i.lands = Time; host.ItemChanged(i); if (!i.fixture) return; After(back, () => { if (i.state != ItemState.Used) return; i.state = ItemState.Rest; i.pos = i.home; host.Cue(Fx.PopIn, i.home, 0); host.ItemChanged(i); });
        }
        /// <summary>A keg goes up, and takes everything near it along. Other kegs do not need to be asked twice.</summary>
        private void Boom(Item keg, GamePlayer by)
        {
            if (keg.state == ItemState.Used) return; Vector3 at = keg.pos + Vector3.up * 0.3f; if (keg.state == ItemState.Held && players.TryGetValue(keg.by, out GamePlayer w)) at = w.hands[keg.hand]; Gone(keg, 14); host.Cue(Fx.Boom, at); MakeNoise(at, 1.4f, 0, NoiseKind.Machine); Unstack(keg.pos);
            foreach (GamePlayer q in new List<GamePlayer>(players.Values))
            {
                if (q.status != PlayerState.Alive || q.toss != null || q.ghost) continue; Vector3 d = q.prey.head + Vector3.down * 0.2f - at; float far = d.magnitude; if (far > Toys.Blast || far > 1 && !Nav.Sees(at + Vector3.up * 0.2f, q.prey.head)) continue;
                Vector3 way = (d / Mathf.Max(0.2f, far) + Vector3.up * 0.8f).normalized; float k = 1 - far / Toys.Blast; if (!q.stray || q.beast) { host.Cue(Fx.Thrown, at, Mathf.RoundToInt((3 + 8 * k) * 10), 0, q.pid, q.pid); continue; }
                if (far < Toys.Deadly) Finish(q.pid, Takedown.Slam); else if (q.heldBy == null) Launch(q, q.prey.head + Vector3.up * 0.05f, way * (4 + 9 * k), by?.pid ?? 0);
            }
            foreach (Monster m in monsters) if (!m.gone && !(m is Beast) && Near(m.pos + Vector3.up, at, Toys.Blast * 0.7f)) { if (m.state == MonsterState.Grab) Interrupt(m, by?.pid ?? 0); else if (m.state != MonsterState.Maul) m.Stun(); }
            foreach (Item i in new List<Item>(items))
            {
                bool toy = Toys.Is(i.kind); if (i == keg || i.state != ItemState.Rest || !toy && i.kind != ItemKind.Body && i.kind != ItemKind.Bottle) continue; Vector3 d = i.pos + Vector3.up * 0.25f - at; float far = d.magnitude; if (far > Toys.Blast * 0.85f) continue;
                if (i.kind == ItemKind.Keg) { After(0.10f + far * 0.06f, () => Boom(i, by)); continue; } float k = 1 - far / Toys.Blast; host.Loosen(i); i.hops = 0; Vector3 was = i.pos; Send(i, i.pos + Vector3.up * (toy ? Toys.Of(i.kind).girth + 0.05f : 0.2f), (d / Mathf.Max(0.3f, far) + Vector3.up * 0.9f).normalized * (3.5f + 8.5f * k), by?.pid ?? 0, false); if (toy) Unstack(was);
            }
        }
        /// <summary>A toy in the air meets somebody.</summary>
        private void Bonk(Item i)
        {
            float t = Time - (i.lands - i.flight); if (i.way == null || t < 0.07f) return; int k = Mathf.Min(Mathf.RoundToInt(t * 60), i.way.Count - 1); if (k < 1) return; Vector3 at = i.way[k], v = (at - i.way[k - 1]) * 60; float speed = v.magnitude; if (speed < 3) return; players.TryGetValue(i.last, out GamePlayer by); float r = Toys.Of(i.kind).girth + 0.30f;
            foreach (Monster m in monsters) { if (m.gone || m is Beast || i.struck == -1 - m.id || (at - m.pos - Vector3.up * (m.Height * 0.6f)).sqrMagnitude > Mathf.Pow(m.Height * 0.4f + 0.2f, 2)) continue; i.struck = -1 - m.id; if (i.kind == ItemKind.Keg) { i.pos = at; Boom(i, by); return; } host.Cue(Fx.Bonk, at, (int)i.kind); if (m.state == MonsterState.Grab) Interrupt(m, i.last); else if (speed > 7 && m.state != MonsterState.Maul) m.Stun(); return; }
            foreach (GamePlayer q in new List<GamePlayer>(players.Values))
            {
                if (q.pid == i.last && t < 0.6f || q.status != PlayerState.Alive || q.ghost || i.struck == q.pid || q.toss != null || (at - q.prey.head - Vector3.down * 0.15f).sqrMagnitude > r * r) continue; i.struck = q.pid; if (i.kind == ItemKind.Keg && speed > Toys.KegGoes) { i.pos = at; Boom(i, by); return; }
                host.Cue(Fx.Bonk, at, (int)i.kind, 0, q.pid); if (q.stray && !q.beast && q.heldBy == null && speed > (i.kind == ItemKind.Duck ? 9 : 5.5f)) Launch(q, q.prey.head + Vector3.up * 0.03f, Vector3.ClampMagnitude(new Vector3(v.x, 0, v.z) * 0.45f, 4) + Vector3.up * 1.6f, 0); return;
            }
        }
        /// <summary>Through the hoop, or into the board at the end of the range? The whole flight is known from the start, so the score is too.</summary>
        private void Judge(List<Vector3> way, Vector3 from, int by, float due, Func<bool> still)
        {
            foreach (Marker m in Some("hoop")) for (int k = 1; k < way.Count; k++)
            {
                Vector3 a = way[k - 1], b = way[k]; if (a.y <= m.pos.y || b.y > m.pos.y) continue; Vector3 c = Vector3.Lerp(a, b, (a.y - m.pos.y) / Mathf.Max(1e-4f, a.y - b.y)); if (Angle.Flat(c, m.pos) > m.size.x) continue; int points = Angle.Flat(from, m.pos) > 7.5f ? 3 : 2; After(k / 60f, () => { if (still()) host.Cue(Fx.Score, m.pos, points, 0, by); }); return;
            }
            foreach (Marker m in Some("bull")) for (int k = 1; k < way.Count; k++)
            {
                Vector3 p = way[k]; if (Mathf.Abs(p.x - m.pos.x) > 0.42f) continue; float r = new Vector2(p.y - m.pos.y, p.z - m.pos.z).magnitude; if (r > m.size.x) continue; int points = r < 0.40f ? 100 : r < 0.90f ? 50 : r < 1.45f ? 25 : 10; After(k / 60f, () => { if (still()) host.Cue(Fx.Score, p, points, 1, by); }); return;
            }
        }

        // ---- the climb, and the ducks ---------------------------------------------------------------------------------------
        private void Climbing()
        {
            List<Marker> rings = Some("ring"); if (rings.Count < 2) return; foreach (GamePlayer p in players.Values)
            {
                if (p.stray || p.status != PlayerState.Alive || p.pid >= best.Length) continue; laps.TryGetValue(p.pid, out Lap l); bool At(int n) { Vector3 q = rings[n].pos; return Near(p.prey.head, q, RingReach) || Near(p.hands[0], q, RingReach * 0.7f) || Near(p.hands[1], q, RingReach * 0.7f); }
                if (At(0)) { if (l == null) laps[p.pid] = l = new Lap(); if (l.next != 1) host.Cue(Fx.Ring, rings[0].pos, 0, 0, p.pid); l.next = 1; l.from = Time; continue; } if (l == null || l.next == 0) continue;
                if (Time - l.from > Slowest) { l.next = 0; host.Cue(Fx.Ring, p.prey.head, -1, 0, p.pid); continue; } if (!At(l.next)) continue; if (l.next < rings.Count - 1) { host.Cue(Fx.Ring, rings[l.next].pos, l.next, 0, p.pid); l.next++; continue; }
                int took = Mathf.Max(1, Mathf.RoundToInt((Time - l.from) * 100)); l.next = 0; bool first = best[p.pid] == 0 || took < best[p.pid]; if (first) { best[p.pid] = took; host.Climbed(p.pid, took); } host.Cue(Fx.Lap, rings[rings.Count - 1].pos, took, first ? 1 : 0, p.pid);
            }
        }
        /// <summary>Somebody squeezed a hidden duck. The last one brings all the others.</summary>
        private bool Quack(GamePlayer p, int n)
        {
            List<Marker> l = Some("goldduck"); if (n < 0 || n >= l.Count || (Found >> n & 1) != 0 || !Near(p.hands[0], l[n].pos, Squeeze) && !Near(p.hands[1], l[n].pos, Squeeze) && !Near(p.prey.head, l[n].pos, Squeeze)) return false; Found |= 1 << n; int got = 0; for (int i = 0; i < l.Count; i++) got += Found >> i & 1;
            host.Cue(Fx.Quack, l[n].pos, got, l.Count, p.pid); Tell(); if (got < l.Count) return true; After(1.5f, () => { host.Cue(Fx.DuckRain, Middle); for (int i = 0; i < 14; i++) After(0.2f + i * 0.22f, () => { Item d = Fresh(ItemKind.Duck); if (d != null) Send(d, Middle + new Vector3((Rand.Next() - 0.5f) * 6, 0, (Rand.Next() - 0.5f) * 6), new Vector3(Rand.Next() - 0.5f, -1, Rand.Next() - 0.5f) * 2, 0); }); }); After(90, () => { Found = 0; Tell(); }); return true;
        }
        /// <summary>High over the middle of the test floor.</summary>
        private Vector3 Middle { get { Vector3 c = Vector3.zero; int n = 0; foreach (Marker m in Some("pad")) if (n < 4) { c += m.pos; n++; } return c / Mathf.Max(1, n) + Vector3.up * 6.6f; } }
    }
}
