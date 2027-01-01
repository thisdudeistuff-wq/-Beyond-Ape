using System;
using System.Collections.Generic;
using UnityEngine;

namespace BeyondApe.Core
{
    /// <summary>What an ape nobody is playing does with itself in the sandbox.</summary>
    public enum Mood : byte { Stand, Wander, Flee, Fight }
    /// <summary>Everything a button in the sandbox can ask for. Most of them take a number: a mood, a kind of monster, a switch, a way to come apart.</summary>
    public enum SandAct : byte { Ape, Crowd, Monster, Beast, Become, Switch, Ghost, Pins, Press, Under, Cannon, Load, Take, Clean, Empty, Reset, Toy, Duck, Bell }
    /// <summary>The switches. They change the place for everybody in it.</summary>
    [Flags] public enum SandFlag : byte { None = 0, Still = 1, Slow = 2, Light = 4, Dark = 8, Quick = 16, Refill = 32 }

    public sealed partial class GamePlayer
    {
        /// <summary>Sandbox only: what it does when nobody is playing it.</summary>
        public Mood mood = Mood.Flee;
        /// <summary>Sandbox only: nothing hunts this player, and nothing hurts them.</summary>
        public bool ghost;
        internal float hopAt = -9;
    }

    /// <summary>The sandbox: no goal, no clock and no score. Whoever is in it decides what is in it. Only the host runs it.</summary>
    public sealed partial class Game
    {
        public bool Sandbox => mode == GameMode.Sandbox;
        public SandFlag Flags { get; private set; }
        public bool Has(SandFlag f) => (Flags & f) != 0;
        /// <summary>The most monsters of the maps at once. Each of them looks for its way around the place several times a second.</summary>
        public const int MostMonsters = 3;
        /// <summary>From the button to the floor, for the press, and from the fuse to the bang, for the cannon.</summary>
        public const float PressFalls = 1.25f, FuseFor = 0.9f;
        /// <summary>Half the width of the press, how fast the cannon fires, and how steeply.</summary>
        public const float PressHalf = 1.85f, CannonSpeed = 20.5f, CannonTilt = 0.36f;
        /// <summary>Metres per second straight up from a launch pad.</summary>
        public const float PadSpeed = 6.8f;
        private readonly List<int> rooms = new List<int>(); private bool pressing, fused;
        private float Usual => Has(SandFlag.Dark) ? 0.03f : 1;

        private void StartSandbox(IEnumerable<Zone> zones) { loose = true; foreach (Zone z in zones) if (z.id > 0 && z.id < power.Length && !rooms.Contains(z.id)) rooms.Add(z.id); for (int k = 0; k < 2; k++) Bottles(); StartToys(); Goal(); }
        /// <summary>A place in the list for one more monster. The ones that have gone leave theirs.</summary>
        private int Slot() { for (int i = 0; i < monsters.Count; i++) if (monsters[i].gone && Sandbox) return i; return monsters.Count; }
        private void Fill(Monster m) { if (m.id == monsters.Count) monsters.Add(m); else monsters[m.id] = m; }

