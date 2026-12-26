using System;
using System.Collections.Generic;
using UnityEngine;

namespace BeyondApe.Core
{
    public sealed partial class GamePlayer
    {
        /// <summary>One of the monsters in a hunt.</summary>
        public bool beast;
        /// <summary>A beast that looks like somebody else right now, and whose looks it has borrowed.</summary>
        public bool masked; public int face;
        /// <summary>Was a monster from the start, rather than somebody who was turned.</summary>
        public bool first;
        /// <summary>The monster this player is, for everything the rules do with monsters, and which of the three it is.</summary>
        public Beast body; public BeastKind kind;
        /// <summary>Somebody was knocked over until then.</summary>
        public float shakenUntil;
        internal float maskReady, unmaskedAt, litFor, eyesUntil;
    }

    /// <summary>
    /// A player who has become the monster. It moves itself; the rules only need to know where it is, and whom it holds.
    /// </summary>
    public sealed class Beast : Monster
    {
        public BeastInfo Info => Catalog.Of(me.kind);
        /// <summary>How much bigger than an ape.</summary>
        public float Size => Info.size;
        public override MonsterKind Kind => MonsterKind.Beast;
        public override float Height => 0.895f * Size;
        public readonly GamePlayer me;
        protected override float Feeds => 1.5f;
        /// <summary>How long a machine leaves it seeing stars. No player can.</summary>
        public const float Reels = 2.6f;

        public Beast(int id, IMonsterWorld w, GamePlayer me) : base(id, w, me.prey.head) { this.me = me; state = MonsterState.Idle; }

        public bool Able => !Busy && me.status == PlayerState.Alive;
        public bool Stunned => state == MonsterState.Stunned;
        public void Take(Prey p) => Seize(p);
        /// <summary>Its hands are empty again.</summary>
        public void Loose() { victim = 0; if (state != MonsterState.Stunned) Set(MonsterState.Roam); }
        public override void Stun() { victim = 0; Set(MonsterState.Stunned); w.Cue(Fx.Stun, pos + Vector3.up, me.pid, Kind); }

        public override void Tick(float dt)
        {
            Prey p = me.prey; Vector3 h = p.head; pos = new Vector3(h.x, h.y - Height * 0.92f, h.z); float y = w.Nav.Height(h.x, h.z); if (!float.IsNaN(y) && Mathf.Abs(y - pos.y) < 0.8f) pos.y = y;
            if (state == MonsterState.Grab || state == MonsterState.Maul)
            {
                // A player who is the monster walks about with whoever it has. Its hands are empty the moment nobody is in them.
                yaw = Mathf.Atan2(p.fwd.x, p.fwd.z); speed = p.vel.magnitude; look = h + p.fwd * 2; bool has = false; foreach (Prey q in w.Prey) has |= q.pid == victim && victim != 0; if (!has) Loose(); return;
            }
            if (Holding(dt, Reels)) return; yaw = Mathf.Atan2(p.fwd.x, p.fwd.z); look = h + p.fwd * 3; speed = p.vel.magnitude; target = 0; float near = me.masked ? 0 : 14; foreach (Prey q in w.Prey) if (q.free && (q.head - h).magnitude < near && w.Nav.Sees(h, q.head)) { near = (q.head - h).magnitude; target = q.pid; }
            MonsterState s = me.masked ? MonsterState.Hidden : target != 0 ? MonsterState.Chase : MonsterState.Roam; if (state != s) Set(s);
        }
    }

    /// <summary>Hunts: rounds in which some of the players are the monsters. Each mode changes who hunts, what death means, and how it can be won.</summary>
    public sealed partial class Game
    {
        public readonly GameMode mode;
        public bool Hunt => mode != GameMode.Expedition && !Contest;
        /// <summary>Seconds everyone else has to run while a beast is still changing.</summary>
        public const float Head = 9;
        /// <summary>How long a disguise can stay off, and how long it takes to be able to put it on again.</summary>
        public const float Unmasked = 22;
        /// <summary>The most amber a hunt ever asks for, however many are playing.</summary>
        public const int MostAmber = 14;
        /// <summary>Amber that has to be found before the lift comes.</summary>
        public int Needs { get; private set; }
        private int found; private bool loose, called;
        /// <summary>Deaths until somebody stays dead in this kind of round.</summary>
        public int LivesHere => mode == GameMode.Expedition ? Lives : mode == GameMode.TwoPlayers ? 2 : Sandbox ? int.MaxValue : 1;
        public int Beasts { get { int n = 0; foreach (GamePlayer p in players.Values) if (p.beast) n++; return n; } }
        /// <summary>People the beasts have not finished with.</summary>
        public int Left => Active();
        public bool Loose => loose;
        public bool LiftOpen => doorOpen;
        public bool LiftCalled => called;

