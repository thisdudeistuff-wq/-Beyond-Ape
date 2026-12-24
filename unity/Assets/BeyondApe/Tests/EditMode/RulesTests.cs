using System;
using System.Collections.Generic;
using System.Linq;
using BeyondApe.Core;
using NUnit.Framework;
using UnityEngine;

namespace BeyondApe.Tests
{
    /// <summary>What a map looks like to a test: its walk grid and collision, its markers and its rooms.</summary>
    public struct TestLevel { public LevelNav nav; public IWorldQuery world; public Marker[] markers; public Zone[] zones; }

    /// <summary>Plays whole expeditions against the rules with scripted players.</summary>
    public sealed class RulesTests
    {
        // ================================================================================================ voting
        [Test] public void MostVotesWin()
        {
            var t = new int[3]; Assert.AreEqual(5, Ballot.Count(new byte[] { 2, 2, 0, 1, 2, 3, 0 }, t)); CollectionAssert.AreEqual(new[] { 1, 3, 1 }, t);
            for (int seed = 0; seed < 50; seed++) { Verdict v = Ballot.Decide(t, new Rng(seed)); Assert.AreEqual(1, v.choice); Assert.AreEqual(3, v.votes); Assert.AreEqual(5, v.cast); Assert.IsFalse(v.tie); }
        }
        [Test] public void LuckSettlesATieBetweenTheLeadersOnly()
        {
            var t = new[] { 4, 1, 4 }; var won = new int[3]; for (int seed = 0; seed < 400; seed++) { Verdict v = Ballot.Decide(t, new Rng(seed * 7919)); Assert.IsTrue(v.tie); won[v.choice]++; } Assert.AreEqual(0, won[1]); Assert.Greater(won[0], 120); Assert.Greater(won[2], 120);
        }
        [Test] public void NoVotesMeansNoDestination() { var t = new int[3]; Assert.AreEqual(0, Ballot.Count(new byte[] { 0, 0, 9 }, t)); Verdict v = Ballot.Decide(t, new Rng(1)); Assert.AreEqual(-1, v.choice); Assert.AreEqual(0, v.cast); }
        [Test] public void MoreThanHalfHasToBeReady()
        {
            Assert.IsTrue(Ballot.Enough(1, 1)); Assert.IsFalse(Ballot.Enough(1, 2)); Assert.IsTrue(Ballot.Enough(2, 3)); Assert.IsFalse(Ballot.Enough(6, 12)); Assert.IsTrue(Ballot.Enough(7, 12)); Assert.IsFalse(Ballot.Enough(0, 0)); Assert.IsFalse(Ballot.Enough(0, 1));
        }
        [Test] public void TheResultIsExplained() { Assert.AreEqual("3 of 5 votes.", Ballot.Why(3, 5, false)); Assert.AreEqual("", Ballot.Why(1, 1, false)); Assert.AreEqual("A tie, 1 vote each. Luck settled it.", Ballot.Why(1, 2, true)); Assert.AreEqual("Nobody picked a map, so luck did.", Ballot.Why(0, 0, false)); }

        private sealed class Host : IGameHost
        {
            public BeastKind kind; public BeastKind KindOf(int pid) => kind; public readonly List<(Fx k, int n, int about, int onlyTo)> told = new List<(Fx, int, int, int)>(); public readonly List<(int pid, Power k, float wait)> used = new List<(int, Power, float)>();
            public readonly List<(Fx k, Vector3 pos, int n)> cues = new List<(Fx, Vector3, int)>();
            public readonly List<int> saved = new List<int>(), killing = new List<int>(), died = new List<int>(), back = new List<int>(), backBy = new List<int>(), roles = new List<int>(); public readonly List<float> waits = new List<float>(); public readonly List<Vector3> fell = new List<Vector3>(); public Action<int, Vector3, float> moved;
            public bool finished, win; public List<ResultRow> rows; public Dictionary<int, List<string>> tapes; public Objective goal;
            public void EntityChanged(Entity e) { }
            public void ItemChanged(Item i) { }
            public void ObjectiveChanged(Objective o) => goal = o;
            public void PowerChanged(int zone, float power) { }
            public void Cue(Fx k, Vector3 pos, int n, int zone, int about, int onlyTo) { cues.Add((k, pos, n)); told.Add((k, n, about, onlyTo)); }
            public void EntityAdded(Entity e) { }
            public void Saved(int pid, int by) => saved.Add(pid);
            public readonly List<(int pid, Grip l, Grip r)> held = new List<(int, Grip, Grip)>(); public readonly List<(int pid, Vector3 at, float yaw)> torn = new List<(int, Vector3, float)>();
            public void Held(int pid, int monster, Grip l, Grip g) => held.Add((pid, l, g));
            public void Torn(int pid, Vector3 at, float yaw, Takedown how) => torn.Add((pid, at, yaw));
            public readonly List<(int pid, int by, Vector3 from, Vector3 vel)> flung = new List<(int, int, Vector3, Vector3)>(); public readonly List<(int pid, float speed)> landed = new List<(int, float)>();
            public void Flung(int pid, int by, Vector3 from, Vector3 vel) => flung.Add((pid, by, from, vel));
            public void Landed(int pid, float speed) => landed.Add((pid, speed));
            public void Killing(int pid, int monster) => killing.Add(pid);
            public void Died(int pid, int monster, Vector3 at, float wait) { died.Add(pid); fell.Add(at); waits.Add(wait); }
            public void Returned(int pid, int by, Vector3 head, float yaw) { back.Add(pid); backBy.Add(by); moved?.Invoke(pid, head, yaw); }
            public void RoleChanged(GamePlayer p) => roles.Add(p.pid);
            public void PowerUsed(int pid, Power k, float wait) => used.Add((pid, k, wait));
            public void Escaped(int pid) { }
            public void MonsterAppeared(Monster m) { }
            /// <summary>The sandbox asks for people. There are twelve seats, like in a real lobby.</summary>
            public readonly List<int> seats = new List<int>(), sent = new List<int>(); public readonly List<Monster> gone = new List<Monster>(); public SandFlag flags; public int ghosts; public Action<int, Vector3, float> came;
            public void MonsterGone(Monster m) => gone.Add(m);
            public int Newcomer(Vector3 at, float yaw, BeastKind? k) { for (int i = 1; i <= Catalog.MaxPlayers; i++) if (!seats.Contains(i)) { seats.Add(i); came?.Invoke(i, at, yaw); return i; } return 0; }
            public void Sent(int pid) { seats.Remove(pid); sent.Add(pid); }
            public void SandChanged(SandFlag f, int g) { flags = f; ghosts = g; Weight.Pull = (f & SandFlag.Light) != 0 ? Weight.Little : Weight.Normal; }
            public void Finished(bool w, List<ResultRow> r, Dictionary<int, List<string>> t) { finished = true; win = w; rows = r; tapes = t; }
        }

        private sealed class Run
        {
            public readonly Host host = new Host(); public readonly Game g; public readonly TestLevel level; public bool calm;
            private readonly Dictionary<int, Vector3> at = new Dictionary<int, Vector3>();
            public Run(MapId map, int players, int difficulty = 0, int seed = 5, bool calm = true)
            {
                this.calm = calm; level = TestLevels.Open(map); var roster = new List<(int, string)>(); for (int i = 1; i <= players; i++) roster.Add((i, "Bot" + i));
                g = new Game(map, difficulty, level.nav, level.markers, level.zones, host, seed, roster);
                int k = 0; foreach (Marker m in level.markers) if (m.kind == "spawn" && k < players) at[++k] = m.pos + Vector3.up * 0.6f;
                Poses();
            }
            public void Warp(int pid, Vector3 p) { at[pid] = p; Poses(); }
            public Vector3 At(int pid) => at[pid];
            private void Poses() { foreach (var a in at) g.Pose(a.Key, a.Value, Vector3.forward, Vector3.zero, a.Value + Vector3.left * 0.1f, a.Value + Vector3.right * 0.1f, 0, false); }
            public void Wait(float s, Func<bool> until = null) { for (float t = 0; t < s && !(until?.Invoke() ?? false); t += 1f / 24) { if (calm) g.monsters.Clear(); Poses(); g.Tick(1f / 24); } }
            public Entity E(EntityKind k, int i = 0) { foreach (Entity e in g.entities) if (e.kind == k && e.index == i) return e; throw new AssertionException($"no {k} {i}"); }
            public void Go(int pid, Entity e) => Warp(pid, e.pos + Vector3.up * 0.15f);
            /// <summary>Bring every missing part to where it belongs, by hand.</summary>
            public void Carry(ItemKind kind, EntityKind to)
            {
                int s = 0;
                foreach (Item i in g.items)
                {
                    if (i.kind != kind) continue;
                    Warp(1, i.pos + Vector3.up * 0.15f); Assert.IsTrue(g.Take(1, i.id, 1), $"could not take {kind} {i.id}"); Assert.AreEqual(ItemState.Held, i.state);
                    Entity e = E(to, to == EntityKind.Breaker ? 0 : s++); Go(1, e); g.Drop(1, i.id, e.pos, Vector3.zero); Assert.AreEqual(ItemState.Used, i.state, $"{kind} did not fit"); Wait(0.5f);
                }
            }
            public List<int> Tones() { var o = new List<int>(); foreach (var c in host.cues) if (c.k == Fx.Tone) o.Add(c.n); return o; }
        }

        [Test]
        public void EveryMapCanBeFinished([Values(MapId.Yellow, MapId.Pipes, MapId.Baths)] MapId map, [Values(0, 2)] int difficulty, [Values(5, 77)] int seed)
        {
            var r = new Run(map, 3, difficulty, seed); Game g = r.g;
            r.Go(1, r.E(EntityKind.Shard)); g.Use(1, r.E(EntityKind.Shard).id); Assert.AreEqual(1, r.E(EntityKind.Shard).state);
            r.Go(2, r.E(EntityKind.Tape)); g.Use(2, r.E(EntityKind.Tape).id); Assert.AreEqual(2, r.E(EntityKind.Tape).state);
            if (map == MapId.Yellow) Yellow(r); else if (map == MapId.Pipes) Pipes(r); else Baths(r);
            Assert.IsFalse(r.host.finished); r.Wait(66, () => r.E(EntityKind.Exit).state == 1); Entity x = r.E(EntityKind.Exit); Assert.AreEqual(1, x.state, "the lift never came");
            for (int p = 1; p <= 3; p++) r.Warp(p, x.pos + new Vector3((p - 1) * 0.3f, 0.6f, 0));
            r.Wait(4); Assert.IsTrue(r.host.finished && r.host.win); Assert.IsTrue(r.host.rows.TrueForAll(q => q.escaped && q.coins > 60 && q.xp > 150)); Assert.AreEqual(1, r.host.tapes[3].Count, "tapes are shared by the group");
        }

        private static void Yellow(Run r)
        {
            Game g = r.g; r.Carry(ItemKind.Fuse, EntityKind.Breaker); Entity breaker = r.E(EntityKind.Breaker); Assert.AreEqual(3, breaker.value); g.Use(1, breaker.id); Assert.AreEqual(1, breaker.state);
            for (int i = 0; i < 4; i++)
            {
                Entity d = r.E(EntityKind.Digit, i); Vector3 f = Angle.Forward(d.yaw);
                foreach (Vector3 dir in new[] { f, -f }) if (d.state == 0) { r.Warp(1, d.pos + dir); r.Wait(0.1f); }
                Assert.AreEqual(1, d.state, $"number {i} cannot be read");
            }
            Entity pad = r.E(EntityKind.Keypad); r.Go(1, pad); for (int i = 0; i < 4; i++) g.Use(1, pad.id, 0); Assert.AreEqual(1, pad.state); r.Wait(1.5f); Assert.AreEqual(0, pad.state, "a wrong code resets");
            for (int i = 0; i < 4; i++) g.Use(1, pad.id, r.E(EntityKind.Digit, i).value); Assert.AreEqual(2, pad.state);
        }

