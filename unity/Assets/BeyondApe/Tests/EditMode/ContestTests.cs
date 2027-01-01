using System;
using System.Collections.Generic;
using System.Linq;
using BeyondApe.Core;
using NUnit.Framework;
using UnityEngine;

namespace BeyondApe.Tests
{
    /// <summary>The party games, played from start to finish in the real rooms: by apes nobody controls, and by one player who does exactly as the test says.</summary>
    public sealed class ContestTests
    {
        // ================================================================================================ the Party Room
        [Test] public void PartyGamesComeFromThePartyRoomAndGoBackThere()
        {
            foreach (GameMode g in Catalog.PartyGames) { Assert.AreEqual(GameMode.PartyRoom, Catalog.Home(g), g.ToString()); Assert.AreEqual("PartyRoom", Catalog.HomeScene(g)); Assert.IsFalse(Catalog.Fits(g, MapId.Party)); Assert.IsFalse(Catalog.Resting(g)); }
            foreach (GameMode g in new[] { GameMode.Expedition, GameMode.Sandbox }) { Assert.AreEqual(GameMode.Expedition, Catalog.Home(g), g.ToString()); Assert.AreEqual(Catalog.LobbyScene, Catalog.HomeScene(g)); Assert.IsFalse(Catalog.Fits(g, MapId.Party)); }
            Assert.AreEqual(GameMode.PartyRoom, Catalog.Home(GameMode.PartyRoom)); Assert.IsTrue(Catalog.Fits(GameMode.PartyRoom, MapId.Party)); Assert.IsFalse(Catalog.Fits(GameMode.PartyRoom, MapId.Sandbox)); Assert.IsFalse(Catalog.Party(GameMode.PartyRoom), "standing in the Party Room is not playing"); Assert.IsTrue(Catalog.IsHome("PartyRoom") && Catalog.IsHome(Catalog.LobbyScene) && !Catalog.IsHome("Sandbox")); Assert.AreEqual("PartyRoom", Catalog.Place(MapId.Party).scene);
        }
        // ================================================================================================ the Night House
        [Test] public void HuntsComeFromTheNightHouseAndGoBackThere()
        {
            foreach (GameMode g in Catalog.HuntModes) { Assert.IsTrue(Catalog.Hunting(g)); Assert.AreEqual(GameMode.NightHouse, Catalog.Home(g), g.ToString()); Assert.AreEqual("NightHouse", Catalog.HomeScene(g)); Assert.IsFalse(Catalog.Fits(g, MapId.Night), "nobody hunts in the lobby"); Assert.IsFalse(Catalog.Resting(g)); foreach (MapId m in Catalog.Hunts) Assert.IsTrue(Catalog.Fits(g, m)); }
            Assert.AreEqual(4, Catalog.HuntModes.Length); Assert.AreEqual(4, Catalog.Hunts.Length); Assert.AreEqual(GameMode.NightHouse, Catalog.Home(GameMode.NightHouse)); Assert.IsTrue(Catalog.Fits(GameMode.NightHouse, MapId.Night) && Catalog.Resting(GameMode.NightHouse) && !Catalog.Hunting(GameMode.NightHouse) && !Catalog.Party(GameMode.NightHouse)); Assert.IsFalse(Catalog.Fits(GameMode.NightHouse, MapId.Yellow)); Assert.IsTrue(Catalog.IsHome("NightHouse")); Assert.AreEqual("NightHouse", Catalog.Place(MapId.Night).scene);
        }
        [Test] public void TheLotFallsOnAnybodyButNotTwiceInARow()
        {
            var here = new ulong[] { 3, 5, 9, 12, 40 }; var had = new Dictionary<ulong, int>(); foreach (ulong p in here) had[p] = 0;
            for (int k = 1; k <= 2000; k++) { List<ulong> w = Lots.Draw(here, new ulong[0], 1, new Rng(k)); Assert.AreEqual(1, w.Count); had[w[0]]++; }
            foreach (ulong p in here) Assert.That(had[p], Is.InRange(320, 480), $"player {p} is drawn as often as anybody");
            for (int k = 1; k <= 300; k++) { List<ulong> w = Lots.Draw(here, new ulong[] { 9 }, 2, new Rng(k)); Assert.AreEqual(2, w.Count); Assert.AreNotEqual(w[0], w[1]); Assert.IsFalse(w.Contains(9), "whoever was it a moment ago sits this one out"); }
            bool a = false, b = false; for (int k = 1; k <= 80; k++) { List<ulong> w = Lots.Draw(new ulong[] { 1, 2 }, new ulong[] { 1 }, 1, new Rng(k)); Assert.AreEqual(1, w.Count); a |= w[0] == 1; b |= w[0] == 2; } Assert.IsTrue(a && b, "with two people it stays open");
            bool it = false, prey = false; for (int k = 1; k <= 80; k++) { int n = Lots.Draw(new ulong[] { 7 }, new ulong[0], 1, new Rng(k)).Count; Assert.LessOrEqual(n, 1); it |= n == 1; prey |= n == 0; } Assert.IsTrue(it && prey, "alone you can be either");
            Assert.AreEqual(0, Lots.Draw(new ulong[0], new ulong[0], 1, new Rng(1)).Count); foreach (GameMode m in Catalog.HuntModes) for (int n = 1; n <= Catalog.MaxPlayers; n++) Assert.That(Lots.Need(m, n), Is.InRange(1, 2), m.ToString());
        }
        [Test] public void EveryApeStandsWellInTheNightHouse()
        {
            TestLevel l = TestLevels.Open(MapId.Night); var s = l.markers.Where(m => m.kind == "spawn").ToList(); Assert.AreEqual(12, s.Count); foreach (string k in new[] { "voteboard", "computer", "leaderboard", "partyboard", "formboard", "wayhome", "exitdoor", "lamp" }) Assert.AreEqual(1, l.markers.Count(m => m.kind == k), k); Assert.AreEqual(4, l.markers.Count(m => m.kind == "gamestand"));
            for (int i = 0; i < s.Count; i++) for (int j = 0; j < i; j++) Assert.Greater(Vector3.Distance(s[i].pos, s[j].pos), 0.9f, "nobody appears inside somebody else");
            foreach (Marker m in s) { Assert.IsTrue(l.world.Sweep(m.pos + Vector3.up * 0.8f, 0, Vector3.down, 0.2f, out SweepHit h), "ground under " + m.pos); Assert.Greater(h.normal.y, 0.9f); Assert.IsFalse(l.world.Overlap(m.pos + Vector3.up * 0.75f, 0.3f, out _, out _), "room for a head at " + m.pos); }
        }
        [Test] public void FourGamesCanBeVotedOn()
        {
            var t = new int[Catalog.PartyGames.Length]; Assert.AreEqual(5, Ballot.Count(new byte[] { 4, 4, 1, 2, 4, 0, 5 }, t)); Verdict v = Ballot.Decide(t, new Rng(3)); Assert.AreEqual(3, v.choice); Assert.AreEqual(3, v.votes); Assert.AreEqual(GameMode.HotPotato, Catalog.PartyGames[v.choice]);
            Ballot.Count(new byte[] { 1, 3 }, t); bool a = false, b = false; for (int k = 1; k < 60; k++) { int c = Ballot.Decide(t, new Rng(k)).choice; Assert.IsTrue(c == 0 || c == 2); a |= c == 0; b |= c == 2; } Assert.IsTrue(a && b, "luck settles a tie, either way"); StringAssert.Contains("game", Ballot.Why(0, 0, false, "game"));
        }
        [Test] public void EveryApeStandsWellInThePartyRoom()
        {
            TestLevel l = TestLevels.Open(MapId.Party); Marker[] m = l.markers.Where(x => x.kind == "spawn").ToArray(); Assert.GreaterOrEqual(m.Length, Catalog.MaxPlayers); foreach (Marker s in m) { Assert.IsTrue(l.world.Sweep(s.pos + Vector3.up * 0.8f, 0, Vector3.down, 0.2f, out SweepHit h), "ground under " + s.pos); Assert.Greater(h.normal.y, 0.9f); Assert.IsFalse(l.world.Overlap(s.pos + Vector3.up * 0.75f, 0.3f, out _, out _), "room for a head at " + s.pos); }
            for (int i = 0; i < m.Length; i++) for (int k = 0; k < i; k++) Assert.Greater(Vector3.Distance(m[i].pos, m[k].pos), 1.0f); foreach (string k in new[] { "voteboard", "leaderboard", "computer", "wayhome", "radio" }) Assert.AreEqual(1, l.markers.Count(x => x.kind == k), k); Assert.AreEqual(4, l.markers.Count(x => x.kind == "gamestand"));
        }
        private sealed class Host : IGameHost
        {
            public readonly List<(Fx k, int n, int zone, int about)> cues = new List<(Fx, int, int, int)>(); public readonly List<(int pid, Vector3 head)> placed = new List<(int, Vector3)>(); public readonly List<int> died = new List<int>(), torn = new List<int>(), held = new List<int>(); public Action<int, Vector3, float> put; public ContestNews news; public int told; public bool win; public List<ResultRow> rows; public Objective goal;
            public void ContestChanged(in ContestNews n) { news = n; told++; }
            public void Placed(int pid, Vector3 head, float yaw) { placed.Add((pid, head)); put?.Invoke(pid, head, yaw); }
            public void Cue(Fx k, Vector3 pos, int n, int zone, int about, int onlyTo) => cues.Add((k, n, zone, about));
            public void Died(int pid, int monster, Vector3 at, float back) => died.Add(pid);
            public void Torn(int pid, Vector3 at, float yaw, Takedown how, ulong cut, Vector3 swing) => torn.Add(pid);
            public void Held(int pid, int monster, Grip l, Grip r) => held.Add(pid);
            public void Finished(bool w, List<ResultRow> r, Dictionary<int, List<string>> tapes) { win = w; rows = r; }
            public void ObjectiveChanged(Objective o) => goal = o;
            public void EntityChanged(Entity e) { } public void ItemChanged(Item i) { } public void PowerChanged(int z, float p) { } public void EntityAdded(Entity e) { } public void Saved(int pid, int by) { } public void Flung(int pid, int by, Vector3 from, Vector3 vel) { } public void Landed(int pid, float s, int h) { } public void Struck(int by, int pid, Blow k, Grip g, Vector3 at, Vector3 way, int h) { } public void Killing(int pid, int m) { }
            public void Returned(int pid, int by, Vector3 head, float yaw) { } public void Escaped(int pid) { } public void RoleChanged(GamePlayer p) { } public BeastKind KindOf(int pid) => BeastKind.Howler; public void MaskReady(int pid, float wait) { } public void MonsterAppeared(Monster m) { } public void MonsterGone(Monster m) { } public int Newcomer(Vector3 at, float yaw, BeastKind? k) => 0; public void Sent(int pid) { } public void SandChanged(SandFlag on, int ghosts, int found) { }
        }
        /// <summary>One round. Seat 1 is the player if there is one; everybody else is computer-played.</summary>
        private sealed class Round
        {
            public readonly Host host = new Host(); public readonly Game g; public readonly List<Stray> strays = new List<Stray>(); public readonly TestLevel level; public Vector3 head, l, r, fwd = Vector3.forward; public float worst; public string how = "";
            public GamePlayer Me => g.players[1];
            public Round(GameMode mode, int people, int apes, int seed = 5, int difficulty = 1)
            {
                level = TestLevels.Open(Catalog.ArenaOf(mode)); var who = new List<(int, string)>(); for (int i = 1; i <= people + apes; i++) who.Add((i, "P" + i)); for (int i = people + 1; i <= people + apes; i++) strays.Add(new Stray(i, level.nav, Arena.Middle, 0, seed * 31 + i));
                host.put = (pid, h, yaw) => { foreach (Stray s in strays) if (s.pid == pid) s.Put(h + Vector3.down * 0.75f, yaw); if (pid == 1 && people > 0) { fwd = Angle.Forward(yaw); Stand(h); } };
                g = new Game(Catalog.ArenaOf(mode), difficulty, level.nav, level.markers, level.zones, host, seed, who.ToArray(), mode); foreach (Stray s in strays) s.game = g; Step(); // the first tick is when everybody is put in their place
            }
            /// <summary>On both knuckles, like an ape stands.</summary>
            public void Stand(Vector3 h) { head = h; l = h + new Vector3(-0.25f, -0.62f, 0.1f); r = h + new Vector3(0.25f, -0.62f, 0.1f); }
            public void Raise(float left, float right) { l = head + new Vector3(-0.25f, left, 0.1f); r = head + new Vector3(0.25f, right, 0.1f); }
            public bool Step(Action each = null)
            {
                each?.Invoke(); if (g.players.ContainsKey(1) && strays.All(s => s.pid != 1)) g.Pose(1, head, fwd, Vector3.zero, l, r, 0, false); strays.RemoveAll(s => !g.players.ContainsKey(s.pid));
                foreach (Stray s in strays) { Vector3 was = s.head; bool put = host.placed.Count > 0; s.Tick(1f / 30); if (g.players[s.pid].toss == null && g.players[s.pid].status == PlayerState.Alive) worst = Mathf.Max(worst, (s.head - was).magnitude); } g.Tick(1f / 30); return host.rows == null;
            }
            public void Play(float most, Action each = null) { for (float t = 0; t < most && Step(each); t += 1f / 30) { } }
            /// <summary>Do what Simon says, the way a careful player would.</summary>
            public void Obey(Order o)
            {
                float t = g.Time - g.ActAt; Vector3 at = level.nav.CellPos(level.nav.Nearest(head.x, head.z)) + Vector3.up * 0.7f; switch (o)
                {
                    case Order.HandsUp: Raise(0.3f, 0.3f); break; case Order.LeftUp: Raise(0.3f, -0.6f); break; case Order.RightUp: Raise(-0.6f, 0.3f); break;
                    case Order.Clap: l = head + new Vector3(-0.05f, -0.2f, 0.3f); r = head + new Vector3(0.05f, -0.2f, 0.3f); break; case Order.Wide: l = head + new Vector3(-0.6f, -0.1f, 0); r = head + new Vector3(0.6f, -0.1f, 0); break; case Order.OnHead: l = head + new Vector3(-0.12f, 0.1f, 0); r = head + new Vector3(0.12f, 0.1f, 0); break;
                    case Order.Jump: Stand(at + Vector3.up * (t > 0.4f && t < 0.9f ? 0.8f : 0)); break; case Order.LookUp: fwd = (Vector3.forward * 0.5f + Vector3.up).normalized; break; case Order.Turn: if (t > 0.3f) fwd = -Angle.Forward(Angle.Towards(head, Arena.Stage)); break;
                    case Order.Ring: Stand(Arena.Middle + Vector3.up * 0.7f); break; case Order.OutOfRing: Stand(Arena.Middle + new Vector3(6, 0.7f, 0)); break; default: Stand(at); break;
                }
            }
        }

