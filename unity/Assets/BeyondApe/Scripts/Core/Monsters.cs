using System;
using System.Collections.Generic;
using UnityEngine;

namespace BeyondApe.Core
{
    /// <summary>What a monster is doing. Animation and sound follow this.</summary>
    public enum MonsterState : byte { Idle, Roam, Investigate, Stalk, Chase, Search, Grab, Stunned, Reach, Listen, Frozen, Retreat, Hidden, Maul, Feed, Loom }
    public enum MonsterKind : byte { Lank, Hark, Bather, Beast, Duplicate, Husk }
    public enum NoiseKind : byte { Slap, Voice, Item, Machine }

    /// <summary>A player as the monsters perceive one.</summary>
    public sealed class Prey
    {
        public int pid, zone;
        public Vector3 head = new Vector3(0, -50, 0), fwd = Vector3.forward, vel;
        /// <summary>Can be hunted right now: alive, connected and not already in something's hands.</summary>
        public bool free;
        public bool torch;
        public float voice;
    }

    public struct Noise { public Vector3 pos; public float loud, at; public int pid; public NoiseKind kind; }

    /// <summary>The expedition as seen by its monsters.</summary>
    public interface IMonsterWorld
    {
        LevelNav Nav { get; }
        float Time { get; }
        Rng Rand { get; }
        IReadOnlyList<Prey> Prey { get; }
        int Difficulty { get; }
        /// <summary>How well lit a zone is, 0 to 1.</summary>
        float Lit(int zone);
        bool SteamNear(Vector3 p);
        /// <summary>who: which kind of monster it is about.</summary>
        void Cue(Fx k, Vector3 pos, int pid, MonsterKind who);
        void Grabbed(Monster m, int pid);
        /// <summary>Where a scarecrow can stand, if this place has any.</summary>
        IReadOnlyList<Marker> Posts { get; }
        bool Vacant(Vector3 at, Monster by);
        /// <summary>Somebody has switched the big lamps on here.</summary>
        bool Floodlit(int zone);
    }

    public abstract class Monster
    {
        public readonly int id;
        public abstract MonsterKind Kind { get; }
        public abstract float Height { get; }
        public Vector3 pos, look;
        /// <summary>It has been sent away, or the player who was it has stopped being it. Its place is free for another.</summary>
        public bool gone;
        public float yaw, speed;
        public MonsterState state = MonsterState.Roam;
        /// <summary>Player it is interested in, or 0.</summary>
        public int target;
        /// <summary>Player in its hands, or 0.</summary>
        public int victim;
        public int pose;
        /// <summary>0..1: how worked up it is. Raised by objectives and failed hunts.</summary>
        public float anger;

        protected readonly IMonsterWorld w;
        protected float since;
        protected readonly List<Vector3> path = new List<Vector3>();
        private Vector3 goal = new Vector3(1e9f, 0, 0);
        private float replan;
        private static readonly float[] BodyHeights = { 0.9f, 0.5f, 0.15f };

        protected Monster(int id, IMonsterWorld w, Vector3 at) { this.id = id; this.w = w; pos = at; look = at + Vector3.up * 1.5f; }

        public abstract void Tick(float dt);
        public virtual void Hear(in Noise n) { }

        protected void Set(MonsterState s) { if (s != state) { state = s; since = w.Time; goal = new Vector3(1e9f, 0, 0); } }
        /// <summary>Hands full, or seeing stars.</summary>
        public bool Busy => state == MonsterState.Grab || state == MonsterState.Maul || state == MonsterState.Feed || state == MonsterState.Stunned;
        /// <summary>Seconds in the current state.</summary>
        protected float T => w.Time - since;
        protected Prey Free(int pid) { foreach (Prey p in w.Prey) if (p.pid == pid && p.free) return p; return null; }
        protected Vector3 Eye => new Vector3(pos.x, pos.y + Height * 0.92f, pos.z);
        protected float Dist(Prey p) => Angle.Flat(p.head, pos);

