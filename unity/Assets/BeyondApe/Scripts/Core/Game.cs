using System;
using System.Collections.Generic;
using UnityEngine;

namespace BeyondApe.Core
{
    /// <summary>One-off things everybody should see or hear.</summary>
    public enum Fx : byte
    {
        None, Flicker, Blackout, Relight, Whisper, Phantom, Knock, Drag, Footsteps, Phone, Groan, Splash, Tannoy,
        Notice, Withdraw, Charge, Lost, Screech, Listen, Slam, Freeze, Stun, Smack, Arrive,
        Shatter, Clunk, Insert, Ready, PowerUp, Key, Denied, Valve, Burst, Lever, Release, Tone, Chime, YourTurn, Drain, Lift, Doors, Departing, Scald,
        Turn, Mask, Reveal, Eyes, Loose, Rise, Shaken,
        Bowl, Pelt, Feat,
        Press, Cannon, Blast, Pad, PopIn, PopOut, Tidy, Full, Switch,
        Gloom, Approach, Cross, Prints, Mimic, Faces, Breath, Pound,
        Latch, Batter, Splinter, Rip, Mended, Crash,
        Bonk, Boom, Thrown, Juice, Ring, Lap, Quack, DuckRain, Score, Bell,
        Wrong, Right, Passed, Crown, Stray,
        Outage, Restored, Loom, Unmask, Vanish,
    }
    public enum EntityKind : byte { Remains, Exit, Shard, Tape, Breaker, Keypad, Digit, Board, Valve, Lever, Socket, Steam, Pad, Gate, Fusebox }
    /// <summary>Body: a piece of somebody, or all of them. Barrels and crates are too heavy for anybody but a monster.</summary>
    public enum ItemKind : byte { Fuse, Canister, Idol, Bottle, Body, Barrel, Crate, Ball, Duck, Tyre, Block, Keg, Melon, Lump, Bag }
    public enum ItemState : byte { Rest, Held, Air, Used }
    /// <summary>Held: in something's hands, and a friend can still knock it off. Dying: too late. Dead: a spirit that may come back. Lost: a spirit for good.</summary>
    public enum PlayerState : byte { Alive, Held, Dying, Dead, Escaped, Lost }

    /// <summary>Something fixed in the map that players can work: a valve, a tape, the lift.</summary>
    public sealed class Entity
    {
        public int id;
        public EntityKind kind;
        public Vector3 pos;
        public float yaw;
        public Vector3 size;
        public int state;
        /// <summary>Position among its own kind (valve 0 to 3, pad 0 to 3, ...).</summary>
        public int index;
        /// <summary>Breaker: fuses in. Keypad: digits typed. Digit: its number. Valve: its colour. Board: the order, as four decimal digits. Tape: which one. Shard and tape once taken: by whom. Remains: whose they are and what colour their fur was. Gate: a door or boards. Fusebox: the area it feeds.</summary>
        public int value;
        /// <summary>Valve: how far it has been turned, 0 to 1. Gate: how badly it has been beaten up. Fusebox: how much of it has been mended.</summary>
        public float turn;
    }

    /// <summary>Something players can pick up, carry and throw.</summary>
    public sealed class Item
    {
        public int id;
        public ItemKind kind;
        public ItemState state;
        public Vector3 pos;
        public float yaw;
        public int by, hand;
        /// <summary>For things in the air: where and how fast they were let go, and when they come to rest.</summary>
        public Vector3 from, vel;
        public float lands, flight;

        /// <summary>For bodies: which piece, whose it was, the colour of their fur, and the remains it belongs to.</summary>
        public Piece piece; public int whose, fur = -1, remains; /// <summary>For what a blade left: every cut it has, see Fragment.</summary>
        public ulong[] code; internal float cutAt = -9;
        /// <summary>For bodies: the part of it that is in the hand.</summary>
        public int part = Anywhere; public const int Anywhere = 255;
        /// <summary>The largest piece: where it lies is where its owner can be called back.</summary>
        public bool main; public Vector3 home; internal List<Vector3> way; internal int last, struck, hops; /// <summary>It belongs to the map, and comes back to its place.</summary>
        public bool fixture;
    }

    [Serializable]
    public struct Objective { public string title, hint; public int done, total, stage; }

    public struct ResultRow { public int pid; public string name; public bool escaped, beast; public int coins, xp, rescues, shards, kills; }

    /// <summary>Where the expedition reports what happened. pid 0 means everyone.</summary>
    public interface IGameHost
    {
        void EntityChanged(Entity e);
        void ItemChanged(Item i);
        /// <summary>Something solid is about to move: it must not be in its own way.</summary>
        void Loosen(Item i) { }
        /// <summary>Sandbox only. Somebody's best time on the climb, in hundredths of a second. 0 when they have left.</summary>
        void Climbed(int pid, int time) { }
        void ObjectiveChanged(Objective o);
        void PowerChanged(int zone, float power);
        /// <summary>The power of the whole building has failed, or is back.</summary>
        void Night(bool fell) { }
        void Cue(Fx k, Vector3 pos, int n = 0, int zone = 0, int about = 0, int onlyTo = 0);
        /// <summary>Something new is lying in the map that was not there when it opened.</summary>
        void EntityAdded(Entity e);
        /// <summary>A friend knocked the monster off somebody in time.</summary>
        void Saved(int pid, int by);
        /// <summary>Something has hold of somebody, and this is where. A friend can still knock it off.</summary>
        void Held(int pid, int monster, Grip left, Grip right);
        /// <summary>The body has come apart. at and yaw are where what is left will lie.</summary>
        void Torn(int pid, Vector3 at, float yaw, Takedown how, ulong cut, Vector3 swing);
        /// <summary>A beast has thrown somebody. Where they left its hands and how fast is all anybody needs to know.</summary>
        void Flung(int pid, int by, Vector3 from, Vector3 vel);
        /// <summary>They hit something, and lived.</summary>
        void Landed(int pid, float speed, int health);
        /// <summary>A monster hit somebody: with what, where on the body, where in the world, which way, and what is left of them. by is 0 when nobody did it.</summary>
        void Struck(int by, int pid, Blow k, Grip where, Vector3 at, Vector3 way, int health);
        /// <summary>Nobody came. The next seconds are the same for everyone who can see it.</summary>
        void Killing(int pid, int monster);
        /// <summary>It is over, and this is where they fell. back is how long until they return by themselves, or 0 for never.</summary>
        void Died(int pid, int monster, Vector3 at, float back);
        /// <summary>A dead player lives again, called back by a friend or by time.</summary>
        void Returned(int pid, int by, Vector3 head, float yaw);
        void Escaped(int pid);
        /// <summary>A player's part in the hunt changed: they became a beast, or put on or dropped a disguise.</summary>
        void RoleChanged(GamePlayer p);
        /// <summary>Which of the three monsters this player is, if they are one.</summary>
        BeastKind KindOf(int pid);
        /// <summary>A shapeshifter changed, and has to wait before the next time.</summary>
        void MaskReady(int pid, float wait);
        void MonsterAppeared(Monster m);
        /// <summary>Sandbox only. A monster of the maps has been sent away.</summary>
        void MonsterGone(Monster m);
        /// <summary>Sandbox only. Somebody nobody is playing should come in, as an ape or, with a kind, as one of the three beasts. Returns their seat, or 0 when all twelve are taken.</summary>
        int Newcomer(Vector3 at, float yaw, BeastKind? kind);
        /// <summary>Sandbox only. That somebody has left again.</summary>
        void Sent(int pid);
        /// <summary>Sandbox only. Somebody worked a switch.</summary>
        void SandChanged(SandFlag on, int ghosts, int found);
        /// <summary>Party games only. What is going on now.</summary>
        void ContestChanged(in ContestNews n) { }
        /// <summary>Party games only. Somebody is put where they start.</summary>
        void Placed(int pid, Vector3 head, float yaw) { }
        void Finished(bool win, List<ResultRow> rows, Dictionary<int, List<string>> tapes);
    }

    public sealed partial class GamePlayer
    {
        public int pid;
        public string name;
        public PlayerState status;
        public int strikes, shards, rescues, kills, fur;
        public readonly Prey prey = new Prey();
        public readonly Vector3[] hands = new Vector3[2];
        public readonly List<string> tapes = new List<string>();

        internal Monster heldBy;
        internal float heldAt, tornAt, scald = -9; internal Vector3 restAt; internal float restYaw;
        /// <summary>Which hands have hold of this player, where, and what that leads to.</summary>
        public Grip gripL, gripR; public Takedown end;
        /// <summary>When a dead player comes back by themselves, or 0 for never.</summary>
        internal float backAt; public Entity remains;
    }

