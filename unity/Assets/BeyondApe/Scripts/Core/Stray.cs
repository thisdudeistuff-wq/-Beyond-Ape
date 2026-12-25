using System.Collections.Generic;
using UnityEngine;

namespace BeyondApe.Core
{
    /// <summary>
    /// An ape nobody is controlling, who fills an empty place in a hunt. It plays by the same rules as everyone else:
    /// it runs from what it can see, looks for amber, helps friends, and hunts once it has been turned.
    /// It also works out where its head and hands are, so that it swings along the floor like a player does.
    /// </summary>
    public sealed class Stray
    {
        public static readonly string[] Names = { "Bruno", "Mags", "Otis", "Pip", "Dorothy", "Hank", "Wren", "Gus", "Ida", "Moss", "Tully", "Bea" };

        public readonly int pid;
        public Vector3 pos, head, vel, fwd = Vector3.forward; public float yaw, speed;
        public readonly Vector3[] hands = new Vector3[2]; public readonly bool[] down = new bool[2]; public bool torch;
        public Game game;

        private readonly LevelNav nav; private readonly Rng rand; private readonly List<Vector3> path = new List<Vector3>(); private readonly Vector3[] from = new Vector3[2]; private readonly float[] lift = { 1, 1 };
        private Vector3 goal, seen; private Vector3? spot; private Entity mend; private float pumped; private float replan, think, rest, scared, lost, clock, bob, wait, acted; private int chore = -1, prey; private float size = 1;

        public Stray(int pid, LevelNav nav, Vector3 at, float yaw, int seed) { this.pid = pid; this.nav = nav; rand = new Rng(seed); clock = rand.Next() * 9; rest = 1 + rand.Next() * 3; Put(at, yaw); }
        public void Put(Vector3 at, float y) { pos = at; yaw = y; speed = 0; path.Clear(); goal = new Vector3(1e9f, 0, 0); spot = null; chore = -1; scared = 0; for (int i = 0; i < 2; i++) { hands[i] = from[i] = Home(i, 0); lift[i] = 1; } Pose(0.03f, pos); }

        private GamePlayer Me => game != null && game.players.TryGetValue(pid, out GamePlayer p) ? p : null;
        private Vector3 Home(int i, float ahead) { Vector3 f = Angle.Forward(yaw), r = new Vector3(f.z, 0, -f.x), p = pos + f * ((0.16f + ahead) * size) + r * ((i == 1 ? 0.23f : -0.23f) * size); float y = nav.Height(p.x, p.z); p.y = (float.IsNaN(y) || Mathf.Abs(y - pos.y) > 0.6f ? pos.y : y) + 0.05f * size; return p; }

        /// <summary>One step of the clock. Before the hunt has begun there is no game yet, and it just looks around.</summary>
        public void Tick(float dt)
        {
            clock += dt; think -= dt; rest -= dt; GamePlayer me = Me; Vector3 was = pos; if (me != null) me.stray = true; float want = 0; torch = me != null && !me.beast && game.Lit(nav.ZoneAt(pos)) < 0.3f; size += ((me != null && me.beast && !me.masked ? me.body.Size : 1) - size) * Mathf.Min(1, dt * 3);
            if (me == null) want = Idle(dt);
            else if (me.toss != null && me.status != PlayerState.Dead && me.status != PlayerState.Lost) { Tumble(me, dt); return; }
            else if (me.status == PlayerState.Held || me.status == PlayerState.Dying) { Caught(me, dt); return; }
            else if (me.status != PlayerState.Alive) { speed = 0; vel = Vector3.zero; return; }
            else if (game.Has(SandFlag.Still)) want = 0;
            else if (me.beast) want = game.Loose && me.body.Able ? Hunt(me, dt) : 0;
            else if (me.mood == Mood.Stand) want = Wait(me, dt);
            else if (me.mood == Mood.Wander) want = Stroll(me);
            else if (me.mood == Mood.Fight && Foe()) want = Brave(me);
            else want = Survive(me, dt);
            if (me != null && me.beast && !game.Has(SandFlag.Still)) Hurl(me); if (flew) Land(); Slide(dt); if (me != null && me.hooked == null && Caught(me)) want = Mathf.Min(want, 0.8f); Move(dt, want); vel = dt > 0 ? (pos - was) / dt : Vector3.zero; Pose(dt, was);
        }