        /// <summary>Follow a path towards a point. True on arrival.</summary>
        protected bool Go(float dt, Vector3 to, float want, float turn = 5, Func<int, float> cost = null, float near = 0.6f)
        {
            float moved = Angle.Flat(goal, to); replan -= dt;
            if (moved > 0.9f && replan <= 0)
            {
                goal = new Vector3(to.x, 0, to.z); replan = want > 3 ? 0.22f : 0.6f;
                w.Nav.Path(pos.x, pos.z, to.x, to.z, path, cost);
            }
            while (path.Count > 0 && Angle.Flat(path[0], pos) < 0.35f) path.RemoveAt(0);
            bool end = Angle.Flat(to, pos) < near;
            if (path.Count == 0 || end) { speed = Mathf.Max(0, speed - 12 * dt); return end || (path.Count == 0 && moved <= 0.9f); }
            Vector3 n = path[0];
            float d = Angle.Wrap(Angle.Towards(pos, n) - yaw);
            yaw = Angle.Wrap(yaw + Mathf.Sign(d) * Mathf.Min(Mathf.Abs(d), turn * dt));
            float face = Mathf.Max(0.15f, Mathf.Cos(d));
            speed += (want * face - speed) * Mathf.Min(1, dt * 5);
            float l = Mathf.Max(Angle.Flat(n, pos), 1e-4f), s = Mathf.Min(l, speed * dt);
            pos.x += (n.x - pos.x) / l * s; pos.z += (n.z - pos.z) / l * s;
            float y = w.Nav.Height(pos.x, pos.z);
            if (!float.IsNaN(y)) pos.y += (y - pos.y) * Mathf.Min(1, dt * 10);
            return false;
        }

        protected void Face(Vector3 p, float dt, float rate = 4)
        {
            float d = Angle.Wrap(Angle.Towards(pos, p) - yaw);
            yaw = Angle.Wrap(yaw + Mathf.Sign(d) * Mathf.Min(Mathf.Abs(d), rate * dt));
        }
        protected void Watch(Vector3 p, float dt, float k = 5) => look = Vector3.Lerp(look, p, dt * k);

        /// <summary>Is a player looking this way with a clear line? cone is the cosine of the half angle.</summary>
        protected bool SeenBy(Prey p, float cone)
        {
            foreach (float h in BodyHeights)
            {
                Vector3 a = new Vector3(pos.x, pos.y + Height * h, pos.z), b = a - p.head; float d = b.magnitude;
                if (d > 30) return false;
                if (Vector3.Dot(b, p.fwd) / Mathf.Max(d, 1e-4f) < cone) continue;
                if (w.Nav.Sees(p.head, a)) return true;
            }
            return false;
        }
        protected bool CanReach(Prey p, float r, float up) => Dist(p) < r && p.head.y - pos.y < up && p.head.y > pos.y - 1.2f && w.Nav.Sees(Eye, p.head);

        private Vector3? slip; private Vector3 toward; private float slipped = -9;
        /// <summary>Be somewhere else, for when nobody is looking. It is out of the world for a moment, so nobody sees it cross the map.</summary>
        public void Slip(Vector3 to, Vector3 face) { slip = to; toward = face; slipped = w.Time; target = 0; path.Clear(); speed = 0; Set(MonsterState.Hidden); }