    /// <summary>One expedition or one hunt: objectives, items, monsters, scares and scoring. Only the host runs it.</summary>
    public sealed partial class Game : IMonsterWorld
    {
        public readonly MapId map;
        public float limit;
        public readonly List<Entity> entities = new List<Entity>();
        public readonly List<Item> items = new List<Item>();
        public readonly List<Monster> monsters = new List<Monster>();
        public readonly SortedDictionary<int, GamePlayer> players = new SortedDictionary<int, GamePlayer>();
        public readonly float[] power = new float[24];
        public Objective objective;
        public bool Over { get; private set; }

        public LevelNav Nav { get; }
        public float Time { get; private set; }
        public Rng Rand { get; }
        public int Difficulty { get; }
        public IReadOnlyList<Prey> Prey => prey;

        private readonly List<Prey> prey = new List<Prey>();
        private readonly IGameHost host;
        private readonly Dictionary<string, List<Marker>> markers = new Dictionary<string, List<Marker>>();
        private readonly List<int> darkZones = new List<int>();
        private readonly List<Noise> noises = new List<Noise>();
        private readonly List<(float at, Action f)> later = new List<(float, Action)>();
        private readonly Dictionary<int, float> levers = new Dictionary<int, float>();
        private readonly List<int> seq = new List<int>();
        private readonly int startCount;
        private int stage, seqAt, round;
        private int[] order = Array.Empty<int>();
        private string code = "", typed = "";
        private float turnedAt, playing, liftAt, leaveAt, nextScare = 18, tension, lastCaught = -99;
        private bool doorOpen;
        private const int Wanted = 3;
        /// <summary>How long a friend has to knock the monster off, and how long the end takes after that.</summary>
        public const float HoldFor = 2.6f, MaulFor = Takedowns.Strain + Takedowns.After;
        /// <summary>Deaths until a player stays dead.</summary>
        public const int Lives = 1;

        public Game(MapId map, int difficulty, LevelNav nav, IEnumerable<Marker> level, IEnumerable<Zone> zones, IGameHost host, int seed, IEnumerable<(int pid, string name)> roster, GameMode mode = GameMode.Expedition, IEnumerable<int> beasts = null)
        {
            Weight.Column = null; this.map = map; this.mode = mode; Difficulty = Mathf.Clamp(difficulty, 0, 2); Nav = nav; this.host = host; Rand = new Rng(seed); limit = LimitOf(map, mode);
            foreach (var p in roster) { Join(p.pid, p.name); startCount++; }
            foreach (Marker m in level) { if (!markers.TryGetValue(m.kind, out var l)) markers[m.kind] = l = new List<Marker>(); l.Add(m); }
            for (int i = 0; i < power.Length; i++) power[i] = 1;
            foreach (Zone z in zones) if (z.dark && z.id >= 0 && z.id < power.Length) { darkZones.Add(z.id); power[z.id] = map == MapId.Yellow ? 0.03f : 0.06f; } Wire();

            if (Sandbox) { StartSandbox(zones); return; } if (Contest) { StartContest(); return; }
            Put(EntityKind.Exit, All("exit")[0]);
            foreach (Marker m in All("shard")) Put(EntityKind.Shard, m);
            var ids = new List<int>(); for (int i = 0; i < Catalog.Tapes.Length; i++) if (Catalog.Tapes[i].map == map) ids.Add(i);
            var spots = Shuffle(Some("tape")); for (int i = 0; i < ids.Count && i < spots.Count; i++) Put(EntityKind.Tape, spots[i], 0, ids[i]);

            if (Hunt) { Bottles(); StartPark(); StartHunt(beasts); return; }
            List<Marker> where;
            if (map == MapId.Baths) { var rest = new List<Marker>(All("item")); Marker first = rest[0]; rest.RemoveAt(0); where = Shuffle(rest).GetRange(0, Wanted - 1); where.Insert(0, first); } // the first idol always sinks
            else where = Spread(All("item"), Wanted);
            foreach (Marker m in where) items.Add(new Item { id = items.Count, kind = Needed, pos = m.pos, yaw = m.yaw });
            Bottles();

            if (map == MapId.Yellow)
            {
                Put(EntityKind.Breaker, All("breaker")[0]); Put(EntityKind.Keypad, All("keypad")[0]);
                for (int i = 0; i < 4; i++) code += (char)('1' + Rand.Range(9));
                var walls = Spread(All("digit"), 4); for (int i = 0; i < walls.Count; i++) Put(EntityKind.Digit, walls[i], 0, code[i] - '0');
            }
            else if (map == MapId.Pipes)
            {
                order = Shuffle(new List<int> { 0, 1, 2, 3 }).ToArray();
                Put(EntityKind.Board, All("board")[0], 0, order[0] * 1000 + order[1] * 100 + order[2] * 10 + order[3]);
                foreach (Marker m in All("valve")) Put(EntityKind.Valve, m, 0, m.index);
                foreach (Marker m in All("lever")) Put(EntityKind.Lever, m);
                foreach (Marker m in All("socket")) Put(EntityKind.Socket, m);
                foreach (Marker m in All("steam")) Put(EntityKind.Steam, m, 1);
            }
            else if (map == MapId.Harvest) { foreach (Marker m in All("socket")) Put(EntityKind.Socket, m); foreach (Marker m in All("lever")) Put(EntityKind.Lever, m); }
            else { foreach (Marker m in All("socket")) Put(EntityKind.Socket, m); foreach (Marker m in All("pad")) Put(EntityKind.Pad, m); }
            Goal();
        }

        /// <summary>How long a round may last, in seconds.</summary>
        public static float LimitOf(MapId map, GameMode mode) => (mode == GameMode.Expedition ? Catalog.Place(map).minutes : Catalog.Modes[(int)mode].minutes) * 60;

        // ---- set-up helpers ------------------------------------------------------------------------------------
        private ItemKind Needed => map == MapId.Yellow ? ItemKind.Fuse : map is MapId.Pipes or MapId.Harvest ? ItemKind.Canister : ItemKind.Idol;
        public List<Marker> All(string kind) => markers.TryGetValue(kind, out var l) ? l : throw new InvalidOperationException($"{map} has no '{kind}' marker");
        private void Bottles() { for (int i = 0; i < 6; i++) { Vector3? p = Nav.Spot(Rand, null, 0, 0); if (p.HasValue) items.Add(new Item { id = items.Count, kind = ItemKind.Bottle, pos = p.Value, yaw = Rand.Next() * 6 }); } }
        private bool Claimed(Entity e) { foreach (GamePlayer p in players.Values) if (p.remains == e) return true; return false; }
        private Entity Put(EntityKind kind, Marker m, int state = 0, int value = 0, Entity again = null)
        {
            if (again != null) { again.pos = m.pos; again.yaw = m.yaw; again.size = m.size; again.state = state; again.value = value; again.turn = 0; return again; }
            int n = 0; foreach (Entity e in entities) if (e.kind == kind) n++;
            var made = new Entity { id = entities.Count, kind = kind, pos = m.pos, yaw = m.yaw, size = m.size, state = state, index = n, value = value }; entities.Add(made); return made;
        }
        private List<T> Shuffle<T>(List<T> a) { var b = new List<T>(a); for (int i = b.Count - 1; i > 0; i--) { int j = Rand.Range(i + 1); (b[i], b[j]) = (b[j], b[i]); } return b; }
        /// <summary>Pick markers far from each other, so the group has a reason to split up.</summary>
        private List<Marker> Spread(List<Marker> a, int n)
        {
            var s = Shuffle(a); var o = new List<Marker> { s[s.Count - 1] }; s.RemoveAt(s.Count - 1);
            while (o.Count < n && s.Count > 0)
            {
                int b = 0; float bd = -1;
                for (int i = 0; i < s.Count; i++)
                {
                    float d = float.MaxValue; foreach (Marker q in o) d = Mathf.Min(d, Angle.Flat(q.pos, s[i].pos));
                    d *= 0.7f + Rand.Next() * 0.6f; if (d > bd) { bd = d; b = i; }
                }
                o.Add(s[b]); s.RemoveAt(b);
            }
            return o;
        }