        private float Idle(float dt) { if (rest < 0) { if (!spot.HasValue) spot = nav.Spot(rand, pos, 0.8f, 3); if (spot.HasValue && !Near(spot.Value, 0.5f)) { goal = spot.Value; return 1.1f; } spot = null; rest = 2 + rand.Next() * 5; } yaw += Mathf.Sin(clock * 0.7f) * dt * 0.5f; return 0; }
        private bool Near(Vector3 p, float r) => Angle.Flat(p, pos) < r;

        // ---- running away and getting things done ---------------------------------------------------------------------
        private float Survive(GamePlayer me, float dt)
        {
            if (game.Time < me.shakenUntil) { speed = 0; scared = Mathf.Max(scared, 2); return 0; } GamePlayer worst = null; float near = 15; foreach (GamePlayer q in game.players.Values) { if (!q.beast || q.masked || q.status != PlayerState.Alive) continue; float d = (q.prey.head - head).magnitude; if (d < near && (d < 4 || nav.Sees(head, q.prey.head))) { near = d; worst = q; } }
            foreach (Monster m in game.monsters) { if (m is Beast || m.gone) continue; Vector3 c = m.pos + Vector3.up * (m.Height * 0.7f); float d = (c - head).magnitude; if (d < near && (d < 4 || nav.Sees(head, c))) { near = d; worst = null; if (scared <= 0) { spot = null; wait = 0.25f + rand.Next() * 0.45f; } scared = 3.5f + rand.Next() * 2; seen = c; } } // the monsters of the maps are only ever here in the sandbox
            if (worst != null) { if (scared <= 0) { spot = null; wait = 0.25f + rand.Next() * 0.45f; } scared = 3.5f + rand.Next() * 2; seen = worst.prey.head; } // it takes a moment to understand what you are looking at
            if (scared > 0)
            {
                scared -= dt; wait -= dt; if (wait > 0) return 0; if (!spot.HasValue || Near(spot.Value, 0.9f) || think < 0 && Angle.Flat(spot.Value, seen) < 7) { think = 1.2f; spot = Away(seen); }
                if (spot.HasValue) { goal = spot.Value; return 3.6f; } return 3;
            }
            Entity exit = null; foreach (Entity e in game.entities) if (e.kind == EntityKind.Exit) exit = e;
            if (exit != null && game.LiftOpen) { goal = exit.pos; if (Near(exit.pos, 0.5f)) return 0; return 4; }
            foreach (GamePlayer q in game.players.Values) if (q.status == PlayerState.Dead && q.remains != null && q.remains.state == 0 && game.mode != GameMode.Infection && Near(q.remains.pos, 16)) { goal = q.remains.pos; if (Near(goal, 1)) game.Use(pid, q.remains.id); return 3; }
            if (pid % 3 == 0 || mend != null) { if (mend == null || mend.state != 1) { mend = null; foreach (Entity e in game.entities) if (e.kind == EntityKind.Fusebox && e.state == 1 && Near(e.pos, 16) && nav.Nearest(e.pos.x, e.pos.z, 1.2f) >= 0) { mend = e; break; } } if (mend != null) { goal = mend.pos; if (Angle.Flat(mend.pos, pos) > 0.95f && !(path.Count == 0 && Near(goal, 1.2f))) return 2.4f; yaw = Angle.Towards(pos, mend.pos); hands[1] = mend.pos + Vector3.up * (Mathf.Sin(clock * 7) * 0.12f); lift[1] = 0; from[1] = hands[1]; Tell(0); if (clock - pumped > 0.2f) { pumped = clock; game.Use(pid, mend.id, 0.05f); } return 0; } }
            if (rest > 0) { if (rest % 6 > 3 && spot.HasValue && !Near(spot.Value, 0.8f)) { goal = spot.Value; return 1.6f; } yaw += Mathf.Sin(clock * 1.3f + pid) * dt * 1.6f; return 0; }
            if (game.mode != GameMode.Infection && !game.LiftCalled)
            {
                Entity e = chore >= 0 ? game.entities[chore] : null; if (e == null || e.state != 0) { chore = Pick(); if (chore < 0) return Roam() + 0.6f; e = game.entities[chore]; }
                goal = e.pos; if (Angle.Flat(e.pos, pos) < 1.2f || path.Count == 0 && Near(goal, 2.2f)) { hands[1] = e.pos; lift[1] = 0; Tell(0); game.Use(pid, e.id); chore = -1; rest = 12 + rand.Next() * 18; return 0; } if (think < -14) { think = 3; chore = -1; } return 2.3f;
            }
            if (exit != null && game.LiftCalled && !Near(exit.pos, 9)) { goal = exit.pos; return 2.8f; }
            return Roam();
        }
        // ---- moods, for the sandbox ---------------------------------------------------------------------------------------
        /// <summary>Stays where it was put, and looks at whoever comes near.</summary>
        private float Wait(GamePlayer me, float dt)
        {
            if (game.Time < me.shakenUntil) return 0; float near = 6; Vector3? at = null; foreach (GamePlayer q in game.players.Values) { float d = (q.prey.head - head).magnitude; if (q.stray || q.status != PlayerState.Alive || d > near) continue; near = d; at = q.prey.head; }
            float want = at.HasValue ? Angle.Towards(pos, at.Value) : yaw + Mathf.Sin(clock * 0.6f + pid) * 0.1f, by = Angle.Wrap(want - yaw); yaw = Angle.Wrap(yaw + Mathf.Clamp(by, -2.2f * dt, 2.2f * dt)); return 0;
        }
        /// <summary>Has seen worse. Wanders about whatever is going on, and stops now and then.</summary>
        private float Stroll(GamePlayer me) { if (game.Time < me.shakenUntil) return 0; if (rest > 0 && rest % 5 < 2) return 0; if (rest < -9) rest = 4; return Roam() * 0.85f; }
        /// <summary>Is there a monster of the maps to go for? Nobody stands up to a player who is one: from those, everybody runs.</summary>
        private bool Foe() { foreach (Monster m in game.monsters) if (!m.gone && !(m is Beast) && Angle.Flat(m.pos, pos) < 24) return true; return false; }
        /// <summary>Goes for the nearest monster of the maps: throws what is lying about, and slaps it once it is close enough.</summary>
        private float Brave(GamePlayer me)
        {
            if (game.Time < me.shakenUntil) return 0; Vector3 at = default; float near = 24; int id = -1; foreach (Monster m in game.monsters) { Vector3 c = m.pos + Vector3.up * (m.Height * 0.55f); float d = (c - head).magnitude; if (m.gone || m is Beast || d > near) continue; near = d; at = c; id = m.id; }
            if (id < 0) return Roam(); goal = at; if (acted < clock)
            {
                if (near > 2.4f && near < 9 && Throw(at)) acted = clock + 2.5f; else if (near < 2.3f) { hands[1] = Vector3.Lerp(head, at, 0.8f); lift[1] = 0; Tell(0); game.Hit(pid, id, 3); acted = clock + 0.9f + rand.Next() * 0.5f; }
            }
            return near > 1.15f ? 3.5f : 0;
        }
        private float Roam() { if (!spot.HasValue || Near(spot.Value, 0.8f)) { spot = nav.Spot(rand, pos, 5, 22); rest = rand.Next() * 5; } if (spot.HasValue) goal = spot.Value; return 2; }
        /// <summary>The nearest piece of amber it has noticed. It does not know where the others are.</summary>
        private int Pick()
        {
            think = 0; int best = -1; float bd = 1e9f; foreach (Entity e in game.entities) { if (e.kind != EntityKind.Shard || e.state != 0 || nav.Nearest(e.pos.x, e.pos.z, 1.2f) < 0 || !(Near(e.pos, 3) || Near(e.pos, 11) && nav.Sees(head, e.pos + Vector3.up * 0.1f))) continue; float d = Angle.Flat(e.pos, pos) * (0.6f + rand.Next() * 0.9f); if (d < bd) { bd = d; best = e.id; } }
            return best;
        }
        private Vector3? Away(Vector3 bad)
        {
            Vector3? best = null; float bs = -1e9f; for (int i = 0; i < 7; i++) { Vector3? q = nav.Spot(rand, pos, 6, 24, null, 12); if (!q.HasValue) continue; Vector3 a = q.Value - pos, b = bad - pos; a.y = b.y = 0; float s = Angle.Flat(q.Value, bad) - Vector3.Dot(a.normalized, b.normalized) * 9 + (nav.Sees(bad, q.Value + Vector3.up * 0.6f) ? -4 : 3); if (s > bs) { bs = s; best = q; } }
            return best;
        }
        /// <summary>Some of them keep their nerve and throw what is lying about.</summary>
        private bool Throw(Vector3 at)
        {
            foreach (Item i in game.items) if ((i.kind == ItemKind.Bottle || Toys.Is(i.kind) && i.kind != ItemKind.Block) && i.state == ItemState.Rest && (i.pos - head).sqrMagnitude < 2.2f) { hands[0] = i.pos; Tell(0); if (!game.Take(pid, i.id, 0)) return false; Vector3 h = head + Vector3.up * 0.2f, d = at - h; float t = d.magnitude / 9; game.Drop(pid, i.id, h, d / Mathf.Max(0.1f, t) + Vector3.up * (Weight.Pull / 2 * t)); return true; }
            return false;
        }
        /// <summary>On somebody's hook: it can hardly get away from there.</summary>
        private bool Caught(GamePlayer me) { foreach (GamePlayer q in game.players.Values) if (q.hooked == me) return true; return false; }
        private void Caught(GamePlayer me, float dt)
        {
            Monster m = me.heldBy; if (m == null) return; Vector3 f = Angle.Forward(m.yaw), to = m.pos + f * 0.85f + Vector3.up * (m.Height * 0.72f); head = Vector3.Lerp(head, to, Mathf.Min(1, dt * 7)); pos = new Vector3(head.x, pos.y, head.z); fwd = (m.pos + Vector3.up * m.Height - head).normalized; yaw = Mathf.Atan2(fwd.x, fwd.z); vel = Vector3.zero;
            for (int i = 0; i < 2; i++) { hands[i] = head + Angle.Turned(yaw, new Vector3((i == 1 ? 0.25f : -0.25f) + Mathf.Sin(clock * 17 + i * 2) * 0.09f, -0.12f + Mathf.Sin(clock * 23 + i) * 0.14f, 0.28f + Mathf.Sin(clock * 14 + i) * 0.1f)); down[i] = false; } Tell(0);
        }

