using System;
using System.Collections.Generic;
using UnityEngine;

namespace BeyondApe.Core
{
    /// <summary>What Simon can ask for.</summary>
    public enum Order : byte { None, HandsUp, LeftUp, RightUp, Clap, Wide, OnHead, Jump, LookUp, Turn, Ring, OutOfRing, Floor, Freeze }
    /// <summary>What a party game is doing right now.</summary>
    public enum Act : byte { None, Ready, Order, Judge, Green, Turning, Red, Calm, Warn, Lava, Potato, Rest, Crown }
    /// <summary>Why somebody lost a chance.</summary>
    public enum Slip : byte { NotSaid, TooSlow, Moved, Burnt, StayedUp, Exploded }

    /// <summary>Everything a player has to know about a party game, sent whenever any of it changes.</summary>
    public struct ContestNews
    {
        public Act act; public Order order;
        /// <summary>Simon said so. Without that, nobody may do it.</summary>
        public bool said;
        /// <summary>The seat with the potato in its hands or, once it is over, of whoever won. 0 for nobody.</summary>
        public byte seat;
        public byte round, rounds;
        /// <summary>Seconds since this act began, and how many it lasts.</summary>
        public float into, lasts;
        /// <summary>Goes up by one with every act, so that two of the same kind in a row can be told apart.</summary>
        public byte serial;
        /// <summary>How high the lava gets, in metres.</summary>
        public float level;
        /// <summary>Two bits for each seat: the chances it has left.</summary>
        public int chances;
        /// <summary>One bit for each seat that has done what this act asks for. In a race: that has touched the far line.</summary>
        public int done;
        /// <summary>One bit for each seat that is home.</summary>
        public int home;
        public readonly int Chances(int s) => s > 0 && s < 15 ? chances >> s * 2 & 3 : 0;
        public readonly bool Done(int s) => s > 0 && s < 31 && (done >> s & 1) != 0;
        public readonly bool Home(int s) => s > 0 && s < 31 && (home >> s & 1) != 0;
    }

    /// <summary>Where things are in the four places the party games are played in. The maps are built around these numbers (tools/art/level_simon.py and its neighbours), and a test compares the two.</summary>
    public static class Arena
    {
        /// <summary>The ring in the middle of the studio and of the crater. The diner has its big potato there. And where Simon stands to see everybody in it.</summary>
        public static readonly Vector3 Middle = new Vector3(16, 0, 16), Stage = new Vector3(16, 0.49f, 7.7f);
        public const float Ring = 4.1f;
        /// <summary>The street is long and straight. The one who watches stands behind the finish, on an island in the middle of the road.</summary>
        public static readonly Vector3 Post = new Vector3(52.2f, 0.16f, 14); public const float Start = 16, Finish = 46;
        /// <summary>How high the lava comes, wave by wave. The last ones leave only the tallest pillars, and whatever you can hang on to.</summary>
        public static readonly float[] Waves = { 0.35f, 0.35f, 0.8f, 1.4f, 1.9f, 3.2f, 4.1f, 5.7f };
        public static bool Range(GameMode g) => g == GameMode.RedLight;
        /// <summary>Is this somewhere a player may be?</summary>
        public static bool Inside(GameMode g, Vector3 p) => Range(g) ? p.x > 2.3f && p.x < 55.5f && p.z > 2.3f && p.z < 25.7f : p.x > 2 && p.x < 30 && p.z > 2 && p.z < 30;
        /// <summary>Where somebody starts, and which way they look.</summary>
        public static (Vector3 at, float yaw) Seat(GameMode g, int n)
        {
            n = Mathf.Max(0, n) % 12; if (Range(g)) return (new Vector3(n % 2 == 0 ? 15.0f : 13.9f, 0, 9.9f + n / 2 * 1.64f), Mathf.PI / 2);
            float a = n * Mathf.PI * 2 / 12; Vector3 p = Middle + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * 3.05f; return (p, Angle.Towards(p, g == GameMode.SimonSays ? Stage : Middle));
        }
        /// <summary>The part of the road somebody keeps to on the way over, so that nobody runs in single file.</summary>
        public static float Lane(int n) => 9.2f + n * 7 % 12 * 0.87f;

