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
        private Vector3 goal, seen; private Vector3? spot; private float replan, think, rest, scared, lost, clock, bob, wait, acted; private int chore = -1, prey; private float size = 1;

        public Stray(int pid, LevelNav nav, Vector3 at, float yaw, int seed) { this.pid = pid; this.nav = nav; rand = new Rng(seed); clock = rand.Next() * 9; rest = 1 + rand.Next() * 3; Put(at, yaw); }
        public void Put(Vector3 at, float y) { pos = at; yaw = y; speed = 0; path.Clear(); goal = new Vector3(1e9f, 0, 0); spot = null; chore = -1; scared = 0; for (int i = 0; i < 2; i++) { hands[i] = from[i] = Home(i, 0); lift[i] = 1; } Pose(0.03f, pos); }

        private GamePlayer Me => game != null && game.players.TryGetValue(pid, out GamePlayer p) ? p : null;
        private Vector3 Home(int i, float ahead) { Vector3 f = Angle.Forward(yaw), r = new Vector3(f.z, 0, -f.x), p = pos + f * ((0.16f + ahead) * size) + r * ((i == 1 ? 0.23f : -0.23f) * size); float y = nav.Height(p.x, p.z); p.y = (float.IsNaN(y) || Mathf.Abs(y - pos.y) > 0.6f ? pos.y : y) + 0.05f * size; return p; }

        /// <summary>One step of the clock. Before the hunt has begun there is no game yet, and it just looks around.</summary>
        public void Tick(float dt)
        {
            clock += dt; think -= dt; rest -= dt; GamePlayer me = Me; Vector3 was = pos; float want = 0; torch = me != null && !me.beast && game.Lit(nav.ZoneAt(pos)) < 0.3f; size += ((me != null && me.beast && !me.masked ? me.body.Size : 1) - size) * Mathf.Min(1, dt * 3);
            if (me == null) want = Idle(dt);
            else if (me.status == PlayerState.Held || me.status == PlayerState.Dying) { Caught(me, dt); return; }
            else if (me.status != PlayerState.Alive) { speed = 0; vel = Vector3.zero; return; }
            else if (me.beast) want = game.Loose && me.body.Able ? Hunt(me, dt) : 0;
            else want = Survive(me, dt);
            Move(dt, want); vel = dt > 0 ? (pos - was) / dt : Vector3.zero; Pose(dt, was);
        }

        private float Idle(float dt) { if (rest < 0) { if (!spot.HasValue) spot = nav.Spot(rand, pos, 0.8f, 3); if (spot.HasValue && !Near(spot.Value, 0.5f)) { goal = spot.Value; return 1.1f; } spot = null; rest = 2 + rand.Next() * 5; } yaw += Mathf.Sin(clock * 0.7f) * dt * 0.5f; return 0; }
        private bool Near(Vector3 p, float r) => Angle.Flat(p, pos) < r;

        // ---- running away and getting things done ---------------------------------------------------------------------
        private float Survive(GamePlayer me, float dt)
        {
            if (game.Time < me.shakenUntil) { speed = 0; scared = Mathf.Max(scared, 2); return 0; } GamePlayer worst = null; float near = 15; foreach (GamePlayer q in game.players.Values) { if (!q.beast || q.masked || q.status != PlayerState.Alive) continue; float d = (q.prey.head - head).magnitude; if (d > 2.4f && game.Time < q.veiledUntil) continue; if (d < near && (d < 4 || nav.Sees(head, q.prey.head))) { near = d; worst = q; } }
            if (worst != null) { if (scared <= 0) { spot = null; wait = 0.25f + rand.Next() * 0.45f; } scared = 3.5f + rand.Next() * 2; seen = worst.prey.head; } // it takes a moment to understand what you are looking at
            if (scared > 0)
            {
                scared -= dt; wait -= dt; if (wait > 0) return 0; if (!spot.HasValue || Near(spot.Value, 0.9f) || think < 0 && Angle.Flat(spot.Value, seen) < 7) { think = 1.2f; spot = Away(seen); }
                if (worst != null && near < 5 && acted < clock && Throw(me, worst)) acted = clock + 6; if (spot.HasValue) { goal = spot.Value; return 3.6f; } return 3;
            }
            Entity exit = null; foreach (Entity e in game.entities) if (e.kind == EntityKind.Exit) exit = e;
            if (game.LiftOpen) { goal = exit.pos; if (Near(exit.pos, 0.5f)) return 0; return 4; }
            foreach (GamePlayer q in game.players.Values) if (q.status == PlayerState.Dead && q.remains != null && q.remains.state == 0 && game.mode != GameMode.Infection && Near(q.remains.pos, 16)) { goal = q.remains.pos; if (Near(goal, 1)) game.Use(pid, q.remains.id); return 3; }
            if (rest > 0) { if (rest % 6 > 3 && spot.HasValue && !Near(spot.Value, 0.8f)) { goal = spot.Value; return 1.6f; } yaw += Mathf.Sin(clock * 1.3f + pid) * dt * 1.6f; return 0; }
            if (game.mode != GameMode.Infection && !game.LiftCalled)
            {
                Entity e = chore >= 0 ? game.entities[chore] : null; if (e == null || e.state != 0) { chore = Pick(); if (chore < 0) return Roam() + 0.6f; e = game.entities[chore]; }
                goal = e.pos; if (Angle.Flat(e.pos, pos) < 1.2f || path.Count == 0 && Near(goal, 2.2f)) { hands[1] = e.pos; lift[1] = 0; Tell(0); game.Use(pid, e.id); chore = -1; rest = 12 + rand.Next() * 18; return 0; } if (think < -14) { think = 3; chore = -1; } return 2.3f;
            }
            if (game.LiftCalled && !Near(exit.pos, 9)) { goal = exit.pos; return 2.8f; }
            return Roam();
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
        private bool Throw(GamePlayer me, GamePlayer at)
        {
            foreach (Item i in game.items) if (i.kind == ItemKind.Bottle && i.state == ItemState.Rest && (i.pos - head).sqrMagnitude < 2.2f) { hands[0] = i.pos; Tell(0); if (!game.Take(pid, i.id, 0)) return false; Vector3 h = head + Vector3.up * 0.2f, d = at.prey.head - h; float t = d.magnitude / 9; game.Drop(pid, i.id, h, d / Mathf.Max(0.1f, t) + Vector3.up * (4.9f * t)); return true; }
            return false;
        }
        private void Caught(GamePlayer me, float dt)
        {
            Monster m = me.heldBy; if (m == null) return; Vector3 f = Angle.Forward(m.yaw), to = m.pos + f * 0.85f + Vector3.up * (m.Height * 0.72f); head = Vector3.Lerp(head, to, Mathf.Min(1, dt * 7)); pos = new Vector3(head.x, pos.y, head.z); fwd = (m.pos + Vector3.up * m.Height - head).normalized; yaw = Mathf.Atan2(fwd.x, fwd.z); vel = Vector3.zero;
            for (int i = 0; i < 2; i++) { hands[i] = head + Angle.Turned(yaw, new Vector3((i == 1 ? 0.25f : -0.25f) + Mathf.Sin(clock * 17 + i * 2) * 0.09f, -0.12f + Mathf.Sin(clock * 23 + i) * 0.14f, 0.28f + Mathf.Sin(clock * 14 + i) * 0.1f)); down[i] = false; } Tell(0);
        }

        // ---- hunting ----------------------------------------------------------------------------------------------------
        private float Hunt(GamePlayer me, float dt)
        {
            GamePlayer best = null; float bs = 1e9f; foreach (GamePlayer q in game.players.Values) { if (q.beast || q.status != PlayerState.Alive) continue; float d = (q.prey.head - head).magnitude; bool see = d < (me.first ? 20 : 11) && nav.Sees(head, q.prey.head); float s = d * (see ? 1 : 2.4f) - (q.pid == prey ? 4 : 0); if (see && s < bs) { bs = s; best = q; } }
            if (me.masked) return Prowl(me, best); if (best != null) { prey = best.pid; seen = best.prey.head; lost = 0; } else lost += dt;
            if (best != null)
            {
                float d = (best.prey.head - head).magnitude; goal = seen + best.prey.vel * Mathf.Min(0.7f, d / 8); if (d < 1.9f && acted < clock) { acted = clock + 0.4f; hands[1] = best.prey.head; lift[1] = 0; Tell(0); if (game.Seize(pid, best.pid)) return 0; }
                if (d > 3.5f && d < 8 && rand.Next() < dt * 0.7f && game.Use(pid, Power.Leap)) wait = clock + 0.6f; Trick(me, d, dt); return wait > clock ? 7.5f : ((me.first ? 3.6f : 2.2f) + game.Difficulty * 0.3f) * me.body.Info.pace;
            }
            if (lost < 4 && prey != 0) { goal = seen; return 3.5f; } if (rand.Next() < dt * 0.05f && me.kind != BeastKind.Goliath && game.Use(pid, me.kind == BeastKind.Skulk ? Power.Dread : Power.Howl)) { GamePlayer q = Anyone(); if (q != null) { seen = q.prey.head; spot = nav.Spot(rand, seen, 0, 9); } }
            if (!spot.HasValue || Near(spot.Value, 1) || think < -9) { think = 0; GamePlayer q = rand.Next() < (me.first ? 0.3f : 0.12f) ? Anyone() : null; spot = nav.Spot(rand, q != null ? q.prey.head : pos, 4, 20); } if (spot.HasValue) goal = spot.Value; return me.first ? 2.4f : 1.9f;
        }
        /// <summary>Each of the three has a favourite moment for its other powers.</summary>
        private void Trick(GamePlayer me, float d, float dt)
        {
            float luck = rand.Next(); if (me.kind == BeastKind.Skulk) { if (d > 4 && luck < dt * 0.35f) game.Use(pid, Power.Howl); } else if (me.kind == BeastKind.Goliath) { if (d < 5 && luck < dt * 0.6f) game.Use(pid, Power.Howl); else if (d < 7 && luck > 1 - dt * 0.15f) game.Use(pid, Power.Dread); } else if (d < 9 && luck < dt * 0.12f) game.Use(pid, Power.Dread);
        }
        /// <summary>Pretending: wander like the rest, and drop the act once somebody is alone.</summary>
        private float Prowl(GamePlayer me, GamePlayer near)
        {
            if (near != null) { int others = 0; foreach (GamePlayer q in game.players.Values) if (!q.beast && q != near && q.status == PlayerState.Alive && (q.prey.head - near.prey.head).magnitude < 7) others++; if (others == 0 && (near.prey.head - head).magnitude < 4.5f && rest < 0 && game.Use(pid, Power.Mask)) { prey = near.pid; seen = near.prey.head; return 0; } if (rest < 0) { goal = near.prey.head; return (near.prey.head - head).magnitude > 2 ? 2.4f : 0; } }
            return Roam();
        }
        private GamePlayer Anyone() { var l = new List<GamePlayer>(); foreach (GamePlayer q in game.players.Values) if (!q.beast && q.status == PlayerState.Alive) l.Add(q); return l.Count == 0 ? null : l[rand.Range(l.Count)]; }

        // ---- getting about ------------------------------------------------------------------------------------------------
        private Vector3 planned = new Vector3(1e9f, 0, 0);
        private void Move(float dt, float want)
        {
            replan -= dt; if (want > 0 && replan <= 0 && Angle.Flat(planned, goal) > 0.7f) { planned = goal; replan = want > 3 ? 0.3f : 0.8f; nav.Path(pos.x, pos.z, goal.x, goal.z, path); }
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
            Vector3 at = pos + Vector3.up * ((0.66f + bob + Mathf.Sin(clock * 1.6f) * 0.008f) * size) + Angle.Forward(yaw) * (0.05f * size); head = dt > 0 && (head - at).sqrMagnitude < 4 ? Vector3.Lerp(head, at, Mathf.Min(1, dt * 14)) : at; Tell(dt);
        }
        /// <summary>Let the rules know where this one is. The same news arrives over the network for real players.</summary>
        private void Tell(float dt) => game?.Pose(pid, head, fwd, vel, hands[0], hands[1], 0, torch);
    }
}