        // ---- thrown, and throwing ----------------------------------------------------------------------------------------
        private bool flew; private float hurlAt = -1; private Vector3 shoved;
        /// <summary>Knocked back by something, along the floor and never through a wall.</summary>
        public void Knock(Vector3 v) { v.y = 0; shoved = Vector3.ClampMagnitude(v, 7); path.Clear(); planned.x = 1e9f; }
        private void Slide(float dt)
        {
            if (shoved.sqrMagnitude < 0.05f) { shoved = Vector3.zero; return; } Vector3 m = shoved * dt; if (nav.world.Sweep(pos + Vector3.up * (0.45f * size), 0.2f * size, m, 0.01f, out SweepHit h)) { m = m.normalized * Mathf.Max(0, h.distance - 0.01f); shoved = Vector3.zero; } Vector3 to = pos + m; float y = nav.Height(to.x, to.z); if (!float.IsNaN(y) && Mathf.Abs(y - pos.y) < 0.5f && nav.Nearest(to.x, to.z, 0.4f) >= 0) { pos = to; pos.y = y; } else shoved = Vector3.zero; shoved *= Mathf.Exp(-4.5f * dt);
        }
        private void Tumble(GamePlayer me, float dt)
        {
            flew = true; float t = game.Time - me.tossAt; head = me.toss.Eyes(t); vel = me.toss.Speed(t); pos = new Vector3(head.x, pos.y, head.z); Vector3 f = vel; f.y = 0; if (f.sqrMagnitude > 0.1f) { yaw = Mathf.Atan2(-f.x, -f.z); fwd = -f.normalized; }
            for (int i = 0; i < 2; i++) { hands[i] = head + Angle.Turned(yaw, new Vector3((i == 1 ? 0.42f : -0.42f) + Mathf.Sin(clock * 15 + i * 2) * 0.12f, 0.12f + Mathf.Sin(clock * 19 + i) * 0.2f, 0.25f)); down[i] = false; } Tell(0);
        }
        /// <summary>Back on the floor, wherever that is.</summary>
        private void Land() { flew = false; int c = nav.Nearest(head.x, head.z, 5); float y = yaw; Put(c >= 0 ? nav.CellPos(c) : pos, y); scared = 5; }
        /// <summary>Sometimes a monster nobody is playing would rather throw what it has. It looks for a wall.</summary>
        private void Hurl(GamePlayer me)
        {
            if (me.body.state != MonsterState.Grab) { hurlAt = -1; return; } if (hurlAt < 0) hurlAt = rand.Next() < 0.42f ? game.Time + 0.7f + rand.Next() * 0.6f : float.MaxValue; if (game.Time < hurlAt) return; hurlAt = float.MaxValue; float best = -1, way = yaw;
            for (int i = 0; i < 9; i++) { float a = yaw + (i - 4) * 0.35f; bool wall = nav.world.Sweep(head, 0.2f, Angle.Forward(a) * 7, 0, out SweepHit h); float s = (wall && h.distance > 1.2f ? 7 - h.distance : 0) + rand.Next() * 2.5f; if (s > best) { best = s; way = a; } }
            Tell(0); game.Fling(pid, (Angle.Forward(way) * (8.5f + rand.Next() * 3) + Vector3.up * (1 + rand.Next() * 1.6f)) * me.body.Info.throws);
        }