        /// <summary>Where the lava stands, so many seconds into an act. The host and everybody watching work it out alike.</summary>
        public static float Lava(Act act, float into, float level) => act == Act.Lava ? Mathf.Lerp(Below, level, Mathf.SmoothStep(0, 1, into / Rises)) : act == Act.Calm || act == Act.Rest || act == Act.Crown ? Mathf.Lerp(level, Below, Mathf.SmoothStep(0, 1, into / Drains)) : act == Act.Warn ? Mathf.Lerp(Below, 0.02f, Mathf.Clamp01(into - 1)) : Below;
        public const float Below = -0.25f, Rises = 2.2f, Drains = 1.6f;

        /// <summary>Is this ape doing what it was told, going by nothing but where its head and hands are?</summary>
        public static bool Doing(Order o, Vector3 head, Vector3 fwd, Vector3 l, Vector3 r, float floor)
        {
            switch (o)
            {
                case Order.HandsUp: return l.y > head.y + 0.1f && r.y > head.y + 0.1f;
                case Order.LeftUp: return l.y > head.y + 0.1f && r.y < head.y - 0.05f;
                case Order.RightUp: return r.y > head.y + 0.1f && l.y < head.y - 0.05f;
                case Order.Clap: return (l - r).sqrMagnitude < 0.24f * 0.24f;
                case Order.Wide: return Angle.Flat(l, r) > 1.0f && l.y > head.y - 0.5f && r.y > head.y - 0.5f;
                case Order.OnHead: return (l - head).sqrMagnitude < 0.36f * 0.36f && (r - head).sqrMagnitude < 0.36f * 0.36f && l.y > head.y - 0.16f && r.y > head.y - 0.16f;
                case Order.LookUp: return fwd.y > 0.55f;
                case Order.Floor: return l.y < floor + 0.24f && r.y < floor + 0.24f;
                case Order.Ring: return Angle.Flat(head, Middle) < Ring;
                case Order.OutOfRing: return Angle.Flat(head, Middle) > Ring;
            }
            return false;
        }
        /// <summary>Things nobody does by accident, so Simon may try to trick people into them.</summary>
        public static readonly Order[] Tricks = { Order.HandsUp, Order.LeftUp, Order.RightUp, Order.Clap, Order.Wide, Order.OnHead, Order.Jump };
        /// <summary>How far a head has to go up to count as a jump.</summary>
        public const float Hop = 0.34f, HopByMistake = 0.55f;
    }

    public sealed partial class GamePlayer
    {
        /// <summary>Party games: mistakes this player can still make, and the place they came in, once they have one.</summary>
        public int chances, place;
        /// <summary>Party games: rounds they were still there for, and whether they have crossed the finish.</summary>
        public int lasted; public bool finished;
        /// <summary>Red light, green light: has touched the far line and is on the way home.</summary>
        public bool turned;
        internal float outAt, doing, lost, coolUntil, lowest, watchAt; internal bool did, already; internal Vector3 heldHead, heldL, heldR, faced;
    }

    /// <summary>The one who runs a party game: Simon himself, or whoever is counting at the far end. It does not wander off. It only leaves its place to fetch somebody.</summary>
    public sealed class Master : Monster
    {
        private readonly MonsterKind kind; public Vector3 home; public float homeYaw;
        /// <summary>Looking at everybody, or away from them.</summary>
        public bool watching = true;
        private Prey wanted; private float gaze; private Prey eyed;
        public override MonsterKind Kind => kind;
        public override float Height => kind == MonsterKind.Lank ? 2.5f : 1.9f;
        protected override float Feeds => 1.4f;
        public Master(int id, IMonsterWorld w, MonsterKind kind, Vector3 at, float yaw) : base(id, w, at) { this.kind = kind; home = at; this.yaw = homeYaw = yaw; state = MonsterState.Idle; }

