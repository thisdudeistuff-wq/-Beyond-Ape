using System.Collections.Generic;
using UnityEngine;

namespace BeyondApe.Core
{
    /// <summary>
    /// The Husk hunts light. On its post it is one scarecrow among the others. Shine a lamp at it, or carry one past it, and it climbs down.
    /// In the dark it can hardly see you; but in the dark you cannot see it either. When nobody is looking, it is on another post.
    /// </summary>
    public sealed class Husk : Monster
    {
        public override MonsterKind Kind => MonsterKind.Husk;
        public override float Height => 2.6f;
        private static readonly float[] Fast = { 3.5f, 4.5f, 5.4f }, Bright = { 20, 25, 30 }, Dim = { 3.4f, 4.4f, 5.6f }, Rest = { 30, 22, 15 }, Warn = { 1.5f, 1.2f, 0.95f };
        private Vector3? spot; private Vector3 seen; private int post = -1, looks; private float burn, lost, cool, stuck, rest = 12;
        /// <summary>Standing on a post like the rest of them, with nothing to give it away.</summary>
        public bool Still => state == MonsterState.Idle;
        /// <summary>How close it is to climbing down, 0 to 1.</summary>
        public float Burn => burn;

        public Husk(int id, IMonsterWorld w, Vector3 at) : base(id, w, at) { Perch(at, 0, 1e9f, false); if (post >= 0) Stand(); }

        /// <summary>How far away somebody can be and still be noticed. A lamp is seen across the whole field.</summary>
        private float Range(Prey p) => p.torch ? Bright[w.Difficulty] + anger * 4 : w.Floodlit(p.zone) ? 14 : Dim[w.Difficulty] + anger * 1.5f + Mathf.Min(1, p.voice) * 5;
        private bool Sees(Prey p)
        {
            Vector3 e = Eye, to = p.head - e; float d = to.magnitude; if (d > Range(p)) return false;
            return (state == MonsterState.Idle || d < 2 || Vector3.Dot(Angle.Forward(yaw), to / d) > (state == MonsterState.Chase ? -0.3f : 0.1f)) && w.Nav.Sees(e, p.head);
        }
        /// <summary>It does not see them, but it sees where their lamp falls.</summary>
        private bool Glimpse(Prey p, out Vector3 at)
        {
            at = p.head + p.fwd * 5; if (!p.torch || Dist(p) > Range(p) * 0.8f) return false; for (float r = 5; r > 1; r -= 2) { at = p.head + p.fwd * r; if (w.Nav.Sees(p.head, at)) return w.Nav.Sees(Eye, at); }
            return false;
        }
        private bool Watched(Vector3 at)
        {
            foreach (Prey p in w.Prey)
            {
                Vector3 h = at + Vector3.up * 1.7f, to = h - p.head; float d = to.magnitude; if (!p.free || d > 26) continue;
                if (d < 2.5f || Vector3.Dot(to / d, p.fwd) > 0.35f && w.Nav.Sees(p.head, h)) return true;
            }
            return false;
        }
        private Prey Best()
        {
            Prey best = null; float top = float.NegativeInfinity;
            foreach (Prey p in w.Prey)
            {
                if (!p.free || !Sees(p) || cool > 0 && p.pid == target) continue; float s = -Dist(p) + (p.torch ? 7 : 0) + Loneliness(p, 12) * 0.5f + (p.pid == target ? 3 : 0); if (s > top) { top = s; best = p; }
            }
            return best;
        }

        // ---- posts
        private bool Perch(Vector3 about, float from, float to, bool unseen)
        {
            IReadOnlyList<Marker> all = w.Posts; int n = 0, pick = -1;
            for (int i = 0; i < all.Count; i++) { float d = Angle.Flat(all[i].pos, about); if (i == post || d < from || d > to || !w.Vacant(all[i].pos, this) || unseen && Watched(all[i].pos)) continue; if (w.Rand.Range(++n) == 0) pick = i; }
            if (pick < 0) return false; post = pick; spot = all[pick].pos; return true;
        }
        private void Stand()
        {
            Marker m = w.Posts[post]; pos = m.pos; yaw = m.yaw; look = pos + Angle.Forward(yaw) * 6 + Vector3.up * 1.2f; speed = 0; target = 0; pose = 0; burn = 0; rest = Rest[w.Difficulty] * (0.7f + w.Rand.Next() * 0.7f); Set(MonsterState.Idle);
        }

        private void Wake(Prey p) { target = p.pid; seen = p.head; lost = 0; burn = 0; pose = 0; Set(MonsterState.Loom); w.Cue(Fx.Loom, pos, p.pid, Kind); }
        private void Charge(Prey p) { target = p.pid; seen = p.head; lost = stuck = 0; if (state != MonsterState.Chase) { Set(MonsterState.Chase); w.Cue(Fx.Charge, pos, p.pid, Kind); } }

        public override void Hear(in Noise n)
        {
            float d = Angle.Flat(n.pos, pos); if (d > n.loud * 17) return;
            if (state == MonsterState.Idle) { if (n.loud > 0.8f && d < 9) burn += 0.2f; return; }
            if (state is MonsterState.Roam or MonsterState.Search && n.loud > 0.45f) { seen = n.pos; Set(MonsterState.Investigate); }
        }