        // ---- hunting ----------------------------------------------------------------------------------------------------
        private float Hunt(GamePlayer me, float dt)
        {
            GamePlayer best = null; float bs = 1e9f; foreach (GamePlayer q in game.players.Values) { if (q.beast || q.ghost || q.status != PlayerState.Alive) continue; float d = (q.prey.head - head).magnitude; bool see = d < (me.first ? 20 : 11) && nav.Sees(head, q.prey.head); float s = d * (see ? 1 : 2.4f) - (q.pid == prey ? 4 : 0); if (see && s < bs) { bs = s; best = q; } }
            if (me.masked) return Prowl(me, best); if (best != null) { prey = best.pid; seen = best.prey.head; lost = 0; } else lost += dt;
            if (best != null)
            {
                float d = (best.prey.head - head).magnitude; goal = seen + best.prey.vel * Mathf.Min(0.7f, d / 8); if (me.hook != null) return Chained(me, d); if (d < 1.15f * me.body.Size && acted < clock) return Attack(me, best);
                if (me.body.Info.arms == Arms.Chain && d > 3.2f && d < 10 && acted < clock && rand.Next() < dt * 0.9f) { Vector3 to = best.prey.head + Vector3.down * 0.25f + best.prey.vel * (d / HookFlight.Speed), way = to - hands[1]; acted = clock + 2.5f; hands[1] = head + (to - head).normalized * (0.75f * size); lift[1] = 0; Tell(0); game.Cast(pid, 1, hands[1], way + Vector3.up * (way.magnitude * 0.02f)); return 0; }
                return ((me.first ? 3.6f : 2.2f) + game.Difficulty * 0.3f) * me.body.Info.pace;
            }
            if (me.hook != null) game.Reel(pid); if (lost < 4 && prey != 0) { goal = seen; return 3.5f; }
            if (!spot.HasValue || Near(spot.Value, 1) || think < -9) { think = 0; GamePlayer q = rand.Next() < (me.first ? 0.3f : 0.12f) ? Anyone() : null; spot = nav.Spot(rand, q != null ? q.prey.head : pos, 4, 20); } if (spot.HasValue) goal = spot.Value; return me.first ? 2.4f : 1.9f;
        }
        /// <summary>Within reach. Each of the three has its own way of going about it.</summary>
        private float Attack(GamePlayer me, GamePlayer q)
        {
            Vector3 at = q.prey.head, way = at - head; way.y = 0; way = way.sqrMagnitude > 1e-3f ? way.normalized : Angle.Forward(yaw); BeastInfo f = me.body.Info; bool blade = f.arms == Arms.Blade; int i = rand.Next() < 0.5f && !blade ? 0 : 1; Grip g = Somewhere(); hands[i] = at + Vector3.down * 0.15f - way * 0.1f; lift[i] = 0; from[i] = hands[i]; Tell(0); swung = clock; swings = i;
            if (rand.Next() < (blade ? 0.8f : 0.42f)) { acted = clock + (blade ? 0.85f : f.recover + 0.45f) + rand.Next() * 0.35f; Vector3 side = new Vector3(way.z, 0, -way.x) * (rand.Next() < 0.5f ? -1 : 1); if (blade && rand.Next() < 0.4f && q.health < 80) { swings = 1; hands[1] = at + Vector3.down * 0.25f - way * (0.62f * size); from[1] = hands[1]; game.Strike(pid, q.pid, Blow.Stab, Grip.Chest, way * 4, at + Vector3.down * 0.25f); return 0; } game.Strike(pid, q.pid, blade ? Blow.Blade : Blow.Fist, g, (blade ? side + way * 0.5f : way + Vector3.up * 0.2f).normalized * (3.6f + rand.Next() * 1.6f), at + Vector3.down * 0.25f); return 1.2f; }
            acted = clock + 0.5f; return game.Seize(pid, q.pid) ? 0 : 2;
        }
        /// <summary>When it last swung an arm, and which: the blade follows it.</summary>
        public float swung = -9; public int swings;
        /// <summary>How far through a swing it is, from 0 to 1. Over 1 when it is not swinging.</summary>
        public float Swing => (clock - swung) / 0.45f;
        /// <summary>The blade is out: somebody is close, or just was.</summary>
        public bool armed => game != null && game.players.TryGetValue(pid, out GamePlayer me) && me.beast && !me.masked && me.body != null && me.body.Info.arms == Arms.Blade && me.status == PlayerState.Alive && Spears(me) || game != null && game.players.TryGetValue(pid, out me) && me.beast && !me.masked && me.body != null && me.body.Info.arms == Arms.Blade && me.status == PlayerState.Alive && me.body.Able && (clock - swung < 1.4f || prey != 0 && lost < 0.6f && (seen - head).sqrMagnitude < 20);
        /// <summary>Somebody is on its blade.</summary>
        private bool Spears(GamePlayer me) { foreach (GamePlayer q in game.players.Values) if (q.heldBy == me.body && (Takedowns.Steel(q.gripL) || Takedowns.Steel(q.gripR))) return true; return false; }
        private Grip Somewhere() { float r = rand.Next(); return r < 0.16f ? Grip.Head : r < 0.32f ? Grip.ArmL : r < 0.48f ? Grip.ArmR : r < 0.76f ? Grip.Chest : r < 0.88f ? Grip.HipL : Grip.HipR; }
        /// <summary>Its chain is out: wait for it, and pull once there is somebody on it.</summary>
        private float Chained(GamePlayer me, float d) { lift[1] = 1; hands[1] = head + Angle.Forward(yaw) * (0.6f * size) + Vector3.down * 0.1f; if (me.hooked != null && game.Time - me.tautAt > 0.45f) game.Yank(pid); return 0; }
        /// <summary>Pretending: wander like the rest, and drop the act once somebody is alone.</summary>
        private float Prowl(GamePlayer me, GamePlayer near)
        {
            if (near != null) { int others = 0; foreach (GamePlayer q in game.players.Values) if (!q.beast && q != near && q.status == PlayerState.Alive && (q.prey.head - near.prey.head).magnitude < 7) others++; if (others == 0 && (near.prey.head - head).magnitude < 4.5f && rest < 0 && game.Mask(pid)) { prey = near.pid; seen = near.prey.head; return 0; } if (rest < 0) { goal = near.prey.head; return (near.prey.head - head).magnitude > 2 ? 2.4f : 0; } }
            return Roam();
        }
        private GamePlayer Anyone() { var l = new List<GamePlayer>(); foreach (GamePlayer q in game.players.Values) if (!q.beast && !q.ghost && q.status == PlayerState.Alive) l.Add(q); return l.Count == 0 ? null : l[rand.Range(l.Count)]; }