        /// <summary>On its way to somebody, or not done with them yet.</summary>
        public bool Out => wanted != null || Busy || state == MonsterState.Hidden || Angle.Flat(pos, home) > 0.6f;
        /// <summary>Go and get them. It is gone for a moment, and then it is right there.</summary>
        public void Fetch(Prey p) { wanted = p; Slip(Beside(p), p.head); }
        private Vector3 Beside(Prey p)
        {
            Vector3 f = p.fwd; f.y = 0; f = f.sqrMagnitude < 0.01f ? Vector3.forward : f.normalized; Vector3 best = p.head + f * 1.25f; float high = float.NaN;
            for (int i = 0; i < 8 && float.IsNaN(high); i++) { Vector3 at = p.head + Angle.Turned(i * Mathf.PI / 4, f) * 1.25f; if (!w.Nav.Sees(p.head, at)) continue; float y = w.Nav.Height(at.x, at.z); if (!float.IsNaN(y)) { best = at; high = y; } }
            best.y = float.IsNaN(high) ? p.head.y - 0.7f : high; return best;
        }
        public override void Tick(float dt)
        {
            if (Holding(dt, 1)) return; speed = 0; target = 0;
            if (wanted != null) { Prey p = Free(wanted.pid); wanted = null; if (p != null) { pos = Beside(p); yaw = Angle.Towards(pos, p.head); Seize(p); return; } }
            if (Angle.Flat(pos, home) > 0.6f) { Slip(home, home + Angle.Forward(homeYaw) * 4); return; }
            if (state != MonsterState.Idle && state != MonsterState.Stalk) Set(MonsterState.Idle);
            if (!watching) { Face(pos - Angle.Forward(homeYaw) * 3, dt, 9); Watch(pos - Angle.Forward(homeYaw) * 3 + Vector3.up * Height, dt, 8); eyed = null; Set(MonsterState.Idle); return; }
            if ((gaze -= dt) <= 0 || eyed == null || !eyed.free) { gaze = 0.7f + w.Rand.Next() * 1.4f; eyed = RandomFree(); } Vector3 see = eyed != null ? eyed.head : home + Angle.Forward(homeYaw) * 5 + Vector3.up; Watch(see, dt, 8);
            float d = Mathf.Clamp(Angle.Wrap(Angle.Towards(pos, see) - homeYaw), -0.7f, 0.7f); Face(pos + Angle.Forward(homeYaw + d) * 3, dt, 9); Set(MonsterState.Stalk);
        }
    }

    /// <summary>Party games: no monsters to run from, only rules to break. Everybody has a few chances, and whoever is left at the end wins. Only the host runs them.</summary>
    public sealed partial class Game
    {
        /// <summary>One of the party games.</summary>
        public bool Contest => Catalog.Party(mode);
        public Act Doing { get; private set; }
        public Order Asked { get; private set; }
        /// <summary>Simon said it.</summary>
        public bool Said { get; private set; }
        /// <summary>Who has the potato.</summary>
        public int Holder { get; private set; }
        public int Wave { get; private set; }
        /// <summary>The one in charge, where there is one.</summary>
        public Master Chief { get; private set; }
        /// <summary>When this act began, and when it ends.</summary>
        public float ActAt { get; private set; }
        public float ActEnds { get; private set; }
        /// <summary>How high the lava is now.</summary>
        public float LavaAt => mode == GameMode.Lava ? Arena.Lava(Doing, Time - ActAt, lavaTop) : Arena.Below;
        /// <summary>How high it is about to be, for whoever is looking for somewhere to stand.</summary>
        public float LavaNext => lavaTop;
        /// <summary>May this one be handed the potato right now?</summary>
        public bool CanTake(GamePlayer p) => p.toss == null && (p.pid != passedBy || Time - passedAt >= 1.8f);
        /// <summary>The most orders Simon gives. Whoever is still there after that has beaten him.</summary>
        public const int Orders = 18;
        private float lavaTop = Arena.Below, passedAt; private int passedBy, tricks, told, winner; private byte acts; private bool crowned; private readonly List<Order> lately = new List<Order>(); private readonly Queue<GamePlayer> losers = new Queue<GamePlayer>();

        /// <summary>Still in it: has a chance left, and has not finished.</summary>
        public static bool Playing(GamePlayer p) => p.chances > 0 && !p.finished && p.status == PlayerState.Alive;
        private int StillIn { get { int n = 0; foreach (GamePlayer p in players.Values) if (p.chances > 0 && p.status <= PlayerState.Held) n++; return n; } }