        /// <summary>Shared by all kinds while a player is in its hands or it has just been knocked off one.</summary>
        protected bool Holding(float dt, float stun)
        {
            if (state == MonsterState.Hidden && w.Time - slipped < 1.2f)
            {
                if (slip.HasValue && w.Time - slipped > 0.35f) { pos = slip.Value; yaw = Angle.Towards(pos, toward); look = toward; slip = null; }
                if (w.Time - slipped > 1) { slipped = -9; Set(MonsterState.Roam); }
                return true;
            }
            if (state == MonsterState.Stunned)
            {
                speed = 0;
                if (T > stun) { Set(MonsterState.Search); anger = Mathf.Min(1, anger + 0.15f); }
                return true;
            }
            if (state == MonsterState.Feed)
            {
                speed = 0; Watch(meal, dt, 6); Face(meal, dt, 5);
                if (T > Feeds) { Set(MonsterState.Search); anger = Mathf.Max(0, anger - 0.25f); }
                return true;
            }
            if (state != MonsterState.Grab && state != MonsterState.Maul) return false;
            speed = 0; Prey v = null;
            foreach (Prey p in w.Prey) if (p.pid == victim) v = p;
            if (v != null) { Watch(v.head, dt, 12); Face(v.head, dt, 10); }
            if (v == null || T > 5) { victim = 0; Set(MonsterState.Roam); }
            return true;
        }
        protected void Seize(Prey p) { victim = target = p.pid; Set(MonsterState.Grab); w.Grabbed(this, p.pid); }
        /// <summary>Knocked off its victim by a rescuer.</summary>
        public virtual void Stun() { victim = 0; Set(MonsterState.Stunned); w.Cue(Fx.Stun, pos, 0, Kind); }
        /// <summary>Nobody stopped it.</summary>
        public void Maul() => Set(MonsterState.Maul);
        /// <summary>It crouches over what it has done for a while, which is everyone else's chance to get away.</summary>
        public void Feed(Vector3 at) { victim = 0; meal = at; Set(MonsterState.Feed); }
        protected virtual float Feeds => 5.5f - w.Difficulty;
        private Vector3 meal;

        protected Prey RandomFree()
        {
            int n = 0; foreach (Prey p in w.Prey) if (p.free) n++;
            if (n == 0) return null;
            int k = w.Rand.Range(n); foreach (Prey p in w.Prey) if (p.free && k-- == 0) return p;
            return null;
        }
        protected float Loneliness(Prey p, float cap) { float m = cap; foreach (Prey q in w.Prey) if (q.free && q != p) m = Mathf.Min(m, (q.head - p.head).magnitude); return m; }
    }

    // --------------------------------------------------------------------------------------------------------
    /// <summary>
    /// The Lank hunts by sight. It would rather watch than run: it peeks from corners, withdraws when stared at, and keeps count.
    /// It prefers whoever has wandered off alone, cuts off escape routes, and waits under ledges it cannot reach.
    /// </summary>
    public sealed class Lank : Monster
    {
        public override MonsterKind Kind => MonsterKind.Lank;
        public override float Height => 2.5f;
        private static readonly float[] Fast = { 4.3f, 5.0f, 5.8f }, Dread = { 1.45f, 1.2f, 0.95f };

        private readonly Dictionary<int, float> aware = new Dictionary<int, float>();
        private readonly List<int> keys = new List<int>();
        private Vector3 seen, lastVel;
        private Vector3? spot;
        private float lost, stare, cool, stuckLow;
        private int peeks, searches;
        private bool flank;

        public Lank(int id, IMonsterWorld w, Vector3 at) : base(id, w, at) { }

        private float ChaseSpeed => Fast[w.Difficulty] + anger * 0.9f;
        private float Aware(int pid) => aware.TryGetValue(pid, out float a) ? a : 0;

        private bool CanSee(Prey p)
        {
            Vector3 e = Eye; float d = (p.head - e).magnitude, range = (p.torch ? 24 : 7 + 14 * w.Lit(p.zone)) + anger * 3;
            if (d > range) return false;
            if (d < 1.6f) return w.Nav.Sees(e, p.head);
            float f = Vector3.Dot(Angle.Forward(yaw), (p.head - e) / d);
            return f > (state == MonsterState.Chase ? -0.1f : 0.28f) && w.Nav.Sees(e, p.head);
        }

        /// <summary>Nearer, more isolated and already-noticed players are more attractive; one on a high ledge is less so.</summary>
        private Prey Choose()
        {
            Prey best = null; float bs = float.NegativeInfinity;
            foreach (Prey p in w.Prey)
            {
                if (!p.free || Aware(p.pid) < 1) continue;
                float s = -Dist(p) + Mathf.Min(Loneliness(p, 20), 12) * 0.7f + (p.pid == target ? 3 : 0) - (p.head.y - pos.y > 2.6f ? 8 : 0);
                if (s > bs) { bs = s; best = p; }
            }
            return best;
        }