        // ---- players coming and going ----------------------------------------------------------------------------
        public void Join(int pid, string name, int strikes = 0) { players[pid] = new GamePlayer { pid = pid, name = name, strikes = strikes }; players[pid].prey.pid = pid; Roll(); if (Hunt && Time > 0) Goal(); if (Contest && Time > 0 && strikes == 0) LateTo(players[pid]); }
        public void Leave(int pid)
        {
            LetGo(pid); foreach (Monster m in monsters) if (m.victim == pid) m.victim = 0;
            if (players.TryGetValue(pid, out GamePlayer gone) && gone.body != null) { gone.body.gone = true; LetVictimGo(gone.body); }
            laps.Remove(pid); if (pid >= 0 && pid < best.Length && best[pid] > 0) { best[pid] = 0; host.Climbed(pid, 0); }      // the next one in this seat starts with no time of their own
            players.Remove(pid); Roll(); if (Contest) { ContestLeft(pid); return; } if (Hunt && !Over) Goal(); Verdict();
        }
        private void Roll() { prey.Clear(); foreach (GamePlayer p in players.Values) if (!p.beast) prey.Add(p.prey); }
        private void LetGo(int pid) { foreach (Item i in items) if (i.state == ItemState.Held && i.by == pid) Drop(pid, i.id, null, Vector3.zero); }

        /// <summary>How far somebody who is being held can be from the face of what holds them.</summary>
        private const float Loosest = 1.3f;
        private static Vector3 Clutch(Monster m) => m is Beast b ? b.me.prey.head : m.pos + Vector3.up * (m.Height * 0.75f);
        /// <summary>Where a player is this tick. Everything the monsters notice comes through here.</summary>
        public void Pose(int pid, Vector3 head, Vector3 fwd, Vector3 vel, Vector3 left, Vector3 right, float voice, bool torch)
        {
            if (!players.TryGetValue(pid, out GamePlayer p)) return;
            if (p.status is PlayerState.Held or PlayerState.Dying && p.tornAt == 0 && p.toss == null && p.heldBy != null)
            {
                // Whoever is in something's hands is where those hands are, whatever their own headset says.
                Vector3 at = Clutch(p.heldBy), off = head - at; float far = off.magnitude; if (far > Loosest) { Vector3 back = off * (Loosest / far) - off; head += back; left += back; right += back; }
            }
            Prey q = p.prey; q.head = head; q.fwd = fwd; q.vel = vel; q.voice = voice; q.torch = torch; q.zone = Nav.ZoneAt(head); q.free = p.status == PlayerState.Alive && !p.ghost;
            p.hands[0] = left; p.hands[1] = right;
            if (voice > 0.12f && q.free) MakeNoise(head, 0.18f + voice * 0.55f, pid, NoiseKind.Voice);
        }

        // ---- what monsters may ask -------------------------------------------------------------------------------
        public float Lit(int zone) => zone >= 0 && zone < power.Length ? Cut(zone) ? Mathf.Min(power[zone], Cold) : power[zone] : 1;
        public bool SteamNear(Vector3 p) { foreach (Entity e in entities) if (e.kind == EntityKind.Steam && e.state == 1 && Near(p, e.pos, 6)) return true; return false; }
        IReadOnlyList<Marker> IMonsterWorld.Posts => Some("perch");
        bool IMonsterWorld.Vacant(Vector3 at, Monster by) { foreach (Monster m in monsters) if (m != by && !m.gone && Angle.Flat(m.pos, at) < 1) return false; return true; }
        bool IMonsterWorld.Floodlit(int zone) => darkZones.Contains(zone) && Lit(zone) > 0.5f;
        void IMonsterWorld.Cue(Fx k, Vector3 pos, int pid, MonsterKind who) => host.Cue(k, pos, (int)who, 0, pid);
        void IMonsterWorld.Grabbed(Monster m, int pid)
        {
            if (!players.TryGetValue(pid, out GamePlayer p) || p.status != PlayerState.Alive) return;
            if (p.gripL == Grip.None && p.gripR == Grip.None) Takedowns.Grips(Takedowns.Habit(m.Kind, Rand), out p.gripL, out p.gripR); if (m is Beast b && Bladed(b.me)) Takedowns.Armed(ref p.gripL, ref p.gripR); p.end = Takedowns.From(p.gripL, p.gripR);
            p.status = PlayerState.Held; p.prey.free = false; p.heldBy = m; p.heldAt = Time; p.tornAt = 0; p.toss = null; p.thrower = null; LetGo(pid);
            host.Held(pid, m.id, p.gripL, p.gripR); lastCaught = Time;
        }

        public void MakeNoise(Vector3 pos, float loud, int pid, NoiseKind kind)
        {
            if (noises.Count > 0) { Noise l = noises[noises.Count - 1]; if (l.pid == pid && l.kind == kind && Time - l.at < 0.12f && l.loud >= loud) return; }
            noises.Add(new Noise { pos = pos, loud = Mathf.Min(loud, 1.4f), at = Time, pid = pid, kind = kind });
        }

        // ---- what players do -------------------------------------------------------------------------------------
        private static bool Near(Vector3 a, Vector3 b, float r) => (a - b).sqrMagnitude < r * r;
        /// <summary>Up and about, with hands that work things. A beast only passes for one while it is disguised.</summary>
        private bool Acting(int pid, out GamePlayer p) => players.TryGetValue(pid, out p) && p.status == PlayerState.Alive && (!p.beast || p.masked);

        /// <summary>A hand closed on something. Anybody who is alive can pick up a body, monsters too. part is where on it.</summary>
        public bool Take(int pid, int id, int hand, int part = Item.Anywhere)
        {
            if (id < 0 || id >= items.Count || hand < 0 || hand > 1 || !players.TryGetValue(pid, out GamePlayer p) || p.status != PlayerState.Alive) return false;
            Item i = items[id]; bool heavy = Gates.Heavy(i.kind), toy = Toys.Is(i.kind); if (i.state == ItemState.Held || i.state == ItemState.Used || heavy && !Swinging(pid, out _) || !heavy && !toy && i.kind != ItemKind.Body && !Acting(pid, out _)) return false;
            Vector3 at = i.state == ItemState.Air && Time < i.lands ? p.hands[hand] : i.pos;
            if (!Near(p.hands[hand], at, heavy || toy ? 1.3f : i.kind != ItemKind.Body ? 0.8f : i.state == ItemState.Air ? 9 : 1.9f)) return false; // a body is long, and nobody's lies in quite the same way
            if (Full(pid, hand)) return false;
            if (toy && i.state == ItemState.Rest) Unstack(i.pos); if (heavy) Nav.Bar(i.pos, 0, 0.7f, 0.7f, 0); i.state = ItemState.Held; i.by = pid; i.hand = hand; i.part = part; i.way = null; host.ItemChanged(i); if (i.kind == ItemKind.Body && i.main) Warm(i.remains);
            return true;
        }