        // ---- the buttons ---------------------------------------------------------------------------------------------------
        /// <summary>Somebody pressed a button. False when it cannot be done right now.</summary>
        public bool Do(int pid, SandAct act, int n)
        {
            if (!Sandbox || Over || !players.TryGetValue(pid, out GamePlayer p)) return false; Vector3 h = p.prey.head;
            switch (act)
            {
                case SandAct.Ape: return n >= 0 && n < 4 && Bring(h, (Mood)n) != null || Full(pid, 1, h);
                case SandAct.Crowd: { int made = 0; while (made < 6 && Bring(h, n >= 0 && n < 4 ? (Mood)n : (Mood)(1 + Rand.Range(3))) != null) made++; return made > 0 || Full(pid, 1, h); }
                case SandAct.Monster: return n is 3 or 4 ? Unleash(n == 3 ? MonsterKind.Duplicate : MonsterKind.Husk, h) || Full(pid, 0, h) : n >= 0 && n < 3 && Unleash((MonsterKind)n, h) || Full(pid, 0, h);
                case SandAct.Beast: return n >= 0 && n < Catalog.Beasts.Length && Bring(h, Mood.Flee, (BeastKind)n) != null || Full(pid, 1, h);
                case SandAct.Become: return n >= 0 && n <= Catalog.Beasts.Length && Turn(p, n);
                case SandAct.Switch: if (n < 0 || n > 5) return false; Set(Flags ^ (SandFlag)(1 << n)); host.Cue(Fx.Switch, h, n * 2 + (Has((SandFlag)(1 << n)) ? 1 : 0)); return true;
                case SandAct.Ghost: p.ghost = !p.ghost; Tell(); return true;
                case SandAct.Pins: return Pins() || Full(pid, 1, h);
                case SandAct.Press: return Stamp();
                case SandAct.Under: { Marker m = All("press")[0]; return Bring(h, Mood.Stand, null, new Marker { kind = "npc", pos = m.pos + new Vector3(Rand.Next() - 0.5f, 0, Rand.Next() - 0.5f) * 1.6f, yaw = m.yaw }) != null || Full(pid, 1, h); }
                case SandAct.Cannon: return Light(pid);
                case SandAct.Load: { Marker m = All("cannon")[0]; if (fused || Bring(h, Mood.Stand, null, m) == null) return Full(pid, 1, h); return Light(pid); }
                case SandAct.Take: { GamePlayer q = Nearest(h); if (q == null || n < 0 || n > (int)Takedown.Cut) return false; Finish(q.pid, (Takedown)n); return true; }
                case SandAct.Clean: Clean(); return true;
                case SandAct.Empty: Empty(); return true;
                case SandAct.Toy: return Toy(p, n) || Full(pid, 2, h);
                case SandAct.Duck: return Quack(p, n);
                case SandAct.Bell: foreach (Marker m in Some("bell")) if (Near(p.hands[0], m.pos, 1.6f) || Near(p.hands[1], m.pos, 1.6f)) { host.Cue(Fx.Bell, m.pos, 0, 0, pid); MakeNoise(m.pos, 1.2f, pid, NoiseKind.Machine); return true; } return false;
                case SandAct.Reset: Empty(); Clean(); PutBack(); Set(SandFlag.None); foreach (GamePlayer q in players.Values) q.ghost = false; Tell(); return true;
            }
            return false;
        }
        private bool Full(int pid, int what, Vector3 at) { host.Cue(Fx.Full, at, what, 0, pid, pid); return false; }
        private void Tell() { int g = 0; foreach (GamePlayer q in players.Values) if (q.ghost && q.pid < 13) g |= 1 << q.pid; host.SandChanged(Flags, g, Found); }
        private void Set(SandFlag f) { bool dark = Has(SandFlag.Dark); Flags = f; if (dark != Has(SandFlag.Dark)) foreach (int z in rooms) SetPower(z, Usual); Tell(); }