        public override void Hear(in Noise n)
        {
            if (Angle.Flat(n.pos, pos) > n.loud * 16 || state == MonsterState.Chase || state == MonsterState.Loom || Busy) return;
            if (state == MonsterState.Stalk && n.kind != NoiseKind.Machine) return;
            seen = n.pos; lastVel = Vector3.zero; searches = 0; Set(MonsterState.Investigate);
        }

        public override void Tick(float dt)
        {
            cool -= dt;
            if (Holding(dt, 4.5f)) return;
            foreach (Prey p in w.Prey)
            {
                float a = Aware(p.pid);
                if (p.free && CanSee(p))
                {
                    float d = Dist(p);
                    a += dt * (d < 4 ? 4 : d < 10 ? 1.6f : 0.7f) * (0.8f + w.Difficulty * 0.3f) * (p.vel.sqrMagnitude > 1 || p.torch ? 1.4f : 0.8f);
                    if (a >= 1 && p.pid == target) { seen = p.head; lastVel = p.vel; lost = 0; }
                }
                else a -= dt * 0.12f;
                aware[p.pid] = p.free ? Mathf.Clamp(a, 0, 1.6f) : 0;
            }

            Prey pick = Choose();
            if (pick != null && state != MonsterState.Chase && state != MonsterState.Loom && state != MonsterState.Stalk && state != MonsterState.Reach && state != MonsterState.Retreat)
            {
                target = pick.pid; seen = pick.head; stare = 0;
                float bold = anger + peeks * 0.28f + w.Difficulty * 0.12f;
                if (Dist(pick) < 5 || bold > 0.9f || cool > 0) Charge(pick);
                else { Set(MonsterState.Stalk); spot = null; w.Cue(Fx.Notice, pos, pick.pid, Kind); }
            }

            Prey t = Free(target); float now = w.Time;
            switch (state)
            {
                case MonsterState.Roam:
                    target = 0;
                    if (!spot.HasValue || T > 26)
                    {
                        Prey c = w.Rand.Next() < 0.45f + anger * 0.4f ? RandomFree() : null;
                        spot = w.Nav.Spot(w.Rand, c != null ? c.head : pos, 6, c != null ? 20 : 34); since = now;
                    }
                    if (spot.HasValue)
                    {
                        Watch(new Vector3(spot.Value.x, 1.6f + Mathf.Sin(now * 0.7f) * 0.4f, spot.Value.z), dt, 1.2f);
                        if (Go(dt, spot.Value, 1.55f + anger * 0.8f, 2.4f)) { spot = null; if (w.Rand.Next() < 0.4f) Set(MonsterState.Idle); }
                    }
                    break;

                case MonsterState.Idle:
                    speed = 0; Watch(new Vector3(pos.x + Mathf.Sin(now * 0.9f) * 4, 1.5f, pos.z + Mathf.Cos(now * 0.9f) * 4), dt, 2);
                    if (T > 2.6f) Set(MonsterState.Roam);
                    break;

                case MonsterState.Investigate:
                    Watch(seen, dt, 3);
                    if (Go(dt, seen, 2.7f + anger, 4)) Set(MonsterState.Search); else if (T > 18) Set(MonsterState.Roam);
                    break;

                case MonsterState.Stalk: Stalk(dt, t); break;

                case MonsterState.Retreat:
                    if (t != null) Watch(t.head, dt, 6);
                    if (!spot.HasValue || Go(dt, spot.Value, 3.6f, 6) || T > 7)
                    {
                        Set(MonsterState.Roam); cool = 0; spot = null;
                        keys.Clear(); keys.AddRange(aware.Keys); foreach (int k in keys) aware[k] = 0.2f;
                    }
                    break;

                case MonsterState.Loom:
                    // It has seen you, and it wants you to know. Everything goes quiet, it draws itself up to its full height, and only then does it come.
                    speed = 0; if (t == null) { Set(MonsterState.Search); break; } Watch(t.head, dt, 14); Face(t.head, dt, 9); if (CanReach(t, 1.05f, 2.35f)) { Seize(t); break; }
                    if (T > Dread[w.Difficulty]) { seen = t.head; lastVel = t.vel; lost = 0; Set(MonsterState.Chase); w.Cue(Fx.Charge, pos, t.pid, Kind); }
                    break;
                case MonsterState.Chase: Chase(dt, t); break;
                case MonsterState.Reach: ReachUp(dt, t); break;

                case MonsterState.Search:
                    if (searches == 0 && T < 0.1f) { seen.x += lastVel.x * 1.4f; seen.z += lastVel.z * 1.4f; spot = null; }
                    Watch(new Vector3(pos.x + Mathf.Sin(now * 1.7f) * 3, 1 + Mathf.Sin(now * 0.6f) * 0.8f, pos.z + Mathf.Cos(now * 1.7f) * 3), dt, 4);
                    if (Go(dt, spot ?? seen, 2.9f + anger * 0.8f, 5))
                    {
                        searches++; spot = w.Nav.Spot(w.Rand, seen, 2, 10); since = Mathf.Max(since, now - 1);
                        if (searches > 3 + w.Difficulty) { spot = null; searches = 0; peeks = Mathf.Max(0, peeks - 1); Set(MonsterState.Roam); }
                    }
                    break;
            }
        }

