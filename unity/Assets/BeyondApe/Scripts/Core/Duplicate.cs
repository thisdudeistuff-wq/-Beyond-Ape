using System.Collections.Generic;
using UnityEngine;

namespace BeyondApe.Core
{
    /// <summary>
    /// The Duplicate looks like somebody you came here with: their name, their colour, what they wear, and the last things they said. It walks up to whoever is alone and
    /// stands about like a friend would. It stops pretending once it has been close for long enough, when somebody slaps it, or when it meets the one it is a copy of.
    /// A slap after that is the end of it.
    /// </summary>
    public sealed class Duplicate : Monster
    {
        public override MonsterKind Kind => MonsterKind.Duplicate;
        public override float Height => 1f;
        /// <summary>Who it looks like.</summary>
        public readonly int like;
        /// <summary>It has stopped pretending.</summary>
        public bool Unmasked { get; private set; }
        /// <summary>There is nothing left of it, and its place can be given away.</summary>
        public bool Over { get; private set; }
        private int mark; private readonly float until, patience; private float stood, pause;
        private static readonly float[] Fast = { 4.4f, 5.0f, 5.7f };

        public Duplicate(int id, IMonsterWorld w, Vector3 at, int like, int mark) : base(id, w, at)
        {
            this.like = like; this.mark = target = mark; pose = like; until = w.Time + 90 + w.Rand.Next() * 60; patience = 8 + w.Rand.Next() * 11;
        }

        public override void Tick(float dt)
        {
            if (Over || Holding(dt, 1.1f)) return; float now = w.Time; if (state == MonsterState.Search) { Leave(); return; } // it has eaten, or somebody has knocked it off
            if (state == MonsterState.Retreat) { speed = 0; Over = T > 0.7f; return; }
            Prey t = Free(mark); if (Unmasked) { After(t, dt); return; }
            if (t == null) { t = Alone(); if (t == null) { if (now > until || NoOneSees()) Leave(); speed = 0; return; } mark = t.pid; }
            target = mark; float d = Dist(t); if (now > until && NoOneSees()) { Leave(); return; }
            Prey real = like != mark ? Free(like) : null; if (real != null && Dist(real) < 6 && w.Nav.Sees(Eye, real.head)) { Reveal(t); return; }
            if (state == MonsterState.Stalk)
            {
                // Close by, doing nothing in particular. Turning your back on it is a mistake.
                speed = Mathf.Max(0, speed - 9 * dt); Watch(t.head, dt, 3); Face(t.head, dt, 2.2f); stood += dt; if (d > 4.4f) { Set(MonsterState.Roam); return; }
                bool back = Vector3.Dot(new Vector3(t.fwd.x, 0, t.fwd.z).normalized, (new Vector3(pos.x, 0, pos.z) - new Vector3(t.head.x, 0, t.head.z)).normalized) < -0.25f; if (stood > patience || stood > 3.5f && back && d < 3.2f) Reveal(t); return;
            }
            if (state != MonsterState.Roam) Set(MonsterState.Roam); if (pause > 0) { pause -= dt; speed = Mathf.Max(0, speed - 9 * dt); Watch(t.head, dt, 2); return; }
            Watch(d < 9 ? t.head : pos + Angle.Forward(yaw + Mathf.Sin(now * 0.9f) * 0.7f) * 4 + Vector3.up * 0.7f, dt, 2.5f); if (Go(dt, t.head, d > 9 ? 3.2f : 1.9f, 4.5f, null, 2.5f)) Set(MonsterState.Stalk); else if (w.Rand.Next() < dt * 0.16f) pause = 0.7f + w.Rand.Next() * 1.8f;
        }

        private void After(Prey t, float dt)
        {
            if (t == null) { t = Alone(); if (t == null) { Leave(); return; } mark = t.pid; } target = mark; Watch(t.head, dt, 12);
            if (state == MonsterState.Loom) { speed = 0; Face(t.head, dt, 6); if (T > 1.35f) { Set(MonsterState.Chase); w.Cue(Fx.Charge, pos, t.pid, Kind); } return; }
            if (state != MonsterState.Chase) Set(MonsterState.Chase); if (CanReach(t, 1f, 2f)) { Seize(t); return; } if (T > 13) { Leave(); return; } Go(dt, t.head, Fast[w.Difficulty], 9, null, 0.4f);
        }