        // ---- who is here ----------------------------------------------------------------------------------------------------
        /// <summary>The marker nearest to somebody that nobody is standing on. One they can see is better than one behind a wall.</summary>
        private Marker? Free(string kind, Vector3 near, float least)
        {
            Marker? best = null; float bs = 1e9f; foreach (Marker m in All(kind))
            {
                float d = Angle.Flat(m.pos, near); if (d < least) continue; bool taken = false; foreach (GamePlayer q in players.Values) taken |= q.status != PlayerState.Dead && Angle.Flat(q.prey.head, m.pos) < 0.8f; foreach (Monster o in monsters) taken |= !o.gone && Angle.Flat(o.pos, m.pos) < 1.2f;
                if (taken) continue; float s = d + (Nav.Sees(near, m.pos + Vector3.up * 0.7f) ? 0 : 7); if (s < bs) { bs = s; best = m; }
            }
            if (best != null) return best; Vector3? any = Nav.Spot(Rand, near, Mathf.Max(1.5f, least), 14); if (!any.HasValue) return null; return new Marker { kind = kind, pos = any.Value, yaw = Rand.Next() * 6 };
        }
        /// <summary>Somebody new walks in. Null when there is no seat for them.</summary>
        private GamePlayer Bring(Vector3 near, Mood mood, BeastKind? kind = null, Marker? where = null)
        {
            where ??= kind.HasValue ? Free("monster", near, 4.5f) : Free("npc", near, 1); if (!where.HasValue) return null; Marker at = where.Value; int pid = host.Newcomer(at.pos, at.yaw, kind); if (pid == 0) return null; Join(pid, "");
            GamePlayer p = players[pid]; p.stray = true; p.mood = mood; p.prey.head = at.pos + Vector3.up * 0.7f; p.prey.fwd = Angle.Forward(at.yaw); p.prey.zone = Nav.ZoneAt(p.prey.head); p.hands[0] = p.hands[1] = at.pos; if (kind.HasValue) { Become(p, true, kind); host.RoleChanged(p); }
            host.Cue(Fx.PopIn, at.pos, kind.HasValue ? 1 : 0, 0, pid); return p;
        }
        private bool Unleash(MonsterKind k, Vector3 near)
        {
            int n = 0; foreach (Monster o in monsters) if (!o.gone && !(o is Beast)) n++; if (n >= MostMonsters) return false; Marker? where = Free("monster", near, 4.5f); if (!where.HasValue) return false; Marker at = where.Value; if (k == MonsterKind.Duplicate) { if (!Copy(at)) return false; host.Cue(Fx.PopIn, at.pos, 1); return true; } int id = Slot();
            Monster m = k == MonsterKind.Lank ? new Lank(id, this, at.pos) : k == MonsterKind.Hark ? (Monster)new Hark(id, this, at.pos) : k == MonsterKind.Husk ? new Husk(id, this, at.pos) : new Bather(id, this, at.pos); m.yaw = at.yaw; Fill(m); host.MonsterAppeared(m); host.Cue(Fx.Arrive, at.pos, (int)k); host.Cue(Fx.PopIn, at.pos, 1); return true;
        }
        /// <summary>Become one of the two, or an ape again. Whatever they had in their hands gets away.</summary>
        private bool Turn(GamePlayer p, int n)
        {
            if (p.status != PlayerState.Alive || p.toss != null) return false; if (p.beast) { if (n > 0 && p.kind == (BeastKind)(n - 1)) return false; p.body.gone = true; LetVictimGo(p.body); p.body = null; p.beast = p.masked = false; p.health = Whole; Roll(); } else if (n == 0) return false;
            if (n > 0) Become(p, true, (BeastKind)(n - 1)); host.RoleChanged(p); host.Cue(Fx.Turn, p.prey.head, n, 0, p.pid); return true;
        }
        /// <summary>An ape that died for good leaves its seat to the next one. What is left of it stays.</summary>
        private void Buried(GamePlayer p)
        {
            Mood mood = p.mood; bool ape = !p.beast; After(1.6f, () => { if (players.TryGetValue(p.pid, out GamePlayer q) && q == p) SendAway(p.pid); });
            if (Has(SandFlag.Refill) && ape) { Vector3 near = p.restAt; After(2.6f, () => { if (Has(SandFlag.Refill)) Bring(near, mood); }); }
        }
        private void SendAway(int pid) { Leave(pid); host.Sent(pid); }
        /// <summary>Everybody nobody is playing goes, and so do the monsters.</summary>
        private void Empty()
        {
            var l = new List<GamePlayer>(players.Values); foreach (GamePlayer q in l) if (q.stray) { if (q.status != PlayerState.Dead && q.status != PlayerState.Lost) host.Cue(Fx.PopOut, q.prey.head + Vector3.down * 0.4f, 0, 0, q.pid); SendAway(q.pid); }
            foreach (Monster m in monsters) if (!m.gone && !(m is Beast)) { m.gone = true; LetVictimGo(m); host.Cue(Fx.PopOut, m.pos + Vector3.up * (m.Height * 0.4f), 1); host.MonsterGone(m); }
        }
        /// <summary>Nothing that happened here happened.</summary>
        private void Clean()
        {
            foreach (Item q in items) if (q.kind == ItemKind.Body && q.state != ItemState.Used) { q.state = ItemState.Used; q.by = 0; q.way = null; host.ItemChanged(q); }
            foreach (Entity e in entities) if (e.kind == EntityKind.Remains && e.state != 2) { foreach (GamePlayer q in players.Values) if (q.remains == e) q.remains = null; Changed(e, 2); } host.Cue(Fx.Tidy, Vector3.zero);
        }
        /// <summary>Whoever would be easiest to take apart from here.</summary>
        private GamePlayer Nearest(Vector3 h) { GamePlayer best = null; float bs = 1e9f; foreach (GamePlayer q in players.Values) { if (!q.stray || q.beast || q.status != PlayerState.Alive || q.toss != null) continue; float d = (q.prey.head - h).magnitude + (Nav.Sees(h, q.prey.head) ? 0 : 12); if (d < bs) { bs = d; best = q; } } return best; }