        public void Drop(int pid, int id, Vector3? pos, Vector3 vel)
        {
            if (id < 0 || id >= items.Count) return;
            Item i = items[id]; if (i.state != ItemState.Held || i.by != pid) return;
            Vector3 at = players.TryGetValue(pid, out GamePlayer p) ? p.hands[i.hand] : i.pos;
            if (pos.HasValue && Near(at, pos.Value, 1.2f)) at = pos.Value;
            vel = Vector3.ClampMagnitude(vel, Reach(i.kind, i.piece, p != null && p.beast && !p.masked, i.piece == Piece.Sliced ? Fragment.Of(i.code).share : 1));
            foreach (Entity e in entities) if ((e.kind == EntityKind.Socket || e.kind == EntityKind.Breaker) && i.kind == Needed && Near(at, e.pos, 0.55f) && Insert(e, i)) return;

            if (p != null) at = Clear(p.prey.head, at, Toys.Is(i.kind) ? Toys.Of(i.kind).girth : 0.05f);
            if (Toys.Is(i.kind)) { if (p != null) i.yaw = Mathf.Atan2(p.prey.fwd.x, p.prey.fwd.z); Square(i, ref at, vel); } i.hops = 0; Send(i, at, vel, pid, !Toys.Is(i.kind));
        }
        /// <summary>A real hand can reach through a wall that is only there in the game. What it lets go of stays on this side.</summary>
        private Vector3 Clear(Vector3 eye, Vector3 at, float girth)
        {
            IWorldQuery w = Nav.world; Vector3 d = at - eye; float far = d.magnitude; if (far > 0.05f && w.Sweep(eye, 0, d, 0.02f, out SweepHit h)) at = eye + d / far * Mathf.Max(0, h.distance - girth - 0.01f);
            for (int k = 0; k < 3 && w.Overlap(at, girth, out Vector3 off, out float deep); k++) at += off * (deep + 0.004f); return at;
        }
        /// <summary>Through the air it goes, and this is what happens where it comes down.</summary>
        private void Send(Item i, Vector3 at, Vector3 vel, int pid, bool turn = true)
        {
            bool body = i.kind == ItemKind.Body, heavy = Gates.Heavy(i.kind), toy = Toys.Is(i.kind); float girth = heavy ? Gates.Girth : body ? Takedowns.Girth(i) : toy ? Toys.Of(i.kind).girth : 0.05f; float t, speed;
            List<Vector3> way = body || heavy || toy ? new List<Vector3>() : null; Vector3 land = toy ? Toys.Path(i.kind, Nav.world, at, vel, out t, out speed, way) : ThrowPath(Nav.world, at, vel, out t, out speed, way, girth, lies: body ? Takedowns.Width(i) : 0); if (way != null) land += Vector3.down * girth; i.way = way; i.last = pid; i.struck = 0;
            i.state = ItemState.Air; i.by = 0; i.from = at; i.vel = vel; i.pos = land; i.lands = Time + t; i.flight = t; if (turn) i.yaw = Rand.Next() * 6; host.ItemChanged(i);
            float due = i.lands; if (Sandbox && way != null) Judge(way, at, pid, due, () => i.state == ItemState.Air && i.lands == due); if (toy && (i.kind == ItemKind.Keg && speed > Toys.KegGoes || i.kind == ItemKind.Melon && speed > Toys.MelonGoes)) { int hit = FirstHit(way, vel); if (hit > 0) { Vector3 where = way[hit]; After(hit / 60f, () => { if (i.state == ItemState.Air && i.lands == due) { i.pos = where + Vector3.down * girth; Lands(i, i.pos, speed); } }); return; } }
            After(t, () =>
            {
                if (i.state != ItemState.Air || i.lands != due) return;
                if (Hops(i, land)) return; if (toy) { if (!Lands(i, land, speed)) return; i.state = ItemState.Rest; i.way = null; host.ItemChanged(i); return; } if (heavy) { i.way = null; Crashed(i, land, speed); return; }
                i.state = ItemState.Rest; i.way = null; if (body) { MakeNoise(land, Mathf.Clamp(speed * 0.09f, 0.1f, 0.8f), 0, NoiseKind.Item); host.ItemChanged(i); if (i.main) Warm(i.remains); return; }
                float loud = Mathf.Min(1.1f, speed * 0.11f * (i.kind == ItemKind.Bottle ? 1.7f : 1));
                if (loud > 0.12f) MakeNoise(land, loud, 0, NoiseKind.Item);
                if (i.kind == ItemKind.Bottle && speed > 4.5f) Shatter(i, land);
                else { host.Cue(Fx.Clunk, land, Mathf.RoundToInt(speed * 10)); host.ItemChanged(i); }
            });
        }

        /// <summary>Broken glass. Another bottle turns up somewhere else later on.</summary>
        private void Shatter(Item i, Vector3 at)
        {
            i.state = ItemState.Used; i.lands = -1; host.Cue(Fx.Shatter, at); host.ItemChanged(i);
            After(70, () => { Vector3? q = Nav.Spot(Rand, null, 0, 0); if (q.HasValue) { i.state = ItemState.Rest; i.pos = q.Value; host.ItemChanged(i); } });
        }

        private int UsedParts { get { int n = 0; foreach (Item q in items) if (q.kind == Needed && q.state == ItemState.Used) n++; return n; } }

        private bool Insert(Entity e, Item i)
        {
            if (e.kind == EntityKind.Breaker) { if (e.value >= Wanted || stage != 0) return false; e.value++; Changed(e, 0); }
            else { if (e.state != 0 || stage != (map == MapId.Pipes ? 1 : 0)) return false; Changed(e, 1); }
            i.state = ItemState.Used; i.by = 0; i.pos = e.pos; host.ItemChanged(i); host.Cue(Fx.Insert, e.pos); Anger(0.08f);
            if (map == MapId.Harvest) { int z = Nav.ZoneAt(e.pos); if (darkZones.Contains(z)) { SetPower(z, 1); host.Cue(Fx.PowerUp, e.pos); } MakeNoise(e.pos, 1.1f, 0, NoiseKind.Machine); } // the lamps come on here, and everything that looks for light knows it
            if (UsedParts >= Wanted)
            {
                if (map == MapId.Baths) { Advance(1); After(2.5f, NewRound); }
                else if (map is MapId.Pipes or MapId.Harvest) Advance(2);
                else host.Cue(Fx.Ready, e.pos);
            }
            Goal(); return true;
        }

        /// <summary>Work something in the map. v is the digit for a keypad, or how far a valve was turned.</summary>
        public void Use(int pid, int id, float v = 0)
        {
            if (!Acting(pid, out GamePlayer p) || id < 0 || id >= entities.Count) return;
            Entity e = entities[id]; if (p.beast && e.kind != EntityKind.Gate) return;      // a disguised monster opens doors like everybody else, and helps with nothing
            bool Close(float r) => Near(p.hands[0], e.pos, r) || Near(p.hands[1], e.pos, r) || Near(p.prey.head, e.pos, r);
            switch (e.kind)
            {
                case EntityKind.Shard: if (e.state == 0 && Close(0.8f)) { p.shards++; e.value = pid; Changed(e, 1); if (Hunt) Gathered(e); } break;
                case EntityKind.Tape:
                    if (e.state != 0 || !Close(1)) break;
                    foreach (GamePlayer q in players.Values) q.tapes.Add(Catalog.Tapes[e.value].id);
                    Changed(e, pid); break;
                case EntityKind.Remains:
                {
                    if (e.state != 0 || !Close(1.7f)) break;
                    foreach (GamePlayer q in players.Values) if (q.remains == e && q.status == PlayerState.Dead) { p.rescues++; MakeNoise(e.pos, 0.5f, pid, NoiseKind.Machine); Return(q, pid); break; }
                    break;
                }
                case EntityKind.Breaker:
                    if (stage != 0 || e.value < Wanted || !Close(1)) break;
                    Changed(e, 1); MakeNoise(e.pos, 1.2f, 0, NoiseKind.Machine); Advance(1); host.Cue(Fx.PowerUp, e.pos);
                    for (int k = 0; k < darkZones.Count; k++) { int z = darkZones[k]; After(0.8f + k * 0.4f, () => SetPower(z, 1)); }
                    break;
                case EntityKind.Keypad: Keypad(e, Close(1.1f), Mathf.RoundToInt(v)); break;
                case EntityKind.Valve: if (Close(1.1f)) TurnValve(pid, e, v); break;
                case EntityKind.Lever: if (Close(1.1f)) PullLever(pid, e); break;
                case EntityKind.Pad: if (Close(1.3f)) PressPad(pid, e); break;
                case EntityKind.Gate: if (Close(e.size.x / 2 + 1.1f)) Swing(pid, e); break;
                case EntityKind.Fusebox: if (Close(1.1f)) Mend(pid, p, e, v); break;
            }
        }


        private void Keypad(Entity e, bool close, int digit)
        {
            if (stage != 1 || !close || e.state != 0 || digit < 0 || digit > 9) return;
            typed += (char)('0' + digit); e.value = typed.Length; Changed(e, 0); host.Cue(Fx.Key, e.pos, digit);
            if (typed.Length < 4) return;
            if (typed == code) { Changed(e, 2); Advance(2); CallLift(38 + Difficulty * 8); }
            else
            {
                e.value = 0; Changed(e, 1); host.Cue(Fx.Denied, e.pos); MakeNoise(e.pos, 1.2f, 0, NoiseKind.Machine); Anger(0.1f);
                After(1.2f, () => { if (e.state == 1) { e.value = 0; Changed(e, 0); } });
            }
            typed = "";
        }

        private void TurnValve(int pid, Entity e, float v)
        {
            if (stage != 0 || e.state != 0) return;
            e.turn = Mathf.Min(1, e.turn + Mathf.Clamp(v, 0, 0.12f));
            if (Time - turnedAt > 0.1f || e.turn >= 1) { turnedAt = Time; host.EntityChanged(e); MakeNoise(e.pos, 0.3f, pid, NoiseKind.Machine); }
            if (e.turn < 1) return;
            int n = Count(EntityKind.Valve);
            if (order[n] == e.value)
            {
                Changed(e, 1); host.Cue(Fx.Valve, e.pos, n + 1);
                if (n == 3) { foreach (Entity s in entities) if (s.kind == EntityKind.Steam) Changed(s, 0); Advance(1); }
            }
            else
            {
                host.Cue(Fx.Burst, e.pos); MakeNoise(e.pos, 1.4f, 0, NoiseKind.Machine); Anger(0.12f);
                foreach (Entity q in entities) if (q.kind == EntityKind.Valve) { q.turn = 0; Changed(q, 0); }
            }
            Goal();
        }

