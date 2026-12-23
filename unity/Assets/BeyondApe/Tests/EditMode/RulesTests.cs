using System;
using System.Collections.Generic;
using BeyondApe.Core;
using NUnit.Framework;
using UnityEngine;

namespace BeyondApe.Tests
{
    /// <summary>What a map looks like to a test: its walk grid and collision, its markers and its rooms.</summary>
    public struct TestLevel { public LevelNav nav; public Marker[] markers; public Zone[] zones; }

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
            public readonly List<(Fx k, Vector3 pos, int n)> cues = new List<(Fx, Vector3, int)>();
            public readonly List<int> freed = new List<int>(), freedBy = new List<int>(), retired = new List<int>(), caged = new List<int>();
            public bool finished, win; public List<ResultRow> rows; public Dictionary<int, List<string>> tapes; public Objective goal;
            public void EntityChanged(Entity e) { }
            public void ItemChanged(Item i) { }
            public void ObjectiveChanged(Objective o) => goal = o;
            public void PowerChanged(int zone, float power) { }
            public void Cue(Fx k, Vector3 pos, int n, int zone, int about, int onlyTo) => cues.Add((k, pos, n));
            public void Teleport(int pid, Vector3 head, float yaw) => caged.Add(pid);
            public void Caught(int pid, int monster) { }
            public void Freed(int pid, int by) { freed.Add(pid); freedBy.Add(by); }
            public void Escaped(int pid) { }
            public void Retired(int pid) => retired.Add(pid);
            public void MonsterAppeared(Monster m) { }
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
        public void EveryMapCanBeFinished([Values] MapId map, [Values(0, 2)] int difficulty, [Values(5, 77)] int seed)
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

        [Test]
        public void FriendsCanSlapAMonsterOffYouOrOpenTheCage()
        {
            var r = new Run(MapId.Yellow, 3, calm: false); Game g = r.g; r.Wait(16, () => g.monsters.Count > 0); Assert.AreEqual(1, g.monsters.Count); Monster m = g.monsters[0];
            void Seize() { r.Warp(1, m.pos + new Vector3(0.3f, 0.6f, 0)); ((IMonsterWorld)g).Grabbed(m, 1); m.victim = 1; m.state = MonsterState.Grab; }
            Seize(); Assert.AreEqual(PlayerState.Held, g.players[1].status); r.Warp(2, m.pos + new Vector3(0.5f, 0.8f, 0)); g.Hit(2, 0, 4); Assert.AreEqual(PlayerState.Alive, g.players[1].status); Assert.AreEqual(MonsterState.Stunned, m.state); Assert.AreEqual(1, g.players[2].rescues);
            r.Warp(2, r.At(3)); Seize(); r.Wait(3); Assert.AreEqual(PlayerState.Caught, g.players[1].status); CollectionAssert.Contains(r.host.caged, 1);
            r.calm = true; Entity cage = r.E(EntityKind.Cage); r.Warp(3, cage.pos + Vector3.up * 0.7f); g.Use(3, cage.id); Assert.AreEqual(PlayerState.Alive, g.players[1].status); Assert.AreEqual(3, r.host.freedBy[r.host.freedBy.Count - 1]);
        }

        [Test]
        public void ThreeCatchesAndYouAreOut()
        {
            var r = new Run(MapId.Baths, 2, calm: false); Game g = r.g; r.Wait(16, () => g.monsters.Count > 0); Monster m = g.monsters[0]; g.players[1].strikes = 2; ((IMonsterWorld)g).Grabbed(m, 1); m.victim = 1; m.state = MonsterState.Grab; r.Wait(3.2f);
            Assert.AreEqual(PlayerState.Lost, g.players[1].status); CollectionAssert.Contains(r.host.retired, 1); Assert.IsFalse(r.host.finished, "the other player plays on"); g.Leave(2); Assert.IsTrue(r.host.finished); Assert.IsFalse(r.host.win);
        }