        private void Stalk(float dt, Prey t)
        {
            if (t == null) { Set(MonsterState.Roam); spot = null; return; }
            Watch(t.head, dt, 8); float d = Dist(t);
            bool watched = false; foreach (Prey p in w.Prey) if (p.free && SeenBy(p, 0.93f)) { watched = true; break; }
            stare = watched ? stare + dt : Mathf.Max(0, stare - dt * 0.5f);
            if (stare > 1.1f)
            {
                peeks++;
                if (peeks >= 3 - Mathf.Min(1, w.Difficulty) || w.Rand.Next() < anger) Charge(t);
                else { Set(MonsterState.Retreat); spot = HiddenFrom(t, 7, 20); w.Cue(Fx.Withdraw, pos, t.pid, Kind); }
                return;
            }
            if (d < 4.2f || T > 22) { Charge(t); return; }
            // Pick a spot that can just see the target from around a corner.
            if (!spot.HasValue)
            {
                Vector3 h = t.head; LevelNav n = w.Nav;
                bool Blind(Vector3 q, float x, float z) => !n.Sees(new Vector3(q.x + x, q.y + 1, q.z + z), h);
                spot = n.Spot(w.Rand, h, 7, 15, q => n.Sees(new Vector3(q.x, q.y + 2.2f, q.z), h) && (Blind(q, 1.1f, 0) || Blind(q, -1.1f, 0) || Blind(q, 0, 1.1f) || Blind(q, 0, -1.1f)), 90);
            }
            if (spot.HasValue)
            {
                if (Go(dt, spot.Value, 2.1f, 4, Sneak(t), 0.5f)) { speed = 0; Face(t.head, dt, 2.5f); if (d > 17) spot = null; }
            }
            else if (Go(dt, t.head, 1.6f, 3, null, 7)) Face(t.head, dt);
        }

        private void Chase(float dt, Prey t)
        {
            if (t == null) { Set(MonsterState.Search); return; }
            lost += dt; float d = Dist(t);
            if (CanReach(t, 1.05f, 2.35f)) { Seize(t); return; }
            Watch(lost < 0.5f ? t.head : seen, dt, 9);
            bool high = t.head.y - pos.y > 2.35f || w.Nav.Nearest(t.head.x, t.head.z, 1.2f) < 0;
            if (high && d < 3) { Set(MonsterState.Reach); stuckLow = 0; return; }
            if (lost > 3.2f || T > 34) { lost = 0; searches = 0; Set(MonsterState.Search); w.Cue(Fx.Lost, pos, 0, Kind); return; }
            // Lead a fleeing target, and with several players about, swing wide to arrive from the side.
            float lead = Mathf.Min(1.1f, d / 9) * (lost < 0.8f ? 1 : 0) + lost * 0.5f;
            Go(dt, new Vector3(seen.x + lastVel.x * lead, 0, seen.z + lastVel.z * lead), ChaseSpeed * (d < 3 ? 1.08f : 1), 7, flank && d > 6 ? Sneak(t) : null, 0.3f);
        }

