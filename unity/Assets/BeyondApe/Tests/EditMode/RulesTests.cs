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
            public BeastKind kind; public BeastKind KindOf(int pid) => kind; public readonly List<(Fx k, int n, int about, int onlyTo)> told = new List<(Fx, int, int, int)>(); public readonly List<(int by, int pid, Blow k, Grip g, Vector3 way, int left)> blows = new List<(int, int, Blow, Grip, Vector3, int)>();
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
            public void Torn(int pid, Vector3 at, float yaw, Takedown how, ulong cut, Vector3 swing) => torn.Add((pid, at, yaw));
            public readonly List<(int pid, int by, Vector3 from, Vector3 vel)> flung = new List<(int, int, Vector3, Vector3)>(); public readonly List<(int pid, float speed)> landed = new List<(int, float)>();
            public void Flung(int pid, int by, Vector3 from, Vector3 vel) => flung.Add((pid, by, from, vel));
            public void Landed(int pid, float speed, int health) => landed.Add((pid, speed));
            public void Struck(int by, int pid, Blow k, Grip g, Vector3 at, Vector3 way, int left) => blows.Add((by, pid, k, g, way, left));
            public void Killing(int pid, int monster) => killing.Add(pid);
            public void Died(int pid, int monster, Vector3 at, float wait) { died.Add(pid); fell.Add(at); waits.Add(wait); }
            public void Returned(int pid, int by, Vector3 head, float yaw) { back.Add(pid); backBy.Add(by); moved?.Invoke(pid, head, yaw); }
            public void RoleChanged(GamePlayer p) => roles.Add(p.pid);
            public void MaskReady(int pid, float wait) { }
            public void Escaped(int pid) { }
            public void MonsterAppeared(Monster m) { }
            /// <summary>The sandbox asks for people. There are twelve seats, like in a real lobby.</summary>
            public readonly List<int> seats = new List<int>(), sent = new List<int>(); public readonly List<Monster> gone = new List<Monster>(); public SandFlag flags; public int ghosts; public Action<int, Vector3, float> came;
            public void MonsterGone(Monster m) => gone.Add(m);
            public int Newcomer(Vector3 at, float yaw, BeastKind? k) { for (int i = 1; i <= Catalog.MaxPlayers; i++) if (!seats.Contains(i)) { seats.Add(i); came?.Invoke(i, at, yaw); return i; } return 0; }
            public void Sent(int pid) { seats.Remove(pid); sent.Add(pid); }
            public int found; public void SandChanged(SandFlag f, int g, int d) { found = d; flags = f; ghosts = g; Weight.Pull = (f & SandFlag.Light) != 0 ? Weight.Little : Weight.Normal; }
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

        // ================================================================================================ the power, and what comes with it
        [Test] public void ThePowerFailsForTwoToThreeMinutes([Values(MapId.Yellow, MapId.Pipes, MapId.Baths, MapId.Harvest)] MapId map, [Values(3, 19, 64)] int seed)
        {
            var r = new Run(map, 2, 1, seed); Game g = r.g; r.Wait(170, () => g.Outage); Assert.IsTrue(g.Outage, "it never happened"); float from = g.Time; Assert.GreaterOrEqual(from, 80); int lit = 0; r.Wait(14); for (int z = 0; z < g.power.Length; z++) if (g.Lit(z) > 0.5f) lit++; Assert.AreEqual(0, lit, "something stayed lit");
            r.Wait(200, () => !g.Outage); float took = g.Time - from; Assert.IsFalse(g.Outage, "it never came back"); Assert.GreaterOrEqual(took, Game.ShortOutage - 0.2f); Assert.LessOrEqual(took, Game.LongOutage + 0.2f); Assert.AreEqual(1, r.host.cues.FindAll(c => c.k == Fx.Outage).Count); Assert.AreEqual(1, r.host.cues.FindAll(c => c.k == Fx.Restored).Count);
            for (int z = 0; z < g.power.Length; z++) Assert.AreEqual(g.power[z], g.Lit(z), 1e-4f); r.Wait(140, () => g.Outage); Assert.IsFalse(g.Outage, "there has to be some rest in between");
        }
        [Test] public void ThePowerFailsInHuntsToo()
        {
            TestLevel l = TestLevels.Open(MapId.Sanctuary); var who = new List<(int, string)> { (1, "A"), (2, "B"), (3, "C") }; var h = new Host(); var g = new Game(MapId.Sanctuary, 1, l.nav, l.markers, l.zones, h, 9, who, GameMode.OnePlayer, new[] { 2 }); int k = 0; foreach (Marker m in l.markers) if (m.kind == "spawn" && k < 3) g.Pose(++k, m.pos + Vector3.up * 0.6f, Vector3.forward, Vector3.zero, m.pos, m.pos, 0, false); for (int i = 0; i < 24 * 160 && !g.Outage; i++) g.Tick(1f / 24); Assert.IsTrue(g.Outage); Assert.AreEqual(1, h.cues.FindAll(c => c.k == Fx.Outage).Count); Assert.IsFalse(g.monsters.Exists(m => m is Duplicate));
        }
        [Test] public void AnOutageStaysOutOfTheSandboxAndTheGames()
        {
            TestLevel l = TestLevels.Open(MapId.Yellow); var who = new List<(int, string)> { (1, "A"), (2, "B") }; var g = new Game(MapId.Yellow, 1, l.nav, l.markers, l.zones, new Host(), 9, who, GameMode.Sandbox); for (int i = 0; i < 24 * 400; i++) { g.Tick(1f / 24); Assert.IsFalse(g.Outage); } g.FailNow(); Assert.IsFalse(g.Outage);
        }
        [Test] public void ThePowerDoesNotFailWhileTheLiftIsOnItsWay()
        {
            for (int seed = 1; seed < 6; seed++) { var r = new Run(MapId.Yellow, 1, 0, seed); Yellow(r); bool before = r.g.Outage; int n = r.host.cues.FindAll(c => c.k == Fx.Outage).Count; r.Wait(64, () => r.E(EntityKind.Exit).state == 1); Assert.AreEqual(n, r.host.cues.FindAll(c => c.k == Fx.Outage).Count, "seed " + seed); Assert.IsTrue(before || !r.g.Outage); }
        }

        /// <summary>Three people, two of them together and one far away from both, and nothing else in the building.</summary>
        private static Run Lonely(int seed, out Duplicate d)
        {
            var r = new Run(MapId.Yellow, 3, 1, seed, false); Game g = r.g; foreach (Monster m in g.monsters) m.gone = true; Vector3 home = r.At(2); var luck = new Rng(seed * 31 + 7); Vector3? far = g.Nav.Spot(luck, home, 24, 40, p => !g.Nav.Sees(home, p + Vector3.up * 0.7f), 400); Assert.IsTrue(far.HasValue); r.Warp(1, far.Value + Vector3.up * 0.6f); r.Warp(3, home + Vector3.right * 0.5f); r.Wait(0.3f);
            bool came = false; for (int k = 0; k < 8 && !came; k++) came = g.CopyNow(); Assert.IsTrue(came, "there was nowhere to come from"); d = (Duplicate)g.monsters[g.monsters.Count - 1]; return r;
        }
        [Test] public void TheDuplicateLooksLikeSomebodyWhoIsNotThere([Values(1, 2, 3, 4, 5, 6)] int seed)
        {
            Run r = Lonely(seed, out Duplicate d); Assert.AreEqual(1, d.target); Assert.AreNotEqual(1, d.like); Assert.AreEqual(d.like, d.pose); Assert.IsFalse(d.Unmasked); Assert.IsFalse(r.g.Nav.Sees(r.At(1), d.pos + Vector3.up * 0.8f), "it appeared in plain sight");
        }
        [Test] public void TheDuplicateComesAndStandsByYouAndThenStopsPretending([Values(1, 2, 3, 4)] int seed)
        {
            Run r = Lonely(seed, out Duplicate d); Game g = r.g; r.Wait(60, () => d.state == MonsterState.Stalk || d.Unmasked); Assert.Less(Angle.Flat(d.pos, r.At(1)), 7f); Assert.AreEqual(0, r.host.held.Count); r.Wait(25, () => d.Unmasked); Assert.IsTrue(d.Unmasked, "it only stood there"); Assert.AreEqual(MonsterState.Loom, d.state);
            float t = g.Time; r.Wait(12, () => r.host.held.Count > 0); Assert.AreEqual(1, r.host.held.Count, "it did not get somebody who stood still"); Assert.AreEqual(1, r.host.held[0].pid); Assert.Greater(g.Time - t, 1.2f, "there was no time to understand it"); r.Wait(12, () => r.host.died.Count > 0); Assert.AreEqual(1, r.host.died.Count); r.Wait(40, () => d.Over); Assert.IsTrue(d.Over, "it stayed"); r.Wait(0.2f); Assert.IsTrue(d.gone); Assert.Contains(d, r.host.gone);
        }
        [Test] public void AFriendCanSlapTheDuplicateAway()
        {
            Run r = Lonely(2, out Duplicate d); Game g = r.g; r.Wait(60, () => d.state == MonsterState.Stalk); d.Slapped(1); Assert.IsTrue(d.Unmasked); Assert.AreEqual(MonsterState.Loom, d.state); d.Slapped(1); Assert.AreEqual(MonsterState.Retreat, d.state); r.Wait(2); Assert.IsTrue(d.gone); Assert.AreEqual(0, r.host.held.Count);
        }
        [Test] public void TheDuplicateGivesUpWhenTheRealOneWalksIn()
        {
            Run r = Lonely(3, out Duplicate d); r.Wait(60, () => d.state == MonsterState.Stalk); Vector3 at = d.pos; r.Warp(d.like, at + Vector3.up * 0.6f + (r.At(1) - at).normalized * 0.8f); r.Wait(1); Assert.IsTrue(d.Unmasked);
        }
        [Test] public void AloneInTheBuildingItIsACopyOfYou()
        {
            var r = new Run(MapId.Baths, 1, 1, 8, false); foreach (Monster m in r.g.monsters) m.gone = true; r.Wait(0.3f); Assert.IsTrue(r.g.CopyNow()); var d = (Duplicate)r.g.monsters[r.g.monsters.Count - 1]; Assert.AreEqual(1, d.like); Assert.AreEqual(1, d.target);
        }
        [Test] public void RoughlyOneExpeditionInThreeHasADuplicateAndNoHuntHasOne()
        {
            int came = 0; for (int seed = 1; seed <= 30; seed++) { var r = new Run(MapId.Pipes, 2, 0, seed * 13, false); Vector3 a = r.At(1); r.Warp(2, r.g.Nav.Spot(new Rng(seed), a, 20, 34, p => true, 300).Value + Vector3.up * 0.6f); r.Wait(260, () => { bool d = false; foreach (Monster m in r.g.monsters) if (m is Duplicate) d = true; else m.gone = true; return d; }); if (r.g.monsters.Exists(m => m is Duplicate)) came++; } Assert.Greater(came, 5); Assert.Less(came, 26);
        }
        [Test] public void TheLankDrawsItselfUpBeforeItRuns([Values(0, 1, 2)] int difficulty)
        {
            var r = new Run(MapId.Yellow, 1, difficulty, 11, false); Game g = r.g; r.Wait(90, () => g.monsters.Count > 0); Monster lank = g.monsters[0]; Vector3 c = r.At(1); Vector3? near = g.Nav.Spot(new Rng(4), c, 3.4f, 5, p => g.Nav.Sees(c, p + Vector3.up * 1.8f), 300); Assert.IsTrue(near.HasValue); lank.pos = near.Value; lank.yaw = Angle.Towards(lank.pos, c); float loom = -1, charge = -1;
            r.Wait(30, () => { foreach (var q in r.host.cues) { if (q.k == Fx.Loom && loom < 0) loom = g.Time; if (q.k == Fx.Charge && charge < 0) charge = g.Time; } if (loom < 0) { lank.pos = near.Value; lank.yaw = Angle.Towards(lank.pos, c); } return charge >= 0; }); Assert.GreaterOrEqual(loom, 0, "no warning"); Assert.Greater(charge - loom, 0.85f); Assert.Less(charge - loom, 1.7f);
        }

        [Test]
        public void EveryMapCanBeFinished([Values(MapId.Yellow, MapId.Pipes, MapId.Baths, MapId.Harvest)] MapId map, [Values(0, 2)] int difficulty, [Values(5, 77)] int seed)
        {
            var r = new Run(map, 3, difficulty, seed); Game g = r.g;
            r.Go(1, r.E(EntityKind.Shard)); g.Use(1, r.E(EntityKind.Shard).id); Assert.AreEqual(1, r.E(EntityKind.Shard).state);
            r.Go(2, r.E(EntityKind.Tape)); g.Use(2, r.E(EntityKind.Tape).id); Assert.AreEqual(2, r.E(EntityKind.Tape).state);
            if (map == MapId.Yellow) Yellow(r); else if (map == MapId.Pipes) Pipes(r); else if (map == MapId.Harvest) Harvest(r); else Baths(r);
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

        private static void Harvest(Run r)
        {
            Game g = r.g; Assert.AreEqual(3, g.entities.Count(e => e.kind == EntityKind.Socket)); Assert.AreEqual(2, g.entities.Count(e => e.kind == EntityKind.Lever)); foreach (Entity s in g.entities.Where(e => e.kind == EntityKind.Socket)) Assert.Less(g.Lit(r.level.nav.ZoneAt(s.pos)), 0.3f, "it has to be dark until the fuel is in");
            r.Carry(ItemKind.Canister, EntityKind.Socket); r.Wait(6); foreach (Entity s in g.entities.Where(e => e.kind == EntityKind.Socket)) Assert.Greater(g.Lit(r.level.nav.ZoneAt(s.pos)), 0.5f, "fuel brings the light back");
            Entity a = r.E(EntityKind.Lever, 0), b = r.E(EntityKind.Lever, 1); Assert.Greater(Angle.Flat(a.pos, b.pos), 20, "the bells hang far apart"); r.Go(1, a); g.Use(1, a.id); r.Wait(7.5f); Assert.AreEqual(0, a.state, "one bell falls silent again"); g.Use(1, a.id); r.Go(2, b); g.Use(2, b.id); Assert.AreEqual(3, r.host.goal.stage);
        }

        // ---- the Husk
        /// <summary>One player on the farm who can be put anywhere, look anywhere, and switch a lamp on and off.</summary>
        private sealed class Field
        {
            public readonly Run r = new Run(MapId.Harvest, 1, 1, 8, false); public Husk h; public Vector3 at, look = Vector3.forward; public bool lamp; public Game g => r.g;
            public Field() { at = r.At(1); Wait(30, () => g.monsters.Count > 0); h = (Husk)g.monsters[0]; }
            public void Wait(float s, Func<bool> until = null) { for (float t = 0; t < s && !(until?.Invoke() ?? false); t += 1f / 24) { g.Pose(1, at, look.normalized, Vector3.zero, at, at, 0, lamp); g.Tick(1f / 24); } }
            /// <summary>Somewhere on foot at this distance, with or without a clear view of it.</summary>
            public Vector3 Near(Vector3 p, float from, float to, bool sees) { foreach (int seed in new[] { 4, 5, 6, 7 }) { Vector3? q = r.level.nav.Spot(new Rng(seed), p, from, to, c => r.level.nav.Sees(p + Vector3.up * 2.2f, c + Vector3.up * 0.9f) == sees, 6000); if (q.HasValue) return q.Value + Vector3.up * 0.9f; } throw new AssertionException($"nowhere to stand between {from} and {to} metres from {p}"); }
        }
        [Test] public void EveryPostOnTheFarmLooksOutOverSomething()
        {
            TestLevel l = TestLevels.Open(MapId.Harvest); var poor = new List<string>(); foreach (Marker m in l.markers.Where(m => m.kind == "perch")) { int seen = 0; var dice = new Rng(3); Vector3 eye = m.pos + Vector3.up * 2.2f; for (int i = 0; i < 400; i++) { Vector3? q = l.nav.Spot(dice, m.pos, 3, 14, null, 400); if (q.HasValue && l.nav.Sees(eye, q.Value + Vector3.up * 0.9f)) seen++; } Console.WriteLine($"   post at {m.pos}: {seen} of 400 places in view"); if (seen < 6) poor.Add($"{m.pos}"); } Assert.IsEmpty(poor);
        }
        [Test] public void TheHuskHangsAmongTheScarecrowsUntilALampFindsIt()
        {
            var f = new Field(); Assert.IsTrue(f.h.Still); Assert.IsTrue(((IMonsterWorld)f.g).Posts.Any(p => Angle.Flat(p.pos, f.h.pos) < 0.1f), "it hangs on a post"); f.at = f.Near(f.h.pos, 3.4f, 12, true); f.look = f.h.pos + Vector3.up * 1.8f - f.at; Vector3 was = f.h.pos; f.Wait(40);
            Assert.IsTrue(f.h.Still, "looking at it in the dark does nothing"); Assert.AreEqual(was, f.h.pos, "and it does not move while it is being looked at"); f.lamp = true; f.Wait(6, () => !f.h.Still); Assert.AreEqual(MonsterState.Loom, f.h.state, "a lamp wakes it"); f.Wait(4, () => f.h.state == MonsterState.Chase); Assert.AreEqual(MonsterState.Chase, f.h.state);
        }
        [Test] public void TheHuskLosesYouInTheDark()
        {
            var f = new Field(); f.at = f.Near(f.h.pos, 3.4f, 12, true); f.look = f.h.pos + Vector3.up * 1.8f - f.at; f.lamp = true; f.Wait(9, () => f.h.state == MonsterState.Chase); Assert.AreEqual(MonsterState.Chase, f.h.state); f.lamp = false; f.at = f.Near(f.h.pos, 12, 18, false); f.look = f.at - f.h.pos;
            f.Wait(12, () => f.h.state != MonsterState.Chase); Assert.AreNotEqual(MonsterState.Chase, f.h.state, "no lamp, nothing to follow"); f.Wait(90, () => f.h.Still); Assert.IsTrue(f.h.Still || f.g.players[1].status != PlayerState.Alive, "it goes back to being a scarecrow");
        }
        [Test] public void TheHuskChangesPostsOnlyWhileNobodyLooks([Values(2, 5, 9)] int turn)
        {
            var f = new Field(); Vector3 was = f.h.pos; int moves = 0; float a = 0; bool Seen(Vector3 p) { Vector3 h = p + Vector3.up * 1.7f, to = h - f.at; return to.magnitude < 25 && Vector3.Dot(to.normalized, f.look.normalized) > 0.5f && f.r.level.nav.Sees(f.at, h); }
            for (int i = 0; i < 24 * 200; i++) { a += turn * 0.004f; f.look = Angle.Forward(a); bool old = Seen(was); f.Wait(0.04f); if (Angle.Flat(was, f.h.pos) > 3) { moves++; Assert.IsFalse(old, "it left while somebody was looking"); Assert.IsFalse(Seen(f.h.pos), "it arrived while somebody was looking"); } was = f.h.pos; if (!f.h.Still && f.h.state != MonsterState.Hidden) break; } Assert.Greater(moves, 0, "it never moved");
        }

        // ---- the building itself
        private static readonly Fx[] Alone = { Fx.Whisper, Fx.Phantom, Fx.Breath, Fx.Prints, Fx.Mimic, Fx.Approach }, Frights = { Fx.Flicker, Fx.Blackout, Fx.Whisper, Fx.Phantom, Fx.Knock, Fx.Drag, Fx.Footsteps, Fx.Phone, Fx.Groan, Fx.Splash, Fx.Tannoy, Fx.Gloom, Fx.Approach, Fx.Cross, Fx.Prints, Fx.Mimic, Fx.Faces, Fx.Breath, Fx.Pound };
        /// <summary>A monster that does only what it is told.</summary>
        private sealed class Statue : Monster
        {
            public Statue(IMonsterWorld w, Vector3 at) : base(99, w, at) { } public override MonsterKind Kind => MonsterKind.Lank; public override float Height => 2.5f; public override void Tick(float dt) => Holding(dt, 1);
        }

        [Test]
        public void TheBuildingFrightensPeopleInManyWays([Values(MapId.Yellow, MapId.Pipes, MapId.Baths, MapId.Harvest)] MapId map, [Values(1, 3)] int players)
        {
            var kinds = new HashSet<Fx>(); int told = 0; float time = 0;
            for (int seed = 1; seed < 15; seed++)
            {
                var r = new Run(map, players, 1, seed * 31, false); var dice = new Rng(seed); float move = 0; var idle = new Statue(r.g, r.At(1)) { state = MonsterState.Listen };
                for (int i = 0; i < 24 * 500; i++) { if ((move -= 1f / 24) <= 0) { move = 7; for (int p = 1; p <= players; p++) r.Warp(p, r.level.nav.Spot(dice, null, 0, 0).Value + Vector3.up * 0.6f); } r.g.monsters.Clear(); r.g.monsters.Add(idle); r.Wait(1f / 25); }
                time += 500; Fx last = Fx.None; foreach (var c in r.host.told) { if (System.Array.IndexOf(Frights, c.k) < 0) continue; Assert.IsFalse(c.k == last && c.k >= Fx.Gloom, $"{c.k} twice in a row"); last = c.k; kinds.Add(c.k); told++; if (System.Array.IndexOf(Alone, c.k) >= 0) Assert.Greater(c.onlyTo, 0, $"{c.k} is meant for one player"); if (c.k == Fx.Mimic) { Assert.Greater(players, 1); Assert.AreNotEqual(c.onlyTo, c.about, "nobody hears their own voice"); } }
            }
            Assert.Greater(kinds.Count, 11, string.Join(" ", kinds)); foreach (Fx k in new[] { Fx.Gloom, Fx.Approach, Fx.Cross, Fx.Prints, Fx.Breath, Fx.Pound }) CollectionAssert.Contains(kinds, k); if (map == MapId.Yellow) CollectionAssert.Contains(kinds, Fx.Faces); Assert.AreEqual(players > 1, kinds.Contains(Fx.Mimic)); float every = time / told; Assert.Greater(every, 11); Assert.Less(every, 34);
        }
        [Test]
        public void NothingPretendsWhileSomethingIsReallyAfterSomebody()
        {
            var r = new Run(MapId.Yellow, 1, 2, calm: false); Game g = r.g; r.Wait(30); g.monsters.Clear(); var m = new Statue(g, r.At(1) + Vector3.right * 6) { state = MonsterState.Chase, target = 1 }; g.monsters.Add(m); r.host.cues.Clear();
            for (int i = 0; i < 24 * 90; i++) { g.monsters.Clear(); g.monsters.Add(m); r.Wait(1f / 25); } foreach (var c in r.host.cues) CollectionAssert.DoesNotContain(Frights, c.k);
        }
        [Test]
        public void SomethingThatNobodySeesComesCloserByItself([Values(MapId.Yellow, MapId.Pipes, MapId.Baths, MapId.Harvest)] MapId map)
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
            r.Warp(2, r.At(3)); r.Wait(Game.MaulFor); Assert.AreEqual(PlayerState.Lost, g.players[1].status, "dead is dead"); Assert.AreEqual(MonsterState.Feed, m.state); Entity body = g.entities.First(e => e.kind == EntityKind.Remains); Assert.AreEqual(1, body.value / 10000); Assert.AreEqual(body.pos, r.host.fell[0]);
            float floor = r.level.nav.Height(body.pos.x, body.pos.z); Assert.AreEqual(floor, body.pos.y, 0.03f, "the remains lie on the floor"); Assert.AreEqual(0, r.host.waits[0], "nobody comes back");
            r.calm = true; r.Warp(3, body.pos + Vector3.up * 0.7f); g.Use(3, body.id); r.Wait(40); Assert.AreEqual(PlayerState.Lost, g.players[1].status, "and nobody can change that"); Assert.AreEqual(1, body.state); Assert.IsTrue(g.items.Any(q => q.kind == ItemKind.Body && q.whose == 1 && q.main && q.state == ItemState.Rest), "what is left of them stays");
        }

        [Test]
        public void TheDeadStayDeadAndTheRestPlayOn()
        {
            var r = new Run(MapId.Baths, 2, calm: false); Game g = r.g; r.Wait(16, () => g.monsters.Count > 0); Monster m = g.monsters[0]; r.calm = false; ((IMonsterWorld)g).Grabbed(m, 1); m.victim = 1; m.state = MonsterState.Grab; r.Wait(Game.HoldFor + Game.MaulFor + 0.4f); r.calm = true;
            Assert.AreEqual(PlayerState.Lost, g.players[1].status); Assert.AreEqual(0, r.host.waits[0]); r.Wait(60); Assert.AreEqual(0, r.host.back.Count); Assert.IsFalse(r.host.finished, "the other player plays on"); g.Leave(2); Assert.IsTrue(r.host.finished); Assert.IsFalse(r.host.win);
        }

        [Test]
        public void WhatIsLeftOfSomebodyNeverDisappears()
        {
            // Far more pieces than there is room for: the scraps go, and the biggest part of everybody stays, also of those who have left.
            var r = new Run(MapId.Yellow, 9); Game g = r.g; r.Wait(0.2f); for (int round = 0; round < 5; round++) for (int i = 2; i <= 9; i++) { GamePlayer p = g.players[i]; p.strikes = -1; p.status = PlayerState.Alive; p.end = Takedown.Arms; KillNow(g, p); r.Wait(0.1f); }
            foreach (Item q in g.items) if (q.kind == ItemKind.Body && q.state != ItemState.Used && g.entities[q.remains].kind != EntityKind.Remains) Assert.Fail("a piece of nobody"); int mains = g.items.Count(q => q.kind == ItemKind.Body && q.main && q.state != ItemState.Used); Console.WriteLine($"   {mains} bodies and {g.items.Count(q => q.kind == ItemKind.Body && q.state != ItemState.Used)} pieces lie about after 40 deaths"); Assert.GreaterOrEqual(mains, 24);
            for (int i = 2; i <= 9; i++) { int who = i; Assert.IsTrue(g.items.Any(q => q.kind == ItemKind.Body && q.main && q.whose == who && q.state != ItemState.Used), $"nothing is left of {i}"); } g.Leave(3); r.Wait(1); Assert.IsTrue(g.items.Any(q => q.kind == ItemKind.Body && q.main && q.whose == 3 && q.state != ItemState.Used));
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
            Assert.IsTrue(g.Do(1, SandAct.Beast, 1)); Assert.IsFalse(g.Do(1, SandAct.Beast, 2), "there are only two"); Assert.AreEqual(BeastKind.Skulk, r.g.players.Values.First(p => p.beast).kind); while (g.Do(1, SandAct.Ape, 1)) { } Assert.AreEqual(12, g.players.Count, "twelve seats"); Assert.IsTrue(r.host.told.Any(c => c.k == Fx.Full && c.n == 1));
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
            var r = new SandRun(); Game g = r.g; r.Play(1); Assert.IsFalse(g.Do(1, SandAct.Become, 3), "there are only two"); for (int k = 1; k <= 2; k++) { Assert.IsTrue(g.Do(1, SandAct.Become, k)); Assert.IsFalse(g.Do(1, SandAct.Become, k), "already"); Assert.AreEqual((BeastKind)(k - 1), r.P(1).kind); Assert.IsTrue(r.P(1).beast); }
            Assert.AreEqual(1, g.monsters.Count, "one body at a time"); r.Play(0.6f); g.Do(1, SandAct.Switch, 4); r.Play(0.2f); g.Do(1, SandAct.Become, 1); r.Play(0.6f);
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
        public void NothingFallsOutOfAnyMap()
        {
            var bad = new List<string>(); foreach (MapId map in (MapId[])Enum.GetValues(typeof(MapId)))
            {
                TestLevel l = TestLevels.Open(map); var rand = new Rng(17); Marker[] from = l.markers.Where(m => m.kind == "spawn" || m.kind == "patrol" || m.kind == "toy" || m.kind == "shard" || m.kind == "ring").ToArray(); int n = 0, lost = 0; Weight.Column = null; float[] girths = { 0.05f, 0.12f, 0.17f, 0.28f };
                for (int k = 0; k < 2400; k++)
                {
                    Vector3 at = from[k % from.Length].pos + Vector3.up * 0.35f; if (!l.nav.world.Sweep(at, 0.1f, Vector3.up * 0.6f, 0.2f, out _)) at += Vector3.up * 0.55f; for (int j = 0; j < 3; j++) { Vector3 way = new Vector3(rand.Next() - 0.5f, 0, rand.Next() - 0.5f).normalized * (1 + rand.Next() * 5); if (!l.nav.world.Sweep(at, 0.3f, way, 0.05f, out _)) at += way; }
                    if (l.nav.world.Overlap(at, 0.29f, out _, out _)) continue; n++; Vector3 v = new Vector3(rand.Next() - 0.5f, rand.Next() * 0.9f - 0.2f, rand.Next() - 0.5f).normalized * (3 + rand.Next() * 11); Vector3 end = Game.ThrowPath(l.nav.world, at, v, out _, out _, null, girths[k % 4], 0.5f, 0.75f); if (end.y > -29) continue; lost++; if (lost < 6) bad.Add($"{map} from {at} at {v} size {girths[k % 4]}");
                }
                Console.WriteLine($"   {map}: {lost} of {n} throws left the map");
            }
            Assert.IsEmpty(bad, string.Join("\n", bad));
        }

        /// <summary>A second of a voice: a buzz with two resonances, or a hiss.</summary>
        private static float[] Say(float f1, float f2, float hiss, float loud)
        {
            var o = new float[MouthShape.Rate]; var r = new Rng(5); float a1 = 0, a2 = 0, b1 = 0, b2 = 0, was = 0; for (int i = 0; i < o.Length; i++)
            {
                float t = (float)i / MouthShape.Rate, x = i % 133 == 0 ? 1 : 0, y = 0; float R(float f, float w, ref float p, ref float q, float input) { float k = Mathf.Exp(-Mathf.PI * w / MouthShape.Rate), n = input + 2 * k * Mathf.Cos(2 * Mathf.PI * f / MouthShape.Rate) * p - k * k * q; q = p; p = n; return n; }
                if (f1 > 0) y = R(f1, 90, ref a1, ref a2, x) * 0.6f * f1 / 500 + R(f2, 120, ref b1, ref b2, x) * 0.35f * f2 / 1500; float n0 = r.Next() * 2 - 1; y += (n0 - was) * hiss; was = n0; o[i] = y * loud * (0.8f + 0.2f * Mathf.Sin(t * 9));
            }
            float s = 0; foreach (float v in o) s += v * v; s = Mathf.Sqrt(s / o.Length); for (int i = 0; i < o.Length; i++) o[i] *= 0.09f * loud / s; return o;
        }
        private static (float open, float wide, float moves) Watch(MouthShape m, float[] sound)
        {
            float open = 0, wide = 0, lo = 9, hi = 0; int n = 0; var part = new float[640]; float owed = 0; int at = 0; for (int f = 0; f < 72; f++) { owed += 1 / 72f; while (owed > 0.04f && at + 640 <= sound.Length) { Array.Copy(sound, at, part, 0, 640); at += 640; owed -= 0.04f; m.Hear(part, 640, 0.06f); } m.Step(1 / 72f, true); if (f < 20) continue; open += m.Open; wide += m.Wide; lo = Mathf.Min(lo, m.Open); hi = Mathf.Max(hi, m.Open); n++; }
            return (open / n, wide / n, hi - lo);
        }

        [Test]
        public void MouthsFollowWhatIsSaid()
        {
            var m = new MouthShape(); var ah = Watch(m, Say(730, 1100, 0, 1)); var ee = Watch(m, Say(290, 2300, 0, 1)); var oo = Watch(m, Say(310, 780, 0, 1)); var ss = Watch(m, Say(0, 0, 1, 0.8f)); Console.WriteLine($"   ah {ah}, ee {ee}, oo {oo}, s {ss}");
            Assert.Greater(ah.open, 0.45f, "a loud vowel opens it"); Assert.Less(ss.open, ah.open * 0.6f, "an s nearly shuts it"); Assert.Greater(ee.wide, oo.wide + 0.5f, "ee is wide and oo is round"); Assert.Greater(ah.moves, 0.02f, "it is never quite still");
            for (int f = 0; f < 30; f++) m.Step(1 / 72f, false); Assert.Less(m.Open, 0.03f, "and shut when nobody speaks"); var hush = Watch(m, new float[MouthShape.Rate]); Assert.Less(hush.open, 0.02f, "silence is not talking"); var low = Watch(new MouthShape(), Say(730, 1100, 0, 0.3f)); Assert.Greater(low.open, 0.15f, "a quiet voice moves it too"); Assert.Less(low.open, ah.open);
        }

        private static Item Hand(SandRun r, ItemKind k) { Game g = r.g; Assert.IsTrue(g.Do(1, SandAct.Toy, k - ItemKind.Ball)); for (int n = 0; n < 20 && !g.items.Any(q => q.kind == k && !q.fixture && q.state == ItemState.Rest); n++) r.Play(0.5f); Item i = g.items.Where(q => q.kind == k && !q.fixture && q.state == ItemState.Rest).OrderByDescending(q => q.lands).First(); Vector3 back = r.Spot("spawn").pos - i.pos; back.y = 0; r.me = i.pos + back.normalized * 0.2f + Vector3.up * 0.7f; r.Play(0.2f); Assert.IsTrue(g.Take(1, i.id, 0), $"{k} at {i.pos} can be picked up from {r.me}, it is {i.state}"); r.Play(0.7f); return i; }

        [Test]
        public void ToysCanBeCarriedThrownAndKickedAbout()
        {
            var r = new SandRun(); Game g = r.g; Assert.Greater(g.items.Count(i => i.fixture), 12, "toys are already lying about"); r.Play(1);
            for (ItemKind k = ItemKind.Ball; k <= ItemKind.Melon; k++)
            {
                Item i = Hand(r, k); Assert.AreEqual(1, i.by); Vector3 from = r.me; g.Drop(1, i.id, from, new Vector3(0, 2.5f, 4)); Assert.AreEqual(ItemState.Air, i.state); r.Play(9); Assert.IsTrue(i.state == ItemState.Rest || k >= ItemKind.Keg && i.state == ItemState.Used, $"{k} comes to rest"); Assert.Less(i.pos.y, from.y + 0.5f); Assert.Greater(i.pos.y, -6, $"{k} does not fall through the floor");
            }
            for (int n = 0; n < Game.MostToys + 20; n++) { g.Do(1, SandAct.Toy, n % 4); r.Play(0.35f); } int live = g.items.Count(i => Toys.Is(i.kind) && i.state != ItemState.Used); Console.WriteLine($"   {live} toys at once"); Assert.LessOrEqual(live, Game.MostToys + 6); Assert.IsFalse(g.Do(1, SandAct.Toy, 99)); Assert.IsFalse(g.Do(1, SandAct.Toy, -1));
            g.Do(1, SandAct.Reset, 0); r.Play(0.2f); Assert.IsTrue(g.items.Where(i => Toys.Is(i.kind)).All(i => i.fixture ? i.state == ItemState.Rest && i.pos == i.home : i.state == ItemState.Used), "everything goes back to where it was");
        }

        [Test]
        public void WhatAHandLetsGoOfInsideAWallStaysInTheRoom()
        {
            var r = new SandRun(); Game g = r.g; var world = r.level.nav.world; int tried = 0; for (int k = 0; k < 8; k++) foreach (ItemKind kind in new[] { ItemKind.Ball, ItemKind.Block, ItemKind.Tyre })
            {
                Vector3 way = new Vector3(Mathf.Sin(k * 0.785f), 0, Mathf.Cos(k * 0.785f)), eye = r.Spot("spawn").pos + Vector3.up; if (!world.Sweep(eye, 0, way * 30, 0, out SweepHit h)) continue; g.Do(1, SandAct.Reset, 0); r.me = eye; r.Play(0.1f); Item i = Hand(r, kind); r.me = eye + way * (h.distance - 0.25f); r.Play(0.1f); tried++;
                g.Drop(1, i.id, r.me + way * 0.8f, way * 3); Assert.Less(Vector3.Dot(i.from - eye, way), h.distance, $"{kind} starts on this side of the wall"); r.Play(7); Assert.Greater(i.pos.y, -5, $"{kind} stays in the room");
            }
            Assert.Greater(tried, 12);
        }

        [Test]
        public void AKegGoesUpAndTakesTheOthersAlong()
        {
            var r = new SandRun(); Game g = r.g; Item keg = Hand(r, ItemKind.Keg); g.Do(1, SandAct.Empty, 0); int seen = r.host.cues.Count, up; g.Drop(1, keg.id, r.me, new Vector3(0, 1, 9)); r.Play(5); Assert.IsTrue(r.host.cues.Any(c => c.k == Fx.Boom), "thrown hard it goes up"); Assert.AreEqual(ItemState.Used, keg.state); Assert.AreEqual(PlayerState.Alive, r.P(1).status, "players are thrown, never killed"); up = r.host.cues.Count(c => c.k == Fx.Boom); Console.WriteLine($"   {up} went up"); Assert.Greater(r.host.cues.Count, seen);
            keg = Hand(r, ItemKind.Keg); g.Drop(1, keg.id, r.me + Vector3.down * 0.3f, Vector3.zero); r.Play(2); Assert.AreEqual(ItemState.Rest, keg.state, "putting it down is safe"); Assert.AreEqual(up, r.host.cues.Count(c => c.k == Fx.Boom));
        }

        [Test]
        public void TheWindCarriesThingsUpTheShaft()
        {
            var r = new SandRun(); Marker w = r.Spot("wind"); Assert.IsNotNull(Weight.Column); try
            {
                Vector3 at = w.pos + Vector3.up * 2; Game.ThrowPath(r.level.nav.world, at, Vector3.zero, out float up, out _); Weight.Column = null; Game.ThrowPath(r.level.nav.world, at, Vector3.zero, out float down, out _); Assert.Greater(up, down * 1.5f, "it is held up"); Weight.Column = new Wind { foot = w.pos, wide = w.size.x, high = w.size.y };
                Vector3 p = w.pos + Vector3.up * 1.2f, v = Vector3.zero; float top = 0; for (int i = 0; i < 12 * 90; i++) { v += (Vector3.down * 9.81f + Weight.Lift(p, v, 1)) / 90f; p += v / 90f; top = Mathf.Max(top, p.y - w.pos.y); } Console.WriteLine($"   the wind lifts a player to {top:0.0} of {w.size.y:0.0} m"); Assert.Greater(top, w.size.y * 0.6f); Assert.Less(top, w.size.y + 3);
            }
            finally { Weight.Column = null; }
        }

        [Test]
        public void TheClimbIsTimedAndTheHiddenDucksCount()
        {
            var r = new SandRun(); Game g = r.g; List<Marker> rings = r.level.markers.Where(m => m.kind == "ring").ToList(); Assert.AreEqual(9, rings.Count); r.me = rings[8].pos; r.Play(0.5f); Assert.AreEqual(0, g.best[1], "the last ring alone is not a climb");
            foreach (Marker m in rings) { r.me = m.pos; r.Play(1); } Assert.Greater(g.best[1], 700); Assert.Less(g.best[1], 1100); int first = g.best[1]; foreach (Marker m in rings) { r.me = m.pos; r.Play(2); } Assert.AreEqual(first, g.best[1], "a slower one does not count"); foreach (Marker m in rings) { r.me = m.pos; r.Play(0.5f); } Assert.Less(g.best[1], first);
            for (int i = 0; i < Game.Ducks; i++) { r.me = r.level.markers.First(m => m.kind == "spawn").pos + Vector3.up; r.Play(0.1f); Assert.IsFalse(g.Do(1, SandAct.Duck, i), "too far away"); r.me = r.level.markers.Where(m => m.kind == "goldduck").ElementAt(i).pos + Vector3.up * 0.5f; r.Play(0.1f); Assert.IsTrue(g.Do(1, SandAct.Duck, i), $"duck {i}"); Assert.IsFalse(g.Do(1, SandAct.Duck, i), "only once"); }
            Assert.AreEqual((1 << Game.Ducks) - 1, g.Found); r.Play(5); Assert.IsTrue(r.host.cues.Any(c => c.k == Fx.DuckRain)); Assert.Greater(g.items.Count(i => i.kind == ItemKind.Duck && !i.fixture && i.state != ItemState.Used), 8, "it rains ducks"); r.Play(95); Assert.AreEqual(0, g.Found, "and then they hide again");
            g.Leave(1); Assert.AreEqual(0, g.best[1], "a time leaves with its player");
        }

        [Test]
        public void TheMoodsOfTheSandboxDiffer()
        {
            float[] far = new float[4]; int hits = 0; for (int seed = 1; seed <= 4; seed++) for (int m = 0; m < 4; m++)
            {
                var r = new SandRun(seed); Game g = r.g; g.Do(1, SandAct.Ghost, 0); r.me = r.Spot("spawn", 5).pos + Vector3.up * 0.7f; r.Play(0.1f); g.Do(1, SandAct.Ape, m); Stray s = r.strays[0]; Vector3 was = s.pos; r.Play(12, () => { far[m] += Angle.Flat(s.pos, was) / 4; was = s.pos; }); if (m != 3) continue;
                g.Do(1, SandAct.Monster, 0); r.host.cues.Clear(); r.Play(25); hits += r.host.cues.Count(c => c.k is Fx.Smack or Fx.Shatter);
            }
            Console.WriteLine($"   metres in 12 s: stand {far[0]:0.0}, wander {far[1]:0.0}, flee {far[2]:0.0}, fight {far[3]:0.0}; fighters hit something {hits} times"); Assert.Less(far[0], 0.5f); Assert.Greater(far[1], 4); Assert.Greater(hits, 0, "a fighter fights");
        }

        [Test]
        public void EveryHuntEndsAndEitherSideCanWin([Values(MapId.Sanctuary, MapId.Yellow, MapId.Pipes, MapId.Baths)] MapId map, [Values(GameMode.OnePlayer, GameMode.TwoPlayers, GameMode.Infection, GameMode.Shapeshifter)] GameMode mode)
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
            Assert.AreEqual(Takedown.Waist, Takedowns.From(Grip.Waist, Grip.Chest)); Assert.AreEqual(Takedown.Open, Takedowns.From(Grip.Chest, Grip.Chest), "from the front the ribs open"); Assert.AreEqual(Takedown.Split, Takedowns.From(Grip.Back, Grip.Back)); Assert.AreEqual(Takedown.Through, Takedowns.From(Grip.None, Grip.Steel)); Assert.AreEqual(Takedown.Through, Takedowns.From(Grip.SteelBack, Grip.None)); Assert.AreEqual(Takedown.Slam, Takedowns.From(Grip.None, Grip.Chest)); Assert.AreEqual(Takedown.Slam, Takedowns.From(Grip.None, Grip.None)); Assert.AreEqual(Takedown.Open, Takedowns.From(Grip.Chest, Grip.Steel), "a blade in the front, and a hand"); Assert.AreEqual(Takedown.Head, Takedowns.From(Grip.Head, Grip.Steel)); Assert.AreEqual(Takedown.Waist, Takedowns.From(Grip.Waist, Grip.Steel));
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
            All(Game.Head + 2); Assert.IsFalse(g.Pull(1), "nobody to pull"); Assert.IsTrue(g.Seize(1, 2, Grip.Chest, Grip.Waist)); Assert.AreEqual((2, Grip.Chest, Grip.Waist), r.host.held[0]); Assert.IsFalse(g.Pull(1), "too soon");
            All(Game.Early + 0.1f); Assert.AreEqual(PlayerState.Held, g.players[2].status, "nothing happens by itself"); Assert.IsFalse(g.Pull(3)); Assert.IsTrue(g.Pull(1)); Assert.IsFalse(g.Pull(1), "only once"); Assert.AreEqual(1, r.host.torn.Count);
            All(Takedowns.After + 0.2f); Assert.AreEqual(PlayerState.Lost, g.players[2].status); Entity e = g.entities.Last(x => x.kind == EntityKind.Remains); Assert.AreEqual((int)Takedown.Waist, e.index); Assert.AreEqual(r.host.torn[0].at, e.pos, "everybody was told the right place"); Assert.AreEqual(r.host.torn[0].yaw, e.yaw);
            // The player who is the monster leaves at the worst moment.
            All(3); Assert.IsTrue(g.Seize(1, 3, Grip.Head, Grip.Chest)); All(Game.Early + 0.1f); Assert.IsTrue(g.Pull(1)); Assert.AreEqual(2, r.host.torn.Count); int saved = r.host.saved.Count; g.Leave(1); All(Takedowns.After + 0.2f); Assert.AreEqual(saved, r.host.saved.Count, "nobody is put back together");
            var s = Quiet(GameMode.TwoPlayers, 4, 2); s.Play(Game.Head + 1, () => { for (int i = 1; i <= 4; i++) Stand(s, i, a + Vector3.right * (i * 0.8f), Vector3.right); }); Assert.IsTrue(s.g.Seize(2, 3, (Grip)77, Grip.None), "nonsense from the network does no harm"); Assert.LessOrEqual((int)s.g.players[3].end, Takedowns.Count - 1); s.g.Leave(2); Assert.AreEqual(PlayerState.Alive, s.g.players[3].status); Assert.AreEqual(Grip.None, s.g.players[3].gripL);
        }

        [Test]
        public void TheSecondHandChangesHowItEnds()
        {
            var r = Quiet(GameMode.OnePlayer, 4); Game g = r.g; Vector3 a = r.level.markers.First(m => m.kind == "spawn").pos + Vector3.up * 0.7f; void All(float s) => r.Play(s, () => { Stand(r, 1, a + Vector3.up * 0.4f, Vector3.right); Stand(r, 2, a + Vector3.right * 1.2f, Vector3.left); Stand(r, 3, a + Vector3.forward * 1.2f, Vector3.back); Stand(r, 4, a + Vector3.forward * 1.4f, Vector3.back); });
            All(Game.Head + 2); Assert.IsFalse(g.Regrip(1, Grip.Head, Grip.Chest), "holding nobody"); Assert.IsTrue(g.Seize(1, 2, Grip.None, Grip.Chest)); Assert.AreEqual(Takedown.Slam, g.players[2].end); Assert.IsFalse(g.Regrip(3, Grip.Head, Grip.Chest), "not a monster");
            Assert.IsTrue(g.Regrip(1, Grip.ArmL, Grip.Chest)); Assert.AreEqual(Takedown.ArmL, g.players[2].end); Assert.AreEqual((2, Grip.ArmL, Grip.Chest), r.host.held.Last(), "everybody hears of it");
            Assert.IsFalse(g.Regrip(1, Grip.Head, Grip.Chest), "a hand that has something does not change its mind"); Assert.IsTrue(g.Regrip(1, Grip.None, Grip.Chest), "one of two hands lets go"); Assert.AreEqual((Grip.None, Grip.Chest), (g.players[2].gripL, g.players[2].gripR)); Assert.AreEqual(PlayerState.Held, g.players[2].status, "the other still has them"); Assert.IsFalse(g.Regrip(1, Grip.None, Grip.None), "opening the last hand is a throw, not this"); Assert.IsTrue(g.Regrip(1, Grip.ArmL, Grip.Chest), "and the first can take hold again"); All(Game.Early); Assert.IsTrue(g.Pull(1)); int told = r.host.held.Count; Assert.IsFalse(g.Regrip(1, Grip.Head, Grip.Chest), "it has happened"); Assert.AreEqual(told, r.host.held.Count); Assert.AreEqual(Takedown.ArmL, g.players[2].end);
        }

        [Test]
        public void WhateverTheNetworkSaysTheyFallWithinReach()
        {
            var r = Quiet(GameMode.OnePlayer, 4); Game g = r.g; Vector3 a = r.level.markers.First(m => m.kind == "spawn").pos + Vector3.up * 0.7f; bool lost = false; void All(float s) => r.Play(s, () => { Stand(r, 1, a + Vector3.up * 0.4f, Vector3.right); Stand(r, 2, a + Vector3.right * (lost ? 9 : 1.2f), Vector3.left); });
            All(Game.Head + 2); Assert.IsTrue(g.Seize(1, 2, Grip.Chest, Grip.Head)); lost = true; All(Game.Early + 0.1f); Assert.IsTrue(g.Pull(1)); Assert.AreEqual(1, r.host.torn.Count); Vector3 d = r.host.torn[0].at - a; d.y = 0; Assert.Less(d.magnitude, 3.2f);
        }

        [Test]
        public void PiecesComeToRestOnTheFloor([Values(MapId.Yellow, MapId.Pipes, MapId.Baths, MapId.Sanctuary)] MapId map)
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
            All(1); Assert.IsTrue(g.Seize(1, 2)); Assert.IsTrue(g.Fling(1, wall * 14 + Vector3.up)); All(3); Assert.AreEqual(1, r.host.died.Count, "a wall at full speed"); Assert.AreEqual(PlayerState.Lost, g.players[2].status); Assert.AreEqual(1, g.players[1].kills); Assert.IsTrue(r.host.cues.Any(c => c.k == Fx.Feat && c.n / 256 == (int)Feat.Splat)); Assert.Greater(g.players[1].style, 0);
            // Somebody who is almost done for does not get up from a fall that a fresh one walks away from.
            far = a + Vector3.right * 1.2f; All(0.1f); Assert.IsTrue(g.Seize(1, 3)); g.players[3].health = 30; Assert.IsTrue(g.Fling(1, wall * 7 + Vector3.up)); far = a + Vector3.right * 30; All(2.5f); Assert.AreEqual(2, r.host.died.Count); Assert.AreEqual(PlayerState.Lost, g.players[3].status);
        }

        [Test]
        public void AFlyingApeKnocksOthersDown()
        {
            var r = Quiet(GameMode.OnePlayer, 4); Game g = r.g; Vector3 a = r.level.markers.First(m => m.kind == "spawn").pos + Vector3.up * 0.7f, way = Vector3.right; float open = 0; for (int i = 0; i < 24; i++) { Vector3 d = Angle.Forward(i * 0.2618f); float l = r.level.world.Sweep(a, 0.3f, d * 9, 0, out SweepHit h) ? h.distance : 9; if (l > open) { open = l; way = d; } } Assert.Greater(open, 3);
            void All(float s) => r.Play(s, () => { Stand(r, 1, a, way); if (g.players[2].toss == null) Stand(r, 2, a + way, -way); Stand(r, 3, a + way * 2.4f, -way); Stand(r, 4, a - way * 3, way); }); All(Game.Head + 2); Assert.IsTrue(g.Seize(1, 2)); Assert.IsTrue(g.Fling(1, way * 7 + Vector3.up * 1.5f)); All(0.6f);
            Assert.IsTrue(r.host.cues.Any(c => c.k == Fx.Bowl)); Assert.Greater(g.players[3].shakenUntil, g.Time); Assert.Less(g.players[3].health, Game.Whole); Assert.LessOrEqual(g.players[4].shakenUntil, 0); Assert.IsTrue(r.host.cues.Any(c => c.k == Fx.Feat && c.n / 256 == (int)Feat.Bowling));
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
            var r = new Run(MapId.Yellow, 3); Game g = r.g; r.Wait(16, () => g.monsters.Count > 0); foreach (Monster m in g.monsters) m.pos = new Vector3(-90, 0, -90); GamePlayer p = g.players[2]; Vector3 home = r.At(2); for (int i = 0; i < 40; i++) { int was = g.items.Count(q => q.kind == ItemKind.Body && q.state != ItemState.Used); p.strikes = -1; KillNow(g, p); r.Wait(0.2f); Assert.AreEqual(PlayerState.Dead, p.status); Assert.AreEqual(1 + (p.end is Takedown.Slam or Takedown.Open or Takedown.Through ? 0 : p.end == Takedown.Arms ? 2 : 1), g.items.Count(q => q.kind == ItemKind.Body && q.state != ItemState.Used)); p.strikes = 0;
                Item body = g.items.First(q => q.kind == ItemKind.Body && q.main && q.state != ItemState.Used); Entity e = p.remains; r.Warp(1, body.pos + Vector3.up * 0.3f); r.Wait(0.1f); Assert.IsTrue(g.Take(1, body.id, 0)); Assert.AreEqual(3, e.state, "not while somebody carries it"); g.Use(1, e.id); Assert.AreEqual(PlayerState.Dead, p.status); Vector3 to = r.At(3) + Vector3.up * 0.2f; r.Warp(1, to); r.Wait(0.1f); g.Drop(1, body.id, to, Vector3.zero); r.Wait(1.5f); Assert.AreEqual(0, e.state); Assert.AreEqual(body.pos, e.pos); g.Use(1, e.id); Assert.AreEqual(PlayerState.Alive, p.status, "called back"); Assert.AreEqual(0, g.items.Count(q => q.kind == ItemKind.Body && q.state != ItemState.Used), "whole again"); }
            Assert.Less(g.items.Count(q => q.kind == ItemKind.Body), 4, "places are used again"); Assert.LessOrEqual(g.entities.Count(q => q.kind == EntityKind.Remains), 2);
        }
        /// <summary>The end of somebody, without waiting for a monster.</summary>
        private static void KillNow(Game g, GamePlayer p) => g.Finish(p.pid);

        private static HuntRun Quiet(GameMode mode, int people, int beasts = 1) { var r = new HuntRun(MapId.Yellow, mode, people, beasts, 3); r.strays.Clear(); return r; }
        // ================================================================================================ the Sanctuary
        private static HuntRun Park(GameMode mode = GameMode.OnePlayer, int people = 3, BeastKind kind = BeastKind.Howler) { var r = new HuntRun(MapId.Sanctuary, mode, people, 1, 3); r.strays.Clear(); r.g.players[1].kind = kind; return r; }
        private static Vector3 Out(Entity e, float x, float z, float up = 0.7f) { float s = Mathf.Sin(e.yaw), c = Mathf.Cos(e.yaw); return e.pos + new Vector3(x * c + z * s, up, -x * s + z * c); }

        [Test]
        public void DoorsAreShutSmashedAndCrawledUnder()
        {
            var r = Park(); Game g = r.g; var gates = g.entities.Where(e => e.kind == EntityKind.Gate).ToList(); Assert.Greater(gates.Count, 20); foreach (Entity e in gates) { Assert.Greater(e.size.x, 1, "a doorway has a width"); Assert.Greater(e.size.y, 2, "and a height"); }
            Entity door = gates.First(e => e.value == Gates.Door && e.state == Gates.Open), boards = gates.First(e => e.value == Gates.Boards); Assert.AreEqual(Gates.Shut, boards.state); Vector3 beast = Out(door, 0, -1.1f, 1.1f), ape = Out(door, 0, 0.9f), far = Out(door, 0, 5); void All(float s) => r.Play(s, () => { Stand(r, 1, beast, Vector3.forward); Stand(r, 2, ape, Vector3.forward); Stand(r, 3, far, Vector3.forward); });
            All(Game.Head + 1); g.Use(3, door.id); Assert.AreEqual(Gates.Open, door.state, "out of reach"); g.Use(1, door.id); Assert.AreEqual(Gates.Open, door.state, "a monster has no use for handles"); Assert.IsNull(g.Barred(beast, ape)); g.Use(2, door.id); Assert.AreEqual(Gates.Shut, door.state); Assert.AreSame(door, g.Barred(beast, ape)); g.Use(2, door.id); Assert.AreEqual(Gates.Shut, door.state, "not twice in one moment"); All(0.6f); g.Use(2, door.id); Assert.AreEqual(Gates.Open, door.state);
            All(0.6f); ape = Out(door, 0, 0.1f); All(0.1f); g.Use(2, door.id); Assert.AreEqual(Gates.Open, door.state, "somebody is standing in it"); Assert.IsTrue(r.host.told.Any(c => c.k == Fx.Latch && c.onlyTo == 2)); ape = Out(door, 0, 0.9f); All(0.1f); g.Use(2, door.id); Assert.AreEqual(Gates.Shut, door.state); g.Use(2, boards.id); Assert.AreEqual(Gates.Shut, boards.state);
            Assert.IsFalse(g.Batter(2, door.id, Blow.Fist, 6, door.pos), "an ape cannot break it"); Assert.IsFalse(g.Batter(1, door.id, Blow.Fist, 0.8f, door.pos), "leaning on it does nothing"); Assert.IsFalse(g.Batter(1, door.id, Blow.Blade, 6, door.pos), "it has no blade"); Assert.IsFalse(g.Batter(1, boards.id, Blow.Fist, 6, boards.pos), "the other side of the park"); float health = g.players[2].health; int blows = 0; while (door.state == Gates.Shut && blows < 9) { Assert.IsTrue(g.Batter(1, door.id, Blow.Fist, 6, door.pos + Vector3.up)); Assert.IsFalse(g.Batter(1, door.id, Blow.Fist, 6, door.pos), "one blow at a time"); blows++; All(1); }
            Assert.AreEqual(Gates.Gone, door.state); Assert.That(blows, Is.InRange(2, 3)); Assert.Less(g.players[2].health, health, "whoever leaned against it feels it"); Assert.AreEqual(PlayerState.Alive, g.players[2].status); Assert.IsTrue(r.host.cues.Any(c => c.k == Fx.Splinter)); g.Use(2, door.id); Assert.AreEqual(Gates.Gone, door.state, "there is no door any more"); Assert.IsNull(g.Barred(beast, ape));
            // A new round has all of its doors, and the way through the old one costs nothing extra.
            var again = Park(); Assert.IsTrue(again.g.entities.Where(e => e.kind == EntityKind.Gate).All(e => e.state != Gates.Gone && e.turn == 0));
        }

        [Test]
        public void TheLightsCanBeTornOutAndMended()
        {
            var r = Park(); Game g = r.g; var boxes = g.entities.Where(e => e.kind == EntityKind.Fusebox).ToList(); Assert.AreEqual(5, boxes.Count); foreach (Entity e in boxes) Assert.IsTrue(r.level.zones.Any(z => z.id == e.value), "it feeds a place that exists");
            Entity b = boxes[0]; Vector3 at = Out(b, 0, -0.6f, 0); void All(float s) => r.Play(s, () => { Stand(r, 1, at + Vector3.up * 0.4f, Vector3.forward); Stand(r, 2, at, Vector3.forward); Stand(r, 3, at + Vector3.right * 30, Vector3.forward); }); All(Game.Head + 1); Assert.AreEqual(1, g.power[b.value]); g.Use(2, b.id, 0.1f); Assert.AreEqual(0, b.turn, "nothing to mend");
            Assert.IsTrue(g.Batter(1, b.id, Blow.Fist, 5, b.pos)); Assert.AreEqual(1, b.state); Assert.Less(g.power[b.value], 0.1f); All(0.2f); Assert.IsFalse(g.Batter(1, b.id, Blow.Fist, 5, b.pos), "it is out already"); for (int i = 0; i < 50; i++) g.Use(2, b.id, 1); Assert.AreEqual(1, b.state, "it cannot be hurried"); Assert.Less(b.turn, 0.2f); g.Use(1, b.id, 1); g.Use(3, b.id, 1);
            float t = 0; while (b.state == 1 && t < 12) { All(0.1f); g.Use(2, b.id, 0.05f); t += 0.1f; } Assert.AreEqual(0, b.state); Assert.AreEqual(1, g.power[b.value]); Assert.That(t, Is.InRange(Gates.Repair - 0.5f, Gates.Repair + 1.5f)); Assert.IsTrue(r.host.cues.Any(c => c.k == Fx.Mended));
        }

        [Test]
        public void OnlyAMonsterCanThrowWhatIsHeavy()
        {
            var r = Park(); Game g = r.g; var heavy = g.items.Where(i => Gates.Heavy(i.kind)).ToList(); Assert.AreEqual(20, heavy.Count); Item crate = heavy.First(i => i.kind == ItemKind.Crate && r.level.nav.Sees(i.pos + Vector3.up * 0.7f, i.pos + new Vector3(-5, 0.7f, 0))); Vector3 home = crate.pos, at = home + new Vector3(0.7f, 0.9f, 0), mark = home + Vector3.left * 4 + Vector3.up * 0.7f;
            void All(float s) => r.Play(s, () => { Stand(r, 1, at, Vector3.left); Stand(r, 2, mark, Vector3.right); Stand(r, 3, at + Vector3.forward * 0.4f, Vector3.left); }); All(Game.Head + 1); Assert.IsFalse(g.Take(3, crate.id, 0), "far too heavy for an ape"); Assert.IsTrue(g.Take(1, crate.id, 1)); Assert.IsFalse(g.Take(1, heavy.First(i => i != crate).id, 0), "out of reach"); float health = g.players[2].health;
            g.Drop(1, crate.id, at + Vector3.left * 0.4f, new Vector3(-30, 2, 0)); All(0.1f); All(2); Assert.Less(g.players[2].health, health, "it hits whoever is in the way"); Assert.AreEqual(ItemState.Used, crate.state, "matchwood"); Assert.IsTrue(r.host.cues.Any(c => c.k == Fx.Crash && c.n >= 1000)); at += Vector3.right * 20; mark += Vector3.left * 20; All(45); Assert.AreEqual(ItemState.Rest, crate.state, "another one where it stood"); Assert.AreEqual(home, crate.pos);
        }

        private static void Stand(HuntRun r, int pid, Vector3 at, Vector3 look, bool torch = false) => r.g.Pose(pid, at, look, Vector3.zero, at + Vector3.left * 0.1f, at + Vector3.right * 0.1f, 0, torch);
        [Test]
        public void NobodyGetsOutOfAMonstersHands()
        {
            var r = Quiet(GameMode.OnePlayer, 4); Game g = r.g; Vector3 a = r.level.markers.First(m => m.kind == "spawn").pos + Vector3.up * 0.7f; float x = 1.2f, wave = 0; void All(float s) => r.Play(s, () => { Stand(r, 1, a + Vector3.up * 0.4f, Vector3.right); Vector3 h = a + Vector3.right * x, w = Vector3.up * (Mathf.Sin(g.Time * 14) * wave); g.Pose(2, h, Vector3.left, Vector3.zero, h + w, h - w, 0, false); Stand(r, 3, a + Vector3.forward * 1.2f, Vector3.back); Stand(r, 4, a + Vector3.forward * 1.4f, Vector3.back); });
            All(1); Assert.IsFalse(g.Seize(1, 2), "still changing"); All(Game.Head + 1); Assert.IsFalse(g.Seize(2, 3), "survivors cannot seize"); Assert.IsFalse(g.CanMask(1), "no disguises in this mode");
            x = 2.1f; All(0.1f); Assert.IsFalse(g.Seize(1, 2, Grip.None, Grip.Chest), "its hand is nowhere near them"); x = 1.2f; All(0.1f); for (Grip k = Grip.Head; k <= Grip.HipR; k++) { Assert.IsTrue(g.Seize(1, 2, Grip.None, k), k + ""); Assert.AreEqual(k, r.host.held.Last().r); Assert.IsTrue(g.Release(1)); All(1.2f); Assert.AreEqual(PlayerState.Alive, g.players[2].status, "put down, not thrown"); }
            Assert.IsTrue(g.Seize(1, 2, Grip.None, Grip.Back)); Assert.AreEqual(PlayerState.Held, g.players[2].status); Assert.IsFalse(g.Seize(1, 3), "one at a time"); wave = 0.3f; float from = g.Time; All(Game.Keeps - 1); Assert.AreEqual(PlayerState.Held, g.players[2].status, "waving their arms gets nobody out"); Assert.AreEqual(Game.Whole, g.players[2].health, "holding hurts nobody");
            // Running does not help either: the host knows where the hands are that have them.
            x = 9; All(0.2f); Assert.Less((g.players[2].prey.head - g.players[1].prey.head).magnitude, 1.4f, "they are where they are held"); Assert.AreEqual(PlayerState.Held, g.players[2].status);
            for (int i = 0; i < 90 && g.players[2].status == PlayerState.Held; i++) All(1f / 30); Assert.AreEqual(PlayerState.Dying, g.players[2].status, "and it does not go on for ever"); Assert.AreEqual(Game.Keeps, g.Time - from, 0.3f); All(Game.MaulFor + 0.3f); Assert.AreEqual(PlayerState.Lost, g.players[2].status);
        }

        [Test]
        public void NobodyCanFightThePlayerWhoIsTheMonster()
        {
            var r = Quiet(GameMode.OnePlayer, 4); Game g = r.g; Vector3 a = r.level.markers.First(m => m.kind == "spawn").pos + Vector3.up * 0.7f; void All(float s) => r.Play(s, () => { Stand(r, 1, a + Vector3.up * 0.4f, Vector3.right); Stand(r, 2, a + Vector3.right * 1.2f, Vector3.left); Stand(r, 3, a + Vector3.forward * 1.2f, Vector3.back); Stand(r, 4, a + Vector3.forward * 1.4f, Vector3.back); });
            All(Game.Head + 1); Assert.IsTrue(g.Seize(1, 2, Grip.Chest, Grip.Head)); int body = g.players[1].body.id; for (int i = 0; i < 5; i++) { g.Hit(3, body, 6); foreach (Blow k in new[] { Blow.Fist, Blow.Shove, Blow.Blade, Blow.Slam, Blow.Stab }) Assert.IsFalse(g.Strike(3, 1, k, Grip.Head, Vector3.right * 6, a)); All(0.3f); } Assert.IsFalse(g.Slam(3, 6, a, Vector3.up)); Assert.AreEqual(PlayerState.Held, g.players[2].status); Assert.IsFalse(g.players[1].body.Stunned);
            // A bottle in its face is a noise and nothing else, and so is what is left of a friend.
            Item b = g.items.First(i => i.kind == ItemKind.Bottle); b.pos = a + Vector3.forward * 1.2f; Assert.IsTrue(g.Take(3, b.id, 0)); g.Drop(3, b.id, a + Vector3.forward * 1.2f, (Vector3.back + Vector3.up * 0.35f) * 8); All(0.4f); Assert.IsFalse(g.players[1].body.Stunned); Assert.AreEqual(PlayerState.Held, g.players[2].status, "it does not even let go"); All(0.6f); Assert.IsTrue(g.Pull(1)); All(1); Item head = g.items.First(i => i.kind == ItemKind.Body && i.state == ItemState.Rest); head.pos = a + Vector3.forward * 1.2f; Assert.IsTrue(g.Take(3, head.id, 0)); g.Drop(3, head.id, a + Vector3.forward * 1.2f, (Vector3.back + Vector3.up * 0.35f) * 7); All(0.5f); Assert.IsFalse(g.players[1].body.Stunned);
            g.Leave(1); Assert.IsTrue(r.host.finished); Assert.IsTrue(r.host.win, "no monster left");
        }

        [Test]
        public void WhereAPunchLandsMatters()
        {
            Game g = Den(BeastKind.Howler, a => new[] { a + Vector3.up * 0.4f, a + Vector3.right * 1.2f, a + Vector3.forward * 1.2f, a + Vector3.forward * 4 }, out HuntRun r, out Action<float> pass); GamePlayer q = g.players[2]; Vector3 at = q.prey.head + Vector3.down * 0.2f; bool Punch(Grip k, float v, int who = 2, Blow b = Blow.Fist) => g.Strike(1, who, b, k, Vector3.right * v, at);
            Assert.IsFalse(Punch(Grip.Chest, 1), "a touch is not a punch"); Assert.IsFalse(Punch(Grip.None, 5)); Assert.IsFalse(Punch((Grip)99, 5)); Assert.IsFalse(Punch(Grip.Chest, 5, 4), "out of reach"); Assert.IsFalse(Punch(Grip.Chest, 5, 2, Blow.Blade), "it has no blade"); Assert.AreEqual(Game.Whole, q.health);
            var harm = new Dictionary<Grip, float>(); foreach (Grip k in new[] { Grip.Head, Grip.Chest, Grip.ArmL, Grip.HipR }) { q.health = Game.Whole; Assert.IsTrue(Punch(k, 5)); Assert.IsFalse(Punch(k, 5), "an arm has to come back first"); harm[k] = Game.Whole - q.health; Assert.AreEqual(k, r.host.blows.Last().g); Assert.AreEqual(Mathf.CeilToInt(q.health), r.host.blows.Last().left); pass(1); }
            Assert.Greater(harm[Grip.Head], harm[Grip.Chest]); Assert.Greater(harm[Grip.Chest], harm[Grip.HipR]); Assert.Greater(harm[Grip.HipR], harm[Grip.ArmL]); q.health = Game.Whole; Assert.IsTrue(Punch(Grip.Chest, 1.9f, 2, Blow.Shove)); Assert.AreEqual(Game.Whole, q.health, "a shove hurts nobody"); Assert.Greater(r.host.blows.Last().way.magnitude, 1.5f, "but it moves them");
            Assert.IsTrue(Punch(Grip.Chest, 1e9f)); Assert.LessOrEqual(r.host.blows.Last().way.magnitude, 8, "nobody is hit into orbit"); Assert.Greater(q.health, 40); pass(Game.HealsAfter + 4); Assert.Greater(q.health, 70, "it heals"); Assert.Less(q.health, Game.Whole);
            q.health = 10; r.host.moved = null; pass(0.1f); Assert.IsTrue(Punch(Grip.Chest, 6)); Assert.AreEqual(PlayerState.Dying, q.status); Assert.IsNotNull(q.toss, "the last one carries them off"); pass(3); Assert.AreEqual(PlayerState.Lost, q.status); Assert.AreEqual(1, g.players[1].kills); Assert.IsFalse(Punch(Grip.Chest, 6), "the dead are not punched");
        }

        [Test]
        public void SlammingSomebodyHurtsThemBitByBit()
        {
            Game g = Den(BeastKind.Howler, a => new[] { a + Vector3.up * 0.4f, a + Vector3.right * 1.2f, a + Vector3.forward * 3, a + Vector3.forward * 4 }, out HuntRun r, out Action<float> pass); GamePlayer q = g.players[2]; Vector3 floor = q.prey.head; floor.y = r.level.nav.Height(floor.x, floor.z); Assert.IsFalse(g.Slam(1, 5, floor, Vector3.up), "nobody to slam"); Assert.IsTrue(g.Seize(1, 2, Grip.None, Grip.HipL)); pass(0.4f);
            Assert.IsFalse(g.Slam(1, 1, floor, Vector3.up), "too gently"); Assert.IsFalse(g.Slam(1, 5, floor + Vector3.up * 1.6f, Vector3.up), "there is nothing there"); Assert.IsTrue(g.Slam(1, 5, floor, Vector3.up)); Assert.IsFalse(g.Slam(1, 5, floor, Vector3.up), "one at a time"); Assert.AreEqual(PlayerState.Held, q.status, "it still has them"); Assert.Less(q.health, 65); Assert.Greater(q.health, 25); Assert.AreEqual(Blow.Slam, r.host.blows.Last().k);
            int n = 1; while (q.status == PlayerState.Held && n < 9) { pass(0.5f); g.Slam(1, 5, floor, Vector3.up); n++; } Assert.AreEqual(3, n); pass(2.5f); Assert.AreEqual(PlayerState.Lost, q.status); Assert.AreEqual(Takedown.Slam, q.end);
        }
        // ================================================================================================ the two monsters
        [Test]
        public void MonstersAreUnlockedByLevel()
        {
            Assert.AreEqual(2, Catalog.Beasts.Length); Assert.AreEqual(1, Catalog.Of(BeastKind.Howler).level, "everybody starts with one"); for (int i = 1; i < Catalog.Beasts.Length; i++) Assert.Greater(Catalog.Beasts[i].level, Catalog.Beasts[i - 1].level);
            for (int i = 0; i < Catalog.Beasts.Length; i++)
            {
                var kind = (BeastKind)i; int level = Catalog.Of(kind).level; Assert.AreEqual(kind, Catalog.Allowed(kind, level)); Assert.AreEqual(kind, Catalog.Allowed(kind, 99)); if (level > 1) Assert.AreEqual(BeastKind.Howler, Catalog.Allowed(kind, level - 1), "one level short");
            }
            Assert.AreEqual(BeastKind.Howler, Catalog.Allowed((BeastKind)200, 99), "nonsense from the network"); Assert.AreEqual(BeastKind.Howler, Catalog.Allowed((BeastKind)2, 99), "the one that is gone");
        }
        /// <summary>A hunt with one monster of a kind and three survivors who stand where they are told.</summary>
        private static Game Den(BeastKind kind, Func<Vector3, Vector3[]> places, out HuntRun r, out Action<float> pass)
        {
            HuntRun run = r = Quiet(GameMode.OnePlayer, 4); Game g = r.g; g.players[1].kind = kind; r.host.kind = kind; Vector3 a = r.level.markers.First(m => m.kind == "spawn").pos + Vector3.up * 0.7f; Vector3[] at = places(a);
            pass = s => run.Play(s, () => { for (int i = 0; i < 4; i++) Stand(run, i + 1, at[i], i == 0 ? Vector3.right : Vector3.left); }); pass(Game.Head + 1); return g;
        }
        [Test]
        public void ABladeCutsWhatItMeets()
        {
            foreach (var c in new[] { (Grip.Head, Takedown.Cut), (Grip.ArmL, Takedown.Cut), (Grip.ArmR, Takedown.Cut), (Grip.Chest, Takedown.Cut), (Grip.HipL, Takedown.Cut) })
            {
                Game g = Den(BeastKind.Skulk, a => new[] { a + Vector3.up * 0.3f, a + Vector3.right * 1.3f, a + Vector3.forward * 1.2f, a + Vector3.forward * 1.4f }, out HuntRun r, out Action<float> pass); GamePlayer q = g.players[2]; Vector3 at = q.prey.head + Vector3.down * 0.2f; Assert.IsFalse(g.Strike(1, 2, Blow.Blade, c.Item1, Vector3.forward, at), "resting it on somebody does nothing");
                int n = 0; while (q.status == PlayerState.Alive && n < 9) { Assert.IsTrue(g.Strike(1, 2, Blow.Blade, c.Item1, Vector3.forward * 5, at)); n++; if (q.status == PlayerState.Alive) pass(0.5f); } Assert.AreEqual(c.Item1 == Grip.Head ? 1 : c.Item1 == Grip.Chest ? 3 : 3, n, c.Item1 + ""); Assert.AreEqual(c.Item2, q.end); Assert.AreEqual(1, r.host.torn.Count); pass(1.5f); Assert.AreEqual(PlayerState.Lost, q.status); Assert.IsTrue(r.host.cues.Any(f => f.k == Fx.Feat && f.n / 256 == (int)Feat.Cut)); Assert.IsTrue(g.items.Any(i => i.kind == ItemKind.Body && i.state == ItemState.Rest), "what is left can be picked up"); Assert.IsFalse(g.items.Any(i => i.kind == ItemKind.Body && i.state == ItemState.Held), "a blade holds nothing");
            }
        }
        /// <summary>A light swing leaves a wound; a full one goes right through, wherever it lands.</summary>
        [Test]
        public void AFullSwingGoesRightThrough()
        {
            foreach (Grip part in new[] { Grip.Head, Grip.ArmL, Grip.Chest, Grip.Waist, Grip.HipR }) foreach (float speed in new[] { 1.9f, 5f, 9f, 15f })
            {
                Game g = Den(BeastKind.Skulk, a => new[] { a + Vector3.up * 0.3f, a + Vector3.right * 1.3f, a + Vector3.forward * 1.2f, a + Vector3.forward * 1.4f }, out HuntRun r, out Action<float> pass); GamePlayer q = g.players[2]; Vector3 at = q.prey.head + Vector3.down * 0.2f;
                Assert.IsTrue(g.Strike(1, 2, Blow.Blade, part, Vector3.right * speed, at)); Assert.AreEqual(speed > 14 || speed > 4 && part == Grip.Head, q.status != PlayerState.Alive, part + " at " + speed); if (speed < 2) Assert.Greater(q.health, 60, "only a scratch: " + part);
            }
        }
        [Test]
        public void ABladeCanBeRunThroughSomebody()
        {
            Func<Vector3, Vector3[]> near = a => new[] { a + Vector3.up * 0.3f, a + Vector3.right * 1.3f, a + Vector3.forward * 1.2f, a + Vector3.forward * 1.4f };
            Game h = Den(BeastKind.Howler, near, out _, out _); Assert.IsFalse(h.Strike(1, 2, Blow.Stab, Grip.Chest, Vector3.right * 3, h.players[2].prey.head), "it has no blade");
            foreach (bool back in new[] { false, true })
            {
                Game g = Den(BeastKind.Skulk, near, out HuntRun r, out Action<float> pass); GamePlayer q = g.players[2]; Vector3 at = q.prey.head + Vector3.down * 0.3f; Grip into = back ? Grip.Back : Grip.Chest, on = back ? Grip.SteelBack : Grip.Steel; const int hand = 1; Assert.IsFalse(g.Strike(1, 2, Blow.Stab, into, Vector3.right * 3, at, 0), "the left one is only a hand");
                Assert.IsFalse(g.Strike(1, 2, Blow.Stab, into, Vector3.right, at, hand), "leaning the point on somebody does nothing"); Assert.IsFalse(g.Strike(1, 2, Blow.Stab, Grip.Steel, Vector3.right * 3, at, hand), "nonsense from the network"); Assert.IsFalse(g.Strike(3, 2, Blow.Stab, into, Vector3.right * 3, at, hand), "an ape has no blade");
                Assert.IsTrue(g.Strike(1, 2, Blow.Stab, into, Vector3.right * 3, at, hand)); Assert.AreEqual(PlayerState.Held, q.status, "they hang on it"); Assert.AreEqual(on, q.gripR); Assert.AreEqual(Grip.None, q.gripL); float left = q.health; Assert.Less(left, Game.Whole); Assert.Greater(left, 20);
                pass(1); Assert.Less(q.health, left, "it bleeds"); Assert.AreEqual(PlayerState.Held, q.status); Assert.IsFalse(g.Strike(1, 2, Blow.Stab, into, Vector3.right * 3, at, hand), "it is in already"); Assert.IsFalse(g.Strike(1, 3, Blow.Stab, Grip.Chest, Vector3.right * 3, g.players[3].prey.head, 1 - hand) && g.players[3].status == PlayerState.Held, "one at a time");
                if (!back) { Assert.IsTrue(g.Fling(1, Vector3.right * 6)); Assert.IsNotNull(q.toss, "flung off the blade"); pass(3); Assert.AreNotEqual(PlayerState.Held, q.status); left = q.health; pass(1); Assert.GreaterOrEqual(q.health, left, "no longer on it"); continue; }
                q.health = 5; pass(1.6f); Assert.AreEqual(Takedown.Through, q.end); Assert.AreEqual(1, r.host.torn.Count); pass(2.5f); Assert.AreEqual(PlayerState.Lost, q.status); Item left2 = g.items.Last(i => i.kind == ItemKind.Body); Assert.AreEqual(Piece.Pierced, left2.piece, "in one piece, with a hole in it"); Assert.AreEqual(1, g.players[1].kills);
            }
        }
        /// <summary>Any place, any angle: what comes off is what was on the other side of the blade, and it is the same for everybody.</summary>
        [Test]
        public void ABladeCutsAtAnyAngle()
        {
            Func<Vector3, Vector3[]> near = a => new[] { a + Vector3.up * 0.3f, a + Vector3.right * 1.3f, a + Vector3.forward * 1.2f, a + Vector3.forward * 1.4f }; var dice = new Rng(8); float R() => dice.Next() * 2 - 1;
            for (int k = 0; k < 14; k++)
            {
                Game g = Den(BeastKind.Skulk, near, out HuntRun r, out Action<float> pass); GamePlayer q = g.players[2]; q.health = 1; Vector3 at = q.prey.head + Vector3.down * 0.2f, n = new Vector3(R(), R(), R()).normalized, p = k % 3 == 0 ? Slice.On(1 + k % 2, 0.15f + dice.Next() * 0.4f) : new Vector3(R() * 0.1f, -0.2f + R() * 0.25f, -0.05f); ulong want = Slicing.At(p, n).Pack();
                Assert.IsTrue(g.Strike(1, 2, Blow.Blade, Grip.Chest, Vector3.right * 5, at, 1, k == 13 ? ulong.MaxValue : want)); Assert.AreEqual(Takedown.Cut, q.end); pass(1.5f); Item[] l = g.items.Where(i => i.kind == ItemKind.Body && i.state != ItemState.Used).ToArray(); Assert.AreEqual(2, l.Length); Fragment a = Game.Shape(l[0]), b = Game.Shape(l[1]); Assert.IsTrue(l[0].main && !l[1].main && a.share >= b.share); Assert.AreEqual(1, a.share + b.share, 1e-3f, "nothing is lost");
                if (k < 13) { Slice s = Slice.Unpack(want); Assert.IsTrue(a.cuts[0].part == s.part && (a.cuts[0].n - s.n).magnitude < 0.01f && Mathf.Abs(a.cuts[0].d - s.d) < 0.03f, "where the blade was, and not somewhere else"); } Vector3 off = l[1].pos - l[0].pos; Assert.Less(off.magnitude, 2.6f); if (off.magnitude > 0.4f) Assert.Greater(off.x, -0.9f, "with the blade, unless there is a wall"); Assert.IsTrue(l.All(i => i.state == ItemState.Rest));
            }
        }
        /// <summary>What is lying there, flying or hanging from the monster's hand can be cut again.</summary>
        [Test]
        public void PiecesCanBeCutAgain()
        {
            Func<Vector3, Vector3[]> near = a => new[] { a + Vector3.up * 0.3f, a + Vector3.right * 1.3f, a + Vector3.forward * 1.2f, a + Vector3.forward * 1.4f }; Game g = Den(BeastKind.Skulk, near, out HuntRun r, out Action<float> pass); GamePlayer me = g.players[1]; g.players[2].health = 1; Vector3 head = g.players[2].prey.head;
            Assert.IsTrue(g.Strike(1, 2, Blow.Blade, Grip.Waist, Vector3.right * 5, head + Vector3.down * 0.3f, 1, new Slice(Slice.Trunk, Vector3.up, -0.36f).Pack())); pass(1.5f); Item big = g.items.Single(i => i.kind == ItemKind.Body && i.main); ulong down = new Slice(Slice.Trunk, Vector3.right, 0.01f).Pack(); Vector3 way = Vector3.right * 5, at = big.pos + Vector3.up * 0.2f; int Left() => g.items.Count(i => i.kind == ItemKind.Body && i.state != ItemState.Used);
            Assert.IsFalse(g.Carve(3, big.id, down, at, way), "an ape has no blade"); Assert.IsFalse(g.Carve(1, big.id, down, at, way * 0.2f), "only resting on it"); Assert.IsFalse(g.Carve(1, big.id, down, at + Vector3.right * 9, way), "not over there"); Assert.IsFalse(g.Carve(1, big.id, Slice.Opened, at, way), "nonsense from the network"); Assert.IsFalse(g.Carve(1, 9999, down, at, way)); Assert.IsFalse(g.Carve(1, big.id, new Slice(Slice.Trunk, Vector3.up, -0.5f).Pack(), at, way), "there is nothing of it there"); Assert.AreEqual(2, Left());
            float all = Game.Shape(big).share; ulong[] was = big.code; Assert.IsTrue(g.Carve(1, big.id, down, at, way)); Assert.AreEqual(3, Left()); Item other = g.items.Single(i => i.kind == ItemKind.Body && i.state == ItemState.Air); Assert.IsTrue(Slicing.Follows(big.code, was) && Slicing.Follows(other.code, was)); Assert.AreEqual(all, Game.Shape(big).share + Game.Shape(other).share, 1e-3f); Assert.IsFalse(g.Carve(1, big.id, new Slice(Slice.Trunk, Vector3.up, -0.2f).Pack(), at, way), "one swing, one cut"); pass(3); Assert.AreEqual(ItemState.Rest, other.state);
            // In its hand: the hand keeps what it has hold of, and where somebody can be called back goes with the bigger half.
            Item arm = big; me.hands[0] = arm.pos; Assert.IsTrue(g.Take(1, arm.id, 0, 0)); Vector3 grip = new Ragdoll(Game.Shape(arm)).bind[0]; pass(0.5f); at = me.hands[0]; Assert.IsTrue(g.Carve(1, arm.id, new Slice(Slice.Trunk, Vector3.up, -0.25f).Pack(), at, way)); Assert.AreEqual(ItemState.Held, arm.state); Assert.IsTrue(Game.Shape(arm).Has(grip)); Assert.Less(arm.part, new Ragdoll(Game.Shape(arm)).Count); Assert.AreEqual(1, g.items.Count(i => i.kind == ItemKind.Body && i.main && i.state != ItemState.Used)); pass(3);
            // For ever is too long: after a while there is nothing left that can be cut, and the floor never fills up.
            int cuts = 0; var dice = new Rng(3); for (int k = 0; k < 400; k++) { Item i = g.items.Where(x => x.kind == ItemKind.Body && x.state == ItemState.Rest).OrderBy(x => (x.pos - me.prey.head).sqrMagnitude).ElementAtOrDefault(dice.Range(4)); if (i == null) { pass(0.12f); continue; } Fragment f = Game.Shape(i); if (g.Carve(1, i.id, Slicing.At(f.middle, new Vector3(dice.Next() - 0.5f, dice.Next() - 0.5f, dice.Next() - 0.5f)).Pack(), i.pos + Vector3.up * 0.1f, way)) cuts++; pass(0.12f); } Assert.Greater(cuts, 15, cuts + " cuts"); Assert.LessOrEqual(Left(), Game.MostBodies); Assert.IsTrue(g.items.Where(i => i.kind == ItemKind.Body && i.state != ItemState.Used).All(i => i.piece != Piece.Sliced || i.code.Length <= Fragment.Most));
        }
        /// <summary>The right arm is steel, so everything a hand does is done with the left.</summary>
        [Test]
        public void ABladeForAnArm()
        {
            Func<Vector3, Vector3[]> near = a => new[] { a + Vector3.up * 0.3f, a + Vector3.right * 1.1f, a + Vector3.forward * 1.2f, a + Vector3.forward * 1.4f };
            Game g = Den(BeastKind.Skulk, near, out HuntRun r, out Action<float> pass); GamePlayer q = g.players[2]; Vector3 at = q.prey.head + Vector3.down * 0.2f;
            Assert.IsFalse(g.Strike(1, 2, Blow.Blade, Grip.ArmL, Vector3.right * 5, at, 0), "no steel on the left"); Assert.IsFalse(g.Strike(1, 2, Blow.Fist, Grip.ArmL, Vector3.right * 5, at, 1), "no fist on the right"); Assert.AreEqual(Game.Whole, q.health); Assert.IsTrue(g.Strike(1, 2, Blow.Fist, Grip.ArmL, Vector3.right * 5, at, 0)); pass(1);
            Assert.IsFalse(g.Seize(1, 2, Grip.None, Grip.Head), "nothing to take hold with"); Assert.IsTrue(g.Seize(1, 2, Grip.Chest, Grip.Head)); Assert.AreEqual(Grip.Chest, q.gripL); Assert.AreEqual(Grip.None, q.gripR); pass(0.4f);
            // Held by the front of the chest, and the blade goes right across below it: the hand keeps the upper half, and the rest falls.
            ulong waist = new Slice(Slice.Trunk, Vector3.up, -0.36f).Pack(); int n = 0; while (q.status == PlayerState.Held && n < 9) { Assert.IsTrue(g.Strike(1, 2, Blow.Blade, Grip.Waist, Vector3.forward * 5, at, 1, waist)); n++; pass(0.5f); } Assert.LessOrEqual(n, 4); Assert.AreEqual(Takedown.Cut, q.end); pass(3); Assert.AreEqual(PlayerState.Lost, q.status);
            Item[] two = g.items.Where(i => i.kind == ItemKind.Body && i.state != ItemState.Used).ToArray(); Assert.AreEqual(2, two.Length); Item inHand = two.Single(i => i.state == ItemState.Held); Assert.AreEqual(0, inHand.hand); Assert.IsTrue(Game.Shape(inHand).Has(new Vector3(0, 0.05f, -0.05f)), "the half with the head on it");
            // In the other order: run through first, then held, then pulled apart.
            foreach (var c in new[] { (Grip.Head, Takedown.Head), (Grip.ArmL, Takedown.ArmL), (Grip.Waist, Takedown.Waist), (Grip.Chest, Takedown.Open), (Grip.Back, Takedown.Split) })
            {
                g = Den(BeastKind.Skulk, near, out r, out pass); q = g.players[2]; at = q.prey.head + Vector3.down * 0.3f; Assert.IsTrue(g.Strike(1, 2, Blow.Stab, c.Item1 == Grip.Back ? Grip.Back : Grip.Chest, Vector3.right * 3, at, 1)); pass(0.4f); g.Regrip(1, c.Item1, q.gripR); Assert.AreEqual(c.Item1, q.gripL); Assert.IsTrue(Takedowns.Steel(q.gripR), "the blade stays where it is"); pass(Game.Early);
                Assert.IsTrue(g.Pull(1)); Assert.AreEqual(c.Item2, q.end); pass(1.5f); Assert.AreEqual(PlayerState.Lost, q.status); Assert.IsFalse(g.items.Any(i => i.kind == ItemKind.Body && i.state == ItemState.Held && i.hand == 1), "nothing is left in a hand that is not there");
            }
        }
        [Test]
        public void ThoseWhoAreTurnedBecomeTheirOwnMonster()
        {
            var r = Quiet(GameMode.Infection, 4); Game g = r.g; Vector3 a = r.level.markers.First(m => m.kind == "spawn").pos + Vector3.up * 0.7f; void All(float s) => r.Play(s, () => { Stand(r, 1, a, Vector3.right); Stand(r, 2, a + Vector3.right * 1.2f, Vector3.left); Stand(r, 3, a + Vector3.forward * 1.2f, Vector3.back); Stand(r, 4, a + Vector3.forward * 1.4f, Vector3.back); });
            r.host.moved = null; All(Game.Head + 1); Assert.AreEqual(BeastKind.Howler, g.players[1].kind); r.host.kind = BeastKind.Skulk; Assert.IsTrue(g.Seize(1, 2)); All(Game.Early + 0.1f); Assert.IsTrue(g.Pull(1)); All(8); Assert.IsTrue(g.players[2].beast); Assert.AreEqual(BeastKind.Skulk, g.players[2].kind); Assert.AreEqual(Game.Whole, g.players[2].health); Assert.AreEqual(BeastKind.Howler, g.players[1].kind, "nobody else changes");
        }

        [Test]
        public void ADisguiseHoldsUntilALampFindsItsEyes()
        {
            var r = Quiet(GameMode.Shapeshifter, 4); Game g = r.g; Vector3 a = r.level.markers.First(m => m.kind == "spawn").pos + Vector3.up * 0.7f; bool lamp = false; void All(float s) => r.Play(s, () => { Stand(r, 1, a, Vector3.right); Stand(r, 2, a + Vector3.right * 1.3f, Vector3.left, lamp); Stand(r, 3, a + Vector3.forward * 1.2f, Vector3.back); Stand(r, 4, a + Vector3.forward * 1.4f, Vector3.back); });
            GamePlayer m = g.players[1]; All(Game.Head + 2); Assert.IsTrue(m.masked); Assert.Contains(m.face, new[] { 2, 3, 4 }); Assert.IsFalse(g.Seize(1, 2), "not while disguised"); Assert.IsFalse(g.Strike(1, 2, Blow.Fist, Grip.Chest, Vector3.right * 5, a), "nor may it hit anybody"); Entity amber = g.entities.First(e => e.kind == EntityKind.Shard); g.Use(1, amber.id); Assert.AreEqual(0, amber.state, "a beast cannot take amber");
            Assert.IsTrue(g.Mask(1)); Assert.IsFalse(m.masked); Assert.IsFalse(g.Mask(1), "not twice in a row"); Assert.IsFalse(g.Seize(1, 2), "it takes a moment to change"); All(1.3f); Assert.IsTrue(g.Seize(1, 2)); Assert.IsTrue(g.Release(1)); All(Game.Unmasked + 1); Assert.IsTrue(m.masked, "the disguise comes back on");
            lamp = true; All(2); Assert.IsTrue(r.host.cues.Any(c => c.k == Fx.Eyes)); Assert.IsTrue(m.masked, "they can see it, but it still has its skin on"); All(1.4f); Assert.IsFalse(m.masked, "a lamp held there burns it off"); Assert.IsFalse(m.body.Stunned); Assert.AreEqual(1, g.players[2].rescues);
        }

        [Test]
        public void ThrownBottlesLandShatterAndMakeNoise()
        {
            var r = new Run(MapId.Yellow, 1); Item b = r.g.items.Find(i => i.kind == ItemKind.Bottle); r.Warp(1, b.pos + Vector3.up * 0.2f); Assert.IsTrue(r.g.Take(1, b.id, 0)); Assert.IsFalse(r.g.Take(1, b.id, 1), "already in a hand");
            r.g.Drop(1, b.id, null, new Vector3(5, 3, 5)); Assert.AreEqual(ItemState.Air, b.state); Assert.Greater(b.pos.y, r.level.nav.bottom - 0.1f); r.Wait(8, () => b.state != ItemState.Air); Assert.AreEqual(ItemState.Used, b.state); Assert.IsTrue(r.host.cues.Exists(c => c.k == Fx.Shatter)); r.Wait(71); Assert.AreEqual(ItemState.Rest, b.state, "another bottle turns up");
        }

        [Test]
        public void EverythingYouNeedCanBeReached([Values(MapId.Yellow, MapId.Pipes, MapId.Baths, MapId.Sanctuary, MapId.Harvest)] MapId map)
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
            public List<Marker> posts = new List<Marker>(); public HashSet<int> flood = new HashSet<int>(); IReadOnlyList<Marker> IMonsterWorld.Posts => posts; bool IMonsterWorld.Vacant(Vector3 at, Monster by) => true; bool IMonsterWorld.Floodlit(int z) => flood.Contains(z);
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

        /// <summary>A floor, and two pipes just too close together for the body to fit between them without touching both.</summary>
        private sealed class Squeeze : IWorldQuery
        {
            public float half;
            public bool Sweep(Vector3 from, float radius, Vector3 move, float skin, out SweepHit hit)
            {
                hit = default; if (radius > half) { hit.normal = from.x > 0 ? Vector3.left : Vector3.right; hit.point = from - hit.normal * half; return true; }
                float gap = from.y - radius; if (move.y >= -1e-6f || gap + move.y > skin) return false; hit.distance = Mathf.Clamp(gap / -move.y, 0, 1) * move.magnitude; hit.normal = Vector3.up; hit.point = from + Vector3.down * radius; return true;
            }
            public bool ClosestClimb(Vector3 at, float reach, out SweepHit hit) { hit = default; return false; }
            public bool Sees(Vector3 a, Vector3 b) => true;
            public bool Overlap(Vector3 at, float radius, out Vector3 dir, out float depth) { dir = Vector3.up; depth = 0; return false; }
        }
        /// <summary>A ball can balance on a rail and a body can not. If the rules think it stays up there, every player sees it slump off to a side of their own.</summary>
        [Test]
        public void ABodyDoesNotStayOnARail()
        {
            var w = new MeshWorld(new[] { MeshWorld.Box(new Vector3(0, -0.5f, 0), new Vector3(30, 1, 30), Surface.Tile, true), MeshWorld.Box(new Vector3(0, 0.5f, 0), new Vector3(0.12f, 1, 6), Surface.Metal, true), MeshWorld.Box(new Vector3(5, 0.5f, 0), new Vector3(2, 1, 6), Surface.Tile, true) });
            var dice = new Rng(5); float girth = Takedowns.Girth(Piece.Right), wide = Takedowns.Width(Piece.Right); for (int i = 0; i < 60; i++)
            {
                Vector3 v = new Vector3(dice.Next() - 0.5f, 0, dice.Next() - 0.5f) * 0.3f; Vector3 on = Game.ThrowPath(w, new Vector3((dice.Next() - 0.5f) * 0.1f, 1.4f, 0), v, out _, out _, null, girth, lies: wide); Assert.Less(on.y, 0.3f, "on the rail"); Assert.Greater(Mathf.Abs(on.x), 0.2f);
                on = Game.ThrowPath(w, new Vector3(5, 1.4f, 0), v, out _, out _, null, girth, lies: wide); Assert.Greater(on.y, 1, "a wide ledge holds it");
            }
        }
        /// <summary>Pools are deeper than anybody can reach, so a body has to be where it floats.</summary>
        [Test]
        public void ABodyFloatsInAPool()
        {
            var w = new MeshWorld(new[] { MeshWorld.Box(new Vector3(0, -5, 0), new Vector3(30, 1, 30), Surface.Tile, true) }); var before = Weight.Water; try
            {
                Weight.Water = p => -0.2f; Vector3 on = Game.ThrowPath(w, new Vector3(0, 1.4f, 0), new Vector3(3, 1, 0), out float t, out _, null, 0.15f, lies: 0.26f); Assert.AreEqual(-0.2f, on.y, 0.1f); Assert.Less(t, 6);
                on = Game.ThrowPath(w, new Vector3(0, -3, 0), Vector3.zero, out _, out _, null, 0.15f, lies: 0.26f); Assert.AreEqual(-0.2f, on.y, 0.1f, "let go under water"); on = Game.ThrowPath(w, new Vector3(0, 1.4f, 0), Vector3.zero, out _, out _, null); Assert.Less(on.y, -4, "a bottle sinks");
            }
            finally { Weight.Water = before; }
        }
        /// <summary>Wherever a piece comes off, it ends up where the host says it lies: also below a ledge, and with an arm hooked around a corner.</summary>
        [Test]
        public void EveryPieceEndsUpWhereItBelongs([Values] MapId map)
        {
            TestLevel l = TestLevels.Open(map); var dice = new Rng(77 + (int)map); int n = 0; for (int i = 0; i < 12000 && n < 240; i++)
            {
                Vector3? q = l.nav.Spot(dice, null, 0, 0); if (!q.HasValue) continue; Vector3 way = Angle.Forward(dice.Next() * 6.28f), o = q.Value; o.y = l.nav.Height(o.x, o.z) + 0.5f + dice.Next() * 0.9f; if (!l.world.Sweep(o, 0.15f, way * 1.2f, 0.02f, out SweepHit wall)) continue; o += way * Mathf.Max(0, wall.distance - 0.25f * dice.Next()); if (!l.world.Sweep(o, 0, Vector3.down * 2.4f, 0, out SweepHit floor)) continue;
                n++; var p = (Piece)(i % ((int)Piece.Pierced + 1)); var r = new Ragdoll(p); float half = dice.Next() * 3; var turn = new Quaternion(0, Mathf.Sin(half), 0, Mathf.Cos(half)); r.Set(l.world, k => o + turn * (r.bind[k] - r.bind[r.core]), way * (dice.Next() * 7) + Vector3.up * 1.5f);
                Vector3 home = Takedowns.Rest(l.world, p, floor.point, dice.Next() * 6) + Vector3.up * r.size[r.core]; bool there = true; for (float t = 0; t < 12 && there; t += 1 / 72f) there = r.Lie(l.world, 1 / 72f, home, float.NegativeInfinity, t > 0.9f); if (!there) continue; // it gave up in time, and is laid down there
                Vector3 d = home - r.Middle; Assert.Less(Mathf.Abs(d.y), 0.4f, $"{p} at {home}"); d.y = 0; Assert.Less(d.magnitude, 0.25f, $"{p} at {home}");
            }
            Assert.Greater(n, 100);
        }
        /// <summary>Somebody with a body in their hand goes through a portal. All of it goes with them.</summary>
        [Test]
        public void AllOfABodyComesAlong()
        {
            var w = new MeshWorld(new[] { MeshWorld.Box(new Vector3(0, -0.5f, 0), new Vector3(60, 1, 10), Surface.Tile, true), MeshWorld.Box(new Vector3(0, 2, 0), new Vector3(0.5f, 4, 10), Surface.Tile, true) }); Vector3 a = new Vector3(-9, 1, 0), b = new Vector3(9, 1, 0);
            foreach (Piece p in System.Enum.GetValues(typeof(Piece)))
            {
                var r = new Ragdoll(p); r.Set(w, k => a + r.bind[k] - r.bind[r.core], Vector3.zero); for (int i = 0; i < 40; i++) r.Tick(w, 1 / 72f, r.core, i < 20 ? a : b); for (int i = 0; i < 150; i++) r.Tick(w, 1 / 72f, -1, default); foreach (Vector3 x in r.at) Assert.Less((x - b).magnitude, 2.4f, p.ToString());
            }
        }
        /// <summary>Somebody who stands wedged between two things is standing, not falling: no speed builds up that would fire them off when they get loose.</summary>
        [Test]
        public void NobodyFallsWhileTheyStand()
        {
            foreach (float hz in new[] { 72f, 90f, 120f })
            {
                var t = new ArmTuning(); var s = new ArmSolver(new Squeeze { half = t.torsoRadius * 0.95f }, t) { facing = Vector3.forward }; Vector3 eyes = new Vector3(0, 1.5f, 0); s.Teleport(Vector3.up * (t.torsoDrop + t.torsoRadius), 0, eyes); var no = new HandInput();
                for (int i = 0; i < hz * 3; i++) { s.Fall(1 / hz, s.grounded); s.Step(1 / hz, eyes, no, no); s.Carry(1 / hz); } Assert.IsTrue(s.grounded, "it is not on the ground"); Assert.Less(-s.velocity.y, 0.3f, $"it thinks it is falling, at {hz} Hz");
            }
        }

        /// <summary>Whatever a fast hand hits, the game knows where and what it was: that decides the sound, the dust, and whether a door breaks.</summary>
        [Test]
        public void AFastHandKnowsWhatItHit()
        {
            foreach (float hz in new[] { 72f, 90f, 120f }) foreach (float speed in new[] { 1.5f, 4f, 9f })
            {
                var body = new ArmSolver(new MeshWorld(new[] { MeshWorld.Box(new Vector3(0, -0.5f, 0), new Vector3(20, 1, 20), Surface.Carpet, true), MeshWorld.Box(new Vector3(0, 1, 1), new Vector3(6, 4, 0.2f), Surface.Metal, true) }), new ArmTuning()); var eyes = new Vector3(0, 1.5f, 0); body.Teleport(new Vector3(0, 0.75f, 0.2f), 0, eyes); int met = 0;
                for (float t = 0; t < 0.6f; t += 1 / hz)
                {
                    HandInput Hand(float x, float z) => new HandInput { pos = eyes + new Vector3(x, 0.1f, z), tracked = true }; body.Step(1 / hz, eyes, Hand(-0.2f, 0.1f), Hand(0.1f, Mathf.Min(0.1f + speed * Mathf.Max(0, t - 0.2f), 0.8f))); body.Carry(1 / hz);
                    for (int i = 0; i < body.contactCount; i++) if (body.contacts[i].hand == 1) { Contact c = body.contacts[i]; met++; Assert.AreEqual(Surface.Metal, c.surface, $"{speed} m/s at {hz} Hz"); Assert.AreEqual(0.9f, c.point.z, 0.02f); Assert.Less(c.normal.z, -0.9f); }
                }
                Assert.Greater(met, 0, $"{speed} m/s at {hz} Hz");
            }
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