        private readonly List<Vector3> perches = new List<Vector3>();
        /// <summary>Tops to stand on when the floor cannot be touched.</summary>
        public IReadOnlyList<Vector3> Perches => perches;
        private void StartContest()
        {
            loose = true; perches.Clear(); if (mode == GameMode.Lava) foreach (Marker m in All("perch")) perches.Add(m.pos);
            int each = mode == GameMode.HotPotato ? players.Count > 6 ? 1 : 2 : 3, n = 0; foreach (GamePlayer p in players.Values) { p.chances = each; seats[p.pid] = n++; }
            if (mode == GameMode.SimonSays) Chief = new Master(0, this, MonsterKind.Lank, Arena.Stage, 0); else if (mode == GameMode.RedLight) Chief = new Master(0, this, MonsterKind.Bather, Arena.Post, -Mathf.PI / 2);
            if (Chief != null) { monsters.Add(Chief); host.MonsterAppeared(Chief); } Goal();
        }
        private readonly Dictionary<int, int> seats = new Dictionary<int, int>();
        /// <summary>Put somebody where they start. Everybody keeps their own spot.</summary>
        private void Place(GamePlayer p, int? n = null)
        {
            if (n.HasValue) seats[p.pid] = n.Value; (Vector3 at, float yaw) = Arena.Seat(mode, seats.TryGetValue(p.pid, out int k) ? k : p.pid - 1); if (p.turned) { at.x = Arena.Finish + 0.6f; yaw = -yaw; } float y = Nav.Height(at.x, at.z); if (!float.IsNaN(y)) at.y = y; p.coolUntil = Time + 1.2f; p.watchAt = 0; p.lost = 0; p.prey.head = at + Vector3.up * 0.75f; p.prey.fwd = Angle.Forward(yaw); p.hands[0] = p.hands[1] = at; host.Placed(p.pid, at + Vector3.up * 0.75f, yaw);
        }
        /// <summary>Somebody arrives while it is already going on. They get one chance, so that leaving and coming back is no use to anybody.</summary>
        private void LateTo(GamePlayer p) { p.chances = 1; p.stray = false; Place(p, seats.Count); Mark(p); News(); }

        private void Begin(Act a, float seconds) { acts++; Doing = a; ActAt = Time; ActEnds = Time + seconds; foreach (GamePlayer p in players.Values) Mark(p); News(); }
        /// <summary>Remember how somebody is standing at the start of an act.</summary>
        private void Mark(GamePlayer p) { p.did = false; p.doing = 0; p.lowest = p.prey.head.y; p.faced = p.prey.fwd; p.heldHead = p.prey.head; p.heldL = p.hands[0]; p.heldR = p.hands[1]; p.watchAt = 0; p.already = Doing == Act.Order && Does(p, Asked); }
        private void News()
        {
            var n = new ContestNews { act = Doing, order = Asked, said = Said, seat = (byte)(Doing == Act.Crown ? winner : Holder), round = (byte)Mathf.Min(255, Wave), rounds = (byte)(mode == GameMode.SimonSays ? Orders : mode == GameMode.Lava ? Arena.Waves.Length : 0), into = Time - ActAt, lasts = ActEnds - ActAt, serial = acts, level = lavaTop };
            foreach (GamePlayer p in players.Values) if (p.pid > 0 && p.pid < 15) { n.chances |= Mathf.Clamp(p.chances, 0, 3) << p.pid * 2; if (p.did || p.turned) n.done |= 1 << p.pid; if (p.finished) n.home |= 1 << p.pid; } host.ContestChanged(n);
        }

        // ---- the clock -----------------------------------------------------------------------------------------------------
        private void TickContest(float dt)
        {
            if (crowned) return; if (Doing == Act.None) { foreach (GamePlayer p in players.Values) Place(p); Begin(Act.Ready, 7); } foreach (GamePlayer p in new List<GamePlayer>(players.Values)) { if (!Playing(p)) continue; Fence(p, dt); Watch(p, dt); } if (Over) return;
            if (losers.Count > 0 && (Chief == null || !Chief.Out)) { GamePlayer p = losers.Dequeue(); if (players.ContainsKey(p.pid) && p.status == PlayerState.Alive) Chief?.Fetch(p.prey); }
            if (mode == GameMode.HotPotato && Doing == Act.Potato) Hand(); if (Settled()) return; if (Time < ActEnds) return;
            switch (mode) { case GameMode.SimonSays: NextOrder(); break; case GameMode.RedLight: NextLight(); break; case GameMode.Lava: NextWave(); break; case GameMode.HotPotato: NextPotato(); break; }
        }
        /// <summary>Nobody is any fun to play with when they have gone into another room.</summary>
        private void Fence(GamePlayer p, float dt)
        {
            if (Arena.Inside(mode, p.prey.head)) { p.lost = 0; return; } bool was = p.lost > 0; p.lost += dt; if (!was) host.Cue(Fx.Stray, p.prey.head, 0, 0, p.pid, p.pid); if (p.lost > 3) Place(p);
        }
        /// <summary>Busy with somebody who has just lost, so everybody else gets to watch.</summary>
        private bool Waiting => losers.Count > 0 || Chief != null && Chief.Out;