        private void PullLever(int pid, Entity e)
        {
            if (stage != 2 || e.state == 1) return;
            Changed(e, 1); levers[e.id] = Time; host.Cue(Fx.Lever, e.pos); MakeNoise(e.pos, 0.6f, pid, NoiseKind.Machine); Goal();
            if (levers.Count >= 2)
            {
                levers.Clear(); Advance(3); host.Cue(Fx.PowerUp, e.pos); foreach (int z in darkZones) SetPower(z, 1); CallLift(32 + Difficulty * 8); return;
            }
            After(Active() > 1 ? map == MapId.Harvest ? 6 : 3 : map == MapId.Harvest ? 30 : 16, () => { if (stage == 2 && levers.Remove(e.id)) { Changed(e, 0); host.Cue(Fx.Release, e.pos); Goal(); } });
        }

        private void PressPad(int pid, Entity e)
        {
            if (stage != 1 || playing > Time || seq.Count == 0) return;
            host.Cue(Fx.Tone, e.pos, e.index); MakeNoise(e.pos, 0.2f, pid, NoiseKind.Machine);
            if (seq[seqAt] != e.index) { host.Cue(Fx.Denied, e.pos); Anger(0.1f); seq.Clear(); After(1.6f, Play); return; }
            if (++seqAt < seq.Count) return;
            seq.Clear(); host.Cue(Fx.Chime, e.pos, round + 1); round++; Goal();
            if (round >= 3)
            {
                Vector3 c = Vector3.zero; int n = 0; foreach (Entity q in entities) if (q.kind == EntityKind.Pad) { c += q.pos; n++; }
                Advance(2); CallLift(24 + Difficulty * 6); host.Cue(Fx.Drain, c / Mathf.Max(1, n));
            }
            else After(1.8f, NewRound);
        }

        /// <summary>A slap landed on a monster. Knocks it off whoever it is holding, as long as it has not started.</summary>
        public void Hit(int pid, int monster, float speed)
        {
            if (!Acting(pid, out GamePlayer p) || monster < 0 || monster >= monsters.Count || speed < 2.2f) return;
            Monster m = monsters[monster]; Vector3 c = m.pos + Vector3.up * (m.Height * 0.5f); if (m is Beast || m is Master) return; // nobody fights a player who is the monster
            if (Mathf.Min((p.hands[0] - c).magnitude, (p.hands[1] - c).magnitude) > m.Height * 0.5f + 0.7f) return;
            host.Cue(Fx.Smack, c); if (m.state == MonsterState.Grab) Interrupt(m, pid); else if (m is Duplicate d) d.Slapped(pid);
        }
        /// <summary>Knock a monster off whoever it is holding.</summary>
        private void Interrupt(Monster m, int by)
        {
            players.TryGetValue(m.victim, out GamePlayer v); m.Stun(); if (v == null || v.status != PlayerState.Held) return;
            Free(v); if (players.TryGetValue(by, out GamePlayer p)) p.rescues++; host.Saved(v.pid, by);
        }
        private static void Free(GamePlayer v) { v.status = PlayerState.Alive; v.heldBy = null; v.gripL = v.gripR = Grip.None; }
        /// <summary>The monster is gone, because the player who was it has left. Whoever is still in one piece lives.</summary>
        private void LetVictimGo(Monster m) { foreach (GamePlayer v in players.Values) if (v.heldBy == m) { if (v.status == PlayerState.Dying && v.tornAt > 0) v.heldBy = null; else if (v.status == PlayerState.Held || v.status == PlayerState.Dying) { Free(v); host.Saved(v.pid, 0); } } }

        // ---- dying ------------------------------------------------------------------------------------------------
        /// <summary>The monster has pulled hard enough, or long enough. After this there is no way back.</summary>
        private void Tear(GamePlayer p)
        {
            Monster m = p.heldBy; p.tornAt = Time; Vector3 head = p.toss != null ? p.toss.at : p.prey.head; if (m != null) { Vector3 to = head - m.pos; to.y = 0; float far = m is Beast ? 2.4f : 3; if (to.sqrMagnitude > far * far) head = m.pos + to.normalized * 1.2f + Vector3.up * 0.6f; } p.restAt = Fell(head, m); // whatever a bad connection says, they fall at its feet
            p.restYaw = Angle.Wrap(m != null ? Angle.Towards(m.pos, p.restAt) + (Rand.Next() - 0.5f) : Rand.Next() * 6); host.Torn(p.pid, p.restAt, p.restYaw, p.end, p.end == Takedown.Cut ? p.cut : 0, p.end == Takedown.Cut ? p.swing : default); MakeNoise(p.restAt, 0.7f, 0, NoiseKind.Machine);
        }
        /// <summary>A player who is the monster has pulled its hands apart.</summary>
        public bool Pull(int pid)
        {
            if (!players.TryGetValue(pid, out GamePlayer p) || !p.beast || p.body == null) return false; foreach (GamePlayer q in players.Values)
            {
                if (q.heldBy != p.body || q.tornAt > 0) continue; if (q.status == PlayerState.Held && Time - q.heldAt >= Early) { Doom(q); Tear(q); return true; } if (q.status == PlayerState.Dying && Time - q.heldAt >= Takedowns.Soonest) { Tear(q); return true; }
            }
            return false;
        }
        /// <summary>It is over: leave what is left where they fell, and let the thing that did it feed.</summary>
        private void Die(GamePlayer p)
        {
            Monster m = p.heldBy ?? p.thrower; if (p.tornAt == 0) Tear(p); p.strikes++; Vector3 at = p.restAt; float yaw = p.restYaw; Entity e = null; lastCaught = Time;
            if (p.heldBy is Beast mine && !mine.me.stray) mine.Loose(); else p.heldBy?.Feed(at); if (m is Beast b) { b.me.kills++; if (Time - b.me.killedAt < 7) Praise(b.me, Feat.Double, 0, at, 25); b.me.killedAt = Time; }
            int same = 0; Entity oldest = null; foreach (Entity q in entities) if (q.kind == EntityKind.Remains) { if (q.state < 2) same++; if (q.state == 1 && oldest == null) oldest = q; }
            if (same >= (Sandbox ? 10 : 30) && oldest != null) { Changed(oldest, 2); Gather(oldest.id); } // a troop that keeps dying must not fill the map with warnings
            Entity spare = null; foreach (Entity q in entities) if (q.kind == EntityKind.Remains && q.state == 2 && !Claimed(q)) spare = q; // nor may a long round fill the list
            e = Put(EntityKind.Remains, new Marker { kind = "remains", pos = at, yaw = yaw, size = Vector3.one }, 0, p.pid * 10000 + p.fur, spare); e.index = (int)p.end; e.turn = Angle.Wrap((m is Beast h ? Mathf.Atan2(h.me.prey.fwd.x, h.me.prey.fwd.z) : yaw) + (Rand.Next() - 0.5f) * 1.1f); if (p.end == Takedown.Cut && p.swing.x * p.swing.x + p.swing.z * p.swing.z > 0.5f) e.turn = Mathf.Atan2(p.swing.x, p.swing.z); p.remains = e; if (spare != null) host.EntityChanged(e); else host.EntityAdded(e); Scatter(p, m, e); p.gripL = p.gripR = Grip.None; p.heldBy = null; p.thrower = null; p.toss = null;
            bool turns = mode == GameMode.Infection, ends = !turns && p.strikes >= LivesHere; p.status = ends ? PlayerState.Lost : PlayerState.Dead; float wait = ends || Sandbox && p.stray ? 0 : turns ? 3.4f : Sandbox ? 3 : Active() <= 1 ? 7 : 24; p.backAt = wait > 0 ? Time + wait : 0;
            if (ends || Sandbox && p.stray) Changed(e, 1); if (Sandbox && p.stray) Buried(p); host.Died(p.pid, m != null ? m.id : 0, at, wait); if (Hunt) Goal(); Verdict();
        }
        /// <summary>The nearest open bit of floor, so that nothing is left hanging in the air or halfway into a wall.</summary>
        private Vector3 Fell(Vector3 head, Monster m)
        {
            int near = Nav.Nearest(head.x, head.z, 4), best = -1, most = -1; if (near < 0) return m != null ? m.pos : head + Vector3.down * 0.6f; int cx = near % Nav.nx, cz = near / Nav.nx; float y = Nav.CellPos(near).y;
            for (int dz = -2; dz <= 2; dz++) for (int dx = -2; dx <= 2; dx++)
            {
                bool Open(int x, int z) => x >= 0 && z >= 0 && x < Nav.nx && z < Nav.nz && Nav.Walkable(x + z * Nav.nx) && Mathf.Abs(Nav.CellPos(x + z * Nav.nx).y - y) < 0.12f;
                if (!Open(cx + dx, cz + dz)) continue; int n = 0; for (int k = 0; k < 25; k++) if (Open(cx + dx + k % 5 - 2, cz + dz + k / 5 - 2)) n++; n = n * 4 - dx * dx - dz * dz; if (n > most) { most = n; best = cx + dx + (cz + dz) * Nav.nx; }
            }
            return best < 0 ? Nav.CellPos(near) : Nav.CellPos(best);
        }
        /// <summary>Alive again: beside whoever called them, or at the way in when nobody did.</summary>
        private void Return(GamePlayer q, int by)
        {
            q.status = PlayerState.Alive; q.health = Whole; q.backAt = 0; Entity e = q.remains; q.remains = null; if (e != null && e.state != 1 && e.state != 2) { Changed(e, by != 0 ? 2 : 1); if (by != 0) Gather(e.id); } // called back, they are whole again; alone, they start over and this stays as a warning
            Vector3 at; float yaw;
            if (by != 0 && e != null) { at = e.pos; yaw = players.TryGetValue(by, out GamePlayer p) ? Angle.Towards(at, p.prey.head) : e.yaw; } else { List<Marker> s = All("spawn"); Marker m = s[Mathf.Max(0, q.pid - 1) % s.Count]; at = m.pos; yaw = m.yaw; }
            host.Returned(q.pid, by, at + Vector3.up * 0.75f, yaw);
        }