        private void ReachUp(float dt, Prey t)
        {
            if (t == null) { Set(MonsterState.Search); return; }
            Watch(t.head, dt, 8); Face(t.head, dt, 6); stuckLow += dt; float d = Dist(t);
            if (CanReach(t, 1.3f, 2.75f)) { Seize(t); return; }
            if (d > 3.4f) { Set(MonsterState.Chase); return; }
            Go(dt, t.head, 1.4f, 5, null, 0.5f); pose = stuckLow > 1.2f ? 1 : 0;
            if (stuckLow <= 9 - w.Difficulty * 1.5f) return;
            pose = 0; Prey other = null;
            foreach (Prey p in w.Prey) if (p.free && p != t && Aware(p.pid) > 0.4f) { other = p; break; }
            if (other != null) { target = other.pid; seen = other.head; aware[other.pid] = 1.2f; Set(MonsterState.Chase); }
            else { aware[t.pid] = 0; Set(MonsterState.Retreat); spot = HiddenFrom(t, 8, 18); }
        }

        private Vector3? HiddenFrom(Prey t, float lo, float hi) { Vector3 h = t.head; LevelNav n = w.Nav; return n.Spot(w.Rand, pos, lo, hi, q => !n.Sees(new Vector3(q.x, q.y + 1.8f, q.z), h), 60); }

        private void Charge(Prey p)
        {
            target = p.pid; seen = p.head; lastVel = p.vel; lost = 0; peeks = 0; cool = 9;
            int free = 0; foreach (Prey q in w.Prey) if (q.free) free++;
            flank = free > 1 && w.Rand.Next() < 0.35f + w.Difficulty * 0.15f;
            aware[p.pid] = 1.5f; if (Dist(p) > 2.4f && state != MonsterState.Chase) { Set(MonsterState.Loom); w.Cue(Fx.Loom, pos, p.pid, Kind); return; } Set(MonsterState.Chase); w.Cue(Fx.Charge, pos, p.pid, Kind);
        }

        /// <summary>Cells in front of a player cost more, so the route bends around their view.</summary>
        private Func<int, float> Sneak(Prey p)
        {
            int nx = w.Nav.nx; float st = w.Nav.step; Vector3 h = p.head, f = p.fwd;
            return c =>
            {
                float dx = (c % nx + 0.5f) * st - h.x, dz = (c / nx + 0.5f) * st - h.z, d = Mathf.Sqrt(dx * dx + dz * dz);
                if (d > 14 || d < 0.5f) return 0;
                float k = (dx * f.x + dz * f.z) / d;
                return k > 0.3f ? (k - 0.3f) * 5 * (1 - d / 14) : 0;
            };
        }
    }

    // --------------------------------------------------------------------------------------------------------
    /// <summary>The Hark is blind. It builds a picture of the world from sound alone, grows bored of repeated decoys, and strikes at noise, not at people.</summary>
    public sealed class Hark : Monster
    {
        public override MonsterKind Kind => MonsterKind.Hark;
        public override float Height => 1.55f;
        private static readonly float[] Fast = { 5.6f, 6.4f, 7.4f };
        private sealed class Habit { public Vector3 pos; public int n; public float at; }

        private readonly List<Habit> habits = new List<Habit>();
        private Vector3 src;
        private Vector3? spot;
        private float loud, startle;
        private int sniff;

        public Hark(int id, IMonsterWorld w, Vector3 at) : base(id, w, at) { }