        private static void Pipes(Run r)
        {
            Game g = r.g; int o = r.E(EntityKind.Board).value; int[] order = { o / 1000, o / 100 % 10, o / 10 % 10, o % 10 }; var valves = new List<Entity>(); for (int i = 0; i < 4; i++) valves.Add(r.E(EntityKind.Valve, i));
            void Spin(int colour) { Entity v = valves.Find(q => q.value == colour); r.Go(1, v); for (int i = 0; i < 10; i++) { g.Use(1, v.id, 0.12f); r.Wait(0.1f); } }
            Spin(order[0]); Spin(order[2]); Assert.IsTrue(valves.TrueForAll(v => v.state == 0 && v.turn < 0.2f), "a wrong valve resets them all"); foreach (int c in order) Spin(c);
            Assert.IsTrue(valves.TrueForAll(v => v.state == 1)); Assert.AreEqual(0, r.E(EntityKind.Steam).state); r.Carry(ItemKind.Canister, EntityKind.Socket);
            Entity a = r.E(EntityKind.Lever, 0), b = r.E(EntityKind.Lever, 1); r.Go(1, a); g.Use(1, a.id); r.Wait(4); Assert.AreEqual(0, a.state, "one lever slips back"); g.Use(1, a.id); r.Go(2, b); g.Use(2, b.id); Assert.AreEqual(3, r.host.goal.stage);
        }

        private static void Baths(Run r)
        {
            Game g = r.g; r.Carry(ItemKind.Idol, EntityKind.Socket);
            for (int round = 0; round < 3; round++)
            {
                r.host.cues.Clear(); r.Wait(9); List<int> song = r.Tones(); Assert.GreaterOrEqual(song.Count, 3 + round, "the floor plays a phrase");
                if (round == 0) { Entity wrong = r.E(EntityKind.Pad, (song[0] + 1) % 4); r.Go(1, wrong); g.Use(1, wrong.id); r.host.cues.Clear(); r.Wait(9); song = r.Tones(); }
                foreach (int k in song) { Entity p = r.E(EntityKind.Pad, k); r.Go(1, p); g.Use(1, p.id); }
            }
            Assert.AreEqual(2, r.host.goal.stage);
        }

        // ---- the building itself
        private static readonly Fx[] Alone = { Fx.Whisper, Fx.Phantom, Fx.Breath, Fx.Prints, Fx.Mimic, Fx.Approach, Fx.Stare }, Frights = { Fx.Flicker, Fx.Blackout, Fx.Whisper, Fx.Phantom, Fx.Knock, Fx.Drag, Fx.Footsteps, Fx.Phone, Fx.Groan, Fx.Splash, Fx.Tannoy, Fx.Gloom, Fx.Approach, Fx.Cross, Fx.Prints, Fx.Mimic, Fx.Faces, Fx.Breath, Fx.Stare, Fx.Pound };
        /// <summary>A monster that does only what it is told.</summary>
        private sealed class Statue : Monster
        {
            public Statue(IMonsterWorld w, Vector3 at) : base(99, w, at) { } public override MonsterKind Kind => MonsterKind.Lank; public override float Height => 2.5f; public override void Tick(float dt) => Holding(dt, 1);
        }

        [Test]
        public void TheBuildingFrightensPeopleInManyWays([Values(MapId.Yellow, MapId.Pipes, MapId.Baths)] MapId map, [Values(1, 3)] int players)
        {
            var kinds = new HashSet<Fx>(); int told = 0; float time = 0;
            for (int seed = 1; seed < 15; seed++)
            {
                var r = new Run(map, players, 1, seed * 31, false); var dice = new Rng(seed); float move = 0; var idle = new Statue(r.g, r.At(1)) { state = MonsterState.Listen };
                for (int i = 0; i < 24 * 500; i++) { if ((move -= 1f / 24) <= 0) { move = 7; for (int p = 1; p <= players; p++) r.Warp(p, r.level.nav.Spot(dice, null, 0, 0).Value + Vector3.up * 0.6f); } r.g.monsters.Clear(); r.g.monsters.Add(idle); r.Wait(1f / 25); }
                time += 500; Fx last = Fx.None; foreach (var c in r.host.told) { if (System.Array.IndexOf(Frights, c.k) < 0) continue; Assert.IsFalse(c.k == last && c.k >= Fx.Gloom, $"{c.k} twice in a row"); last = c.k; kinds.Add(c.k); told++; if (System.Array.IndexOf(Alone, c.k) >= 0) Assert.Greater(c.onlyTo, 0, $"{c.k} is meant for one player"); if (c.k == Fx.Mimic) { Assert.Greater(players, 1); Assert.AreNotEqual(c.onlyTo, c.about, "nobody hears their own voice"); } }
            }
            Assert.Greater(kinds.Count, 11, string.Join(" ", kinds)); foreach (Fx k in new[] { Fx.Gloom, Fx.Approach, Fx.Cross, Fx.Prints, Fx.Breath, Fx.Stare, Fx.Pound }) CollectionAssert.Contains(kinds, k); if (map == MapId.Yellow) CollectionAssert.Contains(kinds, Fx.Faces); Assert.AreEqual(players > 1, kinds.Contains(Fx.Mimic)); float every = time / told; Assert.Greater(every, 11); Assert.Less(every, 34);
        }
        [Test]
        public void NothingPretendsWhileSomethingIsReallyAfterSomebody()
        {
            var r = new Run(MapId.Yellow, 1, 2, calm: false); Game g = r.g; r.Wait(30); g.monsters.Clear(); var m = new Statue(g, r.At(1) + Vector3.right * 6) { state = MonsterState.Chase, target = 1 }; g.monsters.Add(m); r.host.cues.Clear();
            for (int i = 0; i < 24 * 90; i++) { g.monsters.Clear(); g.monsters.Add(m); r.Wait(1f / 25); } foreach (var c in r.host.cues) CollectionAssert.DoesNotContain(Frights, c.k);
        }
        [Test]
        public void SomethingThatNobodySeesComesCloserByItself([Values(MapId.Yellow, MapId.Pipes, MapId.Baths)] MapId map)
        {
            var r = new Run(map, 1, 1, calm: false); Game g = r.g; LevelNav nav = r.level.nav; var dice = new Rng(9); Vector3 far = nav.Spot(dice, r.At(1), 32, 99, null, 400).Value; var m = new Statue(g, far) { state = MonsterState.Roam }; bool hid = false;
            for (int i = 0; i < 24 * 110 && !hid; i++) { g.monsters.Clear(); g.monsters.Add(m); r.Wait(1f / 25); hid = m.state == MonsterState.Hidden; } Assert.IsTrue(hid, "it never moved"); Assert.AreEqual(far, m.pos, "nobody saw it leave, because it was still there"); for (int i = 0; i < 36; i++) { g.monsters.Clear(); g.monsters.Add(m); r.Wait(1f / 25); }
            Assert.AreEqual(MonsterState.Roam, m.state); float d = Angle.Flat(m.pos, r.At(1)); Assert.Greater(d, 13); Assert.Less(d, 26); Assert.IsFalse(nav.Sees(r.At(1), m.pos + Vector3.up * 1.5f), "it came out in plain sight"); Assert.IsFalse(float.IsNaN(nav.Height(m.pos.x, m.pos.z)));
            // one that somebody is looking at stays where it is
            Vector3? seen = nav.Spot(dice, r.At(1), 15.5f, 40, q => nav.Sees(r.At(1), q + Vector3.up * 1.5f), 4000); if (seen == null) return; var n = new Statue(g, seen.Value) { state = MonsterState.Roam }; for (int i = 0; i < 24 * 110; i++) { g.monsters.Clear(); g.monsters.Add(n); r.Wait(1f / 25); } Assert.AreEqual(seen.Value, n.pos);
        }
        [Test]
        public void ItGetsWorseTheLongerYouStayAndTheMoreYouDo()
        {
            var r = new Run(MapId.Yellow, 1); float start = r.g.Horror; r.Wait(200); float later = r.g.Horror; Assert.Greater(later, start + 0.1f); Yellow(r); Assert.Greater(r.g.Horror, later + 0.35f); Assert.LessOrEqual(r.g.Horror, 1); Assert.Greater(new Run(MapId.Yellow, 1, 2).g.Horror, start);
        }

        [Test]
        public void FriendsCanKnockItOffYouOrCallYouBack()
        {
            var r = new Run(MapId.Yellow, 3, calm: false); Game g = r.g; r.Wait(16, () => g.monsters.Count > 0); Assert.AreEqual(1, g.monsters.Count); Monster m = g.monsters[0];
            void Seize() { r.Warp(1, m.pos + new Vector3(0.3f, 0.6f, 0)); ((IMonsterWorld)g).Grabbed(m, 1); m.victim = 1; m.state = MonsterState.Grab; }
            Seize(); Assert.AreEqual(PlayerState.Held, g.players[1].status); r.Warp(2, m.pos + new Vector3(0.5f, 0.8f, 0)); g.Hit(2, 0, 4); Assert.AreEqual(PlayerState.Alive, g.players[1].status); CollectionAssert.Contains(r.host.saved, 1); Assert.AreEqual(MonsterState.Stunned, m.state); Assert.AreEqual(1, g.players[2].rescues);
            // Nobody comes: it starts, it is too late to help, and what is left lies on the floor.
            r.Warp(2, r.At(3)); Seize(); r.Wait(Game.HoldFor + 0.2f); Assert.AreEqual(PlayerState.Dying, g.players[1].status); Assert.AreEqual(MonsterState.Maul, m.state); CollectionAssert.Contains(r.host.killing, 1); r.Warp(2, m.pos + new Vector3(0.5f, 0.8f, 0)); g.Hit(2, 0, 4); Assert.AreEqual(PlayerState.Dying, g.players[1].status);
            r.Warp(2, r.At(3)); r.Wait(Game.MaulFor); Assert.AreEqual(PlayerState.Dead, g.players[1].status); Assert.AreEqual(MonsterState.Feed, m.state); Entity body = g.entities.First(e => e.kind == EntityKind.Remains); Assert.AreEqual(1, body.value / 10000); Assert.AreEqual(body.pos, r.host.fell[0]);
            float floor = r.level.nav.Height(body.pos.x, body.pos.z); Assert.AreEqual(floor, body.pos.y, 0.03f, "the remains lie on the floor"); Assert.Greater(r.host.waits[0], 10);
            r.calm = true; g.Use(2, body.id); Assert.AreEqual(PlayerState.Dead, g.players[1].status, "too far away"); r.Warp(3, body.pos + Vector3.up * 0.7f); g.Use(3, body.id); Assert.AreEqual(PlayerState.Alive, g.players[1].status); Assert.AreEqual(3, r.host.backBy[r.host.backBy.Count - 1]); Assert.AreEqual(2, body.state, "called back, they are whole again");
        }