        // ---- objectives ------------------------------------------------------------------------------------------
        private Entity First(EntityKind k) { foreach (Entity e in entities) if (e.kind == k) return e; return null; }
        private int Count(EntityKind k) { int n = 0; foreach (Entity e in entities) if (e.kind == k && e.state == 1) n++; return n; }
        private void Changed(Entity e, int state) { e.state = state; host.EntityChanged(e); }
        private void After(float s, Action f) => later.Add((Time + s, f));
        /// <summary>Players still in it: walking, held, or dead but able to come back. Beasts are not players in this sense.</summary>
        public int Active() { int n = 0; foreach (GamePlayer p in players.Values) if (p.status <= PlayerState.Dead && !p.beast) n++; return n; }
        private void Anger(float d) { foreach (Monster m in monsters) m.anger = Mathf.Min(1, m.anger + d); }
        private void Advance(int s) { stage = s; Anger(0.15f); Goal(); }

        private void Goal()
        {
            if (Hunt || Contest) { objective = Contest ? ContestGoal() : HuntGoal(); host.ObjectiveChanged(objective); return; }
            Objective O(string title, string hint, int done, int total) => new Objective { title = title, hint = hint, done = done, total = total, stage = stage };
            Objective lift = doorOpen ? O("Get in the lift", "It will not wait for long.", 0, 0) : O("Survive until the lift arrives", "Everything heard that.", 0, 0);
            int used = UsedParts;
            if (map == MapId.Yellow)
                objective = stage == 0 ? used < Wanted ? O("Find the missing fuses", "The breaker is by the service lobby. The Dim Wing has no power.", used, Wanted) : O("Throw the breaker", "All three fuses are in.", 3, 3)
                    : stage == 1 ? O("Find the four numbers", "Someone wrote the lift code on the walls. Tally marks give the order.", Count(EntityKind.Digit), 4) : lift;
            else if (map == MapId.Pipes)
                objective = stage == 0 ? O("Bleed the four valves in order", "The control room board shows the order. Wrong order, loud steam.", Count(EntityKind.Valve), 4)
                    : stage == 1 ? O("Fuel the generators", "Carry a canister to each socket in the Generator Hall.", used, Wanted)
                    : stage == 2 ? O("Pull both levers together", "They slip back if nobody pulls the other one.", levers.Count, 2) : lift;
            else if (map == MapId.Harvest)
                objective = stage == 0 ? O("Fuel the three generators", "One in the barn, one at the farmhouse, one under the mill. Light draws it.", used, Wanted)
                    : stage == 2 ? O("Ring both bells together", "One in the chapel, one at the mill. They swing out if the other stays quiet.", levers.Count, 2) : lift;
            else
                objective = stage == 0 ? O("Return the idols to their altars", "The Rotunda has three empty altars. One idol sank.", used, Wanted)
                    : stage == 1 ? O("Sing back the floor", "Listen, then press the same tiles.", round, 3) : lift;
            host.ObjectiveChanged(objective);
        }

        private void NewRound() { seq.Clear(); int n = 3 + round + (Difficulty > 1 ? 1 : 0); for (int i = 0; i < n; i++) seq.Add(Rand.Range(4)); Play(); }
        private void Play()
        {
            if (stage != 1) return;
            if (seq.Count == 0) { NewRound(); return; }
            seqAt = 0; float gap = 0.72f - Difficulty * 0.08f; playing = Time + seq.Count * gap + 0.3f;
            for (int i = 0; i < seq.Count; i++) { int k = seq[i]; After(0.3f + i * gap, () => { foreach (Entity e in entities) if (e.kind == EntityKind.Pad && e.index == k) host.Cue(Fx.Tone, e.pos, k); }); }
            Vector3 at = First(EntityKind.Pad).pos; After(seq.Count * gap + 0.4f, () => host.Cue(Fx.YourTurn, at));
        }
        private void CallLift(float s) { liftAt = Time + s; Anger(0.6f); Entity e = First(EntityKind.Exit); host.Cue(Fx.Lift, e.pos, Mathf.RoundToInt(s)); MakeNoise(e.pos, 1.4f, 0, NoiseKind.Machine); Goal(); }

        // ---- the clock -------------------------------------------------------------------------------------------
        public void Tick(float dt)
        {
            if (Over) return;
            Time += dt;
            if (Sandbox) TickSandbox(); if (Contest) TickContest(dt); else if (Hunt) TickHunt(dt); else if (monsters.Count == 0 && Time > 14 - Difficulty * 3) SpawnMonsters();
            if (Over) return;
            for (int i = later.Count - 1; i >= 0; i--) if (i < later.Count && later[i].at <= Time) { Action f = later[i].f; later.RemoveAt(i); f(); if (Over) return; }
            for (int n = 0; n < noises.Count; n++) { Noise q = noises[n]; foreach (Monster m in monsters) if (!m.gone) m.Hear(q); }
            noises.Clear();
            foreach (GamePlayer p in players.Values) p.prey.free = p.status == PlayerState.Alive && !p.ghost && p.prey.head.y > -40;
            foreach (Monster m in monsters) if (!m.gone && (m is Beast || m.Busy || !Has(SandFlag.Still))) m.Tick(dt); else m.speed = 0; foreach (Item i in items) if (i.state == ItemState.Air && Time < i.lands) { if (i.kind == ItemKind.Body) Pelt(i); else if (Toys.Is(i.kind)) Bonk(i); else if (Gates.Heavy(i.kind)) Crush(i); }
            foreach (GamePlayer p in new List<GamePlayer>(players.Values)) { if (Hunt && !p.beast) Recover(p, dt); TickPlayer(p); if (Over) return; }

            if (liftAt > 0 && !doorOpen && Time >= liftAt) { doorOpen = true; Entity x = First(EntityKind.Exit); Changed(x, 1); host.Cue(Fx.Doors, x.pos); Goal(); }
            if (doorOpen && TickLift()) return;
            if (Sandbox) return; if (Contest) { if (Time > limit && !crowned) Crown(); return; } if (Time > limit) { Finish(mode == GameMode.Infection); return; }
            TickNight(); TickCopy(); Direct(dt);
        }