        public override void Hear(in Noise n)
        {
            if (Busy) return;
            float d = Angle.Flat(n.pos, pos), r = n.loud * (22 + w.Difficulty * 5);
            if (state == MonsterState.Listen) r *= 1.5f;
            if (w.SteamNear(pos) || w.SteamNear(n.pos)) r *= 0.35f;
            if (d > r) return;
            if (!w.Nav.Sees(Eye, n.pos + Vector3.up * 0.2f)) r *= 0.62f;
            if (d > r) return;
            // The same clatter from the same place stops being interesting.
            if (n.kind == NoiseKind.Item)
            {
                Habit h = null; foreach (Habit q in habits) if ((q.pos - n.pos).magnitude < 4) { h = q; break; }
                if (h == null) { h = new Habit { pos = n.pos, at = w.Time }; habits.Add(h); if (habits.Count > 8) habits.RemoveAt(0); }
                if (w.Time - h.at > 60) h.n = 0;
                h.n++; h.at = w.Time;
                if (h.n > 3 - Mathf.Min(1, w.Difficulty)) return;
            }
            float s = n.loud * 10 / (3 + d);
            if (s < loud * 0.8f && state == MonsterState.Chase) return;
            loud = s; src = n.pos; target = n.pid;
            if (d < 7 || n.loud > 0.8f)
            {
                if (state != MonsterState.Chase) { startle = 0.90f - w.Difficulty * 0.16f; w.Cue(Fx.Screech, pos, 0, Kind); Set(MonsterState.Chase); }
                sniff = 0;
            }
            else if (state != MonsterState.Chase) Set(MonsterState.Investigate);
        }

        public override void Tick(float dt)
        {
            loud *= Mathf.Exp(-dt * 0.35f);
            if (Holding(dt, 5)) return;
            foreach (Prey p in w.Prey)
            {
                if (!p.free) continue;
                float d = Dist(p), dy = Mathf.Abs(p.head.y - pos.y);
                if (d < 0.62f && dy < 1.6f) { Seize(p); return; }
                if (state == MonsterState.Chase && d < 1.35f && dy < 2 && (p.vel.sqrMagnitude > 0.5f || p.voice > 0.2f || T > 0.4f) && w.Nav.Sees(Eye, p.head)) { Seize(p); return; }
            }
            float now = w.Time;
            switch (state)
            {
                case MonsterState.Roam:
                    if (!spot.HasValue) { Prey c = w.Rand.Next() < 0.35f + anger * 0.4f ? RandomFree() : null; spot = w.Nav.Spot(w.Rand, c != null ? c.head : pos, 5, 24); }
                    Watch(pos + Angle.Forward(yaw + Mathf.Sin(now)) * 4 + Vector3.up * 0.6f, dt, 3);
                    if (!spot.HasValue || Go(dt, spot.Value, 1.35f + anger * 0.9f, 2.2f) || T > 14) { spot = null; Set(MonsterState.Listen); w.Cue(Fx.Listen, pos, 0, Kind); }
                    break;
                case MonsterState.Listen:
                    speed = 0; Watch(new Vector3(pos.x + Mathf.Sin(now * 1.1f) * 4, pos.y + 1.4f, pos.z + Mathf.Cos(now * 1.1f) * 4), dt, 2);
                    if (T > 3.6f - w.Difficulty * 0.5f) Set(MonsterState.Roam);
                    break;
                case MonsterState.Investigate:
                    Watch(src, dt, 5);
                    if (Go(dt, src, 3 + anger * 1.2f + w.Difficulty * 0.4f, 4.5f) || T > 16) { Set(MonsterState.Search); sniff = 0; spot = null; }
                    break;
                case MonsterState.Chase:
                    Watch(src, dt, 12); startle -= dt;
                    if (startle > 0) { Face(src, dt, 9); speed = 0; break; }
                    if (Go(dt, src, Fast[w.Difficulty] + anger, 7, null, 0.5f) || T > 9) { Set(MonsterState.Search); sniff = 0; spot = null; w.Cue(Fx.Slam, pos, 0, Kind); }
                    break;
                case MonsterState.Search:
                    Watch(pos + Angle.Forward(yaw + Mathf.Sin(now * 3) * 1.4f) * 2 + Vector3.up * 0.4f, dt, 6);
                    if (!spot.HasValue) spot = w.Nav.Spot(w.Rand, src, 1, 6);
                    if (!spot.HasValue || Go(dt, spot.Value, 1.9f, 4)) { spot = null; if (++sniff > 3 + w.Difficulty) { Set(MonsterState.Listen); target = 0; } }
                    break;
                default: Set(MonsterState.Roam); break;
            }
        }
    }