        [Test]
        public void TheDeadComeBackByThemselvesButOnlyTwice()
        {
            var r = new Run(MapId.Baths, 2, calm: false); Game g = r.g; r.Wait(16, () => g.monsters.Count > 0); Monster m = g.monsters[0]; float one = Game.HoldFor + Game.MaulFor + 0.4f;
            void Seize() { r.calm = false; if (g.monsters.Count == 0) g.monsters.Add(m); ((IMonsterWorld)g).Grabbed(m, 1); m.victim = 1; m.state = MonsterState.Grab; r.Wait(one); r.calm = true; }
            Seize(); Assert.AreEqual(PlayerState.Dead, g.players[1].status); r.Wait(r.host.waits[0] + 0.5f); Assert.AreEqual(PlayerState.Alive, g.players[1].status); Assert.AreEqual(0, r.host.backBy[0]);
            Seize(); r.Wait(r.host.waits[1] + 0.5f); Assert.AreEqual(PlayerState.Alive, g.players[1].status); Seize();
            Assert.AreEqual(PlayerState.Lost, g.players[1].status); Assert.AreEqual(0, r.host.waits[2]); Assert.IsFalse(r.host.finished, "the other player plays on"); g.Leave(2); Assert.IsTrue(r.host.finished); Assert.IsFalse(r.host.win);
        }

        // ================================================================================================ hunts
        /// <summary>A whole hunt played by strays alone, exactly as the host runs it.</summary>
        private sealed class HuntRun
        {
            public readonly Host host = new Host(); public readonly Game g; public readonly List<Stray> strays = new List<Stray>(); public readonly TestLevel level; public float worst;
            public HuntRun(MapId map, GameMode mode, int people, int beasts, int seed, int difficulty = 1)
            {
                level = TestLevels.Open(map); var roster = new List<(int, string)>(); var who = new List<int>(); var spawns = level.markers.Where(m => m.kind == "spawn").ToList();
                for (int i = 1; i <= people; i++) { roster.Add((i, "Stray" + i)); if (i <= beasts) who.Add(i); strays.Add(new Stray(i, level.nav, spawns[(i - 1) % spawns.Count].pos, 0, seed * 31 + i)); }
                g = new Game(map, difficulty, level.nav, level.markers, level.zones, host, seed, roster, mode, who); foreach (Stray s in strays) s.game = g; host.moved = (pid, head, yaw) => strays[pid - 1].Put(head + Vector3.down * 0.75f, yaw);
            }
            public void Play(float seconds, Action each = null)
            {
                for (float t = 0; t < seconds && !host.finished; t += 1f / 30)
                {
                    foreach (Stray s in strays) { Vector3 was = s.head; s.Tick(1f / 30); if (g.players[s.pid].status == PlayerState.Alive && host.back.Count == 0) worst = Mathf.Max(worst, (s.head - was).magnitude); }
                    g.Tick(1f / 30); each?.Invoke();
                }
            }
        }

        // ================================================================================================ the sandbox
        private sealed class SandRun
        {
            public readonly Host host = new Host(); public readonly Game g; public readonly List<Stray> strays = new List<Stray>(); public readonly TestLevel level; public Vector3 me; public Vector3 hand; public float worst;
            public SandRun(int seed = 3)
            {
                level = TestLevels.Open(MapId.Sandbox); me = level.markers.First(m => m.kind == "spawn").pos + Vector3.up * 0.7f; host.seats.Add(1); g = new Game(MapId.Sandbox, 1, level.nav, level.markers, level.zones, host, seed, new[] { (1, "Me") }, GameMode.Sandbox);
                host.came = (pid, at, yaw) => strays.Add(new Stray(pid, level.nav, at, yaw, seed * 31 + pid + strays.Count) { game = g }); host.moved = (pid, head, yaw) => { foreach (Stray q in strays) if (q.pid == pid) q.Put(head + Vector3.down * 0.75f, yaw); }; Play(0.1f);
            }
            public Marker Spot(string kind, int i = 0) => level.markers.Where(m => m.kind == kind).ElementAt(i);
            public void Play(float seconds, Action each = null)
            {
                for (float t = 0; t < seconds; t += 1f / 30)
                {
                    g.Pose(1, me, Vector3.forward, Vector3.zero, me + Vector3.left * 0.2f + hand, me + Vector3.right * 0.2f + hand, 0, false); strays.RemoveAll(s => !g.players.ContainsKey(s.pid)); foreach (Stray s in strays) { Vector3 was = s.head; s.Tick(1f / 30); if (g.players[s.pid].toss == null) worst = Mathf.Max(worst, (s.head - was).magnitude); } g.Tick(1f / 30); each?.Invoke();
                }
            }
            public GamePlayer P(int pid) => g.players[pid]; public int Apes => g.players.Values.Count(p => p.stray && !p.beast); public int Monsters => g.monsters.Count(m => !m.gone && !(m is Beast));
        }

        [Test]
        public void TheSandboxBringsInWhateverYouAskFor()
        {
            var r = new SandRun(); Game g = r.g; Assert.IsFalse(g.Do(9, SandAct.Ape, 0), "nobody by that number"); Assert.IsFalse(g.Do(1, SandAct.Ape, 7)); for (int i = 0; i < 4; i++) Assert.IsTrue(g.Do(1, SandAct.Ape, i)); Assert.AreEqual(4, r.Apes); Assert.AreEqual(Mood.Fight, r.P(5).mood); r.Play(6);
            Assert.Less(Angle.Flat(r.P(2).prey.head, r.strays[0].pos), 0.4f, "the one that stands stays"); for (int i = 0; i < 3; i++) Assert.IsTrue(g.Do(1, SandAct.Monster, i)); Assert.IsFalse(g.Do(1, SandAct.Monster, 0), "three at most"); Assert.IsTrue(r.host.told.Any(c => c.k == Fx.Full && c.n == 0 && c.onlyTo == 1));
            Assert.IsTrue(g.Do(1, SandAct.Beast, 2)); Assert.AreEqual(BeastKind.Goliath, r.g.players.Values.First(p => p.beast).kind); while (g.Do(1, SandAct.Ape, 1)) { } Assert.AreEqual(12, g.players.Count, "twelve seats"); Assert.IsTrue(r.host.told.Any(c => c.k == Fx.Full && c.n == 1));
            r.Play(60); Assert.IsFalse(r.host.finished, "it never ends by itself"); Assert.IsFalse(g.Over); Assert.IsTrue(g.Do(1, SandAct.Empty, 0)); Assert.AreEqual(1, g.players.Count); Assert.AreEqual(0, r.Monsters); Assert.AreEqual(3, r.host.gone.Count); r.Play(3); Assert.AreEqual(PlayerState.Alive, r.P(1).status == PlayerState.Dead ? PlayerState.Alive : r.P(1).status);
            Assert.IsTrue(g.Do(1, SandAct.Monster, 1)); Assert.LessOrEqual(g.monsters.Count, 5, "places are used again"); for (int i = 0; i < g.monsters.Count; i++) Assert.AreEqual(i, g.monsters[i].id); Assert.Less(r.worst, 1.6f);
        }

        [Test]
        public void TheSandboxNeverKeepsScoreAndNobodyStaysDead()
        {
            var r = new SandRun(); Game g = r.g; r.Play(Game.Head + 30); for (int k = 0; k < 5; k++) { g.Finish(1, (Takedown)k); Assert.AreEqual(PlayerState.Dead, r.P(1).status); r.Play(3.6f); Assert.AreEqual(PlayerState.Alive, r.P(1).status, "back every time"); }
            Assert.IsFalse(r.host.finished); Assert.IsTrue(g.Do(1, SandAct.Ape, 0)); int who = r.strays.Last().pid; Assert.IsTrue(g.Do(1, SandAct.Take, (int)Takedown.Waist)); Assert.AreEqual(PlayerState.Dead, r.P(who).status); Assert.IsFalse(g.Do(1, SandAct.Take, 0), "nobody else here"); r.Play(2); Assert.IsFalse(g.players.ContainsKey(who), "the seat is free again");
            int bodies = g.items.Count(i => i.kind == ItemKind.Body && i.state != ItemState.Used); Assert.Greater(bodies, 1, "what is left stays"); Assert.IsTrue(g.Do(1, SandAct.Clean, 0)); Assert.AreEqual(0, g.items.Count(i => i.kind == ItemKind.Body && i.state != ItemState.Used)); Assert.IsTrue(g.entities.All(e => e.kind != EntityKind.Remains || e.state == 2));
            Assert.IsTrue(g.Do(1, SandAct.Switch, 5)); Assert.IsTrue(g.Do(1, SandAct.Ape, 0)); g.Do(1, SandAct.Take, 0); r.Play(4); Assert.AreEqual(1, r.Apes, "another one walks in"); Assert.AreEqual(Mood.Stand, g.players.Values.First(p => p.stray).mood);
        }

        [Test]
        public void YouCanBeAnyMonsterInTheSandboxAndThrowPeople()
        {
            var r = new SandRun(); Game g = r.g; r.Play(1); for (int k = 1; k <= 3; k++) { Assert.IsTrue(g.Do(1, SandAct.Become, k)); Assert.IsFalse(g.Do(1, SandAct.Become, k), "already"); Assert.AreEqual((BeastKind)(k - 1), r.P(1).kind); Assert.IsTrue(r.P(1).beast); r.Play(0.6f); Assert.IsTrue(g.Use(1, Power.Leap)); Assert.IsFalse(g.Use(1, Power.Leap)); }
            Assert.AreEqual(1, g.monsters.Count, "one body at a time"); g.Do(1, SandAct.Switch, 4); g.Do(1, SandAct.Become, 1); r.Play(0.6f); Assert.IsTrue(g.Use(1, Power.Leap)); r.Play(0.6f); Assert.IsTrue(g.Use(1, Power.Leap), "at once");
            g.Do(1, SandAct.Ape, 0); int who = r.strays.Last().pid; r.me = r.P(who).prey.head + new Vector3(0, 0.4f, -1.1f); r.Play(0.2f); Assert.IsTrue(g.Seize(1, who, Grip.None, Grip.Chest)); r.Play(0.5f); Assert.IsTrue(g.Fling(1, new Vector3(3, 4, 9))); r.Play(3); Assert.IsNull(r.P(1).toss); Assert.AreEqual(1, r.host.flung.Count);
            r.Play(1); GamePlayer v = g.players.Values.FirstOrDefault(p => p.stray); if (v == null) { g.Do(1, SandAct.Ape, 0); r.Play(0.1f); v = g.players.Values.First(p => p.stray); } r.me = v.prey.head + new Vector3(0, 0.4f, -1.1f); r.Play(0.2f); Assert.IsTrue(g.Seize(1, v.pid)); Assert.IsTrue(g.Do(1, SandAct.Become, 0)); Assert.AreEqual(PlayerState.Alive, v.status, "an ape lets go"); Assert.IsFalse(r.P(1).beast); Assert.IsFalse(g.Do(1, SandAct.Become, 0));
        }