        // ---- getting about ------------------------------------------------------------------------------------------------
        private Vector3 planned = new Vector3(1e9f, 0, 0); private Entity behind; private float slamAt = -1;
        /// <summary>A door in the way. An ape opens it, or crawls under the boards; a monster has to beat it down. Returns how fast it can go from here.</summary>
        private float Doors(GamePlayer me, float want)
        {
            if (behind != null && clock > slamAt) { if (behind.state == Gates.Open && Angle.Flat(behind.pos, pos) < 2.4f && Angle.Flat(behind.pos, pos) > 0.8f) { hands[1] = behind.pos + Vector3.up; Tell(0); game.Use(pid, behind.id); } behind = null; }
            Vector3 way = path.Count > 0 ? path[0] - pos : Angle.Forward(yaw); way.y = 0; bool big = me.beast && !me.masked; float look = big ? 0.85f * size + 0.35f : 0.75f; Entity g = game.Barred(pos, pos + way.normalized * look); if (g == null) return want;
            if (big) { if (acted < clock && me.body.Able) { BeastInfo f = me.body.Info; bool blade = f.arms == Arms.Blade; int i = rand.Next() < 0.5f && !blade ? 0 : 1; acted = clock + f.recover + 0.35f + rand.Next() * 0.3f; Vector3 at = g.pos + Vector3.up * (0.9f + rand.Next() * 0.4f); hands[i] = at; from[i] = at; lift[i] = 0; swung = clock; swings = i; Tell(0); game.Batter(pid, g.id, blade ? Blow.Blade : Blow.Fist, 4 + rand.Next() * 2, at); } return 0; }
            if (g.value == Gates.Boards) { low = clock + 0.5f; return Mathf.Min(want, 1.3f); } if (acted < clock) { acted = clock + 0.5f; hands[1] = g.pos + Vector3.up * 0.8f; lift[1] = 0; Tell(0); game.Use(pid, g.id); if (scared > 0) { behind = g; slamAt = clock + 0.55f; } } return 0;
        }
        private float low = -9;
        private void Move(float dt, float want)
        {
            if (want > 0 && game != null && Me is GamePlayer who) want = Doors(who, want); replan -= dt; if (want > 0 && replan <= 0 && Angle.Flat(planned, goal) > 0.7f) { planned = goal; replan = want > 3 ? 0.3f : 0.8f; nav.Path(pos.x, pos.z, goal.x, goal.z, path); }
            while (path.Count > 0 && Angle.Flat(path[0], pos) < 0.3f) path.RemoveAt(0); if (want <= 0 || path.Count == 0) { speed = Mathf.Max(0, speed - 9 * dt); if (path.Count == 0) planned.x = 1e9f; if (speed < 0.05f) return; }
            Vector3 n = path.Count > 0 ? path[0] : pos + Angle.Forward(yaw); float d = Angle.Wrap(Angle.Towards(pos, n) - yaw); yaw = Angle.Wrap(yaw + Mathf.Sign(d) * Mathf.Min(Mathf.Abs(d), 6.5f * dt)); speed += (want * Mathf.Max(0.2f, Mathf.Cos(d)) - speed) * Mathf.Min(1, dt * 4);
            float l = Mathf.Max(Angle.Flat(n, pos), 1e-4f), s = Mathf.Min(l, speed * dt); pos.x += (n.x - pos.x) / l * s; pos.z += (n.z - pos.z) / l * s; float y = nav.Height(pos.x, pos.z); if (!float.IsNaN(y)) pos.y += (y - pos.y) * Mathf.Min(1, dt * 10);
        }
        /// <summary>Plant a hand, pull past it, lift it and reach ahead again: the same gait a player has.</summary>
        private void Pose(float dt, Vector3 was)
        {
            float stride = (0.24f + speed * 0.13f) * size, quick = Mathf.Lerp(0.30f, 0.15f, speed / 5) * Mathf.Sqrt(size);
            for (int i = 0; i < 2; i++)
            {
                if (lift[i] < 1) { lift[i] = Mathf.Min(1, lift[i] + dt / quick); Vector3 to = Home(i, stride / size * 0.8f + speed * 0.05f); float u = lift[i] * lift[i] * (3 - 2 * lift[i]); hands[i] = Vector3.Lerp(from[i], to, u) + Vector3.up * (Mathf.Sin(u * Mathf.PI) * (0.09f + speed * 0.03f) * size); }
                else { Vector3 h = Home(i, 0); Vector3 off = hands[i] - h; off.y = 0; float back = Vector3.Dot(off, Angle.Forward(yaw)); if ((back < -stride || off.magnitude > stride * 1.9f) && lift[1 - i] >= (speed > 3 ? 0.65f : 1)) { lift[i] = 0; from[i] = hands[i]; } }
                down[i] = lift[i] >= 1;
            }
            float up = down[0] && down[1] ? 0 : 1; bob += (up * Mathf.Min(0.12f, speed * 0.03f) - bob) * Mathf.Min(1, dt * 9); float look = Mathf.Sin(clock * 0.8f + pid) * 0.35f * Mathf.Clamp01(1 - speed / 2); fwd = (Angle.Forward(yaw + look) + Vector3.down * 0.08f).normalized;
            Vector3 at = pos + Vector3.up * ((clock < low ? 0.36f : 0.66f + bob + Mathf.Sin(clock * 1.6f) * 0.008f) * size) + Angle.Forward(yaw) * (0.05f * size); head = dt > 0 && (head - at).sqrMagnitude < 4 ? Vector3.Lerp(head, at, Mathf.Min(1, dt * 14)) : at; Tell(dt);
        }
        /// <summary>Let the rules know where this one is. The same news arrives over the network for real players.</summary>
        private void Tell(float dt) => game?.Pose(pid, head, fwd, vel, hands[0], hands[1], 0, torch);
    }
}