        // ---- mistakes -------------------------------------------------------------------------------------------------------
        private void Miss(GamePlayer p, Slip why)
        {
            if (!Playing(p)) return; p.chances--; host.Cue(Fx.Wrong, p.prey.head, p.chances, (int)why, p.pid); if (p.chances > 0) return; p.outAt = Time; p.lasted = Wave; Lose(p);
        }
        /// <summary>That was the last chance. One of them is fetched; when several go at once, the rest do not wait for their turn.</summary>
        private void Lose(GamePlayer p)
        {
            if (Chief != null && losers.Count == 0 && !Chief.Out) { losers.Enqueue(p); return; } int pid = p.pid; After(0.5f + Rand.Next() * 0.9f, () => { if (players.TryGetValue(pid, out GamePlayer q) && q == p) Finish(pid, mode == GameMode.HotPotato ? Takedown.Waist : mode == GameMode.Lava ? Takedown.Open : (Takedown?)null); });
        }
        /// <summary>Somebody left. Their place is empty, and the potato needs new hands.</summary>
        private void ContestLeft(int pid) { if (Over || crowned) return; if (Holder == pid && Doing == Act.Potato) { Holder = 0; GamePlayer q = Somebody(0); if (q != null) Give(q, 0); } News(); }

        /// <summary>Is there anything left to play for?</summary>
        private bool Settled()
        {
            if (Doing == Act.Ready) return false; int left = 0, people = 0; bool anybody = false; foreach (GamePlayer p in players.Values) { bool on = p.chances > 0 && !p.finished && p.status <= PlayerState.Held; if (on) left++; if (on && !p.stray) people++; anybody |= !p.stray; }
            bool end = mode == GameMode.RedLight ? left == 0 || people == 0 && anybody : startCount > 1 ? left <= 1 || people == 0 && anybody : left == 0; if (!end) return false; if (Waiting) return false; foreach (GamePlayer p in players.Values) if (p.chances <= 0 && p.status <= PlayerState.Dying) return false; // let the last one fall first
            Crown(); return true;
        }
        /// <summary>It is over. Whoever is left has won, and gets a moment to enjoy it.</summary>
        private void Crown()
        {
            crowned = true; var l = new List<GamePlayer>(players.Values); float Rank(GamePlayer p) => p.finished ? 1e6f - p.outAt : p.chances > 0 && p.status <= PlayerState.Held ? mode == GameMode.RedLight ? 5e5f + (p.turned ? 100 - p.prey.head.x : p.prey.head.x) : 1e6f : p.outAt;
            if (mode == GameMode.SimonSays || mode == GameMode.Lava) foreach (GamePlayer p in l) if (p.chances > 0) p.lasted = Wave; l.Sort((a, b) => Rank(b).CompareTo(Rank(a))); float last = float.NaN; int place = 0; for (int i = 0; i < l.Count; i++) { float r = Rank(l[i]); if (i == 0 || last - r > 0.05f) place = i + 1; last = r; l[i].place = place; }
            winner = 0; int first = 0; foreach (GamePlayer p in l) if (p.place == 1 && (p.finished || p.chances > 0)) { first++; winner = p.pid; } if (first > 1) winner = 0; Holder = 0; acts++; Doing = Act.Crown; ActAt = Time; ActEnds = Time + 5; News(); host.Cue(Fx.Crown, Arena.Range(mode) ? Arena.Post : Arena.Middle, first, 0, winner); After(5, () => Finish(first > 0));
        }