        public override void Tick(float dt)
        {
            if (Busy || state == MonsterState.Hidden) { Holding(dt, 6); return; }
            cool -= dt; Prey b = state is MonsterState.Chase or MonsterState.Loom ? null : Best();
            switch (state)
            {
                case MonsterState.Idle: OnPost(dt); return;
                case MonsterState.Loom:
                {
                    speed = 0; Prey t = Free(target); if (t != null) { seen = t.head; Face(t.head, dt, 5); Watch(t.head, dt, 9); }
                    if (T < Warn[w.Difficulty]) return; if (t == null) { Set(MonsterState.Search); looks = 0; spot = null; } else Charge(t); return;
                }
                case MonsterState.Chase: Hunt(dt); return;
                case MonsterState.Investigate:
                    if (b != null) { Charge(b); return; } foreach (Prey p in w.Prey) if (p.free && Glimpse(p, out Vector3 g)) seen = g;
                    Watch(seen, dt); if (Go(dt, seen, 2.7f, 5) || T > 12) { looks = 0; spot = null; Set(MonsterState.Search); } return;
                case MonsterState.Search:
                    if (b != null) { Charge(b); return; } if (T > 15 || looks > 3) { Home(); return; }
                    if (!spot.HasValue) { spot = w.Nav.Spot(w.Rand, seen, 1.5f, 8); rest = w.Time + 1.4f; if (!spot.HasValue) { Home(); return; } }
                    Watch(spot.Value + Vector3.up, dt, 3); if (Go(dt, spot.Value, 1.9f, 4) && w.Time > rest) { looks++; spot = null; } return;
                default:
                    if (b != null) { if (anger > 0.55f) Charge(b); else Wake(b); return; } foreach (Prey p in w.Prey) if (p.free && T > 1 && Glimpse(p, out Vector3 g)) { seen = g; Set(MonsterState.Investigate); return; }
                    if (w.Posts.Count == 0) { if (!spot.HasValue) { Prey f = RandomFree(); spot = w.Nav.Spot(w.Rand, f != null ? f.head : pos, 6, 24); } if (!spot.HasValue || Go(dt, spot.Value, 1.7f, 4) || T > 30) { spot = null; since = w.Time; } return; }
                    if (post < 0 || !spot.HasValue) { Home(); return; } Watch(spot.Value + Vector3.up * 1.5f, dt, 3);
                    if (Go(dt, spot.Value, 1.7f + anger * 0.6f, 4) || Angle.Flat(pos, spot.Value) < 0.7f) { if (w.Vacant(spot.Value, this)) Stand(); else { post = -1; spot = null; } } else if (T > 45) { post = -1; spot = null; since = w.Time; } return;
            }
        }

        private void Home() { Prey f = RandomFree(); target = 0; pose = 0; post = -1; spot = null; if (!Perch(f != null ? f.head : pos, 7, 24, true)) Perch(pos, 0, 1e9f, false); Set(MonsterState.Roam); }

        private void OnPost(float dt)
        {
            speed = 0; float heat = 0; Prey who = null;
            foreach (Prey p in w.Prey)
            {
                if (!p.free) continue; float d = Dist(p), h = 0; Vector3 to = Eye - p.head; bool clear = w.Nav.Sees(p.head, Eye); if (!clear) continue;
                if (p.torch && d < 15 && Vector3.Dot(to.normalized, p.fwd) > 0.93f) h = 1 / Mathf.Lerp(0.8f, 2.6f, d / 15); else if (p.torch && d < 6) h = 0.45f; else if (d < 1.9f) h = 0.8f;
                if (h > heat) { heat = h; who = p; }
            }
            burn = Mathf.Clamp(burn + (heat > 0 ? heat : -0.3f) * dt, 0, 1); pose = burn > 0.35f ? 1 : 0; if (who != null && pose == 1) Watch(who.head, dt, 2.5f);
            if (burn >= 1 && who != null) { Wake(who); return; }
            if (T < rest || burn > 0) return; if (Watched(pos)) return;
            // Nobody is looking. By the time somebody does, it is on a post nearer to them.
            Prey f = RandomFree(); if (f == null) return; rest = T + 6; Vector3 was = pos; int old = post; if (Perch(f.head, 6, 20, true)) { Marker m = w.Posts[post]; Slip(m.pos, m.pos + Angle.Forward(m.yaw) * 5); w.Cue(Fx.Withdraw, was, 0, Kind); } else post = old;
        }

        private void Hunt(float dt)
        {
            Prey t = Free(target); if (t == null) { looks = 0; spot = null; Set(MonsterState.Search); return; }
            bool see = Sees(t); if (see) { lost = 0; seen = t.head; } else { lost += dt; if (Glimpse(t, out Vector3 g)) { seen = g; lost = Mathf.Min(lost, 1); } }
            if (!see || Dist(t) > 5) { Prey other = null; foreach (Prey p in w.Prey) if (p != t && p.free && p.torch && Dist(p) < Dist(t) * 0.6f && Sees(p)) other = p; if (other != null) { target = other.pid; t = other; seen = t.head; lost = 0; } }
            if (lost > (t.torch ? 3.2f : 1.5f)) { w.Cue(Fx.Lost, pos, t.pid, Kind); Set(MonsterState.Investigate); return; } // the lamp went out, and so did they
            Watch(seen, dt, 10); pose = 0; if (CanReach(t, 1.05f, 2.5f)) { Seize(t); return; }
            bool there = Go(dt, seen, Fast[w.Difficulty] + anger * 0.9f, 7, null, 0.4f); if (there && see) { stuck += dt; pose = 1; Face(t.head, dt, 8); } else stuck = Mathf.Max(0, stuck - dt);
            if (stuck > 5) { cool = 12; Home(); w.Cue(Fx.Withdraw, pos, t.pid, Kind); }    // up there it cannot get at them: it goes back to its post, and waits
        }
        public override void Stun() { base.Stun(); cool = 0; }
    }
}