    // --------------------------------------------------------------------------------------------------------
    /// <summary>The Bather is glazed porcelain while anyone is looking. Unobserved, she crosses a room in a breath. She picks whoever the group is not covering.</summary>
    public sealed class Bather : Monster
    {
        public override MonsterKind Kind => MonsterKind.Bather;
        public override float Height => 1.9f;
        private static readonly float[] Grace = { 0.42f, 0.28f, 0.16f }, Fast = { 3.4f, 4.4f, 5.6f };
        private float unseen;
        private Vector3? spot;

        public Bather(int id, IMonsterWorld w, Vector3 at) : base(id, w, at) { }

        private bool Observed()
        {
            bool dark = w.Lit(w.Nav.ZoneAt(pos)) < 0.12f;
            foreach (Prey p in w.Prey)
            {
                if (!p.free || (dark && !p.torch && Dist(p) > 3.5f)) continue;
                if (SeenBy(p, 0.55f)) return true;
            }
            return false;
        }

        public override void Tick(float dt)
        {
            if (Busy || state == MonsterState.Hidden) { Holding(dt, 6); return; }
            if (Observed()) { if (state != MonsterState.Frozen) { Set(MonsterState.Frozen); w.Cue(Fx.Freeze, pos, 0, Kind); } speed = 0; unseen = 0; return; }
            unseen += dt;
            if (unseen < Grace[w.Difficulty]) return; // a beat of grace for a blink
            Prey t = null; float bs = float.NegativeInfinity;
            foreach (Prey p in w.Prey)
            {
                if (!p.free || w.Nav.Nearest(p.head.x, p.head.z, 1.2f) < 0 || p.head.y - pos.y > 2.3f) continue;
                Vector3 c = pos - p.head; c.y = 0; float back = -Vector3.Dot(c.normalized, p.fwd);
                float s = -Dist(p) * 0.8f + Loneliness(p, 14) * 0.6f + back * 4 + (p.pid == target ? 2 : 0);
                if (s > bs) { bs = s; t = p; }
            }
            if (t != null && (Dist(t) < 22 + anger * 25 || anger > 0.5f))
            {
                target = t.pid; if (state != MonsterState.Chase) Set(MonsterState.Chase);
                float d = Dist(t); look = t.head; pose = d < 2.6f ? 3 : d < 6 ? 2 : d < 13 ? 1 : 0;
                if (CanReach(t, 0.95f, 2.1f)) { pose = 4; Seize(t); return; }
                Go(dt, t.head, Fast[w.Difficulty] + anger * 1.2f, 14, d > 5 ? Behind(t) : null, 0.4f);
                if (d < 5) Face(t.head, dt, 14);
                return;
            }
            target = 0; pose = 0;
            if (state != MonsterState.Roam) { Set(MonsterState.Roam); spot = null; }
            if (!spot.HasValue) { Prey f = RandomFree(); spot = w.Nav.Spot(w.Rand, f != null ? f.head : pos, 8, 26); }
            if (!spot.HasValue || Go(dt, spot.Value, 1.8f, 6) || T > 30) { spot = null; since = w.Time; }
        }

        private Func<int, float> Behind(Prey p)
        {
            int nx = w.Nav.nx; float st = w.Nav.step; Vector3 h = p.head, f = p.fwd;
            return c =>
            {
                float dx = (c % nx + 0.5f) * st - h.x, dz = (c / nx + 0.5f) * st - h.z, d = Mathf.Sqrt(dx * dx + dz * dz);
                return d > 12 || d < 1 ? 0 : Mathf.Max(0, (dx * f.x + dz * f.z) / d) * 4 * (1 - d / 12);
            };
        }
    }
}
