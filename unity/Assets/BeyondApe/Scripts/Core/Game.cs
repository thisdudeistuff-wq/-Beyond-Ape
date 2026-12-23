using System;
using System.Collections.Generic;
using UnityEngine;

namespace BeyondApe.Core
{
    /// <summary>One-off things everybody should see or hear.</summary>
    public enum Fx : byte
    {
        None, Flicker, Blackout, Relight, Whisper, Phantom, Knock, Drag, Footsteps, Phone, Groan, Splash, Tannoy,
        Notice, Withdraw, Charge, Lost, Screech, Listen, Slam, Freeze, Stun, Grab, Smack, Arrive,
        Shatter, Clunk, Insert, Ready, PowerUp, Key, Denied, Valve, Burst, Lever, Release, Tone, Chime, YourTurn, Drain, Lift, Doors, Departing, Scald,
    }
    public enum EntityKind : byte { Cage, Exit, Shard, Tape, Breaker, Keypad, Digit, Board, Valve, Lever, Socket, Steam, Pad }
    public enum ItemKind : byte { Fuse, Canister, Idol, Bottle }
    public enum ItemState : byte { Rest, Held, Air, Used }
    public enum PlayerState : byte { Alive, Held, Caught, Escaped, Lost }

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
        /// <summary>Breaker: fuses in. Keypad: digits typed. Digit: its number. Valve: its colour. Board: the order, as four decimal digits. Tape: which one. Shard and tape once taken: by whom.</summary>
        public int value;
        /// <summary>Valve: how far it has been turned, 0 to 1.</summary>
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
        public float lands;
    }

    [Serializable]
    public struct Objective { public string title, hint; public int done, total, stage; }

    public struct ResultRow { public int pid; public string name; public bool escaped; public int coins, xp, rescues, shards; }

    /// <summary>Where the expedition reports what happened. pid 0 means everyone.</summary>
    public interface IGameHost
    {
        void EntityChanged(Entity e);
        void ItemChanged(Item i);
        void ObjectiveChanged(Objective o);
        void PowerChanged(int zone, float power);
        void Cue(Fx k, Vector3 pos, int n = 0, int zone = 0, int about = 0, int onlyTo = 0);
        void Teleport(int pid, Vector3 head, float yaw);
        void Caught(int pid, int monster);
        void Freed(int pid, int by);
        void Escaped(int pid);
        /// <summary>Caught three times: this player is out and carries on as a ghost.</summary>
        void Retired(int pid);
        void MonsterAppeared(Monster m);
        void Finished(bool win, List<ResultRow> rows, Dictionary<int, List<string>> tapes);
    }

    public sealed class GamePlayer
    {
        public int pid;
        public string name;
        public PlayerState status;
        public int strikes, shards, rescues;
        public readonly Prey prey = new Prey();
        public readonly Vector3[] hands = new Vector3[2];
        public readonly List<string> tapes = new List<string>();

        internal Monster heldBy;
        internal float heldAt, cagedAt, scald = -9;
    }

    /// <summary>One expedition: objectives, items, monsters, scares and scoring. Only the host runs it.</summary>
    public sealed class Game : IMonsterWorld
    {
        public readonly MapId map;
        public readonly float limit;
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

        public Game(MapId map, int difficulty, LevelNav nav, IEnumerable<Marker> level, IEnumerable<Zone> zones, IGameHost host, int seed, IEnumerable<(int pid, string name)> roster)
        {
            this.map = map; Difficulty = Mathf.Clamp(difficulty, 0, 2); Nav = nav; this.host = host; Rand = new Rng(seed); limit = Catalog.Maps[(int)map].minutes * 60;
            foreach (var p in roster) { Join(p.pid, p.name); startCount++; }
            foreach (Marker m in level) { if (!markers.TryGetValue(m.kind, out var l)) markers[m.kind] = l = new List<Marker>(); l.Add(m); }
            for (int i = 0; i < power.Length; i++) power[i] = 1;
            foreach (Zone z in zones) if (z.dark && z.id >= 0 && z.id < power.Length) { darkZones.Add(z.id); power[z.id] = map == MapId.Yellow ? 0.03f : 0.06f; }

            Put(EntityKind.Cage, All("cage")[0]); Put(EntityKind.Exit, All("exit")[0]);
            foreach (Marker m in All("shard")) Put(EntityKind.Shard, m);
            var ids = new List<int>(); for (int i = 0; i < Catalog.Tapes.Length; i++) if (Catalog.Tapes[i].map == map) ids.Add(i);
            var spots = Shuffle(All("tape")); for (int i = 0; i < ids.Count && i < spots.Count; i++) Put(EntityKind.Tape, spots[i], 0, ids[i]);

            List<Marker> where;
            if (map == MapId.Baths) { var rest = new List<Marker>(All("item")); Marker first = rest[0]; rest.RemoveAt(0); where = Shuffle(rest).GetRange(0, Wanted - 1); where.Insert(0, first); } // the first idol always sinks
            else where = Spread(All("item"), Wanted);
            foreach (Marker m in where) items.Add(new Item { id = items.Count, kind = Needed, pos = m.pos, yaw = m.yaw });
            for (int i = 0; i < 6; i++) { Vector3? p = nav.Spot(Rand, null, 0, 0); if (p.HasValue) items.Add(new Item { id = items.Count, kind = ItemKind.Bottle, pos = p.Value, yaw = Rand.Next() * 6 }); }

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
            else { foreach (Marker m in All("socket")) Put(EntityKind.Socket, m); foreach (Marker m in All("pad")) Put(EntityKind.Pad, m); }
            Goal();
        }

        // ---- set-up helpers ------------------------------------------------------------------------------------
        private ItemKind Needed => map == MapId.Yellow ? ItemKind.Fuse : map == MapId.Pipes ? ItemKind.Canister : ItemKind.Idol;
        private List<Marker> All(string kind) => markers.TryGetValue(kind, out var l) ? l : throw new InvalidOperationException($"{map} has no '{kind}' marker");
        private void Put(EntityKind kind, Marker m, int state = 0, int value = 0)
        {
            int n = 0; foreach (Entity e in entities) if (e.kind == kind) n++;
            entities.Add(new Entity { id = entities.Count, kind = kind, pos = m.pos, yaw = m.yaw, size = m.size, state = state, index = n, value = value });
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
        public void Join(int pid, string name, int strikes = 0) { players[pid] = new GamePlayer { pid = pid, name = name, strikes = strikes }; players[pid].prey.pid = pid; Roll(); }
        public void Leave(int pid)
        {
            LetGo(pid); foreach (Monster m in monsters) if (m.victim == pid) m.victim = 0;
            players.Remove(pid); Roll(); Verdict();
        }
        private void Roll() { prey.Clear(); foreach (GamePlayer p in players.Values) prey.Add(p.prey); }
        private void LetGo(int pid) { foreach (Item i in items) if (i.state == ItemState.Held && i.by == pid) Drop(pid, i.id, null, Vector3.zero); }

        /// <summary>Where a player is this tick. Everything the monsters notice comes through here.</summary>
        public void Pose(int pid, Vector3 head, Vector3 fwd, Vector3 vel, Vector3 left, Vector3 right, float voice, bool torch)
        {
            if (!players.TryGetValue(pid, out GamePlayer p)) return;
            Prey q = p.prey; q.head = head; q.fwd = fwd; q.vel = vel; q.voice = voice; q.torch = torch; q.zone = Nav.ZoneAt(head); q.free = p.status == PlayerState.Alive;
            p.hands[0] = left; p.hands[1] = right;
            if (voice > 0.12f && q.free) MakeNoise(head, 0.18f + voice * 0.55f, pid, NoiseKind.Voice);
        }

        // ---- what monsters may ask -------------------------------------------------------------------------------
        public float Lit(int zone) => zone >= 0 && zone < power.Length ? power[zone] : 1;
        public bool SteamNear(Vector3 p) { foreach (Entity e in entities) if (e.kind == EntityKind.Steam && e.state == 1 && Near(p, e.pos, 6)) return true; return false; }
        void IMonsterWorld.Cue(Fx k, Vector3 pos, int pid) => host.Cue(k, pos, 0, 0, pid);
        void IMonsterWorld.Grabbed(Monster m, int pid)
        {
            if (!players.TryGetValue(pid, out GamePlayer p) || p.status != PlayerState.Alive) return;
            p.status = PlayerState.Held; p.prey.free = false; p.heldBy = m; p.heldAt = Time; LetGo(pid);
            host.Cue(Fx.Grab, m.pos, m.id, 0, pid); lastCaught = Time;
        }

        public void MakeNoise(Vector3 pos, float loud, int pid, NoiseKind kind)
        {
            if (noises.Count > 0) { Noise l = noises[noises.Count - 1]; if (l.pid == pid && l.kind == kind && Time - l.at < 0.12f && l.loud >= loud) return; }
            noises.Add(new Noise { pos = pos, loud = Mathf.Min(loud, 1.4f), at = Time, pid = pid, kind = kind });
        }

        // ---- what players do -------------------------------------------------------------------------------------
        private static bool Near(Vector3 a, Vector3 b, float r) => (a - b).sqrMagnitude < r * r;
        private bool Acting(int pid, out GamePlayer p) => players.TryGetValue(pid, out p) && p.status == PlayerState.Alive;

        public bool Take(int pid, int id, int hand)
        {
            if (!Acting(pid, out GamePlayer p) || id < 0 || id >= items.Count || hand < 0 || hand > 1) return false;
            Item i = items[id]; if (i.state == ItemState.Held || i.state == ItemState.Used) return false;
            Vector3 at = i.state == ItemState.Air && Time < i.lands ? p.hands[hand] : i.pos;
            if (!Near(p.hands[hand], at, 0.8f)) return false;
            foreach (Item q in items) if (q.state == ItemState.Held && q.by == pid && q.hand == hand) return false;
            i.state = ItemState.Held; i.by = pid; i.hand = hand; host.ItemChanged(i);
            return true;
        }

        public void Drop(int pid, int id, Vector3? pos, Vector3 vel)
        {
            if (id < 0 || id >= items.Count) return;
            Item i = items[id]; if (i.state != ItemState.Held || i.by != pid) return;
            Vector3 at = players.TryGetValue(pid, out GamePlayer p) ? p.hands[i.hand] : i.pos;
            if (pos.HasValue && Near(at, pos.Value, 1.2f)) at = pos.Value;
            vel = Vector3.ClampMagnitude(vel, 14);
            foreach (Entity e in entities) if ((e.kind == EntityKind.Socket || e.kind == EntityKind.Breaker) && i.kind == Needed && Near(at, e.pos, 0.55f) && Insert(e, i)) return;

            Vector3 land = ThrowPath(Nav.world, at, vel, out float t, out float speed);
            i.state = ItemState.Air; i.by = 0; i.from = at; i.vel = vel; i.pos = land; i.lands = Time + t; i.yaw = Rand.Next() * 6; host.ItemChanged(i);
            float due = i.lands;
            After(t, () =>
            {
                if (i.state != ItemState.Air || i.lands != due) return;
                i.state = ItemState.Rest;
                float loud = Mathf.Min(1.1f, speed * 0.11f * (i.kind == ItemKind.Bottle ? 1.7f : 1));
                if (loud > 0.12f) MakeNoise(land, loud, 0, NoiseKind.Item);
                if (i.kind == ItemKind.Bottle && speed > 4.5f)
                {
                    i.state = ItemState.Used; host.Cue(Fx.Shatter, land); host.ItemChanged(i);
                    After(70, () => { Vector3? q = Nav.Spot(Rand, null, 0, 0); if (q.HasValue) { i.state = ItemState.Rest; i.pos = q.Value; host.ItemChanged(i); } });
                }
                else { host.Cue(Fx.Clunk, land, Mathf.RoundToInt(speed * 10)); host.ItemChanged(i); }
            });
        }

        private int UsedParts { get { int n = 0; foreach (Item q in items) if (q.kind == Needed && q.state == ItemState.Used) n++; return n; } }

        private bool Insert(Entity e, Item i)
        {
            if (e.kind == EntityKind.Breaker) { if (e.value >= Wanted || stage != 0) return false; e.value++; Changed(e, 0); }
            else { if (e.state != 0 || stage != (map == MapId.Pipes ? 1 : 0)) return false; Changed(e, 1); }
            i.state = ItemState.Used; i.by = 0; i.pos = e.pos; host.ItemChanged(i); host.Cue(Fx.Insert, e.pos); Anger(0.08f);
            if (UsedParts >= Wanted)
            {
                if (map == MapId.Baths) { Advance(1); After(2.5f, NewRound); }
                else if (map == MapId.Pipes) Advance(2);
                else host.Cue(Fx.Ready, e.pos);
            }
            Goal(); return true;
        }

        /// <summary>Work something in the map. v is the digit for a keypad, or how far a valve was turned.</summary>
        public void Use(int pid, int id, float v = 0)
        {
            if (!Acting(pid, out GamePlayer p) || id < 0 || id >= entities.Count) return;
            Entity e = entities[id];
            bool Close(float r) => Near(p.hands[0], e.pos, r) || Near(p.hands[1], e.pos, r) || Near(p.prey.head, e.pos, r);
            switch (e.kind)
            {
                case EntityKind.Shard: if (e.state == 0 && Close(0.8f)) { p.shards++; e.value = pid; Changed(e, 1); } break;
                case EntityKind.Tape:
                    if (e.state != 0 || !Close(1)) break;
                    foreach (GamePlayer q in players.Values) q.tapes.Add(Catalog.Tapes[e.value].id);
                    Changed(e, pid); break;
                case EntityKind.Cage:
                {
                    if (!Close(1.9f)) break;
                    int n = 0; foreach (GamePlayer q in players.Values) if (q.status == PlayerState.Caught) { Release(q, pid); n++; }
                    if (n == 0) break;
                    p.rescues += n; OpenCage(); MakeNoise(e.pos, 0.8f, pid, NoiseKind.Machine); break;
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
            }
        }

        private void OpenCage() { Entity c = First(EntityKind.Cage); Changed(c, 1); After(6, () => Changed(c, 0)); }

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
            After(Active() > 1 ? 3 : 16, () => { if (stage == 2 && levers.Remove(e.id)) { Changed(e, 0); host.Cue(Fx.Release, e.pos); Goal(); } });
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

        /// <summary>A slap landed on a monster. Knocks it off whoever it is holding.</summary>
        public void Hit(int pid, int monster, float speed)
        {
            if (!Acting(pid, out GamePlayer p) || monster < 0 || monster >= monsters.Count || speed < 2.2f) return;
            Monster m = monsters[monster]; Vector3 c = m.pos + Vector3.up * (m.Height * 0.5f);
            if (Mathf.Min((p.hands[0] - c).magnitude, (p.hands[1] - c).magnitude) > m.Height * 0.5f + 0.7f) return;
            host.Cue(Fx.Smack, c); if (m.victim == 0) return;
            players.TryGetValue(m.victim, out GamePlayer v); m.Stun();
            if (v != null && v.status == PlayerState.Held) { v.status = PlayerState.Alive; v.heldBy = null; p.rescues++; host.Freed(v.pid, pid); }
        }

        private void Release(GamePlayer q, int by) { q.status = PlayerState.Alive; host.Freed(q.pid, by); }

        // ---- objectives ------------------------------------------------------------------------------------------
        private Entity First(EntityKind k) { foreach (Entity e in entities) if (e.kind == k) return e; return null; }
        private int Count(EntityKind k) { int n = 0; foreach (Entity e in entities) if (e.kind == k && e.state == 1) n++; return n; }
        private void Changed(Entity e, int state) { e.state = state; host.EntityChanged(e); }
        private void SetPower(int zone, float v) { power[zone] = v; host.PowerChanged(zone, v); }
        private void After(float s, Action f) => later.Add((Time + s, f));
        /// <summary>Players still in it: walking, held or caged.</summary>
        public int Active() { int n = 0; foreach (GamePlayer p in players.Values) if (p.status <= PlayerState.Caught) n++; return n; }
        private void Anger(float d) { foreach (Monster m in monsters) m.anger = Mathf.Min(1, m.anger + d); }
        private void Advance(int s) { stage = s; Anger(0.15f); Goal(); }

        private void Goal()
        {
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
            if (monsters.Count == 0 && Time > 14 - Difficulty * 3) SpawnMonsters();
            for (int i = later.Count - 1; i >= 0; i--) if (i < later.Count && later[i].at <= Time) { Action f = later[i].f; later.RemoveAt(i); f(); if (Over) return; }
            for (int n = 0; n < noises.Count; n++) { Noise q = noises[n]; foreach (Monster m in monsters) m.Hear(q); }
            noises.Clear();
            foreach (GamePlayer p in players.Values) p.prey.free = p.status == PlayerState.Alive && p.prey.head.y > -40;
            foreach (Monster m in monsters) m.Tick(dt);
            foreach (GamePlayer p in new List<GamePlayer>(players.Values)) { TickPlayer(p); if (Over) return; }

            if (liftAt > 0 && !doorOpen && Time >= liftAt) { doorOpen = true; Entity x = First(EntityKind.Exit); Changed(x, 1); host.Cue(Fx.Doors, x.pos); Goal(); }
            if (doorOpen && TickLift()) return;
            if (Time > limit) { Finish(false); return; }
            Direct(dt);
        }

        private void TickPlayer(GamePlayer p)
        {
            Entity cage = First(EntityKind.Cage);
            if (p.status == PlayerState.Held && Time - p.heldAt > 2.8f)
            {
                Monster m = p.heldBy; p.heldBy = null; p.strikes++; if (m != null) m.Stun();
                p.status = PlayerState.Caught; p.cagedAt = Time; host.Caught(p.pid, m != null ? m.id : 0);
                if (p.strikes >= 3) { p.status = PlayerState.Lost; host.Retired(p.pid); }
                else { float a = p.pid * 1.7f; host.Teleport(p.pid, cage.pos + new Vector3(Mathf.Cos(a) * 0.35f, 0.7f, Mathf.Sin(a) * 0.35f), cage.yaw); }
                Verdict();
            }
            if (p.status == PlayerState.Caught && Time - p.cagedAt > (Active() <= 1 ? 9 : 50)) { Release(p, 0); OpenCage(); }
            if (p.status != PlayerState.Alive) return;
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
            bool In(GamePlayer p) => p.status == PlayerState.Alive && Mathf.Abs(p.prey.head.x - x.pos.x) < x.size.x + 0.1f && Mathf.Abs(p.prey.head.z - x.pos.z) < x.size.z + 0.1f;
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
                Monster m = map == MapId.Yellow ? new Lank(i, this, p) : map == MapId.Pipes ? (Monster)new Hark(i, this, p) : new Bather(i, this, p);
                monsters.Add(m); host.MonsterAppeared(m);
            }
            host.Cue(Fx.Arrive, monsters[0].pos);
        }
        private float NearestPrey(Vector3 m) { float d = 1e9f; foreach (Prey p in prey) d = Mathf.Min(d, Angle.Flat(p.head, m)); return d; }

        /// <summary>Paces the scares: quiet after a hunt, busier when the group has had it easy. Never piles onto a live chase.</summary>
        private void Direct(float dt)
        {
            bool hot = false; foreach (Monster m in monsters) hot |= m.state == MonsterState.Chase || m.state == MonsterState.Grab;
            tension += ((hot ? 1 : 0) - tension) * dt * (hot ? 0.8f : 0.05f);
            if (hot || Time < nextScare || Time - lastCaught < 12) return;
            var free = prey.FindAll(q => q.free); if (free.Count == 0) return;
            nextScare = Time + (16 + Rand.Next() * 26) * (1 + tension) * (1.15f - Difficulty * 0.15f);
            Prey p = free[Rand.Range(free.Count)]; int z = p.zone; float r = Rand.Next(); bool alone = true;
            foreach (Prey q in free) if (q != p && (q.head - p.head).magnitude < 7) alone = false;
            Vector3 flat = p.fwd; flat.y = 0; Vector3 behind = p.head - flat.normalized * 2.2f;
            Vector3 side = Nav.Spot(Rand, p.head, 6, 16) ?? behind;
            bool lit = z != 0 && Lit(z) > 0.5f;
            if (r < 0.2f && lit) host.Cue(Fx.Flicker, p.head, 2 + Rand.Range(3), z);
            else if (r < 0.34f && lit) { SetPower(z, 0.02f); host.Cue(Fx.Blackout, p.head, 0, z); After(6 + Rand.Next() * 5, () => { SetPower(z, 1); host.Cue(Fx.Relight, Vector3.zero, 0, z); }); }
            else if (r < 0.48f && alone) host.Cue(Fx.Whisper, behind, 0, 0, p.pid, p.pid);
            else if (r < 0.62f && alone && FarAhead(p) is Vector3 far) host.Cue(Fx.Phantom, far, (int)map, 0, p.pid, p.pid);
            else if (r < 0.78f) { int k = Rand.Range(3); host.Cue(k == 0 ? Fx.Knock : k == 1 ? Fx.Drag : Fx.Footsteps, side); }
            else if (r < 0.9f) host.Cue(map == MapId.Yellow ? Fx.Phone : map == MapId.Pipes ? Fx.Groan : Fx.Splash, side);
            else host.Cue(Fx.Tannoy, side, Rand.Range(4));
        }
        private Vector3? FarAhead(Prey p) => Nav.Spot(Rand, p.head, 9, 18, q => { Vector3 v = q + Vector3.up * 1.8f - p.head; return Vector3.Dot(v.normalized, p.fwd) > 0.75f && Nav.Sees(p.head, q + Vector3.up * 1.8f); }, 60);

        private bool AllCaught() { int n = 0; foreach (GamePlayer p in players.Values) if (p.status <= PlayerState.Caught) { if (p.status != PlayerState.Caught) return false; n++; } return n > 0; }
        private void Verdict()
        {
            if (Over) return;
            if (Active() == 0) { Finish(false); return; }
            if (startCount > 1 && Active() > 1 && AllCaught()) After(1.5f, () => { if (AllCaught()) Finish(false); });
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
                bool esc = p.status == PlayerState.Escaped; tapes[p.pid] = p.tapes;
                rows.Add(new ResultRow
                {
                    pid = p.pid, name = p.name, escaped = esc, shards = p.shards, rescues = p.rescues,
                    coins = Mathf.RoundToInt((total * 2 + p.shards * 2 + (esc ? 60 : 0) + p.rescues * 15) * k),
                    xp = Mathf.RoundToInt((40 + stage * 35 + (esc ? 150 : 0) + p.rescues * 30 + Mathf.Min(Time / 6, 60)) * k),
                });
            }
            host.Finished(win, rows, tapes);
        }

        /// <summary>A toss with a few dull bounces. Everyone runs the same steps, so what you see is where it lands.</summary>
        public static Vector3 ThrowPath(IWorldQuery world, Vector3 from, Vector3 vel, out float time, out float speed, List<Vector3> each = null)
        {
            Vector3 p = from, v = vel; const float dt = 1f / 60f; time = 0; speed = 0; int still = 0;
            for (int i = 0; i < 480; i++)
            {
                v.y -= 9.81f * dt; Vector3 m = v * dt; time += dt;
                if (world.Sweep(p, 0.05f, m, 0.002f, out SweepHit hit))
                {
                    p += m.normalized * Mathf.Max(0, hit.distance - 0.002f);
                    float into = Vector3.Dot(v, hit.normal); if (speed == 0) speed = v.magnitude;
                    if (into < 0) v -= hit.normal * (into * 1.32f);
                    v *= 0.62f;
                    if (hit.normal.y > 0.6f && v.magnitude < 0.55f && ++still > 2) { each?.Add(p); break; }
                }
                else p += m;
                each?.Add(p); if (p.y < -30) break;
            }
            return p;
        }
    }
}