        // ---- watching everybody ------------------------------------------------------------------------------------------------
        private bool Does(GamePlayer p, Order o)
        {
            Vector3 h = p.prey.head; if (o == Order.Jump) return h.y - p.lowest > (Said ? Arena.Hop : Arena.HopByMistake); /* running along lifts you a little too */ if (o == Order.Turn) { Vector3 a = p.faced, b = p.prey.fwd; a.y = b.y = 0; return a.sqrMagnitude > 1e-3f && b.sqrMagnitude > 1e-3f && Vector3.Dot(a.normalized, b.normalized) < -0.62f; }
            float y = Nav.Height(h.x, h.z); return Arena.Doing(o, h, p.prey.fwd, p.hands[0], p.hands[1], float.IsNaN(y) ? h.y - 0.7f : y);
        }
        private static bool Stirred(GamePlayer p, float head, float hand) => (p.prey.head - p.heldHead).sqrMagnitude > head * head || (p.hands[0] - p.heldL).sqrMagnitude > hand * hand || (p.hands[1] - p.heldR).sqrMagnitude > hand * hand;
        private void Watch(GamePlayer p, float dt)
        {
            float t = Time - ActAt; switch (Doing)
            {
                case Act.Order:
                    p.lowest = Mathf.Min(p.lowest, p.prey.head.y);
                    if (Asked == Order.Freeze) { if (t < 1.5f || p.did && p.watchAt < 0) return; if (p.watchAt == 0) { Mark(p); p.watchAt = Time; p.did = true; News(); return; } if (Stirred(p, 0.26f, 0.42f)) { p.did = false; p.watchAt = -1; Miss(p, Core.Slip.Moved); News(); } return; }
                    bool does = Does(p, Asked); if (!does) p.already = false;
                    if (Asked == Order.Ring || Asked == Order.OutOfRing || Asked == Order.Floor) { if (does != p.did) { p.did = does; News(); } return; } // where you are when time is up is what counts
                    if (p.did || p.already && !Said) return; p.doing = does ? p.doing + dt : 0; if (p.doing < (Asked == Order.Jump || Asked == Order.Clap ? 0.03f : 0.16f) || t < (Said ? 0.2f : 0.55f)) return; p.did = true; News(); if (Said) host.Cue(Fx.Right, p.prey.head, 0, 0, p.pid, p.pid); else Miss(p, Core.Slip.NotSaid); return;
                case Act.Green: case Act.Turning: Home(p); return;
                case Act.Red:
                    if (Home(p) || Time < p.coolUntil) return; if (p.watchAt == 0) { if (t < 0.25f) return; Mark(p); p.watchAt = Time; return; }
                    if (Stirred(p, 0.32f, 0.55f)) { Miss(p, Core.Slip.Moved); if (p.chances > 0) Place(p); } return;
                case Act.Calm: if (!p.did && t > 0.8f && Angle.Flat(p.prey.head, Arena.Middle) < Arena.Ring && p.prey.head.y < 1.5f) { p.did = true; News(); host.Cue(Fx.Right, p.prey.head, 0, 0, p.pid, p.pid); } return;
                case Act.Lava:
                    float y = LavaAt; if (Time < p.coolUntil || y < 0.05f || p.toss != null) return; if (p.prey.head.y - 0.5f > y && p.hands[0].y > y - 0.05f && p.hands[1].y > y - 0.05f) { p.doing = 0; return; } p.doing += dt; if (p.doing < 0.22f) return;
                    p.doing = 0; p.coolUntil = Wave <= 3 ? ActEnds : Time + 3.6f; /* the first waves teach: they cost one chance at most */ Vector3 h = p.prey.head; h.y = Mathf.Max(h.y, y + 0.5f); Miss(p, Core.Slip.Burnt); if (p.chances > 0) Launch(p, h, Vector3.up * 6.4f + Angle.Forward(Angle.Towards(h, Arena.Middle)) * 1.2f, 0); return;
            }
        }
        /// <summary>To the far line and back again. Whoever is home is safe.</summary>
        private bool Home(GamePlayer p)
        {
            if (!p.turned) { if (p.prey.head.x < Arena.Finish) return false; p.turned = true; host.Cue(Fx.Right, p.prey.head, 0, 2, p.pid); News(); return false; }
            if (p.prey.head.x > Arena.Start) return false; p.finished = true; if (n0 == 0) { n0 = 1; limit = Mathf.Min(limit, Time + LastCall); } p.outAt = Time; p.lasted = Wave; int n = 0; foreach (GamePlayer q in players.Values) if (q.finished) n++; host.Cue(Fx.Right, p.prey.head, n, 1, p.pid); News(); return true;
        }