        [Test]
        public void ThrownBottlesLandShatterAndMakeNoise()
        {
            var r = new Run(MapId.Yellow, 1); Item b = r.g.items.Find(i => i.kind == ItemKind.Bottle); r.Warp(1, b.pos + Vector3.up * 0.2f); Assert.IsTrue(r.g.Take(1, b.id, 0)); Assert.IsFalse(r.g.Take(1, b.id, 1), "already in a hand");
            r.g.Drop(1, b.id, null, new Vector3(5, 3, 5)); Assert.AreEqual(ItemState.Air, b.state); Assert.Greater(b.pos.y, r.level.nav.bottom - 0.1f); r.Wait(8, () => b.state != ItemState.Air); Assert.AreEqual(ItemState.Used, b.state); Assert.IsTrue(r.host.cues.Exists(c => c.k == Fx.Shatter)); r.Wait(71); Assert.AreEqual(ItemState.Rest, b.state, "another bottle turns up");
        }

        [Test]
        public void EverythingYouNeedCanBeReached([Values] MapId map)
        {
            TestLevel l = TestLevels.Open(map); Vector3 from = Array.Find(l.markers, m => m.kind == "spawn").pos; int far = 0;
            foreach (Marker m in l.markers)
            {
                if (Array.IndexOf(new[] { "exit", "breaker", "keypad", "socket", "valve", "lever", "pad", "cage", "monster", "board" }, m.kind) < 0) continue;
                if (map == MapId.Pipes && m.kind == "exit") continue; // behind the blast door: players crawl under it, the Hark cannot
                float d = l.nav.PathLength(from, m.pos, 60000); Assert.IsFalse(float.IsInfinity(d), $"{map}: no way to {m.kind} at {m.pos}"); if (d > 40) far++;
            }
            Assert.Greater(far, 0);
        }
    }

    public sealed class MonsterTests
    {
        private sealed class Arena : IMonsterWorld
        {
            public readonly LevelNav nav; public readonly List<Prey> prey = new List<Prey>(); public readonly List<Fx> log = new List<Fx>(); public readonly List<int> caught = new List<int>(); public float time; public int difficulty = 1; private readonly Rng rand = new Rng(7);
            public Arena(MapId m) { nav = TestLevels.Open(m).nav; }
            public LevelNav Nav => nav; public float Time => time; public Rng Rand => rand; public IReadOnlyList<Prey> Prey => prey; public int Difficulty => difficulty;
            public float Lit(int zone) => 1; public bool SteamNear(Vector3 p) => false; public void Cue(Fx k, Vector3 pos, int pid) => log.Add(k);
            public void Grabbed(Monster m, int pid) { caught.Add(pid); prey.Find(p => p.pid == pid).free = false; }
            public Prey Add(int pid, Vector3 feet) { var p = new Prey { pid = pid, head = feet + Vector3.up * 0.6f, fwd = Vector3.forward, free = true, torch = true, zone = 1 }; prey.Add(p); return p; }
            public float Run(Monster m, float s, Func<bool> until = null) { float t = 0; while (t < s && !(until?.Invoke() ?? false)) { time += 1f / 24; t += 1f / 24; m.Tick(1f / 24); } return t; }
        }

        [Test]
        public void TheLankFindsStalksAndCatchesACarelessPlayer()
        {
            var w = new Arena(MapId.Yellow); var r = new Rng(3); Vector3 at = w.nav.Spot(r, null, 0, 0).Value, from = w.nav.Spot(r, at, 14, 22, null, 400).Value; w.Add(1, at); var m = new Lank(0, w, from);
            m.Hear(new Noise { pos = at, loud = 1.2f, pid = 1, kind = NoiseKind.Machine }); int off = 0; float far = 0; Vector3 last = m.pos;
            w.Run(m, 150, () => { if (w.nav.Nearest(m.pos.x, m.pos.z, 0.8f) < 0) off++; far = Mathf.Max(far, (last - m.pos).magnitude); last = m.pos; return w.caught.Count > 0; });
            CollectionAssert.AreEqual(new[] { 1 }, w.caught); Assert.AreEqual(0, off, "left the walkable floor"); Assert.Less(far, 0.4f, "jumped");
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