        [Test]
        public void TheSwitchesOfTheSandboxWork()
        {
            var r = new SandRun(); Game g = r.g; try
            {
                g.Do(1, SandAct.Ape, 1); g.Do(1, SandAct.Monster, 0); g.Do(1, SandAct.Switch, 0); Assert.AreEqual(SandFlag.Still, r.host.flags); Monster lank = g.monsters[0]; r.Play(0.5f); Vector3 a = lank.pos, b = r.strays[0].pos; r.Play(5); Assert.AreEqual(a, lank.pos); Assert.Less((b - r.strays[0].pos).magnitude, 0.01f); g.Do(1, SandAct.Switch, 0); r.Play(12); Assert.Greater((a - lank.pos).magnitude, 0.5f, "and on it goes");
                Assert.AreEqual(1, g.power[3]); g.Do(1, SandAct.Switch, 3); Assert.Less(g.power[3], 0.1f); g.Do(1, SandAct.Switch, 3); Assert.AreEqual(1, g.power[3]);
                Vector3 flat = Game.ThrowPath(r.level.nav.world, r.Spot("spawn").pos + Vector3.up, new Vector3(0, 3, 3), out float t0, out _); g.Do(1, SandAct.Switch, 2); Vector3 far = Game.ThrowPath(r.level.nav.world, r.Spot("spawn").pos + Vector3.up, new Vector3(0, 3, 3), out float t1, out _); Assert.Greater(t1, t0 * 1.5f, "everything falls more slowly"); g.Do(1, SandAct.Switch, 2); Assert.AreEqual(Weight.Normal, Weight.Pull);
                g.Do(1, SandAct.Empty, 0); g.Do(1, SandAct.Ghost, 0); Assert.AreEqual(2, r.host.ghosts); for (int i = 0; i < 3; i++) g.Do(1, SandAct.Monster, i); g.Do(1, SandAct.Beast, 0); int before = r.host.died.Count; r.Play(60); Assert.AreEqual(before, r.host.died.Count, "nothing touches a ghost"); g.Do(1, SandAct.Reset, 0); Assert.AreEqual(0, r.host.ghosts); Assert.AreEqual(1, g.players.Count);
            }
            finally { Weight.Pull = Weight.Normal; }
        }

        [Test]
        public void ThePressTheCannonThePinsAndThePads()
        {
            var r = new SandRun(); Game g = r.g; Marker press = r.Spot("press"), gun = r.Spot("cannon"); Assert.IsTrue(g.Do(1, SandAct.Under, 0)); int who = r.strays.Last().pid; r.Play(0.4f); Assert.IsTrue(g.Do(1, SandAct.Press, 0)); Assert.IsFalse(g.Do(1, SandAct.Press, 0), "one at a time"); r.Play(Game.PressFalls - 0.2f); Assert.AreEqual(PlayerState.Alive, r.P(who).status); r.Play(0.4f); Assert.AreEqual(PlayerState.Dead, r.P(who).status, "flat"); r.Play(4); Assert.IsTrue(g.Do(1, SandAct.Press, 0)); r.Play(5);
            Item body = g.items.First(i => i.kind == ItemKind.Body && i.main); Assert.IsTrue(r.host.cues.Any(c => c.k == Fx.Pelt), "what is left under it is hit again");
            Assert.IsTrue(g.Do(1, SandAct.Load, 0)); who = r.strays.Last().pid; Assert.IsFalse(g.Do(1, SandAct.Cannon, 0)); r.Play(Game.FuseFor + 0.2f); Assert.IsNotNull(r.P(who).toss); Vector3 from = r.P(who).toss.from; float far = r.P(who).toss.Far; Console.WriteLine($"   the cannon throws an ape {far:0.0} m"); Assert.Greater(far, 12, "a long way up the range"); Assert.Less(Vector3.Angle(r.P(who).toss.vel, Game.Barrel(gun.yaw)), 1); Assert.Greater(r.P(who).toss.at.x, from.x, "up the range, not into the wall behind it"); r.Play(5); Assert.IsTrue(r.host.told.Any(c => c.k == Fx.Feat && c.about == 1 && c.n >> 8 == (int)Feat.Throw), "whoever fired it hears how far");
            r.me = gun.pos + Vector3.up * 0.9f; r.Play(0.1f); g.Do(1, SandAct.Cannon, 0); r.Play(1.1f); Assert.IsTrue(r.host.told.Any(c => c.k == Fx.Blast && c.onlyTo == 1), "a real player flies by themselves"); Assert.IsNull(r.P(1).toss); r.me = r.Spot("spawn").pos + Vector3.up * 0.7f; r.Play(0.1f);
            g.Do(1, SandAct.Empty, 0); Assert.IsTrue(g.Do(1, SandAct.Pins, 0)); Assert.AreEqual(6, r.Apes); r.Play(1); Assert.IsTrue(g.Do(1, SandAct.Pins, 0), "they are all still there"); Assert.AreEqual(6, r.Apes); g.Do(1, SandAct.Take, 0); r.Play(2); Assert.AreEqual(5, r.Apes); g.Do(1, SandAct.Pins, 0); Assert.AreEqual(6, r.Apes);
            Marker pad = r.Spot("pad"); Stray s = r.strays[0]; s.Put(pad.pos, 0); r.host.cues.Clear(); r.Play(0.2f); Assert.IsTrue(r.host.cues.Any(c => c.k == Fx.Pad)); float high = 0; r.Play(1.6f, () => high = Mathf.Max(high, s.head.y)); Assert.Greater(high, 2.2f, "up it goes"); r.Play(2);
            g.Do(1, SandAct.Clean, 0); Assert.IsTrue(g.Do(1, SandAct.Take, (int)Takedown.Head)); r.Play(1); body = g.items.First(i => i.kind == ItemKind.Body && i.state == ItemState.Rest && i.piece == Piece.Head); r.me = body.pos + Vector3.up * 0.5f; r.hand = Vector3.down * 0.4f; r.Play(0.1f); Assert.IsTrue(g.Take(1, body.id, 0)); r.me = pad.pos + new Vector3(0, 1.1f, 0.4f); r.Play(0.1f); r.host.cues.Clear(); g.Drop(1, body.id, pad.pos + Vector3.up * 0.5f, Vector3.zero); r.Play(8); Console.WriteLine($"   a head bounced {r.host.cues.Count(c => c.k == Fx.Pad)} times"); Assert.Greater(r.host.cues.Count(c => c.k == Fx.Pad), 0); Assert.AreEqual(ItemState.Rest, body.state);
        }

        [Test]
        public void TheMoodsOfTheSandboxDiffer()
        {
            float[] far = new float[4]; int hits = 0; for (int seed = 1; seed <= 4; seed++) for (int m = 0; m < 4; m++)
            {
                var r = new SandRun(seed); Game g = r.g; g.Do(1, SandAct.Ghost, 0); r.me = r.Spot("spawn", 5).pos + Vector3.up * 0.7f; r.Play(0.1f); g.Do(1, SandAct.Ape, m); Stray s = r.strays[0]; Vector3 was = s.pos; r.Play(12, () => { far[m] += Angle.Flat(s.pos, was) / 4; was = s.pos; }); if (m != 3) continue;
                g.Do(1, SandAct.Beast, 0); r.host.cues.Clear(); r.Play(25); hits += r.host.cues.Count(c => c.k is Fx.Smack or Fx.Shatter);
            }
            Console.WriteLine($"   metres in 12 s: stand {far[0]:0.0}, wander {far[1]:0.0}, flee {far[2]:0.0}, fight {far[3]:0.0}; fighters hit something {hits} times"); Assert.Less(far[0], 0.5f); Assert.Greater(far[1], 4); Assert.Greater(hits, 0, "a fighter fights");
        }

        [Test]
        public void EveryHuntEndsAndEitherSideCanWin([Values(MapId.Yellow, MapId.Pipes, MapId.Baths)] MapId map, [Values(GameMode.OnePlayer, GameMode.TwoPlayers, GameMode.Infection, GameMode.Shapeshifter)] GameMode mode)
        {
            ModeInfo m = Catalog.Modes[(int)mode]; int wins = 0, kills = 0, rounds = 6; float time = 0; for (int seed = 1; seed <= rounds; seed++)
            {
                var r = new HuntRun(map, mode, m.beasts + m.crowd, m.beasts, seed); Assert.AreEqual(m.beasts, r.g.Beasts); Assert.AreEqual(mode == GameMode.Shapeshifter, r.g.players[1].masked); r.Play(m.minutes * 60 + 60);
                Assert.IsTrue(r.host.finished, $"{mode} on {map} never ended"); if (r.host.win) wins++; time += r.g.Time; foreach (ResultRow q in r.host.rows) kills += q.kills; Assert.AreEqual(m.beasts + m.crowd, r.host.rows.Count);
                foreach (Entity e in r.g.entities) if (e.kind == EntityKind.Remains) Assert.AreEqual(r.level.nav.Height(e.pos.x, e.pos.z), e.pos.y, 0.05f);
                if (mode == GameMode.Infection) Assert.AreEqual(r.host.died.Count, r.host.roles.Count + (r.g.players.Values.Count(p => p.status == PlayerState.Dead)), "everyone who dies rises"); Assert.Less(r.worst, 1.2f, "nobody jumps about");
            }
            Console.WriteLine($"   {map} {mode}: survivors won {wins} of {rounds}, {kills / (float)rounds:0.0} kills and {time / rounds:0} s a round"); Assert.Greater(kills, 0, "the beasts never caught anybody");
        }

        [Test]
        public void WhereAHandClosesDecidesTheEnd()
        {
            Assert.AreEqual(Takedown.Head, Takedowns.From(Grip.Chest, Grip.Head)); Assert.AreEqual(Takedown.Head, Takedowns.From(Grip.Head, Grip.ArmL)); Assert.AreEqual(Takedown.Arms, Takedowns.From(Grip.ArmR, Grip.ArmL)); Assert.AreEqual(Takedown.ArmL, Takedowns.From(Grip.None, Grip.ArmL)); Assert.AreEqual(Takedown.ArmR, Takedowns.From(Grip.ArmR, Grip.Waist));
            Assert.AreEqual(Takedown.Waist, Takedowns.From(Grip.Waist, Grip.Chest)); Assert.AreEqual(Takedown.Split, Takedowns.From(Grip.Chest, Grip.Chest)); Assert.AreEqual(Takedown.Slam, Takedowns.From(Grip.None, Grip.Chest)); Assert.AreEqual(Takedown.Slam, Takedowns.From(Grip.None, Grip.None));
            for (int i = 0; i < Takedowns.Count; i++)
            {
                var t = (Takedown)i; Takedowns.Grips(t, out Grip l, out Grip q); Assert.AreEqual(t, Takedowns.From(l, q)); var hands = new List<int>();
                foreach (Piece p in Takedowns.Pieces(t)) { int h = Takedowns.Hand(t, p, l, q); if (h < 0) continue; Assert.IsFalse(hands.Contains(h), "one piece in a hand"); hands.Add(h); Assert.AreNotEqual(Grip.None, h == 0 ? l : q, $"{t}: that hand holds nothing"); }
            }
            var dice = new Rng(4); foreach (MonsterKind k in new[] { MonsterKind.Lank, MonsterKind.Hark, MonsterKind.Bather, MonsterKind.Beast }) { var seen = new HashSet<Takedown>(); for (int i = 0; i < 300; i++) seen.Add(Takedowns.Habit(k, dice)); Assert.GreaterOrEqual(seen.Count, 4, $"{k} always does the same"); }
        }