        // ---- things to play with --------------------------------------------------------------------------------------------
        /// <summary>Six apes stand where the pins stand. The ones that are still standing there stay.</summary>
        private bool Pins() { bool any = false, room = true; foreach (Marker m in All("pin")) { bool up = false; foreach (GamePlayer q in players.Values) up |= q.status == PlayerState.Alive && Angle.Flat(q.prey.head, m.pos) < 0.6f; if (!up) { if (Bring(m.pos, Mood.Stand, null, m) == null) { room = false; break; } any = true; } } return any || room; }
        private bool Below(Vector3 p, Marker m) => Mathf.Abs(p.x - m.pos.x) < PressHalf && Mathf.Abs(p.z - m.pos.z) < PressHalf && p.y < m.pos.y + 4.5f;
        private bool Stamp()
        {
            if (pressing) return false; pressing = true; Marker m = All("press")[0]; host.Cue(Fx.Press, m.pos); MakeNoise(m.pos, 0.8f, 0, NoiseKind.Machine); After(PressFalls, () =>
            {
                MakeNoise(m.pos, 1.4f, 0, NoiseKind.Machine); foreach (Item i in new List<Item>(items)) if (i.state == ItemState.Rest && Below(i.pos, m)) { if (i.kind == ItemKind.Body) host.Cue(Fx.Pelt, i.pos + Vector3.up * 0.1f, (int)i.piece); else if (i.kind == ItemKind.Keg) Boom(i, null); else if (i.kind == ItemKind.Melon) { host.Cue(Fx.Juice, i.pos + Vector3.up * 0.1f); Gone(i, 6); } else if (i.kind == ItemKind.Duck) host.Cue(Fx.Bonk, i.pos, (int)i.kind); }
                foreach (Monster o in monsters) if (!o.gone && !(o is Beast) && Below(o.pos, m)) { if (o.state == MonsterState.Grab) Interrupt(o, 0); else if (o.state != MonsterState.Maul) o.Stun(); }
                foreach (GamePlayer q in new List<GamePlayer>(players.Values)) if (!q.ghost && Below(q.prey.head, m)) Finish(q.pid, Takedown.Slam, q.prey.head);
            }); After(4.2f, () => pressing = false); return true;
        }
        /// <summary>The way out of the barrel.</summary>
        public static Vector3 Barrel(float yaw) => Angle.Forward(yaw) * Mathf.Cos(CannonTilt) + Vector3.up * Mathf.Sin(CannonTilt);
        private bool Light(int by)
        {
            if (fused) return false; fused = true; Marker m = All("cannon")[0]; host.Cue(Fx.Cannon, m.pos, 0); After(FuseFor, () => { fused = false; Bang(m, by); }); return true;
        }
        /// <summary>Everything that is in the barrel, or right beside it, goes up the range. A real player flies too, but keeps their arms.</summary>
        private void Bang(Marker m, int by)
        {
            Vector3 way = Barrel(m.yaw), mouth = m.pos + Vector3.up * 1.25f + way * 1.3f; host.Cue(Fx.Cannon, mouth, 1); MakeNoise(m.pos, 1.4f, 0, NoiseKind.Machine); int n = 0; foreach (GamePlayer q in new List<GamePlayer>(players.Values))
            {
                if (q.status != PlayerState.Alive || q.toss != null || q.heldBy != null || Angle.Flat(q.prey.head, m.pos) > 1.5f || Mathf.Abs(q.prey.head.y - m.pos.y - 1) > 1.4f) continue; if (!q.stray || q.beast) { host.Cue(Fx.Blast, mouth, Mathf.RoundToInt(CannonSpeed * 0.62f * 10), 0, q.pid, q.pid); continue; }
                Launch(q, mouth + Vector3.up * (Toss.Below + n * 0.12f), way * (CannonSpeed - n * 0.8f) + Angle.Forward(m.yaw + Mathf.PI / 2) * ((n % 2 == 0 ? 1 : -1) * n * 0.5f), by); n++;
            }
            foreach (Item i in new List<Item>(items)) if ((i.kind == ItemKind.Body || Toys.Is(i.kind)) && i.state == ItemState.Rest && Angle.Flat(i.pos, m.pos) < 1.5f && Mathf.Abs(i.pos.y - m.pos.y - 0.7f) < 1.3f) { i.hops = 0; host.Loosen(i); Send(i, mouth, way * (CannonSpeed * 0.9f) + new Vector3(Rand.Next() - 0.5f, Rand.Next() - 0.3f, Rand.Next() - 0.5f) * 1.6f, by); }
        }
        /// <summary>Somebody is in the air without having asked for it, and no monster threw them.</summary>
        private void Launch(GamePlayer q, Vector3 from, Vector3 vel, int by) { q.thrower = null; q.sender = by; q.toss = new Toss(Nav.world, from, vel); Toss flown = q.toss; Judge(flown.Way, from, by, 0, () => q.toss == flown); q.tossAt = Time; q.hits.Clear(); q.bowled = 0; LetGo(q.pid); host.Flung(q.pid, 0, from, vel); }