        private void StartHunt(IEnumerable<int> beasts)
        {
            if (map == MapId.Pipes) foreach (Marker m in All("steam")) Put(EntityKind.Steam, m, 1);
            foreach (int pid in beasts ?? Array.Empty<int>()) if (players.TryGetValue(pid, out GamePlayer p)) { Become(p, true); if (mode == GameMode.Shapeshifter) { p.masked = true; p.face = SomeFace(p); } }
            Needs = Mathf.Min(MostAmber, 6 + Active()); Goal();
        }
        /// <summary>Make somebody one of the monsters. The caller tells the others.</summary>
        private void Become(GamePlayer p, bool first, BeastKind? kind = null)
        {
            p.beast = true; p.first = first; p.kind = kind ?? host.KindOf(p.pid); p.status = PlayerState.Alive; p.prey.free = false; LetGo(p.pid); int at = Slot(); p.body = new Beast(at, this, p); Fill(p.body); Roll(); p.health = Whole; if (mode == GameMode.Shapeshifter) Wait(p, first ? Head : 1.5f);
        }
        private int SomeFace(GamePlayer me) { var l = new List<int>(); foreach (GamePlayer p in players.Values) if (!p.beast) l.Add(p.pid); return l.Count == 0 ? me.pid : l[Rand.Range(l.Count)]; }

        /// <summary>Someone who was caught gets up again on the other side.</summary>
        private void Rise(GamePlayer p)
        {
            p.backAt = 0; if (p.remains != null) { Changed(p.remains, 2); Gather(p.remains.id); } Vector3 at = p.remains != null ? p.remains.pos : p.prey.head; p.remains = null; Become(p, false); host.RoleChanged(p); host.Returned(p.pid, 0, at + Vector3.up * 1.2f, Mathf.Atan2(p.prey.fwd.x, p.prey.fwd.z)); host.Cue(Fx.Rise, at, 0, 0, p.pid); MakeNoise(at, 1, 0, NoiseKind.Machine); Goal(); Verdict();
        }

        private Objective HuntGoal()
        {
            Objective O(string t, string h, int done, int total, int s) => new Objective { title = t, hint = h, done = done, total = total, stage = s }; if (Sandbox) return O(Catalog.Ground.title, Catalog.Ground.blurb, 0, 0, 0); int left = Left; string who = left == 1 ? "One of you is left." : left + " of you are left.";
            if (mode == GameMode.Infection) return O("Stay an ape", who + " Whoever is caught joins the hunt.", 0, 0, 0);
            if (doorOpen) return O("Get in the lift", who + " It will not wait for long.", 0, 0, 2);
            if (called) return O("Hold on until the lift arrives", who, 0, 0, 1);
            return O("Find amber to call the lift", who + " Every piece you take makes a sound.", found, Needs, 0);
        }
        private void Gathered(Entity e)
        {
            if (mode == GameMode.Infection || called) return; found++; MakeNoise(e.pos, 0.9f, 0, NoiseKind.Machine); if (found >= Needs) { called = true; host.Cue(Fx.PowerUp, e.pos); CallLift(26 + Difficulty * 5); } else Goal();
        }

        private void TickHunt(float dt)
        {
            if (!loose && Time >= Head) { loose = true; foreach (GamePlayer p in players.Values) if (p.beast) { host.Cue(Fx.Loose, p.prey.head, 0, 0, p.masked ? 0 : p.pid); } }
            foreach (GamePlayer p in players.Values)
            {
                if (!p.beast || p.status != PlayerState.Alive) continue;
                if (mode == GameMode.Shapeshifter && !p.masked && p.body.Able && Time - p.unmaskedAt > Unmasked) { PutOn(p); }
                if (p.masked) Eyes(p, dt);
            }
        }
        /// <summary>A disguise does not cover the eyes: a lamp held on them for a moment lights them up for everyone, and one held there longer burns the disguise away.</summary>
        private void Eyes(GamePlayer p, float dt)
        {
            bool lit = false; GamePlayer by = null; Vector3 e = p.prey.head; foreach (GamePlayer q in players.Values) { if (q.beast || q.status != PlayerState.Alive || !q.prey.torch) continue; Vector3 d = e - q.prey.head; float r = d.magnitude; if (r < 8 && r > 0.2f && Vector3.Dot(d / r, q.prey.fwd) > 0.94f && Vector3.Dot(d / r, p.prey.fwd) < 0.2f && Nav.Sees(q.prey.head, e)) { lit = true; by = q; break; } }
            p.litFor = lit ? p.litFor + dt : Mathf.Max(0, p.litFor - dt * 0.7f); if (p.litFor > 1.3f && Time > p.eyesUntil) { p.litFor = 0; p.eyesUntil = Time + 5; p.burnt = 0; host.Cue(Fx.Eyes, e, 5, 0, p.pid); }
            if (Time < p.eyesUntil && loose) { p.burnt = lit ? p.burnt + dt : p.burnt; if (p.burnt > Burns) { p.burnt = p.eyesUntil = 0; if (by != null) by.rescues++; TakeOff(p); } }
        }
        /// <summary>How long a lamp has to stay on eyes that are already shining.</summary>
        public const float Burns = 1.6f;
        private void PutOn(GamePlayer p) { p.masked = true; p.face = SomeFace(p); p.litFor = p.burnt = 0; Wait(p, 18); host.RoleChanged(p); host.Cue(Fx.Mask, p.prey.head, 0, 0, p.pid); }
        private void TakeOff(GamePlayer p) { p.masked = false; p.unmaskedAt = Time; Wait(p, 6); host.RoleChanged(p); host.Cue(Fx.Reveal, p.prey.head, 0, 0, p.pid); }
        private void Wait(GamePlayer p, float s) { p.maskReady = Time + s; host.MaskReady(p.pid, s); }