        [Test]
        public void PullingFinishesItAndThenThereIsNoWayBack()
        {
            var r = Quiet(GameMode.OnePlayer, 4); Game g = r.g; Vector3 a = r.level.markers.First(m => m.kind == "spawn").pos + Vector3.up * 0.7f; void All(float s) => r.Play(s, () => { Stand(r, 1, a + Vector3.up * 0.4f, Vector3.right); Stand(r, 2, a + Vector3.right * 1.2f, Vector3.left); Stand(r, 3, a + Vector3.forward * 1.2f, Vector3.back); Stand(r, 4, a + Vector3.forward * 1.4f, Vector3.back); });
            All(Game.Head + 2); Assert.IsFalse(g.Pull(1), "nobody to pull"); Assert.IsTrue(g.Seize(1, 2, Grip.Chest, Grip.Waist)); Assert.AreEqual((2, Grip.Chest, Grip.Waist), r.host.held[0]); Assert.IsFalse(g.Pull(1), "a friend still has a chance");
            for (int i = 0; i < 120 && g.players[2].status == PlayerState.Held; i++) All(1f / 30); Assert.AreEqual(PlayerState.Dying, g.players[2].status); Assert.IsFalse(g.Pull(1), "too soon"); All(Takedowns.Soonest + 0.1f); Assert.IsFalse(g.Pull(3)); Assert.IsTrue(g.Pull(1)); Assert.IsFalse(g.Pull(1), "only once"); Assert.AreEqual(1, r.host.torn.Count);
            All(Takedowns.After + 0.2f); Assert.AreEqual(PlayerState.Lost, g.players[2].status); Entity e = g.entities.Last(x => x.kind == EntityKind.Remains); Assert.AreEqual((int)Takedown.Waist, e.index); Assert.AreEqual(r.host.torn[0].at, e.pos, "everybody was told the right place"); Assert.AreEqual(r.host.torn[0].yaw, e.yaw);
            // The player who is the monster leaves at the worst moment.
            All(3); Assert.IsTrue(g.Seize(1, 3, Grip.Head, Grip.Chest)); for (int i = 0; i < 120 && g.players[3].status == PlayerState.Held; i++) All(1f / 30); All(Takedowns.Strain + 0.1f); Assert.AreEqual(2, r.host.torn.Count, "it happens by itself"); int saved = r.host.saved.Count; g.Leave(1); All(Takedowns.After + 0.2f); Assert.AreEqual(saved, r.host.saved.Count, "nobody is put back together");
            var s = Quiet(GameMode.TwoPlayers, 4, 2); s.Play(Game.Head + 1, () => { for (int i = 1; i <= 4; i++) Stand(s, i, a + Vector3.right * (i * 0.8f), Vector3.right); }); Assert.IsTrue(s.g.Seize(2, 3, (Grip)77, Grip.None), "nonsense from the network does no harm"); Assert.LessOrEqual((int)s.g.players[3].end, Takedowns.Count - 1); s.g.Leave(2); Assert.AreEqual(PlayerState.Alive, s.g.players[3].status); Assert.AreEqual(Grip.None, s.g.players[3].gripL);
        }

        [Test]
        public void TheSecondHandChangesHowItEnds()
        {
            var r = Quiet(GameMode.OnePlayer, 4); Game g = r.g; Vector3 a = r.level.markers.First(m => m.kind == "spawn").pos + Vector3.up * 0.7f; void All(float s) => r.Play(s, () => { Stand(r, 1, a + Vector3.up * 0.4f, Vector3.right); Stand(r, 2, a + Vector3.right * 1.2f, Vector3.left); Stand(r, 3, a + Vector3.forward * 1.2f, Vector3.back); Stand(r, 4, a + Vector3.forward * 1.4f, Vector3.back); });
            All(Game.Head + 2); Assert.IsFalse(g.Regrip(1, Grip.Head, Grip.Chest), "holding nobody"); Assert.IsTrue(g.Seize(1, 2, Grip.None, Grip.Chest)); Assert.AreEqual(Takedown.Slam, g.players[2].end); Assert.IsFalse(g.Regrip(3, Grip.Head, Grip.Chest), "not a monster");
            Assert.IsTrue(g.Regrip(1, Grip.ArmL, Grip.Chest)); Assert.AreEqual(Takedown.ArmL, g.players[2].end); Assert.AreEqual((2, Grip.ArmL, Grip.Chest), r.host.held.Last(), "everybody hears of it");
            for (int i = 0; i < 120 && g.players[2].status == PlayerState.Held; i++) All(1f / 30); All(Takedowns.Strain + 0.1f); int told = r.host.held.Count; Assert.IsFalse(g.Regrip(1, Grip.Head, Grip.Chest), "it has happened"); Assert.AreEqual(told, r.host.held.Count); Assert.AreEqual(Takedown.ArmL, g.players[2].end);
        }

        [Test]
        public void WhateverTheNetworkSaysTheyFallWithinReach()
        {
            var r = Quiet(GameMode.OnePlayer, 4); Game g = r.g; Vector3 a = r.level.markers.First(m => m.kind == "spawn").pos + Vector3.up * 0.7f; bool lost = false; void All(float s) => r.Play(s, () => { Stand(r, 1, a + Vector3.up * 0.4f, Vector3.right); Stand(r, 2, a + Vector3.right * (lost ? 9 : 1.2f), Vector3.left); });
            All(Game.Head + 2); Assert.IsTrue(g.Seize(1, 2, Grip.Chest, Grip.Head)); lost = true; for (int i = 0; i < 120 && g.players[2].status == PlayerState.Held; i++) All(1f / 30); All(Takedowns.Strain + 0.1f); Assert.AreEqual(1, r.host.torn.Count); Vector3 d = r.host.torn[0].at - a; d.y = 0; Assert.Less(d.magnitude, 3.2f);
        }

        [Test]
        public void PiecesComeToRestOnTheFloor([Values(MapId.Yellow, MapId.Pipes, MapId.Baths)] MapId map)
        {
            TestLevel l = TestLevels.Open(map); var dice = new Rng(9); int apart = 0, tried = 0; for (int i = 0; i < 250; i++)
            {
                Vector3? q = l.nav.Spot(dice, l.markers.First(m => m.kind == "spawn").pos, 2, 60); if (!q.HasValue) continue; Vector3 at = q.Value; at.y = l.nav.Height(at.x, at.z); float turn = dice.Next() * 6;
                foreach (Piece p in new[] { Piece.Head, Piece.ArmL, Piece.ArmR, Piece.Lower, Piece.Left })
                {
                    Vector3 to = Takedowns.Rest(l.world, p, at, turn); Assert.AreEqual(to, Takedowns.Rest(l.world, p, at, turn)); Assert.Less((to - at).magnitude, 2.6f); tried++; if ((to - at).magnitude > 0.35f) apart++; Assert.IsTrue(to == at || l.world.Sees(at + Vector3.up * 0.42f, new Vector3(to.x, at.y + 0.42f, to.z)), "thrown through a wall");
                    Assert.IsTrue(to == at || l.world.Sweep(to + Vector3.up * 0.1f, 0, Vector3.down * 0.2f, 0, out _), "nothing under it");
                }
            }
            Console.WriteLine($"   {map}: {apart} of {tried} pieces landed clear of the body"); Assert.Greater(tried, 400); Assert.Greater(apart, tried * 0.9f);
        }

        [Test]
        public void AThrownApeFliesAndTheWallDecides()
        {
            var r = Quiet(GameMode.OnePlayer, 4); Game g = r.g; Vector3 a = r.level.markers.First(m => m.kind == "spawn").pos + Vector3.up * 0.7f, far = a + Vector3.forward * 1.4f; void All(float s) => r.Play(s, () => { Stand(r, 1, a + Vector3.up * 0.4f, Vector3.right); if (g.players[2].toss == null) Stand(r, 2, a + Vector3.right * 1.2f, Vector3.left); Stand(r, 3, far, Vector3.back); Stand(r, 4, far, Vector3.back); });
            Vector3 way = Vector3.right; float open = 0, near = 99; Vector3 wall = way; for (int i = 0; i < 24; i++) { Vector3 d = Angle.Forward(i * 0.2618f); bool hit = r.level.world.Sweep(a + Vector3.right * 1.2f + Vector3.down * Toss.Below, Toss.Girth, d * 14, 0, out SweepHit h); float l = hit ? h.distance : 14; if (l > open) { open = l; way = d; } if (hit && l > 0.8f && l < near && Mathf.Abs(h.normal.y) < 0.2f) { near = l; wall = d; } }
            All(Game.Head + 2); Assert.IsFalse(g.Fling(1, way * 5), "nobody to throw"); Assert.IsTrue(g.Seize(1, 2)); Assert.IsFalse(g.Fling(3, way * 5), "not a monster"); Assert.IsTrue(g.Fling(1, way * 4 + Vector3.up)); Assert.AreEqual(1, r.host.flung.Count); Assert.IsFalse(g.Fling(1, way * 4), "its hands are empty"); Assert.IsTrue(g.players[1].body.Able, "and free");
            Assert.IsFalse(g.Seize(1, 2), "still in the air"); All(2); Assert.AreEqual(1, r.host.landed.Count, "a soft landing"); Assert.AreEqual(PlayerState.Alive, g.players[2].status); Assert.AreEqual(0, r.host.died.Count);
            // The same throw is the same flight for everybody, and it never ends inside a wall.
            var x = new Toss(r.level.world, r.host.flung[0].from, r.host.flung[0].vel); var y = new Toss(r.level.world, r.host.flung[0].from, r.host.flung[0].vel); Assert.AreEqual(x.at, y.at); Assert.AreEqual(x.time, y.time); Assert.IsFalse(r.level.world.Overlap(x.at, Toss.Girth - 0.02f, out _, out _));
            All(Game.Bruised + 1); Assert.IsTrue(g.Seize(1, 2)); Assert.IsTrue(g.Fling(1, wall * 14 + Vector3.up)); All(3); Assert.AreEqual(1, r.host.died.Count, "a wall at full speed"); Assert.AreEqual(PlayerState.Lost, g.players[2].status); Assert.AreEqual(1, g.players[1].kills); Assert.IsTrue(r.host.cues.Any(c => c.k == Fx.Feat && c.n / 256 == (int)Feat.Splat)); Assert.Greater(g.players[1].style, 0);
            // Limp ones do not get up, however softly they land.
            Assert.IsTrue(g.Seize(1, 3)); for (int i = 0; i < 120 && g.players[3].status == PlayerState.Held; i++) All(1f / 30); Assert.IsTrue(g.Fling(1, way * 3)); far = a + Vector3.right * 30; All(2.5f); Assert.AreEqual(2, r.host.died.Count); Assert.AreEqual(PlayerState.Lost, g.players[3].status);
        }

        [Test]
        public void AFlyingApeKnocksOthersDown()
        {
            var r = Quiet(GameMode.OnePlayer, 4); Game g = r.g; Vector3 a = r.level.markers.First(m => m.kind == "spawn").pos + Vector3.up * 0.7f, way = Vector3.right; float open = 0; for (int i = 0; i < 24; i++) { Vector3 d = Angle.Forward(i * 0.2618f); float l = r.level.world.Sweep(a, 0.3f, d * 9, 0, out SweepHit h) ? h.distance : 9; if (l > open) { open = l; way = d; } } Assert.Greater(open, 3);
            void All(float s) => r.Play(s, () => { Stand(r, 1, a, way); if (g.players[2].toss == null) Stand(r, 2, a + way, -way); Stand(r, 3, a + way * 2.4f, -way); Stand(r, 4, a - way * 3, way); }); All(Game.Head + 2); Assert.IsTrue(g.Seize(1, 2)); Assert.IsTrue(g.Fling(1, way * 7 + Vector3.up * 1.5f)); All(0.6f);
            Assert.IsTrue(r.host.cues.Any(c => c.k == Fx.Bowl)); Assert.Greater(g.players[3].shakenUntil, g.Time); Assert.LessOrEqual(g.players[4].shakenUntil, 0); Assert.IsTrue(r.host.cues.Any(c => c.k == Fx.Feat && c.n / 256 == (int)Feat.Bowling));
        }