        // ---- Simon Says ------------------------------------------------------------------------------------------------------------
        private void NextOrder()
        {
            if (Doing == Act.Order) { if (Said && Asked != Order.Freeze) foreach (GamePlayer p in new List<GamePlayer>(players.Values)) if (Playing(p) && !p.did) Miss(p, Core.Slip.TooSlow); Begin(Act.Judge, 1.5f); return; }
            if (Waiting) { ActEnds = Time + 0.5f; return; } if (Wave >= Orders) { Crown(); return; } Wave++;
            Said = Wave < 3 || tricks > 1 || told < 4 && Rand.Next() > 0.38f; tricks = Said ? 0 : tricks + 1; told = Said ? told + 1 : 0; /* never more than four honest ones in a row */ Order o; int tries = 0; do o = Said ? (Order)(1 + Rand.Range(13)) : Arena.Tricks[Rand.Range(Arena.Tricks.Length)]; while (lately.Contains(o) && tries++ < 40); if (Wave == 1) o = Order.HandsUp; lately.Add(o); if (lately.Count > 4) lately.RemoveAt(0); Asked = o;
            float quick = (Wave - 1) / (float)(Orders - 1), time = Mathf.Lerp(5.4f, 2.9f, quick) - Difficulty * 0.2f + 0.2f; if (o == Order.Ring) { float far = 0; foreach (GamePlayer p in players.Values) if (Playing(p)) far = Mathf.Max(far, Angle.Flat(p.prey.head, Arena.Middle) - Arena.Ring); time = Mathf.Max(time + 1.4f, Mathf.Min(9, 2.2f + far / 1.8f)); /* everybody can make it from where they are */ } else if (o == Order.OutOfRing) time += 1.4f; else if (o == Order.Freeze) time = 3.6f + 1.2f * quick; else if (!Said) time = Mathf.Min(time, 3.4f); Begin(Act.Order, time);
        }

        // ---- Red Light, Green Light ----------------------------------------------------------------------------------------------------
        /// <summary>Once somebody is home, everybody else has this long.</summary>
        public const float LastCall = 50;
        private int n0;
        private void NextLight()
        {
            if (Doing == Act.Green) { Chief.watching = true; Begin(Act.Turning, 0.95f - 0.1f * Difficulty); return; } if (Doing == Act.Turning) { Begin(Act.Red, 2.4f + Rand.Next() * 2.2f); return; }
            if (Waiting) { ActEnds = Time + 0.4f; return; } Wave++; Chief.watching = false; Begin(Act.Green, Mathf.Max(1.2f, 3.4f - Wave * 0.14f) * (0.4f + Rand.Next() * 0.8f) + 0.5f);
        }

        // ---- The Floor Is Lava -----------------------------------------------------------------------------------------------------------
        private void NextWave()
        {
            switch (Doing)
            {
                case Act.Lava: if (Wave >= Arena.Waves.Length) { Crown(); return; } Begin(Act.Calm, 10.5f - Wave * 0.35f); return;
                case Act.Calm: foreach (GamePlayer p in new List<GamePlayer>(players.Values)) if (Playing(p) && !p.did) { Miss(p, Core.Slip.StayedUp); } goto default;
                case Act.Warn: Begin(Act.Lava, Arena.Rises + 5.5f + Wave * 0.4f); return;
                default: Wave++; lavaTop = Arena.Waves[Mathf.Min(Wave, Arena.Waves.Length) - 1]; Begin(Act.Warn, 5 + (lavaTop > 1.5f ? 1.5f : 0) + (lavaTop > 3 ? 2.5f : 0)); return;
            }
        }