        /// <summary>Nobody came. From here on there is no way back.</summary>
        private void Doom(GamePlayer p) { p.status = PlayerState.Dying; p.heldAt = Time; p.heldBy?.Maul(); host.Killing(p.pid, p.heldBy != null ? p.heldBy.id : 0); }
        private void TickPlayer(GamePlayer p)
        {
            if (p.toss != null && p.tornAt == 0) { Fly(p); return; }
            if (p.status == PlayerState.Held && Time - p.heldAt > Holds(p)) Doom(p);
            if (p.status == PlayerState.Dying && p.tornAt == 0 && Time - p.heldAt > Takedowns.Strain) Tear(p);
            if (p.status == PlayerState.Dying && p.tornAt > 0 && Time - p.tornAt > Aftermath(p)) { Die(p); return; }
            if (p.status == PlayerState.Dead && p.backAt > 0 && Time >= p.backAt) { if (mode == GameMode.Infection) Rise(p); else Return(p, 0); }
            if (p.status != PlayerState.Alive || p.beast) return;
            Vector3 h = p.prey.head;
            foreach (Entity e in entities)
            {
                if (e.kind == EntityKind.Digit && e.state == 0 && Near(h, e.pos, 3.2f) && Nav.Sees(h, Vector3.Lerp(e.pos, h, 0.12f))) { Changed(e, 1); Goal(); }
                else if (e.kind == EntityKind.Steam && e.state == 1 && Near(h, e.pos, 1.15f) && Time - p.scald > 1.4f) { p.scald = Time; host.Cue(Fx.Scald, e.pos, 0, 0, p.pid); MakeNoise(h, 0.8f, p.pid, NoiseKind.Machine); }
            }
        }

        private bool TickLift()
        {
            Entity x = First(EntityKind.Exit); int inside = 0;
            bool In(GamePlayer p) => p.status == PlayerState.Alive && !p.beast && Mathf.Abs(p.prey.head.x - x.pos.x) < x.size.x + 0.1f && Mathf.Abs(p.prey.head.z - x.pos.z) < x.size.z + 0.1f;
            foreach (GamePlayer p in players.Values) if (In(p)) inside++;
            if (inside == 0) { leaveAt = 0; return false; }
            int wait = inside == Active() ? 3 : 25; float due = Time + wait;
            if (leaveAt == 0 || due < leaveAt) { leaveAt = due; host.Cue(Fx.Departing, x.pos, wait); }
            if (Time < leaveAt) return false;
            foreach (GamePlayer p in players.Values) if (In(p)) { p.status = PlayerState.Escaped; host.Escaped(p.pid); }
            Finish(true); return true;
        }

        private void SpawnMonsters()
        {
            int n = players.Count, count = 1 + (Difficulty > 0 && n >= 5 ? 1 : 0) + (Difficulty > 1 && n >= 9 ? 1 : 0);
            var at = new List<Marker>(All("monster")); at.Sort((a, b) => NearestPrey(b.pos).CompareTo(NearestPrey(a.pos)));
            for (int i = 0; i < count; i++)
            {
                Vector3 p = at[i % at.Count].pos;
                Monster m = map == MapId.Yellow ? new Lank(i, this, p) : map == MapId.Pipes ? (Monster)new Hark(i, this, p) : map == MapId.Harvest ? new Husk(i, this, p) : new Bather(i, this, p);
                monsters.Add(m); host.MonsterAppeared(m);
            }
            host.Cue(Fx.Arrive, monsters[0].pos, (int)monsters[0].Kind);
        }
        private float NearestPrey(Vector3 m) { float d = 1e9f; foreach (Prey p in prey) d = Mathf.Min(d, Angle.Flat(p.head, m)); return d; }

        /// <summary>Paces the scares: quiet after a hunt, busier when the group has had it easy. Never piles onto a live chase.</summary>
        // ---- the building itself --------------------------------------------------------------------------------------
        /// <summary>How bad it has got, 0 to 1: time, difficulty and everything the troop has done to the place.</summary>
        public float Horror => Mathf.Clamp01(stage * 0.2f + Difficulty * 0.12f + Time / 1100 + (liftAt > 0 ? 0.4f : 0));
        private readonly List<Vector3> route = new List<Vector3>(); private Fx lastScare; private float nextJump; private readonly List<Fx> scares = new List<Fx>(); private readonly List<float> odds = new List<float>(); private float quiet;
        private void Maybe(Fx k, float w) { if (w > 0 && k != lastScare) { scares.Add(k); odds.Add(w); } }
        private Marker? Around(string kind, Vector3 at, float reach)
        {
            if (!markers.TryGetValue(kind, out List<Marker> all)) return null; int n = 0; foreach (Marker m in all) if ((m.pos - at).magnitude < reach) n++; if (n == 0) return null; int i = Rand.Range(n); foreach (Marker m in all) if ((m.pos - at).magnitude < reach && i-- == 0) return m; return null;
        }