        [Test]
        public void AnybodyCanCarryAndThrowWhatIsLeft()
        {
            var r = Quiet(GameMode.OnePlayer, 4); Game g = r.g; Vector3 a = r.level.markers.First(m => m.kind == "spawn").pos + Vector3.up * 0.7f; Vector3 three = a + Vector3.forward * 1.2f; void All(float s) => r.Play(s, () => { Stand(r, 1, a + Vector3.up * 0.4f, Vector3.right); Stand(r, 2, a + Vector3.right * 1.2f, Vector3.left); Stand(r, 3, three, Vector3.back); Stand(r, 4, a + Vector3.forward * 1.4f, Vector3.back); });
            All(Game.Head + 2); Assert.IsTrue(g.Seize(1, 2, Grip.Chest, Grip.Head)); All(Game.Early + 0.1f); Assert.IsTrue(g.Pull(1), "strong hands do not have to wait"); All(1);
            Item head = g.items.First(i => i.kind == ItemKind.Body && i.piece == Piece.Head), rest = g.items.First(i => i.kind == ItemKind.Body && i.piece == Piece.NoHead); Assert.AreEqual(ItemState.Held, head.state, "what it tore off is still in its hand"); Assert.AreEqual(1, head.by); Assert.AreEqual(1, head.hand); Assert.AreEqual(ItemState.Rest, rest.state); Assert.AreEqual(2, rest.whose);
            Assert.IsFalse(g.Take(3, head.id, 0), "not out of a hand"); g.Drop(1, head.id, null, Vector3.forward * 40); Assert.AreEqual(ItemState.Air, head.state); Assert.LessOrEqual(head.vel.magnitude, Toss.Fastest + 0.01f); All(9); Assert.AreEqual(ItemState.Rest, head.state); three = head.pos + Vector3.up * 0.4f; All(0.1f); Assert.IsTrue(g.Take(3, head.id, 1, 2)); Assert.AreEqual(2, head.part); Assert.IsFalse(g.Take(3, rest.id, 1), "that hand is full");
            three = rest.pos + Vector3.up * 0.4f; All(0.1f); Assert.IsTrue(g.Take(3, rest.id, 0)); g.Drop(3, rest.id, null, Vector3.up * 30); Assert.LessOrEqual(rest.vel.magnitude, 7.51f, "a whole ape is heavy"); All(9); Assert.IsTrue(g.Take(1, rest.id, 0) || (rest.pos - a).magnitude > 1.8f, "monsters may pick up bodies"); Assert.IsFalse(g.Take(1, g.items.First(i => i.kind == ItemKind.Bottle).id, 1), "but not bottles");
        }

        [Test]
        public void SomebodyIsCalledBackWhereTheirBodyWasCarried()
        {
            var r = new Run(MapId.Yellow, 3); Game g = r.g; r.Wait(16, () => g.monsters.Count > 0); foreach (Monster m in g.monsters) m.pos = new Vector3(-90, 0, -90); GamePlayer p = g.players[2]; Vector3 home = r.At(2); for (int i = 0; i < 40; i++) { int was = g.items.Count(q => q.kind == ItemKind.Body && q.state != ItemState.Used); KillNow(g, p); r.Wait(0.2f); Assert.AreEqual(PlayerState.Dead, p.status); Assert.AreEqual(1 + (p.end == Takedown.Slam ? 0 : p.end == Takedown.Arms ? 2 : 1), g.items.Count(q => q.kind == ItemKind.Body && q.state != ItemState.Used)); p.strikes = 0;
                Item body = g.items.First(q => q.kind == ItemKind.Body && q.main && q.state != ItemState.Used); Entity e = p.remains; r.Warp(1, body.pos + Vector3.up * 0.3f); r.Wait(0.1f); Assert.IsTrue(g.Take(1, body.id, 0)); Assert.AreEqual(3, e.state, "not while somebody carries it"); g.Use(1, e.id); Assert.AreEqual(PlayerState.Dead, p.status); Vector3 to = r.At(3) + Vector3.up * 0.2f; r.Warp(1, to); r.Wait(0.1f); g.Drop(1, body.id, to, Vector3.zero); r.Wait(1.5f); Assert.AreEqual(0, e.state); Assert.AreEqual(body.pos, e.pos); g.Use(1, e.id); Assert.AreEqual(PlayerState.Alive, p.status, "called back"); Assert.AreEqual(0, g.items.Count(q => q.kind == ItemKind.Body && q.state != ItemState.Used), "whole again"); }
            Assert.Less(g.items.Count(q => q.kind == ItemKind.Body), 4, "places are used again"); Assert.LessOrEqual(g.entities.Count(q => q.kind == EntityKind.Remains), 2);
        }
        /// <summary>The end of somebody, without waiting for a monster.</summary>
        private static void KillNow(Game g, GamePlayer p) => g.Finish(p.pid);

        private static HuntRun Quiet(GameMode mode, int people, int beasts = 1) { var r = new HuntRun(MapId.Yellow, mode, people, beasts, 3); r.strays.Clear(); return r; }
        private static void Stand(HuntRun r, int pid, Vector3 at, Vector3 look, bool torch = false) => r.g.Pose(pid, at, look, Vector3.zero, at + Vector3.left * 0.1f, at + Vector3.right * 0.1f, 0, torch);
        [Test]
        public void ABeastHasToWaitThenCanSeizeAndBeStopped()
        {
            var r = Quiet(GameMode.OnePlayer, 4); Game g = r.g; Vector3 a = r.level.markers.First(m => m.kind == "spawn").pos + Vector3.up * 0.7f; void All(float s) => r.Play(s, () => { Stand(r, 1, a + Vector3.up * 0.4f, Vector3.right); Stand(r, 2, a + Vector3.right * 1.2f, Vector3.left); Stand(r, 3, a + Vector3.forward * 1.2f, Vector3.back); Stand(r, 4, a + Vector3.forward * 1.4f, Vector3.back); });
            All(1); Assert.IsFalse(g.Seize(1, 2), "still changing"); Assert.IsFalse(g.Use(1, Power.Leap)); All(Game.Head + 1); Assert.IsFalse(g.Seize(2, 3), "survivors cannot seize"); Assert.IsFalse(g.Can(1, Power.Mask), "no disguises in this mode");
            Assert.IsTrue(g.Seize(1, 2)); Assert.AreEqual(PlayerState.Held, g.players[2].status); Assert.IsFalse(g.Seize(1, 3), "one at a time"); g.Slapped(3, 1, 4); Assert.AreEqual(PlayerState.Alive, g.players[2].status); Assert.IsTrue(g.players[1].body.Stunned); Assert.IsFalse(g.Seize(1, 2), "stunned"); All(4.5f);
            Assert.IsTrue(g.Seize(1, 2)); All(5); Assert.AreEqual(PlayerState.Lost, g.players[2].status, "one life in this mode"); Assert.AreEqual(1, g.players[1].kills); Assert.AreEqual(2, g.Left); Assert.IsTrue(g.Use(1, Power.Howl), "a player does not have to stand there and eat"); Assert.IsFalse(g.Use(1, Power.Howl), "it has to wait");
            // A bottle in flight stops it too.
            Item b = g.items.First(i => i.kind == ItemKind.Bottle); b.pos = a + Vector3.forward * 1.2f; Assert.IsTrue(g.Take(3, b.id, 0)); g.Drop(3, b.id, a + Vector3.forward * 1.2f, (Vector3.back + Vector3.up * 0.35f) * 8); All(0.4f); Assert.IsTrue(g.players[1].body.Stunned, "the bottle hit it"); g.Leave(1); Assert.IsTrue(r.host.finished); Assert.IsTrue(r.host.win, "no monster left");
        }
        // ================================================================================================ the three monsters
        [Test]
        public void MonstersAreUnlockedByLevel()
        {
            Assert.AreEqual(3, Catalog.Beasts.Length); Assert.AreEqual(1, Catalog.Of(BeastKind.Howler).level, "everybody starts with one"); for (int i = 1; i < Catalog.Beasts.Length; i++) Assert.Greater(Catalog.Beasts[i].level, Catalog.Beasts[i - 1].level);
            for (int i = 0; i < Catalog.Beasts.Length; i++)
            {
                var kind = (BeastKind)i; int level = Catalog.Of(kind).level; Assert.AreEqual(kind, Catalog.Allowed(kind, level)); Assert.AreEqual(kind, Catalog.Allowed(kind, 99)); if (level > 1) Assert.AreEqual(BeastKind.Howler, Catalog.Allowed(kind, level - 1), "one level short");
            }
            Assert.AreEqual(BeastKind.Howler, Catalog.Allowed((BeastKind)200, 99), "nonsense from the network");
        }
        /// <summary>A hunt with one monster of a kind and three survivors who stand where they are told.</summary>
        private static Game Den(BeastKind kind, Func<Vector3, Vector3[]> places, out HuntRun r, out Action<float> pass)
        {
            HuntRun run = r = Quiet(GameMode.OnePlayer, 4); Game g = r.g; g.players[1].kind = kind; r.host.kind = kind; Vector3 a = r.level.markers.First(m => m.kind == "spawn").pos + Vector3.up * 0.7f; Vector3[] at = places(a);
            pass = s => run.Play(s, () => { for (int i = 0; i < 4; i++) Stand(run, i + 1, at[i], i == 0 ? Vector3.right : Vector3.left); }); pass(Game.Head + 1); return g;
        }
        [Test]
        public void TheSkulkVanishesUntilItStrikes()
        {
            Game g = Den(BeastKind.Skulk, a => new[] { a + Vector3.up * 0.3f, a + Vector3.right * 1.2f, a + Vector3.forward * 1.2f, a + Vector3.forward * 1.4f }, out HuntRun r, out Action<float> pass); Assert.IsTrue(g.Use(1, Power.Howl)); Assert.IsTrue(r.host.told.Any(c => c.k == Fx.Vanish && c.n == Game.VeilFor && c.about == 1)); Assert.IsFalse(r.host.told.Any(c => c.k == Fx.Howl), "it never howls");
            pass(Game.VeilFor - 1); Assert.IsFalse(r.host.told.Any(c => c.k == Fx.Appear)); pass(1.5f); Assert.AreEqual(1, r.host.told.Count(c => c.k == Fx.Appear)); pass(Catalog.Of(BeastKind.Skulk).waits[(int)Power.Howl]); Assert.IsTrue(g.Use(1, Power.Howl)); Assert.IsTrue(g.Seize(1, 2)); Assert.AreEqual(2, r.host.told.Count(c => c.k == Fx.Appear), "taking hold of somebody shows it");
            g.Slapped(3, 1, 4); Assert.AreEqual(PlayerState.Alive, g.players[2].status, "one slap is enough"); pass(Catalog.Of(BeastKind.Skulk).stun - 0.5f); Assert.IsTrue(g.players[1].body.Stunned); pass(1); Assert.IsFalse(g.players[1].body.Stunned);
        }
        [Test]
        public void OnlyTheNearestHearsTheSkulkWhisper()
        {
            Game g = Den(BeastKind.Skulk, a => new[] { a, a + Vector3.right * 3, a + Vector3.right * 1.5f, a + Vector3.right * 4 }, out HuntRun r, out _); Assert.IsTrue(g.Use(1, Power.Dread)); var heard = r.host.told.Where(c => c.k == Fx.Murmur).ToList(); Assert.AreEqual(2, heard.Count); Assert.IsTrue(heard.All(c => c.about == 3)); CollectionAssert.AreEquivalent(new[] { 1, 3 }, heard.Select(c => c.onlyTo));
        }
        [Test]
        public void TheGoliathShakesThoseNearIt()
        {
            Game g = Den(BeastKind.Goliath, a => new[] { a, a + Vector3.right * 1.2f, a + Vector3.right * 2.2f, a + Vector3.right * (Game.QuakeReach + 2) }, out HuntRun r, out _); Assert.IsTrue(g.Use(1, Power.Howl)); var hit = r.host.told.Where(c => c.k == Fx.Shaken).ToDictionary(c => c.onlyTo, c => c.n); CollectionAssert.AreEquivalent(new[] { 2, 3 }, hit.Keys); Assert.Greater(hit[2], hit[3], "closer is worse"); Assert.IsTrue(g.players.Values.Where(p => !p.beast).All(p => p.status == PlayerState.Alive), "it kills nobody");
        }
        [Test]
        public void TheGoliathNeedsTwoSlapsAndNoneWorkInARage()
        {
            Game g = Den(BeastKind.Goliath, a => new[] { a + Vector3.up * 0.4f, a + Vector3.right * 1.2f, a + Vector3.forward * 1.2f, a + Vector3.forward * 1.4f }, out HuntRun r, out Action<float> pass); Assert.IsTrue(g.Seize(1, 2)); pass(1.4f); g.Slapped(3, 1, 4); Assert.AreEqual(PlayerState.Held, g.players[2].status, "one is not enough"); pass(0.8f); Assert.AreEqual(PlayerState.Held, g.players[2].status, "but it buys time"); g.Slapped(4, 1, 4); Assert.AreEqual(PlayerState.Alive, g.players[2].status); Assert.IsTrue(g.players[1].body.Stunned); pass(3.2f);
            Assert.IsTrue(g.Seize(1, 2)); g.Slapped(3, 1, 4); pass(1.65f); g.Slapped(3, 1, 4); Assert.AreEqual(PlayerState.Held, g.players[2].status, "too long after the first"); g.Slapped(4, 1, 4); Assert.AreEqual(PlayerState.Alive, g.players[2].status); pass(3.2f);
            Assert.IsTrue(g.Use(1, Power.Dread)); Assert.IsTrue(r.host.told.Any(c => c.k == Fx.Rage && c.n == Game.RageFor)); Assert.IsTrue(g.Seize(1, 2)); for (int i = 0; i < 5; i++) { g.Slapped(3, 1, 4); g.Slapped(4, 1, 4); pass(0.2f); } Assert.AreEqual(PlayerState.Held, g.players[2].status); pass(5); Assert.AreEqual(PlayerState.Lost, g.players[2].status, "nothing stops a rage");
        }
        [Test]
        public void ThoseWhoAreTurnedBecomeTheirOwnMonster()
        {
            var r = Quiet(GameMode.Infection, 4); Game g = r.g; Vector3 a = r.level.markers.First(m => m.kind == "spawn").pos + Vector3.up * 0.7f; void All(float s) => r.Play(s, () => { Stand(r, 1, a, Vector3.right); Stand(r, 2, a + Vector3.right * 1.2f, Vector3.left); Stand(r, 3, a + Vector3.forward * 1.2f, Vector3.back); Stand(r, 4, a + Vector3.forward * 1.4f, Vector3.back); });
            r.host.moved = null; All(Game.Head + 1); Assert.AreEqual(BeastKind.Howler, g.players[1].kind); r.host.kind = BeastKind.Goliath; Assert.IsTrue(g.Seize(1, 2)); All(12); Assert.IsTrue(g.players[2].beast); Assert.AreEqual(BeastKind.Goliath, g.players[2].kind); Assert.AreEqual(BeastKind.Howler, g.players[1].kind, "nobody else changes"); Assert.IsFalse(g.Can(2, Power.Dread), "the third power is for the first monster");
        }

