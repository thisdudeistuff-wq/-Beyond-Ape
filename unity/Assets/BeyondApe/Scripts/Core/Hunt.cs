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
        /// <summary>The monster this player is, for everything the rules do with monsters.</summary>
        public Beast body;
        internal readonly float[] ready = new float[4]; internal float unmaskedAt, litFor, eyesUntil; internal bool shown;
    }

    /// <summary>
    /// A player who has become the monster. It moves itself; the rules only need to know where it is, whom it holds,
    /// and whether it has just been hit.
    /// </summary>
    public sealed class Beast : Monster
    {
        /// <summary>How much bigger than an ape.</summary>
        public const float Size = 1.62f;
        public override MonsterKind Kind => MonsterKind.Beast;
        public override float Height => 1.45f;
        public readonly GamePlayer me; internal bool gone;
        protected override float Feeds => 1.5f;

        public Beast(int id, IMonsterWorld w, GamePlayer me) : base(id, w, me.prey.head) { this.me = me; state = MonsterState.Idle; }

        public bool Able => !Busy && me.status == PlayerState.Alive;
        public bool Stunned => state == MonsterState.Stunned;
        public void Take(Prey p) => Seize(p);
        public override void Stun() { victim = 0; Set(MonsterState.Stunned); w.Cue(Fx.Stun, pos + Vector3.up, me.pid); }

        public override void Tick(float dt)
        {
            Prey p = me.prey; Vector3 h = p.head; pos = new Vector3(h.x, h.y - Height * 0.92f, h.z); float y = w.Nav.Height(h.x, h.z); if (!float.IsNaN(y) && Mathf.Abs(y - pos.y) < 0.8f) pos.y = y;
            if (Holding(dt, 3.6f)) return; yaw = Mathf.Atan2(p.fwd.x, p.fwd.z); look = h + p.fwd * 3; speed = p.vel.magnitude; target = 0; float near = me.masked ? 0 : 14; foreach (Prey q in w.Prey) if (q.free && (q.head - h).magnitude < near && w.Nav.Sees(h, q.head)) { near = (q.head - h).magnitude; target = q.pid; }
            MonsterState s = me.masked ? MonsterState.Hidden : target != 0 ? MonsterState.Chase : MonsterState.Roam; if (state != s) Set(s);
        }
    }

    /// <summary>Hunts: rounds in which some of the players are the monsters. Each mode changes who hunts, what death means, and how it can be won.</summary>
    public sealed partial class Game
    {
        public readonly GameMode mode;
        public bool Hunt => mode != GameMode.Expedition;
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
        public int LivesHere => mode == GameMode.Expedition ? Lives : mode == GameMode.TwoPlayers ? 2 : 1;
        private float Holds => Hunt ? 1.7f : HoldFor;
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
        private void Become(GamePlayer p, bool first)
        {
            p.beast = true; p.first = first; p.status = PlayerState.Alive; p.prey.free = false; LetGo(p.pid); p.body = new Beast(monsters.Count, this, p); monsters.Add(p.body); Roll();
            for (int i = 0; i < 4; i++) if (first) p.ready[i] = Time + Head; else Wait(p, (Power)i, 1.5f);
        }
        private int SomeFace(GamePlayer me) { var l = new List<int>(); foreach (GamePlayer p in players.Values) if (!p.beast) l.Add(p.pid); return l.Count == 0 ? me.pid : l[Rand.Range(l.Count)]; }

        /// <summary>Someone who was caught gets up again on the other side.</summary>
        private void Rise(GamePlayer p)
        {
            p.backAt = 0; if (p.remains != null) Changed(p.remains, 2); Vector3 at = p.remains != null ? p.remains.pos : p.prey.head; p.remains = null; Become(p, false); host.RoleChanged(p); host.Returned(p.pid, 0, at + Vector3.up * 1.2f, Mathf.Atan2(p.prey.fwd.x, p.prey.fwd.z)); host.Cue(Fx.Rise, at, 0, 0, p.pid); MakeNoise(at, 1, 0, NoiseKind.Machine); Goal(); Verdict();
        }

        private Objective HuntGoal()
        {
            Objective O(string t, string h, int done, int total, int s) => new Objective { title = t, hint = h, done = done, total = total, stage = s }; int left = Left; string who = left == 1 ? "One of you is left." : left + " of you are left.";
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
            foreach (Item i in items) if (i.kind == ItemKind.Bottle && i.state == ItemState.Air && Time < i.lands) Struck(i);
        }
        /// <summary>A bottle that hits a beast on its way stuns it, and frees whoever it was holding.</summary>
        private void Struck(Item i)
        {
            float t = Time - (i.lands - i.flight); if (t < 0.05f || i.vel.sqrMagnitude < 9) return; Vector3 at = i.from + i.vel * t + Vector3.down * (4.905f * t * t);
            foreach (Monster m in monsters) if (m is Beast b && !b.gone && !b.me.masked && b.me.status == PlayerState.Alive && !b.Stunned && b.state != MonsterState.Maul && ((at - b.me.prey.head).sqrMagnitude < 0.64f || (at - (b.me.prey.head + Vector3.down * 0.7f)).sqrMagnitude < 0.64f)) { Shatter(i, at); if (b.state == MonsterState.Grab) Interrupt(b, 0); else b.Stun(); return; }
        }
        /// <summary>A disguise does not cover the eyes: a lamp held on them for a moment lights them up for everyone.</summary>
        private void Eyes(GamePlayer p, float dt)
        {
            bool lit = false; Vector3 e = p.prey.head; foreach (GamePlayer q in players.Values) { if (q.beast || q.status != PlayerState.Alive || !q.prey.torch) continue; Vector3 d = e - q.prey.head; float r = d.magnitude; if (r < 8 && r > 0.2f && Vector3.Dot(d / r, q.prey.fwd) > 0.94f && Vector3.Dot(d / r, p.prey.fwd) < 0.2f && Nav.Sees(q.prey.head, e)) { lit = true; break; } }
            p.litFor = lit ? p.litFor + dt : Mathf.Max(0, p.litFor - dt * 0.7f); if (p.litFor > 1.3f && Time > p.eyesUntil) { p.litFor = 0; p.eyesUntil = Time + 5; host.Cue(Fx.Eyes, e, 5, 0, p.pid); }
        }
        private void PutOn(GamePlayer p) { p.masked = true; p.face = SomeFace(p); p.litFor = 0; Wait(p, Power.Mask, 18); host.RoleChanged(p); host.Cue(Fx.Mask, p.prey.head, 0, 0, p.pid); }
        private void TakeOff(GamePlayer p) { p.masked = false; p.unmaskedAt = Time; Wait(p, Power.Mask, 6); host.RoleChanged(p); host.Cue(Fx.Reveal, p.prey.head, 0, 0, p.pid); }
        private void Wait(GamePlayer p, Power k, float s) { p.ready[(int)k] = Time + s; host.PowerUsed(p.pid, k, s); }

        // ---- what beasts ask for ------------------------------------------------------------------------------------
        private bool Hunter(int pid, out GamePlayer p) => players.TryGetValue(pid, out p) && p.beast && loose && p.status == PlayerState.Alive && p.body.Able;
        public bool Can(int pid, Power k) => Hunter(pid, out GamePlayer p) && Time >= p.ready[(int)k] && (k == Power.Mask ? mode == GameMode.Shapeshifter : !p.masked) && (k != Power.Dread || p.first);
        public bool Use(int pid, Power k)
        {
            if (!Can(pid, k)) return false; GamePlayer p = players[pid]; Vector3 h = p.prey.head; float slow = mode == GameMode.TwoPlayers || !p.first ? 1.35f : 1;
            switch (k)
            {
                case Power.Leap: Wait(p, k, 5 * slow); host.Cue(Fx.Leap, h, 0, 0, pid); break;
                case Power.Howl: Wait(p, k, 20 * slow); host.Cue(Fx.Howl, h, mode == GameMode.TwoPlayers ? 6 : 5, 0, pid); break;
                case Power.Dread:
                    Wait(p, k, 34 * slow); host.Cue(Fx.Dread, h, 6, 0, pid); int z = Nav.ZoneAt(h);
                    if (z > 0 && z < power.Length && !darkZones.Contains(z) && Lit(z) > 0.5f) { SetPower(z, 0.02f); host.Cue(Fx.Blackout, h, 0, z); After(7, () => { SetPower(z, 1); host.Cue(Fx.Relight, Vector3.zero, 0, z); }); }
                    break;
                case Power.Mask: if (p.masked) TakeOff(p); else PutOn(p); break;
            }
            return true;
        }
        /// <summary>Its other hand has closed on them too. A hand that already has something does not change its mind.</summary>
        public bool Regrip(int pid, Grip left, Grip right)
        {
            if (!players.TryGetValue(pid, out GamePlayer p) || !p.beast) return false; foreach (GamePlayer q in players.Values)
            {
                if (q.heldBy != p.body || q.tornAt > 0 || q.status != PlayerState.Held && q.status != PlayerState.Dying) continue; bool more = false; if (q.gripL == Grip.None && left != Grip.None && left <= Grip.Waist) { q.gripL = left; more = true; } if (q.gripR == Grip.None && right != Grip.None && right <= Grip.Waist) { q.gripR = right; more = true; } if (!more) return false;
                q.end = Takedowns.From(q.gripL, q.gripR); host.Held(q.pid, p.body.id, q.gripL, q.gripR); return true;
            }
            return false;
        }
        /// <summary>A beast's hand closed on somebody, or both did. Without a word about where, it is up to chance.</summary>
        public bool Seize(int pid, int who, Grip left = Grip.None, Grip right = Grip.None)
        {
            if (!Hunter(pid, out GamePlayer p) || p.masked || !players.TryGetValue(who, out GamePlayer q) || q.beast || q.status != PlayerState.Alive || mode == GameMode.Shapeshifter && Time - p.unmaskedAt < 1.1f) return false;
            Vector3 a = p.prey.head, b = q.prey.head; if ((a - b).sqrMagnitude > 2.7f * 2.7f || !Nav.Sees(a, b)) return false; q.gripL = left <= Grip.Waist ? left : Grip.None; q.gripR = right <= Grip.Waist ? right : Grip.None; p.body.Take(q.prey); return true;
        }
        /// <summary>One player slapped another. Friends may; a beast's victim is let go; a disguise whose eyes are showing comes off.</summary>
        public void Slapped(int pid, int who, float speed)
        {
            if (!Acting(pid, out GamePlayer p) || p.beast || speed < 1.6f || !players.TryGetValue(who, out GamePlayer q) || !q.beast || q.status != PlayerState.Alive || (p.prey.head - q.prey.head).sqrMagnitude > 9) return; host.Cue(Fx.Smack, q.prey.head + Vector3.down * 0.3f);
            if (q.masked) { if (Time < q.eyesUntil) { TakeOff(q); q.body.Stun(); p.rescues++; } } else if (q.body.state == MonsterState.Grab) Interrupt(q.body, pid);
        }

        private ResultRow HuntScore(GamePlayer p, bool win, bool escaped)
        {
            float k = 1 + Difficulty * 0.35f; bool good = p.beast ? !win : escaped; int coins = p.beast ? p.kills * 22 + (good ? 60 : 10) : p.shards * 6 + p.rescues * 15 + (escaped ? 80 : 0);
            return new ResultRow { pid = p.pid, name = p.name, beast = p.beast, escaped = escaped, shards = p.shards, rescues = p.rescues, kills = p.kills, coins = Mathf.RoundToInt(coins * k), xp = Mathf.RoundToInt((40 + p.kills * 30 + p.shards * 10 + p.rescues * 30 + (good ? 120 : 0) + Mathf.Min(Time / 5, 60)) * k) };
        }
    }
}