        // ---- what beasts ask for ------------------------------------------------------------------------------------
        private bool Hunter(int pid, out GamePlayer p) => players.TryGetValue(pid, out p) && p.beast && loose && p.status == PlayerState.Alive && p.body.Able;
        public bool CanMask(int pid) => mode == GameMode.Shapeshifter && Hunter(pid, out GamePlayer p) && Time >= p.maskReady;
        /// <summary>Shapeshifter only: drop the disguise, or put it back on.</summary>
        public bool Mask(int pid) { if (!CanMask(pid)) return false; GamePlayer p = players[pid]; if (p.masked) TakeOff(p); else PutOn(p); return true; }
        /// <summary>Its other hand has closed on them too, or one of the two has opened. A hand that already has something does not change its mind.</summary>
        public bool Regrip(int pid, Grip left, Grip right)
        {
            if (!players.TryGetValue(pid, out GamePlayer p) || !p.beast) return false; foreach (GamePlayer q in players.Values)
            {
                if (q.heldBy != p.body || q.tornAt > 0 || q.status != PlayerState.Held && q.status != PlayerState.Dying) continue; if (Bladed(p) && right != Grip.None) { if (!Takedowns.Steel(q.gripR)) return false; right = q.gripR; } bool more = false; if (q.gripL == Grip.None && left != Grip.None && left <= Grip.HipR) { q.gripL = left; more = true; } if (q.gripR == Grip.None && right != Grip.None && right <= Grip.HipR) { q.gripR = right; more = true; } if (!more && q.status == PlayerState.Held && q.gripL != Grip.None && q.gripR != Grip.None && left == Grip.None != (right == Grip.None)) { if (left == Grip.None) q.gripL = Grip.None; else q.gripR = Grip.None; more = true; } if (!more) return false;
                q.end = Takedowns.From(q.gripL, q.gripR); host.Held(q.pid, p.body.id, q.gripL, q.gripR); return true;
            }
            return false;
        }
        /// <summary>A beast's hand closed on somebody, or both did. Without a word about where, it is up to chance.</summary>
        public bool Seize(int pid, int who, Grip left = Grip.None, Grip right = Grip.None)
        {
            if (!Hunter(pid, out GamePlayer p) || p.masked || !Hittable(p, who, out GamePlayer q) || q.status != PlayerState.Alive || Time < q.safeUntil || mode == GameMode.Shapeshifter && Time - p.unmaskedAt < 1.1f) return false;
            Vector3 a = p.prey.head, b = q.prey.head; float reach = 0.75f * p.body.Size + 1.45f; if ((a - b).sqrMagnitude > reach * reach || !Nav.Sees(a, b)) return false; if (left > Grip.HipR) left = Grip.None; if (right > Grip.HipR) right = Grip.None;
            if (Bladed(p)) { if (right != Grip.None && left == Grip.None) return false; right = Grip.None; } // that arm is a blade
            if (!p.stray && (left != Grip.None || right != Grip.None)) { Vector3 c = b + Vector3.down * 0.3f; float arm = 1.05f + 0.3f * p.body.Size; if ((left == Grip.None || !Near(p.hands[0], c, arm)) && (right == Grip.None || !Near(p.hands[1], c, arm))) return false; } // one of those hands has to be there
            q.gripL = left; q.gripR = right; q.struggle = 0; for (int i = 0; i < 2; i++) q.wriggled[i] = q.hands[i] - b; p.body.Take(q.prey); return true;
        }
        /// <summary>It opened its hands without throwing: they drop to the floor in front of it.</summary>
        public bool Release(int pid) => players.TryGetValue(pid, out GamePlayer p) && p.beast && Fling(pid, Vector3.ClampMagnitude(p.prey.vel, 2));

        private ResultRow HuntScore(GamePlayer p, bool win, bool escaped)
        {
            float k = 1 + Difficulty * 0.35f; bool good = p.beast ? !win : escaped; int coins = p.beast ? p.kills * 22 + (good ? 60 : 10) : p.shards * 6 + p.rescues * 15 + (escaped ? 80 : 0);
            return new ResultRow { pid = p.pid, name = p.name, beast = p.beast, escaped = escaped, shards = p.shards, rescues = p.rescues, kills = p.kills, coins = Mathf.RoundToInt(coins * k), xp = Mathf.RoundToInt((40 + p.kills * 30 + p.shards * 10 + p.rescues * 30 + (good ? 120 : 0) + Mathf.Min(Time / 5, 60) + Mathf.Min(p.style, 200)) * k) };
        }
    }
}