        // ---- Hot Potato ----------------------------------------------------------------------------------------------------------------------
        private GamePlayer Somebody(int not) { var l = new List<GamePlayer>(); foreach (GamePlayer p in players.Values) if (Playing(p) && p.pid != not) l.Add(p); return l.Count == 0 ? null : l[Rand.Range(l.Count)]; }
        private void Give(GamePlayer p, int from) { Holder = p.pid; passedBy = from; passedAt = Time; News(); host.Cue(Fx.Passed, p.prey.head, from, 0, p.pid); }
        /// <summary>
        /// Whoever has it says they have touched somebody. They know best, because they see where both of them are; the host has somewhat older news of everybody else. So it only has to be possible:
        /// near enough for an arm and for how far two people can have moved in the meantime.
        /// </summary>
        public bool Pass(int pid, int who)
        {
            if (mode != GameMode.HotPotato || Doing != Act.Potato || pid != Holder || Time - passedAt < Quick || !players.TryGetValue(pid, out GamePlayer c) || !Playing(c) || !players.TryGetValue(who, out GamePlayer q) || q == c || !Playing(q) || !CanTake(q)) return false;
            if ((c.prey.head - q.prey.head).sqrMagnitude > Within * Within) return false; Give(q, c.pid); return true;
        }
        /// <summary>How long somebody has it at least, and how far apart two people can be for one of them to have touched the other.</summary>
        public const float Quick = 0.3f, Within = 2.6f;
        /// <summary>One touch is enough, with either hand, the arm behind it or the potato itself. It cannot go straight back.</summary>
        private void Hand()
        {
            if (!players.TryGetValue(Holder, out GamePlayer c) || !Playing(c)) { GamePlayer q = Somebody(0); if (q != null) Give(q, 0); return; } if (Time - passedAt < Quick) return;
            foreach (GamePlayer q in players.Values) { if (q == c || !Playing(q) || !CanTake(q)) continue; Vector3 a = q.prey.head, b = a + Vector3.down * 0.5f; for (int i = 0; i < 2; i++) if (Apart(c.hands[i], a, b) < 0.45f || Apart(c.hands[i] + Vector3.up * 0.17f, a, b) < 0.42f || Apart(Vector3.Lerp(c.hands[i], c.prey.head + Vector3.down * 0.2f, 0.4f), a, b) < 0.34f || Near(c.hands[i], q.hands[0], 0.2f) || Near(c.hands[i], q.hands[1], 0.2f)) { Give(q, c.pid); return; } }
        }
        /// <summary>How far a point is from the line between two others.</summary>
        private static float Apart(Vector3 p, Vector3 a, Vector3 b) { Vector3 d = b - a; return (p - a - d * Mathf.Clamp01(Vector3.Dot(p - a, d) / Mathf.Max(1e-6f, d.sqrMagnitude))).magnitude; }
        private void NextPotato()
        {
            if (Doing != Act.Potato) { if (Waiting) return; Wave++; float fuse = Mathf.Max(9, 19 - Wave * 1.1f) * (0.75f + Rand.Next() * 0.5f); GamePlayer p = Somebody(passedBy); if (p == null) return; Holder = p.pid; passedBy = 0; passedAt = Time; Begin(Act.Potato, fuse); host.Cue(Fx.Passed, p.prey.head, 0, 0, p.pid); return; }
            if (players.TryGetValue(Holder, out GamePlayer c) && Playing(c))
            {
                Vector3 at = Vector3.Lerp(c.hands[1], c.prey.head, 0.4f); host.Cue(Fx.Boom, at); foreach (GamePlayer q in new List<GamePlayer>(players.Values)) { if (q == c || !Playing(q) || q.toss != null) continue; Vector3 d = q.prey.head - at; if (d.magnitude > 2.4f) continue; d.y = 0; Launch(q, q.prey.head + Vector3.up * 0.05f, (d.sqrMagnitude < 0.01f ? Vector3.forward : d.normalized) * 3.4f + Vector3.up * 3, 0); }
                Miss(c, Core.Slip.Exploded); if (c.chances > 0) Launch(c, c.prey.head + Vector3.up * 0.05f, Vector3.up * 7 + Angle.Forward(Rand.Next() * 6.28f) * 2, 0); passedBy = c.pid;
            }
            Holder = 0; Begin(Act.Rest, 4);
        }

        // ---- what it was worth -------------------------------------------------------------------------------------------------------------------
        private Objective ContestGoal()
        {
            Objective O(string t, string h) => new Objective { title = t, hint = h }; ModeInfo m = Catalog.Modes[(int)mode]; return O(m.title, m.line);
        }
        /// <summary>Short games pay less than long ones, so that nobody gets rich by losing quickly.</summary>
        private ResultRow ContestScore(GamePlayer p)
        {
            bool won = p.place == 1 && (p.finished || p.chances > 0); float minutes = Mathf.Min(Time / 60, 6); int beaten = 0; foreach (GamePlayer q in players.Values) if (q.place > p.place) beaten++;
            return new ResultRow { pid = p.pid, name = p.name, escaped = won, shards = p.lasted, rescues = p.place, coins = Mathf.RoundToInt(minutes * (6 + 1.5f * beaten + (won ? 10 : 0))), xp = Mathf.RoundToInt(20 + minutes * (18 + 4 * beaten) + (won ? 40 : 0)) };
        }
    }
}