        private void Reveal(Prey t) { Unmasked = true; mark = target = t.pid; Set(MonsterState.Loom); w.Cue(Fx.Unmask, pos + Vector3.up * 0.7f, t.pid, Kind); }
        private void Leave() { target = victim = 0; Set(MonsterState.Retreat); w.Cue(Fx.Vanish, pos + Vector3.up * 0.5f, 0, Kind); }
        /// <summary>Somebody wanted to know for sure.</summary>
        public void Slapped(int pid) { if (Over || Busy || state == MonsterState.Retreat) return; Prey p = Free(pid); if (Unmasked || p == null) Leave(); else Reveal(p); }

        private bool NoOneSees() { foreach (Prey p in w.Prey) if (p.free && SeenBy(p, 0.2f)) return false; return true; }
        /// <summary>Whoever is furthest from everybody else, and is not the one it copies if there is any choice.</summary>
        private Prey Alone() { Prey best = null; float most = -1; foreach (Prey p in w.Prey) { if (!p.free) continue; float l = Loneliness(p, 60) + 1 - (p.pid == like ? 80 : 0) + 80 - Mathf.Min(40, Dist(p) * 0.5f); if (l > most) { most = l; best = p; } } return best; }
    }

    public sealed partial class Game
    {
        /// <summary>How many expeditions have a Duplicate in them, and how often an outage brings one.</summary>
        public const float DuplicateOdds = 0.34f, DarkOdds = 0.3f; private float copyAt = -1; private bool copied;

        private void TickCopy()
        {
            foreach (Monster m in monsters) if (m is Duplicate d && d.Over && !m.gone) { m.gone = true; LetVictimGo(m); host.MonsterGone(m); }
            if (copyAt < 0 || Time < copyAt) return; if (liftAt > 0 || doorOpen) { copyAt = -1; return; } copyAt = monsters.Count > 0 && Copy(null) ? -1 : Time + 12;
        }
        /// <summary>Bring one in, for whoever is most alone. near: where to look first, for the sandbox.</summary>
        private bool Copy(Marker? where)
        {
            Prey mark = null; float most = -1; foreach (Prey p in prey) { if (!p.free || players.TryGetValue(p.pid, out GamePlayer a) && (a.beast || a.stray)) continue; float l = 90; foreach (Prey q in prey) if (q != p && q.free) l = Mathf.Min(l, Angle.Flat(p.head, q.head)); if (where.HasValue) l = 90 - Mathf.Min(89, Angle.Flat(p.head, where.Value.pos)); if (l > most) { most = l; mark = p; } } if (mark == null) return false;
            // A friend who is right there would spoil it. With nobody else around, it is a copy of you.
            GamePlayer like = null; float far = where.HasValue ? 0 : 14; int others = 0; foreach (GamePlayer q in players.Values) { if (q.pid == mark.pid || q.beast || q.status == PlayerState.Escaped || q.status == PlayerState.Lost) continue; others++; float d = q.status == PlayerState.Dead ? 60 : Angle.Flat(q.prey.head, mark.head); if (q.stray) d *= 0.5f; if (d >= far) { far = d; like = q; } } if (like == null) { if (others > 0) return false; like = players[mark.pid]; }
            Vector3 at; if (where.HasValue) at = where.Value.pos; else { bool Hid(Vector3 s) { foreach (Prey q in prey) if (q.free && (Angle.Flat(s, q.head) < 8 || Nav.Sees(q.head, s + Vector3.up * 0.8f))) return false; return true; } if (!(Nav.Spot(Rand, mark.head, 9, 22, Hid, 200) is Vector3 s) || Nav.PathLength(s, mark.head) > 50) return false; at = s; }
            int id = Sandbox ? Slot() : monsters.Count; var m = new Duplicate(id, this, at, like.pid, mark.pid) { yaw = Angle.Towards(at, mark.head) }; Fill(m); copied = true; host.MonsterAppeared(m); return true;
        }
        /// <summary>For tests and for the host's own tools: one comes now, if there is anybody to fool.</summary>
        public bool CopyNow() => Copy(null);
    }
}