        [Test]
        public void ADisguiseHoldsUntilALampFindsItsEyes()
        {
            var r = Quiet(GameMode.Shapeshifter, 4); Game g = r.g; Vector3 a = r.level.markers.First(m => m.kind == "spawn").pos + Vector3.up * 0.7f; bool lamp = false; void All(float s) => r.Play(s, () => { Stand(r, 1, a, Vector3.right); Stand(r, 2, a + Vector3.right * 1.3f, Vector3.left, lamp); Stand(r, 3, a + Vector3.forward * 1.2f, Vector3.back); Stand(r, 4, a + Vector3.forward * 1.4f, Vector3.back); });
            GamePlayer m = g.players[1]; All(Game.Head + 2); Assert.IsTrue(m.masked); Assert.Contains(m.face, new[] { 2, 3, 4 }); Assert.IsFalse(g.Seize(1, 2), "not while disguised"); g.Slapped(2, 1, 4); Assert.IsTrue(m.masked, "a slap proves nothing by itself"); Entity amber = g.entities.First(e => e.kind == EntityKind.Shard); g.Use(1, amber.id); Assert.AreEqual(0, amber.state, "a beast cannot take amber");
            Assert.IsTrue(g.Use(1, Power.Mask)); Assert.IsFalse(m.masked); Assert.IsFalse(g.Seize(1, 2), "it takes a moment to change"); All(1.3f); Assert.IsTrue(g.Seize(1, 2)); g.Slapped(3, 1, 4); All(Game.Unmasked + 1); Assert.IsTrue(m.masked, "the disguise comes back on");
            lamp = true; All(2); Assert.IsTrue(r.host.cues.Any(c => c.k == Fx.Eyes)); g.Slapped(3, 1, 4); Assert.IsFalse(m.masked); Assert.IsTrue(m.body.Stunned); Assert.AreEqual(2, g.players[3].rescues);
        }

        [Test]
        public void ThrownBottlesLandShatterAndMakeNoise()
        {
            var r = new Run(MapId.Yellow, 1); Item b = r.g.items.Find(i => i.kind == ItemKind.Bottle); r.Warp(1, b.pos + Vector3.up * 0.2f); Assert.IsTrue(r.g.Take(1, b.id, 0)); Assert.IsFalse(r.g.Take(1, b.id, 1), "already in a hand");
            r.g.Drop(1, b.id, null, new Vector3(5, 3, 5)); Assert.AreEqual(ItemState.Air, b.state); Assert.Greater(b.pos.y, r.level.nav.bottom - 0.1f); r.Wait(8, () => b.state != ItemState.Air); Assert.AreEqual(ItemState.Used, b.state); Assert.IsTrue(r.host.cues.Exists(c => c.k == Fx.Shatter)); r.Wait(71); Assert.AreEqual(ItemState.Rest, b.state, "another bottle turns up");
        }

        [Test]
        public void EverythingYouNeedCanBeReached([Values(MapId.Yellow, MapId.Pipes, MapId.Baths)] MapId map)
        {
            TestLevel l = TestLevels.Open(map); Vector3 from = Array.Find(l.markers, m => m.kind == "spawn").pos; int far = 0;
            foreach (Marker m in l.markers)
            {
                if (Array.IndexOf(new[] { "exit", "breaker", "keypad", "socket", "valve", "lever", "pad", "monster", "board" }, m.kind) < 0) continue;
                if (map == MapId.Pipes && m.kind == "exit") continue; // behind the blast door: players crawl under it, the Hark cannot
                float d = l.nav.PathLength(from, m.pos, 60000); Assert.IsFalse(float.IsInfinity(d), $"{map}: no way to {m.kind} at {m.pos}"); if (d > 40) far++;
            }
            Assert.Greater(far, 0);
            int amber = l.markers.Count(m => m.kind == "shard"), near = l.markers.Count(m => m.kind == "shard" && !float.IsInfinity(l.nav.PathLength(from, m.pos, 60000))); Console.WriteLine($"   {map}: {amber} pieces of amber, {near} on foot");
            Assert.GreaterOrEqual(near, Game.MostAmber, "a hunt must never ask for more than can be found");
        }
    }

    public sealed class MonsterTests
    {
        private sealed class Arena : IMonsterWorld
        {
            public readonly LevelNav nav; public readonly List<Prey> prey = new List<Prey>(); public readonly List<Fx> log = new List<Fx>(); public readonly List<int> caught = new List<int>(); public float time; public int difficulty = 1; private readonly Rng rand = new Rng(7);
            public Arena(MapId m) { nav = TestLevels.Open(m).nav; }
            public LevelNav Nav => nav; public float Time => time; public Rng Rand => rand; public IReadOnlyList<Prey> Prey => prey; public int Difficulty => difficulty;
            public float Lit(int zone) => 1; public bool SteamNear(Vector3 p) => false; public void Cue(Fx k, Vector3 pos, int pid, MonsterKind who) => log.Add(k);
            public void Grabbed(Monster m, int pid) { caught.Add(pid); prey.Find(p => p.pid == pid).free = false; }
            public Prey Add(int pid, Vector3 feet) { var p = new Prey { pid = pid, head = feet + Vector3.up * 0.6f, fwd = Vector3.forward, free = true, torch = true, zone = 1 }; prey.Add(p); return p; }
            public float Run(Monster m, float s, Func<bool> until = null) { float t = 0; while (t < s && !(until?.Invoke() ?? false)) { time += 1f / 24; t += 1f / 24; m.Tick(1f / 24); } return t; }
        }

        [Test]
        public void TheLankFindsStalksAndCatchesACarelessPlayer()
        {
            int tried = 0, caught = 0;
            for (int seed = 1; seed <= 12; seed++)
            {
                var w = new Arena(MapId.Yellow); var r = new Rng(seed); Vector3 at = w.nav.Spot(r, null, 0, 0).Value; Vector3? from = w.nav.Spot(r, at, 12, 18, null, 400); if (!from.HasValue) continue; // within earshot
                tried++; w.Add(1, at); var m = new Lank(0, w, from.Value); m.Hear(new Noise { pos = at, loud = 1.2f, pid = 1, kind = NoiseKind.Machine }); int off = 0; float far = 0; Vector3 last = m.pos;
                w.Run(m, 150, () => { if (w.nav.Nearest(m.pos.x, m.pos.z, 0.8f) < 0) off++; far = Mathf.Max(far, (last - m.pos).magnitude); last = m.pos; return w.caught.Count > 0; });
                if (w.caught.Count == 1 && w.caught[0] == 1) caught++; Assert.AreEqual(0, off, "left the walkable floor"); Assert.Less(far, 0.4f, "jumped");
            }
            Console.WriteLine($"   the Lank caught {caught} of {tried}"); Assert.Greater(tried, 8); Assert.GreaterOrEqual(caught, tried - 2, "it walked past people it had heard");
        }

        [Test]
        public void TheLankBacksOffWhenStaredAt()
        {
            int withdrew = 0, charged = 0;
            for (int s = 1; s <= 10; s++)
            {
                var w = new Arena(MapId.Yellow) { difficulty = 0 }; var r = new Rng(s); Vector3 at = w.nav.Spot(r, null, 0, 0).Value; Vector3? from = w.nav.Spot(r, at, 9, 16, q => w.nav.Sees(q + Vector3.up * 2, at + Vector3.up * 0.6f), 400); if (!from.HasValue) continue;
                Prey p = w.Add(1, at); var m = new Lank(0, w, from.Value) { yaw = Angle.Towards(from.Value, at) };
                w.Run(m, 12, () => { p.fwd = (m.pos + Vector3.up * 1.6f - p.head).normalized; return w.log.Contains(Fx.Withdraw) || w.log.Contains(Fx.Charge); });
                if (w.log.Contains(Fx.Withdraw)) withdrew++; else if (w.log.Contains(Fx.Charge)) charged++;
            }
            Assert.Greater(withdrew, charged);
        }