        [Test] public void ThePartyGamesAreInTheCatalogue()
        {
            Assert.AreEqual(Enum.GetValues(typeof(GameMode)).Length, Catalog.Modes.Length, "every mode has its page"); foreach (GameMode m in Catalog.PartyGames) { Assert.IsTrue(Catalog.Party(m)); Assert.IsFalse(Catalog.Hunting(m)); Assert.IsFalse(Catalog.Fits(m, MapId.Yellow)); Assert.AreEqual(3, Catalog.Modes[(int)m].rules.Length); }
            foreach (GameMode m in new[] { GameMode.Expedition, GameMode.Sandbox, GameMode.Infection }) Assert.IsFalse(Catalog.Party(m)); Assert.IsFalse(Catalog.Hunting(GameMode.Sandbox));
        }
        [Test] public void EveryPartyGameHasAPlaceOfItsOwn()
        {
            var scenes = new HashSet<string>(); foreach (GameMode m in Catalog.PartyGames)
            {
                MapId at = Catalog.ArenaOf(m); MapInfo i = Catalog.Place(at); Assert.IsTrue(scenes.Add(i.scene), i.scene + " is used twice"); Assert.IsFalse(Catalog.IsHome(i.scene)); Assert.AreNotEqual(Catalog.Ground.scene, i.scene); Assert.AreEqual(Array.IndexOf(Catalog.PartyGames, m), Catalog.ArenaAt(i.scene));
                foreach (MapId other in (MapId[])Enum.GetValues(typeof(MapId))) Assert.AreEqual(other == at, Catalog.Fits(m, other), m + " in " + other); foreach (GameMode g in (GameMode[])Enum.GetValues(typeof(GameMode))) if (g != m) Assert.IsFalse(Catalog.Fits(g, at), g + " in the place of " + m);
            }
            Assert.AreEqual(-1, Catalog.ArenaAt("Sandbox")); Assert.AreEqual(Catalog.PartyGames.Length, Catalog.Arenas.Length); Assert.AreEqual("Sandbox", Catalog.Place(MapId.Sandbox).scene);
        }
        [Test] public void ThePlacesOfThePartyGamesAreReallyThere()
        {
            TestLevel v = TestLevels.Open(MapId.Crater); Vector3[] tops = v.markers.Where(m => m.kind == "perch").Select(m => m.pos).ToArray(); foreach (Vector3 p in tops)
            {
                Assert.IsTrue(v.world.Sweep(p + Vector3.up * 0.6f, 0.1f, Vector3.down * 1.2f, 0, out SweepHit h), "nothing to stand on at " + p); Assert.AreEqual(p.y, p.y + 0.5f - h.distance, 0.06f, "the top at " + p + " is somewhere else"); Assert.IsTrue(Arena.Inside(GameMode.Lava, p + Vector3.up * 0.6f), "perch outside: " + p);
            }
            foreach (float y in Arena.Waves) Assert.GreaterOrEqual(tops.Count(p => p.y > y + 0.05f), 3, "somewhere to go at " + y);
            foreach (GameMode m in Catalog.PartyGames)
            {
              v = TestLevels.Open(Catalog.ArenaOf(m)); Assert.AreEqual(2, v.markers.Count(x => x.kind == "scoreboard"), m.ToString()); if (m == GameMode.SimonSays) Assert.AreEqual(Arena.Stage.y, v.nav.Height(Arena.Stage.x, Arena.Stage.z), 0.12f, "Simon stands on something"); if (m == GameMode.RedLight) Assert.AreEqual(Arena.Post.y, v.nav.Height(Arena.Post.x, Arena.Post.z), 0.12f, "she stands on something");
              for (int i = 0; i < 12; i++)
              {
                (Vector3 at, float _) = Arena.Seat(m, i); Assert.IsTrue(Arena.Inside(m, at + Vector3.up * 0.7f), m + " seat " + i); float y = v.nav.Height(at.x, at.z); Assert.IsFalse(float.IsNaN(y), m + " seat " + i + " has no floor"); Assert.AreEqual(0, y, 0.12f, m + " seat " + i); Vector3 judge = m == GameMode.RedLight ? new Vector3(96.5f, 7.4f, Arena.Post.z) : Arena.Stage + Vector3.up * 2;
                if (m == GameMode.SimonSays || m == GameMode.RedLight) Assert.IsTrue(v.nav.Sees(judge, at + Vector3.up * 0.7f), m + " seat " + i + " cannot see who is talking");
              }
            }
        }
        [Test] public void EveryPartyGamePlaysToItsEnd()
        {
            foreach (GameMode m in Catalog.PartyGames) { int wins = 0; float long_ = 0, short_ = 1e9f, worst = 0; var last = new List<string>(); for (int s = 0; s < 6; s++)
            {
                var q = new Round(m, 0, s == 5 ? 12 : s == 4 ? 2 : 6, 11 + s * 7, s % 3); q.Play(600); Assert.IsNotNull(q.host.rows, m + " never ended, seed " + s); Assert.AreEqual(q.g.players.Count, q.host.rows.Count); Assert.Greater(q.host.told, 5);
                Assert.IsTrue(q.host.rows.All(r => r.rescues >= 1 && r.rescues <= q.host.rows.Count), "everybody has a place"); Assert.IsTrue(q.host.rows.Any(r => r.rescues == 1)); foreach (ResultRow r in q.host.rows) { Assert.LessOrEqual(r.coins, 260); Assert.LessOrEqual(r.xp, 460); Assert.AreEqual(r.escaped, r.rescues == 1 && q.g.players[r.pid].chances > 0); }
                if (q.host.win) wins++; long_ = Mathf.Max(long_, q.g.Time); short_ = Mathf.Min(short_, q.g.Time); worst = Mathf.Max(worst, q.worst); last.Add($"{q.g.Time:0}s w{q.g.Wave} died{q.host.died.Count} miss{q.host.cues.Count(c => c.k == Fx.Wrong)}/{string.Join("", q.host.cues.Where(c => c.k == Fx.Wrong).GroupBy(c => c.zone).Select(k => (Slip)k.Key + "" + k.Count() + " "))}top{q.host.rows.Max(r => r.coins)}/{q.host.rows.Max(r => r.xp)}");
            } Console.WriteLine($"  {m}: wins {wins}/6, {short_:0}-{long_:0} s, biggest step {worst:0.00} m\n    " + string.Join("\n    ", last)); }
        }
        [Test] public void SimonIsFairToWhoeverListens()
        {
            for (int s = 0; s < 4; s++) { var q = new Round(GameMode.SimonSays, 1, 0, 40 + s); int said = 0, tricks = 0; float at = -1; var seen = new HashSet<Order>(); q.Play(400, () => { if (q.g.Doing != Act.Order) { q.fwd = Angle.Forward(Angle.Towards(q.head, Arena.Stage)); q.Stand(q.level.nav.CellPos(q.level.nav.Nearest(q.head.x, q.head.z)) + Vector3.up * 0.7f); return; } if (at != q.g.ActAt) { at = q.g.ActAt; if (q.g.Said) said++; else tricks++; seen.Add(q.g.Asked); } if (q.g.Said) q.Obey(q.g.Asked); }); Assert.AreEqual(3, q.Me.chances, "a player who does everything right loses nothing: " + string.Join(",", q.host.cues.Where(c => c.k == Fx.Wrong).Select(c => (Slip)c.zone))); Assert.IsTrue(q.host.win); Assert.AreEqual(Game.Orders, said + tricks); Assert.Greater(tricks, 2); Assert.Greater(seen.Count, 6); Assert.AreEqual(1, q.host.rows[0].rescues); }
        }
        [Test] public void SimonCatchesWhoeverDoesNot()
        {
            var q = new Round(GameMode.SimonSays, 1, 0, 9); q.Play(200); Assert.AreEqual(0, q.g.players[1].chances, "standing there does not work"); Assert.IsTrue(q.host.cues.Any(c => c.k == Fx.Wrong && c.zone == (int)Slip.TooSlow)); CollectionAssert.AreEqual(new[] { 1 }, q.host.died); CollectionAssert.AreEqual(new[] { 1 }, q.host.held, "he comes and fetches them himself"); Assert.IsNotNull(q.host.rows); Assert.IsFalse(q.host.win); Assert.IsFalse(q.g.Chief.Out, "and goes back to his place");
            q = new Round(GameMode.SimonSays, 1, 0, 9); q.Play(400, () => { if (q.g.Doing == Act.Order) q.Obey(q.g.Asked); else { q.fwd = Vector3.forward; q.Stand(q.level.nav.CellPos(q.level.nav.Nearest(q.head.x, q.head.z)) + Vector3.up * 0.7f); } }); Assert.AreEqual(0, q.host.cues.Count(c => c.k == Fx.Wrong && c.zone == (int)Slip.TooSlow)); Assert.AreEqual(3, q.host.cues.Count(c => c.k == Fx.Wrong && c.zone == (int)Slip.NotSaid), "whoever does everything falls for the tricks");
            q = new Round(GameMode.SimonSays, 1, 0, 9); q.Raise(0.3f, 0.3f); int wrong = 0; q.Play(60, () => { if (q.g.Doing == Act.Order && !q.g.Said && q.g.Asked == Order.HandsUp) wrong++; q.Raise(0.3f, 0.3f); }); if (wrong > 0) Assert.AreEqual(0, q.host.cues.Count(c => c.k == Fx.Wrong && c.zone == (int)Slip.NotSaid), "hands that were already up are nobody's mistake");
        }
        [Test] public void NobodyMovesOnRed()
        {
            var q = new Round(GameMode.RedLight, 1, 0, 3); int back = 0; q.host.put += (pid, h, y) => back++; Vector3 start = q.head; q.Play(120, () => { if (q.g.Doing == Act.Green) q.Stand(new Vector3(Mathf.Min(q.head.x + 0.12f, 40), 0.7f, q.head.z)); if (q.g.Doing == Act.Red && q.g.Time - q.g.ActAt > 0.6f && q.Me.chances == 3) q.Stand(q.head + Vector3.right * 0.15f); if (q.Me.chances == 2 && back == 1) { Assert.AreEqual(start.x, q.head.x, 0.3f, "back to the start"); back = 2; } });
            Assert.AreEqual(2, q.Me.chances); Assert.AreEqual(2, back);
            q = new Round(GameMode.RedLight, 1, 0, 4); q.Play(200, () => { if (q.g.Doing == Act.Green && !q.Me.finished) q.Stand(new Vector3(q.head.x + 0.14f, 0.7f, q.head.z)); }); Assert.IsTrue(q.Me.finished); Assert.Greater(Arena.Finish - Arena.Start, 65, "a long way"); Assert.IsTrue(q.host.win); Assert.AreEqual(3, q.Me.chances); Assert.Greater(q.g.Time, 25, "it is not over in a moment"); Assert.IsTrue(q.host.news.Home(1));
            q = new Round(GameMode.RedLight, 1, 0, 4); q.Play(200, () => q.Stand(q.head + Vector3.right * 0.01f)); Assert.AreEqual(0, q.g.players[1].chances); CollectionAssert.AreEqual(new[] { 1 }, q.host.held, "she takes them"); Assert.IsFalse(q.host.win);
        }
        [Test] public void TheFloorIsLava()
        {
            var q = new Round(GameMode.Lava, 1, 0, 3); q.Play(300); Assert.AreEqual(0, q.g.players[1].chances); CollectionAssert.AreEqual(new[] { 1 }, q.host.torn); CollectionAssert.IsEmpty(q.host.held, "nobody comes for them");
            q = new Round(GameMode.Lava, 1, 0, 3); float top = -1; q.Play(300, () => { top = Mathf.Max(top, q.g.LavaAt); if (q.g.Doing == Act.Calm) q.Stand(Arena.Middle + Vector3.up * 0.7f); else if (q.g.Doing == Act.Warn) { Vector3 p = q.g.Perches.First(k => k.y > q.g.LavaNext + 0.05f); q.Stand(p + Vector3.up * 0.7f); } }); Assert.AreEqual(3, q.Me.chances, string.Join(",", q.host.cues.Where(c => c.k == Fx.Wrong).Select(c => (Slip)c.zone))); Assert.IsTrue(q.host.win); Assert.AreEqual(Arena.Waves.Length, q.g.Wave); Assert.AreEqual(Arena.Waves.Last(), top, 0.01f);
            q = new Round(GameMode.Lava, 1, 0, 3); q.Play(200, () => q.Stand(q.g.Perches.OrderByDescending(k => k.y).First() + Vector3.up * 0.7f)); Assert.AreEqual(0, q.g.players[1].chances, "whoever stays on the tallest pillar loses as well"); Assert.IsTrue(q.host.cues.Where(c => c.k == Fx.Wrong).All(c => c.zone == (int)Slip.StayedUp));
        }
        [Test] public void WhoeverSeesTheTouchDecides()
        {
            var q = new Round(GameMode.HotPotato, 4, 0, 6); float apart = 2; void Row() { for (int i = 1; i <= 4; i++) { if (!q.g.players.ContainsKey(i)) continue; Vector3 h = Arena.Middle + new Vector3(i * apart - apart * 2.5f, 0.7f, 0); Vector3 hand = h + Vector3.down * 0.6f; if (i == 1) { q.Stand(h); q.r = hand; } else q.g.Pose(i, h, Vector3.forward, Vector3.zero, hand, hand, 0, false); } }
            q.Play(20, () => { if (q.g.Doing != Act.Potato) Row(); }); q = new Round(GameMode.HotPotato, 4, 0, 6); int from = 0, to = 0, far = 0; bool early = false, other = false, tooFar = false, self = false, worked = false, back = true;
            q.Play(12, () =>
            {
                Row(); if (q.g.Doing != Act.Potato || q.g.Holder == 0) return; int h = q.g.Holder; if (from == 0) { from = h; to = h == 4 ? 3 : h + 1; far = h <= 2 ? 4 : 1; early = q.g.Pass(from, to); }
                if (worked || q.g.Time - q.g.ActAt < 0.8f || h != from) return; other = q.g.Pass(to, from); self = q.g.Pass(from, from); tooFar = q.g.Pass(from, far); worked = q.g.Pass(from, to); Assert.AreEqual(to, q.g.Holder); back = q.g.Pass(to, from);
            });
            Assert.Greater(from, 0); Assert.IsFalse(early, "it has to be held for a moment first"); Assert.IsFalse(other, "only whoever has it can pass it on"); Assert.IsFalse(self); Assert.IsFalse(tooFar, "nobody has arms that long"); Assert.IsTrue(worked, "two people who are two metres apart on the host may have touched on their own screens"); Assert.IsFalse(back, "and it does not come straight back");
        }
        [Test] public void ThePotatoGoesFromHandToHand()
        {
            var q = new Round(GameMode.HotPotato, 4, 0, 6); Vector3 At(int i) => Arena.Middle + new Vector3(i * 2 - 5, 0.7f, 0); int to = 0; void Others(int touching) { for (int i = 1; i <= 4; i++) { if (!q.g.players.ContainsKey(i)) continue; Vector3 h = At(i); Vector3 hand = i == q.g.Holder && touching > 0 ? At(touching) + Vector3.down * 0.2f : h + Vector3.down * 0.6f; if (i == 1) { q.Stand(h); q.r = hand; } else q.g.Pose(i, h, Vector3.forward, Vector3.zero, h + new Vector3(-0.2f, -0.6f, 0), hand, 0, false); } }
            q.Play(40, () => { Others(to); if (q.g.Doing == Act.Potato && to == 0 && q.g.Time - q.g.ActAt > 0.6f) to = q.g.Holder % 4 + 1; }); q = new Round(GameMode.HotPotato, 4, 0, 6);
            int first = 0, second = 0; bool returned = false; q.Play(9, () => { if (q.g.Doing != Act.Potato) { Others(0); return; } if (first == 0) first = q.g.Holder; int want = first % 4 + 1; if (q.g.Holder == first && second == 0) Others(want); else { second = want; if (q.g.Time - q.g.ActAt < 2.0f && q.g.Holder == first) returned = true; Others(q.g.Holder == want ? first : 0); } }); Assert.Greater(first, 0); Assert.Greater(second, 0, "a touch passes it on"); Assert.IsFalse(returned, "and it does not come straight back");
            q = new Round(GameMode.HotPotato, 1, 0, 6); q.Play(60); Assert.IsTrue(q.host.cues.Any(c => c.k == Fx.Boom)); Assert.Less(q.g.players[1].chances, 2);
        }
        [Test] public void PeopleMayComeAndGo()
        {
            foreach (GameMode m in Catalog.PartyGames) { var q = new Round(m, 0, 6, 77); q.Play(14); q.g.Join(9, "Late"); Assert.AreEqual(1, q.g.players[9].chances, "one chance for whoever is late"); Assert.IsTrue(q.host.placed.Any(p => p.pid == 9)); q.strays.Add(new Stray(9, q.level.nav, Arena.Seat(m, 7).at, 0, 5) { game = q.g }); q.Play(5); int h = q.g.Holder; q.g.Leave(h > 0 ? h : 2); if (m == GameMode.HotPotato && q.g.Doing == Act.Potato) { Assert.AreNotEqual(h, q.g.Holder); Assert.Greater(q.g.Holder, 0, "somebody else has it now"); } q.g.Leave(3); q.Play(500); Assert.IsNotNull(q.host.rows, m + " never ended"); }
            var w = new Round(GameMode.HotPotato, 1, 3, 8); int back = w.host.placed.Count; w.Play(5, () => { if (w.g.Time > 0.5f && w.host.placed.Count == back) w.Stand(new Vector3(31, 0.7f, 20)); }); Assert.AreEqual(back + 1, w.host.placed.Count, "whoever wanders off is brought back"); Assert.IsTrue(w.host.cues.Any(c => c.k == Fx.Stray));
            var all = new Round(GameMode.SimonSays, 2, 3, 8); all.Play(9); all.g.Leave(1); all.g.Leave(2); all.Play(200); Assert.IsNotNull(all.host.rows);
        }
        [Test] public void NoApeHasLongerArmsThanAPlayer()
        {
            float worst = 0; string where = "", all = ""; foreach (GameMode m in Catalog.PartyGames) { var q = new Round(m, 0, 8, 21); var seen = new List<float>(); q.Play(240, () => { foreach (Stray s in q.strays) for (int i = 0; i < 2; i++) { float far = (s.hands[i] - s.head).magnitude; seen.Add(far); if (far > worst) { worst = far; where = $"{m} at {q.g.Time:0.0} s"; } } }); seen.Sort(); all += ($"\n{m}: half the time {seen[seen.Count / 2]:0.00} m, 99 of 100 {seen[seen.Count * 99 / 100]:0.00} m, longest {seen[seen.Count - 1]:0.00} m"); }
            Assert.LessOrEqual(worst, Stray.Longest + 0.001f, "a hand was left behind in " + where + all);
        }
        [Test] public void NobodyFightsTheOneInCharge()
        {
            var q = new Round(GameMode.SimonSays, 1, 3, 12); q.Play(3); Vector3 at = q.g.Chief.pos + new Vector3(0, 1.2f, 0.4f); q.Play(1, () => { q.Stand(at); q.g.Hit(1, q.g.Chief.id, 6); }); Assert.AreNotEqual(MonsterState.Stunned, q.g.Chief.state); Assert.IsFalse(q.g.Hunt); Assert.IsTrue(q.g.Contest); Assert.AreEqual("Simon Says", q.host.goal.title);
        }
    }
}