        private void TickSandbox()
        {
            Climbing(); if (Weight.Column != null) foreach (GamePlayer q in new List<GamePlayer>(players.Values)) if (q.stray && !q.beast && q.status == PlayerState.Alive && q.toss == null && q.heldBy == null && Time - q.hopAt > 3 && Weight.Column.Holds(q.prey.head)) { q.hopAt = Time; Launch(q, q.prey.head + Vector3.up * 0.1f, Vector3.up * 2, 0); }
            foreach (GamePlayer q in players.Values)
            {
                if (!q.stray || q.beast || q.status != PlayerState.Alive || q.toss != null || Time - q.hopAt < 2.2f) continue; foreach (Marker m in All("pad")) if (Angle.Flat(q.prey.head, m.pos) < 0.62f && q.prey.head.y - m.pos.y < 1.1f && q.prey.head.y > m.pos.y - 0.2f) { q.hopAt = Time; Vector3 v = q.prey.vel; v.y = 0; host.Cue(Fx.Pad, m.pos, m.index); Launch(q, q.prey.head + Vector3.up * 0.05f, Vector3.ClampMagnitude(v, 3) + Vector3.up * PadSpeed, 0); break; }
            }
        }
        /// <summary>A piece that comes down on a launch pad goes straight up again, a few times.</summary>
        private bool Hops(Item i, Vector3 land)
        {
            if (!Sandbox || i.kind != ItemKind.Body && !Toys.Is(i.kind) || i.hops >= 5) return false; if (Weight.Column != null && Weight.Column.Holds(land)) { i.hops++; Send(i, land + Vector3.up * 0.3f, new Vector3(Rand.Next() - 0.5f, 1, Rand.Next() - 0.5f) * 2, i.last); return true; } foreach (Marker m in All("pad")) if (Angle.Flat(land, m.pos) < 0.78f && Mathf.Abs(land.y - m.pos.y) < 0.5f) { i.hops++; host.Cue(Fx.Pad, m.pos, m.index); Send(i, land + Vector3.up * 0.3f, new Vector3((Rand.Next() - 0.5f) * 1.5f, PadSpeed * 0.95f, (Rand.Next() - 0.5f) * 1.5f), i.last); return true; } return false;
        }
    }
}