        [Test]
        public void TheHarkHuntsNoiseAndGetsBoredOfDecoys()
        {
            var w = new Arena(MapId.Pipes); var r = new Rng(5); Vector3 from = default; Vector3? quiet = null, noisy = null;
            for (int i = 0; i < 40 && !(quiet.HasValue && noisy.HasValue); i++) { from = w.nav.Spot(r, null, 0, 0).Value; quiet = w.nav.Spot(r, from, 4, 9); noisy = w.nav.Spot(r, from, 6, 11, q => w.nav.PathLength(from, q) < 20); }
            w.Add(1, quiet.Value); var m = new Hark(0, w, from); w.Run(m, 1); Assert.AreNotEqual(MonsterState.Chase, m.state, "silence is safe");
            m.Hear(new Noise { pos = noisy.Value, loud = 0.9f, pid = 2, kind = NoiseKind.Slap }); Assert.AreEqual(MonsterState.Chase, m.state); float d0 = (m.pos - noisy.Value).magnitude;
            w.Run(m, 8, () => (m.pos - noisy.Value).magnitude < 1); Assert.Less((m.pos - noisy.Value).magnitude, d0 - 3, "it goes to the sound");
            var bored = new Hark(1, w, noisy.Value); int reacted = 0; for (int i = 0; i < 6; i++) { bored.state = MonsterState.Roam; bored.Hear(new Noise { pos = noisy.Value + Vector3.right, loud = 0.9f, at = w.time, kind = NoiseKind.Item }); if (bored.state != MonsterState.Roam) reacted++; }
            Assert.That(reacted, Is.InRange(1, 3));
        }

        [Test]
        public void TheBatherOnlyMovesUnseen()
        {
            var w = new Arena(MapId.Baths); var r = new Rng(9); Vector3? from = null; Vector3 at = default;
            for (int i = 0; i < 50 && !from.HasValue; i++) { at = w.nav.Spot(r, null, 0, 0).Value; from = w.nav.Spot(r, at, 6, 11, q => w.nav.Sees(q + Vector3.up * 1.5f, at + Vector3.up * 0.6f), 80); }
            Prey a = w.Add(1, at), b = w.Add(2, at); var m = new Bather(0, w, from.Value); Vector3 To(Prey p) => (m.pos + Vector3.up * 1.2f - p.head).normalized;
            a.fwd = To(a); b.fwd = -To(b); w.Run(m, 5); Assert.Less((m.pos - from.Value).magnitude, 1e-5f, "one watcher is enough"); a.fwd = -To(a);
            float t = w.Run(m, 12, () => { a.fwd = -To(a); b.fwd = -To(b); return w.caught.Count > 0; }); Assert.AreEqual(1, w.caught.Count); Assert.Greater(t, 0.8f);
        }
    }

    public sealed class SmallTests
    {
        private sealed class Desk : ITypingHost
        {
            public bool online = true; public readonly List<string> sent = new List<string>(); public readonly Typing t;
            public Desk() { t = new Typing(this); t.Profile("Ape123", 0); }
            public bool Online => online; public string OfflineReason => "Alone.";
            public void SetName(string n) => sent.Add("name " + n); public void SetFur(int f) => sent.Add("fur " + f); public void JoinCode(string c) => sent.Add("join " + c); public void JoinPublic() => sent.Add("public");
            public void Type(string s) { foreach (char c in s) t.Press(c == ' ' ? "SPACE" : c.ToString()); }
        }

        [Test]
        public void AHeadsetOnADeskIsNotBeingWorn()
        {
            var s = new Stillness(); Assert.IsTrue(s.Still(0)); float t = 0; Vector3 at = new Vector3(0.2f, 1.1f, 0.4f); void For(float seconds, Func<float, Vector3> p, Func<float, Vector3> f) { for (float end = t + seconds; t < end; t += 1f / 72) s.See(p(t), f(t).normalized, t); }
            For(1, k => at, k => Vector3.forward); Assert.IsFalse(s.Still(t), "just picked up"); For(1.5f, k => at + Vector3.one * (0.0005f * Mathf.Sin(k * 40)), k => new Vector3(0.0005f * Mathf.Sin(k * 31), 0, 1)); Assert.IsTrue(s.Still(t), "tracking noise is not a head");
            For(4, k => at + new Vector3(0.006f * Mathf.Sin(k * 1.4f), 0.004f * Mathf.Sin(k * 1.9f), 0), k => new Vector3(0.02f * Mathf.Sin(k * 1.1f), 0.01f, 1)); Assert.IsFalse(s.Still(t), "someone standing quietly");
        }

        [Test]
        public void TypingANameOnTheLobbyComputer()
        {
            var d = new Desk(); Assert.AreEqual("Ape123", d.t.name); d.t.Press("CLEAR"); d.Type("BIG  KOKO"); Assert.AreEqual("BIG KOKO", d.t.name); Assert.AreEqual(0, d.sent.Count); d.t.Profile("Ape123", 0); Assert.AreEqual("BIG KOKO", d.t.name, "half-typed names survive other news");
            d.t.Press("DELETE"); d.Type("O"); d.t.Press("ENTER"); CollectionAssert.AreEqual(new[] { "name BIG KOKO" }, d.sent); d.t.Profile("BIG KOKO", 0); Assert.AreEqual(Tone.Good, d.t.tone); d.Type("XXXXXXXXXXXXXXXX"); Assert.AreEqual(16, d.t.name.Length); d.t.Press("CLEAR"); d.t.Press("ENTER"); Assert.AreEqual(Tone.Bad, d.t.tone); Assert.AreEqual(1, d.sent.Count);
            d.Type("RUDE"); d.t.Press("ENTER"); d.t.Profile("Ape777", 0); Assert.AreEqual("Ape777", d.t.name); Assert.AreEqual(Tone.Bad, d.t.tone);
        }

        [Test]
        public void TypingAColourAndACode()
        {
            var d = new Desk(); d.t.Press("COLOR"); d.t.Press("CLEAR"); d.sent.Clear(); d.Type("904"); CollectionAssert.AreEqual(new[] { "fur 1900", "fur 1900", "fur 1904" }, d.sent); d.t.Press("B"); d.Type("7"); d.Type("Q"); CollectionAssert.AreEqual(new[] { 9, 0, 7 }, d.t.rgb);
            d.sent.Clear(); d.t.Press("CODE"); d.Type("AB"); d.t.Press("ENTER"); Assert.AreEqual(0, d.sent.Count); d.Type("- C1"); Assert.AreEqual("ABC1", d.t.code); d.t.Press("ENTER"); CollectionAssert.AreEqual(new[] { "join ABC1" }, d.sent); d.t.Room("ZZZZ", false, 1); Assert.AreEqual("ABC1", d.t.code); d.t.Room("ABC1", false, 3); Assert.AreEqual(Tone.Good, d.t.tone); Assert.AreEqual("", d.t.code);
            d.Type("FULL"); d.t.Press("ENTER"); d.t.Refused("That lobby is full."); Assert.AreEqual("That lobby is full.", d.t.note); d.online = false; d.t.Press("PUBLIC"); Assert.AreEqual("Alone.", d.t.note);
        }

        [Test]
        public void NamesAndCodesAreCleaned()
        {
            Assert.AreEqual("ABC123", Words.Code(" ab-c1 23")); Assert.IsNull(Words.Name("  ")); Assert.IsNull(Words.Name("F.u c-k")); Assert.AreEqual("Koko the 3rd", Words.Name("Koko   the <3rd>")); Assert.IsFalse(Words.CodeAllowed("AB")); Assert.IsTrue(Words.CodeAllowed("MONKE"));
            var r = new Rng(1); for (int i = 0; i < 200; i++) Assert.IsTrue(Words.CodeAllowed(Words.NewCode(r)));
        }

        [Test]
        public void FursLevelsAndLooks()
        {
            var rgb = new int[3]; Catalog.NearestDigits(Catalog.TypedFur(9, 0, 4), rgb); CollectionAssert.AreEqual(new[] { 9, 0, 4 }, rgb); Assert.IsTrue(Catalog.ValidFur(1999)); Assert.IsFalse(Catalog.ValidFur(500)); Assert.AreEqual(1, Catalog.LevelOf(0)); for (int l = 2; l < 40; l++) { Assert.AreEqual(l, Catalog.LevelOf(Catalog.XpFor(l))); Assert.AreEqual(l - 1, Catalog.LevelOf(Catalog.XpFor(l) - 1)); }
            var look = new Look { fur = 1234, hat = "crown", face = "crown", neck = "", back = "backpack" }; Look o = Catalog.Sanitize(look, new[] { "crown" }); Assert.AreEqual("crown", o.hat); Assert.AreEqual("", o.face); Assert.AreEqual("", o.back); Assert.AreEqual(look, Look.Unpack(look.Pack()));
        }

        // ================================================================================================ moving
        /// <summary>How far somebody gets in six seconds who stands up straight, eyes at a real height, and paddles with arms that hang the given distance below the eyes.</summary>
        private static float Paddle(float down, float hz, bool lift)
        {
            var body = new ArmSolver(new MeshWorld(new[] { MeshWorld.Box(new Vector3(0, -0.5f, 0), new Vector3(90, 1, 90), Surface.Carpet, true) }), new ArmTuning()) { facing = Vector3.forward }; var eyes = new Vector3(0, 1.65f, 0); body.Teleport(Vector3.up * 0.75f, 0, eyes); Vector3 from = Vector3.zero;
            for (float t = -1.5f; t < 6; t += 1 / hz)
            {
                HandInput Hand(int i)
                {
                    float c = Mathf.Repeat(t * 1.1f + i * 0.5f, 1), k = Mathf.Clamp01(t * 3); bool pull = c < 0.5f; float z = pull ? 0.36f - 1.3f * c : -0.29f + 1.3f * (c - 0.5f), y = pull || !lift ? -0.04f : 0.14f * Mathf.Sin((c - 0.5f) * 2 * Mathf.PI);
                    return new HandInput { pos = eyes + new Vector3(i == 0 ? -0.21f : 0.21f, y * k - down, z * k), tracked = true };
                }
                body.Fall(1 / hz, body.grounded); body.Step(1 / hz, eyes, Hand(0), Hand(1)); body.Carry(1 / hz); if (t < 0) from = body.head;
            }
            Vector3 way = body.head - from; return new Vector2(way.x, way.z).magnitude;
        }
        /// <summary>The floor of the game is half a metre below the eyes, and hanging arms are longer than that. Hands that start out under the floor have to push like any other.</summary>
        [Test]
        public void SomebodyStandingUpCanMove()
        {
            foreach (float hz in new[] { 72f, 90f, 120f }) foreach (float down in new[] { 0.6f, 0.75f, 0.9f, 1.05f }) { Assert.Greater(Paddle(down, hz, true), 3, $"hands {down} m below the eyes at {hz} Hz"); Assert.Greater(Paddle(down, hz, false), 1, $"never lifting a hand, {down} m below the eyes at {hz} Hz"); }
        }

        private static Vector3 Throw(float rate, float late) { var s = new Swing(); Vector3 p = Vector3.zero; double t = 0; for (; t < 0.5; t += 1 / rate) { if (t > 0.2) p.x += 6 / rate; s.Add(p, t); } for (double e = t + late; t < e; t += 1 / rate) s.Add(p, t); return s.Release(t); }
        [Test]
        public void ThrowsKeepTheirSpeed()
        {
            foreach (float rate in new[] { 36f, 72f, 90f, 120f }) foreach (float late in new[] { 0f, 0.03f, 0.08f }) Assert.AreEqual(6, Throw(rate, late).x, 0.4f, $"{rate} Hz, {late} s late");
            Assert.Less(Throw(72, 0.3f).magnitude, 0.01f);
        }
    }
}