        private void Direct(float dt)
        {
            bool hot = false; foreach (Monster m in monsters) hot |= m.state == MonsterState.Chase || m.state == MonsterState.Grab;
            tension += ((hot ? 1 : 0) - tension) * dt * (hot ? 0.8f : 0.05f); Closer(hot);
            if (hot || Time < nextScare || Time - lastCaught < 12) return;
            var free = prey.FindAll(q => q.free); if (free.Count == 0) return;
            float bad = Mathf.Clamp01(Horror + (Outage ? 0.35f : 0)); nextScare = Time + (11 + Rand.Next() * 21) * (1.2f - 0.5f * bad) * (1 + tension) * (1.15f - Difficulty * 0.15f) * (Outage ? 0.62f : 1);
            Prey p = free[Rand.Range(free.Count)]; int z = p.zone; bool alone = true; Prey other = null;
            foreach (Prey q in free) if (q != p) { if ((q.head - p.head).magnitude < 7) alone = false; other = q; }
            Vector3 flat = p.fwd; flat.y = 0; Vector3 behind = p.head - flat.normalized * 2.2f; bool lit = z != 0 && Lit(z) > 0.5f, story = !Hunt; int which = Mathf.Max(0, Catalog.TripOf(map));
            Vector3? far = FarAhead(p); Marker? door = Around("knock", p.head, 15), tv = Around("tv", p.head, 11);

            // Small things first; the worse it gets, the more often it is one of the bad ones.
            scares.Clear(); odds.Clear(); Maybe(Fx.Flicker, lit ? 1.1f : 0); Maybe(Fx.Blackout, lit ? 0.5f + 0.4f * bad : 0); Maybe(Fx.Whisper, alone ? 0.7f : 0); Maybe(Fx.Phantom, alone && story && far.HasValue ? 0.7f : 0); Maybe(Fx.Knock, 0.8f); Maybe(Fx.Phone, 0.55f); Maybe(Fx.Tannoy, 0.35f);
            Maybe(Fx.Pound, door.HasValue ? 1.2f : 0); Maybe(Fx.Faces, tv.HasValue ? 0.9f + bad : 0); Maybe(Fx.Breath, alone ? 0.6f + 0.5f * bad : 0); Maybe(Fx.Prints, alone ? 0.5f + 0.5f * bad : 0); Maybe(Fx.Cross, story && far.HasValue && Crossing.Plan(Nav, p.head, far.Value, Rand, route, out _) ? 1.1f + 0.6f * bad : 0);
            Maybe(Fx.Mimic, alone && other != null ? 0.8f + 0.4f * bad : 0); Maybe(Fx.Gloom, bad > 0.12f ? 0.4f + 0.9f * bad : 0); Maybe(Fx.Approach, alone && story && far.HasValue && bad > 0.2f && Time > nextJump ? 1 + 2 * bad : 0);
            float sum = 0; foreach (float o in odds) sum += o; float r = Rand.Next() * sum; Fx pick = scares[0]; for (int i = 0; i < scares.Count; i++) { pick = scares[i]; if ((r -= odds[i]) <= 0) break; } lastScare = pick;
            Vector3 side = Nav.Spot(Rand, p.head, 6, 16) ?? behind;
            switch (pick)
            {
                case Fx.Flicker: host.Cue(Fx.Flicker, p.head, 2 + Rand.Range(3), z); break;
                case Fx.Blackout: SetPower(z, Cold); host.Cue(Fx.Blackout, p.head, 0, z); After(6 + Rand.Next() * (5 + 5 * bad), () => { SetPower(z, 1, false); if (!Outage) host.Cue(Fx.Relight, Vector3.zero, 0, z); }); break;
                case Fx.Whisper: host.Cue(Fx.Whisper, behind, 0, 0, p.pid, p.pid); break;
                case Fx.Phantom: host.Cue(Fx.Phantom, far.Value, which, 0, p.pid, p.pid); break;
                case Fx.Knock: int k = Rand.Range(3); host.Cue(k == 0 ? Fx.Knock : k == 1 ? Fx.Drag : Fx.Footsteps, side); break;
                case Fx.Phone: host.Cue(map == MapId.Yellow ? Fx.Phone : map == MapId.Pipes ? Fx.Groan : map == MapId.Harvest ? Fx.Drag : Fx.Splash, side); break;
                case Fx.Tannoy: host.Cue(Fx.Tannoy, side, Rand.Range(4)); break;
                case Fx.Pound: host.Cue(Fx.Pound, door.Value.pos, 3 + Rand.Range(3), z); break;
                case Fx.Faces: host.Cue(Fx.Faces, tv.Value.pos, 0, z); break;
                case Fx.Breath: host.Cue(Fx.Breath, behind, 0, 0, p.pid, p.pid); break;
                case Fx.Prints: host.Cue(Fx.Prints, Nav.Spot(Rand, p.head, 5, 10, q => Nav.Sees(p.head, q + Vector3.up * 0.5f), 120) ?? side, 0, 0, p.pid, p.pid); break;
                case Fx.Cross: host.Cue(Fx.Cross, far.Value, which, z, p.pid, alone ? p.pid : 0); nextScare += 5; break;
                case Fx.Mimic: host.Cue(Fx.Mimic, Nav.Spot(Rand, p.head, 6, 13, q => !Nav.Sees(p.head, q + Vector3.up), 120) ?? side, 0, 0, other.pid, p.pid); break;
                case Fx.Gloom: host.Cue(Fx.Gloom, Nav.Spot(Rand, p.head, 12, 22, q => Nav.Sees(p.head, q + Vector3.up * 1.4f), 200) ?? side, 0, z, p.pid); nextScare += 7; break;
                case Fx.Approach: host.Cue(Fx.Approach, far.Value, which, 0, p.pid, p.pid); nextScare += 9; nextJump = Time + 130 + Rand.Next() * 90; break; // the worst one has to stay rare
            }
        }
        /// <summary>
        /// Nobody is ever safe for long. When no monster has been near anybody for a while, one that nobody can see is somewhere closer the next time it is heard of.
        /// It never comes out in front of someone, and never while a chase is on.
        /// </summary>
        private void Closer(bool hot)
        {
            if (Sandbox || Hunt || hot || Time - lastCaught < 25) { quiet = Time; return; } float near = 99; foreach (Monster m in monsters) if (!m.gone) foreach (Prey q in prey) if (q.free) near = Mathf.Min(near, Angle.Flat(m.pos, q.head));
            if (near < 15) { quiet = Time; return; } if (Time - quiet < (52 - 9 * Difficulty - 18 * Horror) * (Outage ? 0.55f : 1)) return; quiet = Time - 30; // try again soon if there is no good place now
            Prey p = null; int n = 0; foreach (Prey q in prey) if (q.free && Rand.Range(++n) == 0) p = q; if (p == null) return;
            bool Hid(Vector3 at) { foreach (Prey q in prey) if (q.free && (Angle.Flat(at, q.head) < 13 || Nav.Sees(q.head, at + Vector3.up * 1.5f) || Nav.Sees(q.head, at + Vector3.up * 0.5f))) return false; return true; }
            foreach (Monster m in monsters) { if (m.gone || m.Busy || m is Beast || m.state != MonsterState.Roam && m.state != MonsterState.Search && m.state != MonsterState.Idle || !Hid(m.pos)) continue; if (Nav.Spot(Rand, p.head, 15, 25, Hid, 160) is Vector3 to && Nav.PathLength(to, p.head) < 60) { m.Slip(to, p.head); quiet = Time; return; } }
        }
        private Vector3? FarAhead(Prey p) => Nav.Spot(Rand, p.head, 7, 18, q => { Vector3 v = q + Vector3.up * 1.8f - p.head; return Vector3.Dot(v.normalized, p.fwd) > 0.6f && Nav.Sees(p.head, q + Vector3.up * 1.8f); }, 160);

        private bool AllDead() { int n = 0; foreach (GamePlayer p in players.Values) if (p.status <= PlayerState.Dead && !p.beast) { if (p.status != PlayerState.Dead) return false; n++; } return n > 0; }
        private void Verdict()
        {
            if (Over || Sandbox || Contest) return;
            if (Hunt && Beasts == 0) { Finish(true); return; }
            if (Active() == 0) { if (Hunt) After(4, () => { if (Active() == 0) Finish(false); }); else Finish(false); return; } // a hunt gives the last death a moment to be seen
            if (startCount > 1 && Active() > 1 && AllDead() && mode != GameMode.Infection) After(1.5f, () => { if (AllDead()) Finish(false); });
        }
        /// <summary>The host called it off.</summary>
        public void Abandon() => Finish(false);
        private void Finish(bool win)
        {
            if (Over) return;
            Over = true; int total = 0; foreach (GamePlayer p in players.Values) total += p.shards;
            float k = 1 + Difficulty * 0.35f; var rows = new List<ResultRow>(); var tapes = new Dictionary<int, List<string>>();
            foreach (GamePlayer p in players.Values)
            {
                bool esc = p.status == PlayerState.Escaped || win && mode == GameMode.Infection && !p.beast && p.status <= PlayerState.Held; tapes[p.pid] = p.tapes; if (Contest) { rows.Add(ContestScore(p)); continue; } if (Hunt) { rows.Add(HuntScore(p, win, esc)); continue; }
                rows.Add(new ResultRow
                {
                    pid = p.pid, name = p.name, escaped = esc, shards = p.shards, rescues = p.rescues,
                    coins = Mathf.RoundToInt((total * 2 + p.shards * 2 + (esc ? 60 : 0) + p.rescues * 15) * k),
                    xp = Mathf.RoundToInt((40 + stage * 35 + (esc ? 150 : 0) + p.rescues * 30 + Mathf.Min(Time / 6, 60)) * k),
                });
            }
            host.Finished(win, rows, tapes);
        }

        /// <summary>The step of a flight on which it first hits something, or 0.</summary>
        private static int FirstHit(List<Vector3> way, Vector3 vel) { Vector3 v = vel; for (int k = 1; k < way.Count; k++) { Vector3 w = (way[k] - way[k - 1]) * 60; if ((w - v).magnitude > 1.6f && k > 1) return k; v = w; } return 0; }
        /// <summary>A toss with a few dull bounces. Everyone runs the same steps, so what you see is where it lands.</summary>
        public static Vector3 ThrowPath(IWorldQuery world, Vector3 from, Vector3 vel, out float time, out float speed, List<Vector3> each = null, float girth = 0.05f, float bounce = 0.32f, float keep = 0.62f, float lies = 0)
        {
            Vector3 p = from, v = vel; const float dt = 1f / 60f; time = 0; speed = 0; int still = 0, tips = 0;
            for (int i = 0; i < 480; i++)
            {
                float top = lies > 0 && Weight.Water != null ? Weight.Water(p) : float.NegativeInfinity; bool wet = p.y - girth < top;
                if (wet)
                {
                    // It goes under, comes up again and drifts to a stop, which is what everybody sees it do.
                    if (speed == 0) speed = v.magnitude; v.y += ((top - p.y) * 25 - v.y * 10) * dt; v.x *= 0.96f; v.z *= 0.96f; if (v.magnitude < 0.25f && Mathf.Abs(top - p.y) < 0.06f) { each?.Add(p); break; }
                }
                else { v.y -= Weight.Pull * dt; if (Weight.Column != null) v += Weight.Lift(p, v) * dt; }
                Vector3 m = v * dt; time += dt;
                if (world.Sweep(p, girth, m, 0.002f, out SweepHit hit))
                {
                    p += m.normalized * Mathf.Max(0, hit.distance - 0.002f);
                    float into = Vector3.Dot(v, hit.normal); if (speed == 0) speed = v.magnitude;
                    if (into < 0) v -= hit.normal * (into * (1 + bounce));
                    v *= keep;
                    if (!wet && hit.normal.y > 0.6f && v.magnitude < 0.55f && ++still > 2)
                    {
                        if (lies <= 0 || tips++ > 12 || !Takedowns.Tips(world, p, girth, lies, v, out Vector3 over)) { each?.Add(p); break; }
                        v = over * 1.3f + Vector3.up * 0.6f; still = 0; // a ball could stay up here, a body slumps over the edge
                    }
                }
                else p += m;
                each?.Add(p); if (p.y < -30) break;
            }
            return p;
        }
    }
}
