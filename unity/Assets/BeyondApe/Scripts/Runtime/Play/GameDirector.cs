using System;
using System.Collections.Generic;
using BeyondApe.Core;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>
    /// Runs one expedition or one hunt. The host's copy owns the rules (<see cref="Game"/>) and the monsters; every other copy receives what changed.
    /// Players ask for things here and the host decides whether they happen.
    /// </summary>
    public sealed class GameDirector : NetworkBehaviour, IGameHost
    {
        public static GameDirector Instance { get; private set; }

        [Tooltip("The Lank, the Hark, the Bather and the Duplicate, in that order.")] public NetworkObject[] monsterPrefabs = new NetworkObject[4];

        private readonly NetworkList<EntityNet> entities = new NetworkList<EntityNet>();
        private readonly NetworkList<ItemNet> items = new NetworkList<ItemNet>();
        private readonly NetworkList<byte> power = new NetworkList<byte>();
        private readonly NetworkVariable<bool> night = new NetworkVariable<bool>();
        private readonly NetworkVariable<GoalNet> goal = new NetworkVariable<GoalNet>();
        private readonly NetworkVariable<double> began = new NetworkVariable<double>();
        private readonly NetworkVariable<MapId> map = new NetworkVariable<MapId>();
        private readonly NetworkVariable<byte> difficulty = new NetworkVariable<byte>();
        private readonly NetworkVariable<GameMode> mode = new NetworkVariable<GameMode>();
        /// <summary>The switches of the sandbox, and above them one bit for every seat nothing may touch.</summary>
        private readonly NetworkVariable<int> sand = new NetworkVariable<int>(); private readonly NetworkList<int> climbs = new NetworkList<int>(); private readonly NetworkVariable<ContestNet> contest = new NetworkVariable<ContestNet>();

        // ---- what everyone's copy tells the scene
        public event Action<EntityNet> EntityUpdated, EntityAdded; public event Action<ItemNet> ItemUpdated, ItemAdded; public event Action<GoalNet, GoalNet> GoalUpdated;
        public event Action<Fx, Vector3, int, int, int> Cued;

        public GameMode Mode => mode.Value; public MapId Map => map.Value; public int Difficulty => difficulty.Value; public GoalNet Goal => goal.Value;
        public float Limit => Game.LimitOf(map.Value, mode.Value); public float Elapsed => IsSpawned ? Mathf.Max(0, (float)(NetworkManager.ServerTime.Time - began.Value)) : 0;
        public bool Party => Catalog.Party(mode.Value); public ContestNet Contest => contest.Value;
        public bool Sandbox => mode.Value == GameMode.Sandbox; public SandFlag Switches => (SandFlag)(sand.Value & 255); public bool Ghost(int seat) => seat > 0 && (sand.Value >> 8 >> seat & 1) != 0;
        /// <summary>Has this hidden duck been found?</summary>
        public bool Duck(int n) => (sand.Value >> 21 >> n & 1) != 0;
        /// <summary>The best climbs: who, and how many hundredths of a second they took.</summary>
        public int Climbs => climbs.Count; public (int seat, int time) ClimbAt(int i) => (climbs[i] >> 16, climbs[i] & 65535);
        public int EntityCount => entities.Count; public EntityNet EntityAt(int i) => entities[i]; public int ItemCount => items.Count; public ItemNet ItemAt(int i) => items[i];
        public bool FindEntity(EntityKind k, out EntityNet e) { for (int i = 0; i < entities.Count; i++) if (entities[i].kind == k) { e = entities[i]; return true; } e = default; return false; }

        // ---- host only
        private Game game; private float acc; private MapId wantMap; private byte wantDifficulty; private GameMode wantMode; private List<int> wantBeasts; private readonly List<Stray> strays = new List<Stray>();
        private readonly Dictionary<int, MonsterActor> actors = new Dictionary<int, MonsterActor>(); private readonly Dictionary<int, (float at, int n)> budget = new Dictionary<int, (float, int)>();

        /// <summary>Host only: the rules are running.</summary>
        public bool Running => game != null;

        public void Prepare(MapId m, byte d, GameMode g = GameMode.Expedition, List<int> beasts = null) { wantMap = m; wantDifficulty = d; wantMode = g; wantBeasts = beasts; }

        public override void OnNetworkSpawn()
        {
            Instance = this;
            if (IsServer)
            {
                map.Value = wantMap; difficulty.Value = wantDifficulty; mode.Value = wantMode; began.Value = NetworkManager.ServerTime.Time; Level l = Level.Current; for (int i = 0; i < 24; i++) power.Add(Quantise(l.Power(i)));
                var roster = new List<(int, string)>(); RoomState r = RoomState.Instance; for (int i = 0; i < r.Count; i++) if (r.Here(r.Row(i).client)) roster.Add((r.Row(i).seat, r.Row(i).name.ToString()));
                // Everybody in the lobby is expected; those still loading are let in the moment they arrive.
                for (int i = 0; i < r.Count; i++) if (!roster.Exists(p => p.Item1 == r.Row(i).seat)) roster.Add((r.Row(i).seat, r.Row(i).name.ToString()));
                game = new Game(wantMap, wantDifficulty, l.Nav, l.AllMarkers(), l.zones, this, Environment.TickCount, roster, wantMode, wantBeasts);
                foreach (GamePlayer p in game.players.Values) if (p.beast) ((IGameHost)this).RoleChanged(p); List<Marker> spawns = game.All("spawn");
                for (int i = 0; i < r.Count; i++) if (r.Row(i).stray) { int seat = r.Row(i).seat; Marker at = spawns[(seat - 1) % spawns.Count]; strays.Add(new Stray(seat, l.Nav, at.pos, at.yaw, Environment.TickCount + seat * 77) { game = game }); }
                foreach (Entity e in game.entities) entities.Add(new EntityNet(e)); foreach (Item i in game.items) items.Add(new ItemNet(i)); goal.Value = new GoalNet(game.objective);
            }
            entities.OnListChanged += Entity_; items.OnListChanged += Item_; power.OnListChanged += Power_; night.OnValueChanged += Night_; goal.OnValueChanged += Goal_; sand.OnValueChanged += Sand_; Proving.Apply(Switches);
            if (Level.Current) for (int i = 0; i < power.Count; i++) Level.Current.SetPower(i, power[i] / 100f, true); if (Level.Current) Level.Current.Cut(night.Value, true);
            Expedition.Begin(this);
        }
        public override void OnNetworkDespawn() { if (Instance == this) Instance = null; Expedition.End(); Proving.Reset(); game = null; strays.Clear(); }
        private void Sand_(int was, int now) => Proving.Apply(Switches);

        private static byte Quantise(float v) => (byte)Mathf.RoundToInt(Mathf.Clamp(v, 0, 2.5f) * 100);
        private void Entity_(NetworkListEvent<EntityNet> e) { if (e.Type == NetworkListEvent<EntityNet>.EventType.Value) EntityUpdated?.Invoke(e.Value); else if (e.Type == NetworkListEvent<EntityNet>.EventType.Add) EntityAdded?.Invoke(e.Value); }
        private void Item_(NetworkListEvent<ItemNet> e) { if (e.Type == NetworkListEvent<ItemNet>.EventType.Value) ItemUpdated?.Invoke(e.Value); else if (e.Type == NetworkListEvent<ItemNet>.EventType.Add) ItemAdded?.Invoke(e.Value); }
        private void Night_(bool was, bool now) { if (Level.Current) Level.Current.Cut(now); }
        /// <summary>The power is out in the whole building.</summary>
        public bool Outage => night.Value;
        private void Power_(NetworkListEvent<byte> e) { if (e.Type == NetworkListEvent<byte>.EventType.Value && Level.Current) Level.Current.SetPower(e.Index, e.Value / 100f); }
        private void Goal_(GoalNet was, GoalNet now) => GoalUpdated?.Invoke(was, now);

        // ================================================================================================ the host's clock
        private void Update()
        {
            if (!IsServer || game == null || game.Over) return;
            foreach (NetPlayer p in NetPlayer.All) if (!p.IsStray && p.HasPose && p.Seat > 0 && RoomState.Instance.Here(p.OwnerClientId)) { BodyPose b = p.Latest; game.Pose(p.Seat, b.head, b.headRot * Vector3.forward, b.velocity, b.left, b.right, p.Row.silenced ? 0 : b.voice, (b.flags & PoseFlags.Torch) != 0); }
            float step = Mathf.Clamp(Time.timeScale, 0.1f, 1) / 30; acc = Mathf.Min(acc + Time.deltaTime, step * 4.5f); while (acc >= step && !game.Over) { acc -= step; foreach (Stray s in strays) { s.Tick(step); NetPlayer p = NetPlayer.BySeat(s.pid); if (p) p.Drive(s); } game.Tick(step); }
            foreach (Monster m in game.monsters) if (actors.TryGetValue(m.id, out MonsterActor a) && a) a.Drive(m);
        }
        public int StrikesOf(int seat) => game != null && game.players.TryGetValue(seat, out GamePlayer p) ? p.strikes : 0;
        /// <summary>Somebody has finished loading, or came to join an expedition that already left.</summary>
        public void Admit(int seat, string name, int strikes) { if (game == null || game.Over || game.players.ContainsKey(seat)) return; game.Join(seat, name, strikes); if (strikes < game.LivesHere) return; game.players[seat].status = PlayerState.Lost; RoomState.Instance.SetStatus(seat, Status.Out); }
        public void Remove(int seat) { strays.RemoveAll(s => s.pid == seat); game?.Leave(seat); }
        public void Abandon() => game?.Abandon();

        // ================================================================================================ asking for things
        /// <summary>Whatever moves this player now, it is not their own arms.</summary>
        private static void Pardon(int seat) { if (RoomState.Instance.Seat(seat, out PlayerRow r) && !r.stray) RoomState.Instance.guard.Forgive(r.client, Time.time); }
        private int Who(RpcParams q)
        {
            ulong c = q.Receive.SenderClientId; if (game == null || !RoomState.Instance.Find(c, out PlayerRow r)) return 0;
            budget.TryGetValue(r.seat, out var b); if (Time.time - b.at > 1) b = (Time.time, 0); b.n++; budget[r.seat] = b; return b.n > 90 ? 0 : r.seat; // nobody needs ninety actions a second
        }
        private static bool Sane(Vector3 v) => !float.IsNaN(v.x + v.y + v.z) && v.sqrMagnitude < 1e6f;
        [Rpc(SendTo.Server)] public void TakeRpc(ushort id, byte hand, byte part, RpcParams q = default) { int s = Who(q); if (s > 0 && !game.Take(s, id, hand, part) && id < items.Count) RefusedRpc(id, RpcTarget.Single(q.Receive.SenderClientId, RpcTargetUse.Temp)); }
        [Rpc(SendTo.SpecifiedInParams, InvokePermission = RpcInvokePermission.Server)] private void RefusedRpc(ushort id, RpcParams to = default) { if (id < items.Count) ItemUpdated?.Invoke(items[id]); }
        [Rpc(SendTo.Server)] public void ShoveRpc(ushort id, Vector3 at, Vector3 vel, RpcParams q = default) { int s = Who(q); if (s > 0 && Sane(at) && Sane(vel) && !game.Shove(s, id, at, vel) && id < items.Count) RefusedRpc(id, RpcTarget.Single(q.Receive.SenderClientId, RpcTargetUse.Temp)); }
        [Rpc(SendTo.Server)] public void DropRpc(ushort id, Vector3 at, Vector3 vel, RpcParams q = default) { int s = Who(q); if (s > 0 && Sane(at) && Sane(vel)) game.Drop(s, id, at, vel); }
        [Rpc(SendTo.Server)] public void UseRpc(ushort id, float v, RpcParams q = default) { int s = Who(q); if (s > 0 && !float.IsNaN(v)) game.Use(s, id, v); }
        [Rpc(SendTo.Server)] public void HitRpc(byte monster, float speed, RpcParams q = default) { int s = Who(q); if (s > 0 && !float.IsNaN(speed)) game.Hit(s, monster, Mathf.Min(speed, 12)); }
        [Rpc(SendTo.Server)] public void MaskRpc(RpcParams q = default) { int s = Who(q); if (s > 0 && !game.Mask(s)) MaskReadyRpc(0, RpcTarget.Single(q.Receive.SenderClientId, RpcTargetUse.Temp)); }
        /// <summary>Hot Potato: I have it, and I have just touched this one.</summary>
        [Rpc(SendTo.Server)] public void PassRpc(byte seat, RpcParams q = default) { int s = Who(q); if (s > 0) game.Pass(s, seat); }
        [Rpc(SendTo.Server)] public void SeizeRpc(byte seat, Grip left, Grip right, RpcParams q = default) { int s = Who(q); if (s > 0 && (left != Grip.None || right != Grip.None)) game.Seize(s, seat, left, right); }
        [Rpc(SendTo.Server)] public void GripRpc(Grip left, Grip right, RpcParams q = default) { int s = Who(q); if (s > 0) game.Regrip(s, left, right); }
        [Rpc(SendTo.Server)] public void PullRpc(RpcParams q = default) { int s = Who(q); if (s > 0) game.Pull(s); }
        [Rpc(SendTo.Server)] public void ThrowRpc(Vector3 at, Vector3 vel, RpcParams q = default) { int s = Who(q); if (s > 0 && Sane(at) && Sane(vel)) game.Fling(s, vel, at); }
        [Rpc(SendTo.Server)] public void StrikeRpc(byte seat, Blow k, Grip g, Vector3 way, Vector3 at, byte hand, ulong cut, RpcParams q = default) { int s = Who(q); if (s > 0 && Sane(way) && Sane(at)) game.Strike(s, seat, k, g, way, at, hand == 0 ? 0 : 1, cut); }
        /// <summary>A blade went through something that was somebody.</summary>
        [Rpc(SendTo.Server)] public void SliceRpc(ushort id, ulong cut, Vector3 at, Vector3 way, RpcParams q = default) { int s = Who(q); if (s > 0 && Sane(at) && Sane(way)) game.Carve(s, id, cut, at, way); }
        [Rpc(SendTo.Server)] public void SlamRpc(float speed, Vector3 at, Vector3 normal, RpcParams q = default) { int s = Who(q); if (s > 0 && Sane(at) && Sane(normal) && !float.IsNaN(speed)) game.Slam(s, Mathf.Min(speed, 9), at, normal); }
        /// <summary>A monster hits a door or a fuse box.</summary>
        [Rpc(SendTo.Server)] public void BatterRpc(ushort id, Blow k, float speed, Vector3 at, RpcParams q = default) { int s = Who(q); if (s > 0 && Sane(at) && !float.IsNaN(speed)) game.Batter(s, id, k, Mathf.Min(speed, 9), at); }
        /// <summary>A button in the sandbox.</summary>
        [Rpc(SendTo.Server)] public void SandRpc(SandAct act, byte n, RpcParams q = default) { int s = Who(q); if (s > 0) game.Do(s, act, n); }
        [Rpc(SendTo.Server, Delivery = RpcDelivery.Unreliable)]
        public void NoiseRpc(Vector3 at, float loud, RpcParams q = default)
        {
            int s = Who(q); if (s == 0 || !Sane(at) || !game.players.TryGetValue(s, out GamePlayer p) || (p.prey.head - at).sqrMagnitude > 6.25f) return; game.MakeNoise(at, Mathf.Clamp(loud, 0, 0.75f), s, NoiseKind.Slap);
        }

        // ================================================================================================ what the rules report
        void IGameHost.EntityChanged(Entity e) { if (e.id < entities.Count) entities[e.id] = new EntityNet(e); }
        void IGameHost.ItemChanged(Item i) { if (i.kind == ItemKind.Body && i.fur < 0) i.fur = RoomState.Instance.Seat(i.whose, out PlayerRow w) ? Look.Unpack(w.look.ToString()).fur : 0; if (i.id < items.Count) items[i.id] = new ItemNet(i); else if (i.id == items.Count) items.Add(new ItemNet(i)); }
        void IGameHost.ObjectiveChanged(Objective o) { if (IsSpawned) goal.Value = new GoalNet(o); }
        void IGameHost.PowerChanged(int zone, float v) { if (zone < power.Count) power[zone] = Quantise(v); }
        void IGameHost.Night(bool fell) => night.Value = fell;
        void IGameHost.EntityAdded(Entity e) { if (e.id == entities.Count) entities.Add(new EntityNet(e)); }
        private static bool Nobody(int seat) => seat > 0 && RoomState.Instance.Seat(seat, out PlayerRow r) && r.stray;
        private RpcParams To(int seat) => seat > 0 && RoomState.Instance.Seat(seat, out PlayerRow r) ? RpcTarget.Single(r.client, RpcTargetUse.Temp) : RpcTarget.ClientsAndHost;
        void IGameHost.Cue(Fx k, Vector3 pos, int n, int zone, int about, int onlyTo) { if (!Nobody(onlyTo)) CueRpc(k, pos, (short)n, (byte)zone, (byte)about, To(onlyTo)); }
        void IGameHost.Saved(int pid, int by) => SavedRpc((byte)pid, (byte)by);
        /// <summary>The seat of the player who is this monster, or 0.</summary>
        private byte Player(int monster) { foreach (Monster m in game.monsters) if (m.id == monster && m is Beast b) return (byte)b.me.pid; return 0; }
        void IGameHost.Held(int pid, int monster, Grip left, Grip right) { Pardon(pid); HeldRpc((byte)pid, (byte)monster, Player(monster), left, right); }
        void IGameHost.Torn(int pid, Vector3 at, float yaw, Takedown how, ulong cut, Vector3 swing) => TornRpc((byte)pid, at, yaw, how, cut, swing);
        void IGameHost.Flung(int pid, int by, Vector3 from, Vector3 vel) { Pardon(pid); FlungRpc((byte)pid, (byte)by, from, vel); }
        void IGameHost.Landed(int pid, float speed, int health) => LandedRpc((byte)pid, speed, (byte)Mathf.Clamp(health, 0, 255));
        void IGameHost.Struck(int by, int pid, Blow k, Grip where, Vector3 at, Vector3 way, int health) { foreach (Stray s in strays) if (s.pid == pid && k != Blow.Stab) s.Knock(way); StruckRpc((byte)by, (byte)pid, k, where, at, way, (byte)Mathf.Clamp(health, 0, 255)); }
        void IGameHost.Killing(int pid, int monster) => KillingRpc((byte)pid, (byte)monster, Player(monster));
        void IGameHost.Died(int pid, int monster, Vector3 at, float back) { DiedRpc((byte)pid, at, back); RoomState.Instance.SetStatus(pid, back > 0 ? Status.Dead : Status.Out); }
        void IGameHost.RoleChanged(GamePlayer p) => RoomState.Instance.SetRole(p.pid, p.beast, p.masked, p.face, p.kind);
        BeastKind IGameHost.KindOf(int pid) => RoomState.Instance && RoomState.Instance.Seat(pid, out PlayerRow r) ? r.kind : BeastKind.Howler;
        void IGameHost.MaskReady(int pid, float wait) { if (!Nobody(pid)) MaskReadyRpc(wait, To(pid)); }
        void IGameHost.Returned(int pid, int by, Vector3 head, float yaw)
        { Pardon(pid);
            RoomState.Instance.SetStatus(pid, Status.Alive); foreach (Stray s in strays) if (s.pid == pid) s.Put(new Vector3(head.x, Level.Current.Nav.Height(head.x, head.z) is float y && !float.IsNaN(y) ? y : head.y - 0.75f, head.z), yaw); ReturnedRpc((byte)pid, (byte)by, head, yaw);
        }
        void IGameHost.Escaped(int pid) { RoomState.Instance.SetStatus(pid, Status.Escaped); EscapedRpc((byte)pid); }
        void IGameHost.MonsterAppeared(Monster m) { NetworkObject o = Instantiate(monsterPrefabs[m.Kind == MonsterKind.Duplicate ? 3 : m.Kind == MonsterKind.Husk ? 4 : (int)m.Kind], m.pos, Quaternion.Euler(0, m.yaw * Mathf.Rad2Deg, 0)); MonsterActor a = o.GetComponent<MonsterActor>(); actors[m.id] = a; a.Drive(m); o.Spawn(true); }
        void IGameHost.MonsterGone(Monster m) { if (actors.TryGetValue(m.id, out MonsterActor a) && a && a.IsSpawned) a.NetworkObject.Despawn(); actors.Remove(m.id); }
        int IGameHost.Newcomer(Vector3 at, float yaw, BeastKind? kind) { int seat = RoomState.Instance.Newcomer(kind); if (seat > 0) strays.Add(new Stray(seat, Level.Current.Nav, at, yaw, Environment.TickCount + seat * 77) { game = game }); return seat; }
        void IGameHost.Sent(int pid) { strays.RemoveAll(s => s.pid == pid); RoomState.Instance.Send(pid); }
        void IGameHost.SandChanged(SandFlag on, int ghosts, int found) => sand.Value = (int)on | ghosts << 8 | found << 21;
        void IGameHost.Loosen(Item i) { if (Expedition.Props && i.id < Expedition.Props.Items.Count && Expedition.Props.Items[i.id] is ToyItem t) t.Loosen(); }
        void IGameHost.Climbed(int pid, int time) { int v = pid << 16 | time; for (int i = 0; i < climbs.Count; i++) if (climbs[i] >> 16 == pid) { if (time > 0) climbs[i] = v; else climbs.RemoveAt(i); return; } if (time > 0) climbs.Add(v); }
        void IGameHost.ContestChanged(in ContestNews n) => contest.Value = new ContestNet(n, NetworkManager.ServerTime.Time);
        void IGameHost.Placed(int pid, Vector3 head, float yaw) { Pardon(pid); foreach (Stray s in strays) if (s.pid == pid) s.Put(head + Vector3.down * 0.75f, yaw); if (!Nobody(pid) && RoomState.Instance.Seat(pid, out _)) PlacedRpc(head, yaw, To(pid)); }
        void IGameHost.Finished(bool win, List<ResultRow> rows, Dictionary<int, List<string>> tapes) => RoomState.Instance.Finish(win, rows, tapes, game.Time);

        [Rpc(SendTo.SpecifiedInParams, InvokePermission = RpcInvokePermission.Server)] private void PlacedRpc(Vector3 head, float yaw, RpcParams to = default) => ContestStage.Placed(head, yaw);
        [Rpc(SendTo.SpecifiedInParams, InvokePermission = RpcInvokePermission.Server)] private void CueRpc(Fx k, Vector3 pos, short n, byte zone, byte about, RpcParams to = default) => Cued?.Invoke(k, pos, n, zone, about);
        [Rpc(SendTo.SpecifiedInParams, InvokePermission = RpcInvokePermission.Server)] private void MaskReadyRpc(float wait, RpcParams to = default) { if (Hunter.Instance) Hunter.Instance.MaskWaits(wait); }
        [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Server)] private void StruckRpc(byte by, byte seat, Blow k, Grip where, Vector3 at, Vector3 way, byte health) => Blows.Struck(by, seat, k, where, at, way, health);
        [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Server)] private void SavedRpc(byte seat, byte by) => Expedition.Saved(seat, by);
        [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Server)] private void KillingRpc(byte seat, byte monster, byte beast) => Killing.Begin(seat, monster, beast);
        [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Server)] private void HeldRpc(byte seat, byte monster, byte beast, Grip left, Grip right) => Expedition.Held(seat, monster, beast, left, right);
        [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Server)] private void TornRpc(byte seat, Vector3 at, float yaw, Takedown how, ulong cut, Vector3 swing) => Killing.Tear(seat, at, yaw, how, cut, swing);
        [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Server)] private void FlungRpc(byte seat, byte by, Vector3 from, Vector3 vel) => Killing.Fling(seat, by, from, vel);
        [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Server)] private void LandedRpc(byte seat, float speed, byte health) => Expedition.Landed(seat, speed, health);
        [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Server)] private void DiedRpc(byte seat, Vector3 at, float back) => Expedition.Died(seat, at, back);
        [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Server)] private void ReturnedRpc(byte seat, byte by, Vector3 head, float yaw) => Expedition.Returned(seat, by, head, yaw);
        [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Server)] private void EscapedRpc(byte seat) => Expedition.Escaped(seat);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Clear() => Instance = null;
    }
}
