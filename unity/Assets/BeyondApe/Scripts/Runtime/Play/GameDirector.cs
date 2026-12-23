using System;
using System.Collections.Generic;
using BeyondApe.Core;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>
    /// Runs one expedition. The host's copy owns the rules (<see cref="Game"/>) and the monsters; every other copy receives what changed.
    /// Players ask for things here and the host decides whether they happen.
    /// </summary>
    public sealed class GameDirector : NetworkBehaviour, IGameHost
    {
        public static GameDirector Instance { get; private set; }

        [Tooltip("The Lank, the Hark, the Bather, in that order.")] public NetworkObject[] monsterPrefabs = new NetworkObject[3];

        private readonly NetworkList<EntityNet> entities = new NetworkList<EntityNet>();
        private readonly NetworkList<ItemNet> items = new NetworkList<ItemNet>();
        private readonly NetworkList<byte> power = new NetworkList<byte>();
        private readonly NetworkVariable<GoalNet> goal = new NetworkVariable<GoalNet>();
        private readonly NetworkVariable<double> began = new NetworkVariable<double>();
        private readonly NetworkVariable<MapId> map = new NetworkVariable<MapId>();
        private readonly NetworkVariable<byte> difficulty = new NetworkVariable<byte>();

        // ---- what everyone's copy tells the scene
        public event Action<EntityNet> EntityUpdated; public event Action<ItemNet> ItemUpdated; public event Action<GoalNet, GoalNet> GoalUpdated;
        public event Action<Fx, Vector3, int, int, int> Cued;

        public MapId Map => map.Value; public int Difficulty => difficulty.Value; public GoalNet Goal => goal.Value;
        public float Limit => Catalog.Maps[(int)map.Value].minutes * 60; public float Elapsed => IsSpawned ? Mathf.Max(0, (float)(NetworkManager.ServerTime.Time - began.Value)) : 0;
        public int EntityCount => entities.Count; public EntityNet EntityAt(int i) => entities[i]; public int ItemCount => items.Count; public ItemNet ItemAt(int i) => items[i];
        public bool FindEntity(EntityKind k, out EntityNet e) { for (int i = 0; i < entities.Count; i++) if (entities[i].kind == k) { e = entities[i]; return true; } e = default; return false; }

        // ---- host only
        private Game game; private float acc; private MapId wantMap; private byte wantDifficulty;
        private readonly Dictionary<int, MonsterActor> actors = new Dictionary<int, MonsterActor>(); private readonly Dictionary<int, (float at, int n)> budget = new Dictionary<int, (float, int)>();

        /// <summary>Host only: the rules are running.</summary>
        public bool Running => game != null;

        public void Prepare(MapId m, byte d) { wantMap = m; wantDifficulty = d; }

        public override void OnNetworkSpawn()
        {
            Instance = this;
            if (IsServer)
            {
                map.Value = wantMap; difficulty.Value = wantDifficulty; began.Value = NetworkManager.ServerTime.Time; Level l = Level.Current; for (int i = 0; i < 24; i++) power.Add(Quantise(l.Power(i)));
                var roster = new List<(int, string)>(); RoomState r = RoomState.Instance; for (int i = 0; i < r.Count; i++) if (r.Here(r.Row(i).client)) roster.Add((r.Row(i).seat, r.Row(i).name.ToString()));
                // Everybody in the lobby is expected; those still loading are let in the moment they arrive.
                for (int i = 0; i < r.Count; i++) if (!roster.Exists(p => p.Item1 == r.Row(i).seat)) roster.Add((r.Row(i).seat, r.Row(i).name.ToString()));
                game = new Game(wantMap, wantDifficulty, l.Nav, l.AllMarkers(), l.zones, this, Environment.TickCount, roster);
                foreach (Entity e in game.entities) entities.Add(new EntityNet(e)); foreach (Item i in game.items) items.Add(new ItemNet(i)); goal.Value = new GoalNet(game.objective);
            }
            entities.OnListChanged += Entity_; items.OnListChanged += Item_; power.OnListChanged += Power_; goal.OnValueChanged += Goal_;
            if (Level.Current) for (int i = 0; i < power.Count; i++) Level.Current.SetPower(i, power[i] / 100f, true);
            Expedition.Begin(this);
        }
        public override void OnNetworkDespawn() { if (Instance == this) Instance = null; Expedition.End(); game = null; }

        private static byte Quantise(float v) => (byte)Mathf.RoundToInt(Mathf.Clamp(v, 0, 2.5f) * 100);
        private void Entity_(NetworkListEvent<EntityNet> e) { if (e.Type == NetworkListEvent<EntityNet>.EventType.Value) EntityUpdated?.Invoke(e.Value); }
        private void Item_(NetworkListEvent<ItemNet> e) { if (e.Type == NetworkListEvent<ItemNet>.EventType.Value) ItemUpdated?.Invoke(e.Value); }
        private void Power_(NetworkListEvent<byte> e) { if (e.Type == NetworkListEvent<byte>.EventType.Value && Level.Current) Level.Current.SetPower(e.Index, e.Value / 100f); }
        private void Goal_(GoalNet was, GoalNet now) => GoalUpdated?.Invoke(was, now);

        // ================================================================================================ the host's clock
        private void Update()
        {
            if (!IsServer || game == null || game.Over) return;
            foreach (NetPlayer p in NetPlayer.All) if (p.HasPose && p.Seat > 0 && RoomState.Instance.Here(p.OwnerClientId)) { BodyPose b = p.Latest; game.Pose(p.Seat, b.head, b.headRot * Vector3.forward, b.velocity, b.left, b.right, p.Row.silenced ? 0 : b.voice, (b.flags & PoseFlags.Torch) != 0); }
            acc = Mathf.Min(acc + Time.deltaTime, 0.15f); while (acc >= 1f / 30 && !game.Over) { acc -= 1f / 30; game.Tick(1f / 30); }
            foreach (Monster m in game.monsters) if (actors.TryGetValue(m.id, out MonsterActor a) && a) a.Drive(m);
        }
        public int StrikesOf(int seat) => game != null && game.players.TryGetValue(seat, out GamePlayer p) ? p.strikes : 0;
        /// <summary>Somebody has finished loading, or came to join an expedition that already left.</summary>
        public void Admit(int seat, string name, int strikes) { if (game == null || game.Over || game.players.ContainsKey(seat)) return; game.Join(seat, name, strikes); if (strikes >= 3) { game.players[seat].status = PlayerState.Lost; Retired(seat); } }
        public void Remove(int seat) => game?.Leave(seat);
        public void Abandon() => game?.Abandon();

        // ================================================================================================ asking for things
        private int Who(RpcParams q)
        {
            ulong c = q.Receive.SenderClientId; if (game == null || !RoomState.Instance.Find(c, out PlayerRow r)) return 0;
            budget.TryGetValue(r.seat, out var b); if (Time.time - b.at > 1) b = (Time.time, 0); b.n++; budget[r.seat] = b; return b.n > 90 ? 0 : r.seat; // nobody needs ninety actions a second
        }
        private static bool Sane(Vector3 v) => !float.IsNaN(v.x + v.y + v.z) && v.sqrMagnitude < 1e6f;
        [Rpc(SendTo.Server)] public void TakeRpc(ushort id, byte hand, RpcParams q = default) { int s = Who(q); if (s > 0 && !game.Take(s, id, hand) && id < items.Count) RefusedRpc(id, RpcTarget.Single(q.Receive.SenderClientId, RpcTargetUse.Temp)); }
        [Rpc(SendTo.SpecifiedInParams)] private void RefusedRpc(ushort id, RpcParams to = default) { if (id < items.Count) ItemUpdated?.Invoke(items[id]); }
        [Rpc(SendTo.Server)] public void DropRpc(ushort id, Vector3 at, Vector3 vel, RpcParams q = default) { int s = Who(q); if (s > 0 && Sane(at) && Sane(vel)) game.Drop(s, id, at, vel); }
        [Rpc(SendTo.Server)] public void UseRpc(ushort id, float v, RpcParams q = default) { int s = Who(q); if (s > 0 && !float.IsNaN(v)) game.Use(s, id, v); }
        [Rpc(SendTo.Server)] public void HitRpc(byte monster, float speed, RpcParams q = default) { int s = Who(q); if (s > 0 && !float.IsNaN(speed)) game.Hit(s, monster, Mathf.Min(speed, 12)); }
        [Rpc(SendTo.Server, Delivery = RpcDelivery.Unreliable)]
        public void NoiseRpc(Vector3 at, float loud, RpcParams q = default)
        {
            int s = Who(q); if (s == 0 || !Sane(at) || !game.players.TryGetValue(s, out GamePlayer p) || (p.prey.head - at).sqrMagnitude > 6.25f) return; game.MakeNoise(at, Mathf.Clamp(loud, 0, 0.75f), s, NoiseKind.Slap);
        }

        // ================================================================================================ what the rules report
        void IGameHost.EntityChanged(Entity e) { if (e.id < entities.Count) entities[e.id] = new EntityNet(e); }
        void IGameHost.ItemChanged(Item i) { if (i.id < items.Count) items[i.id] = new ItemNet(i); }
        void IGameHost.ObjectiveChanged(Objective o) { if (IsSpawned) goal.Value = new GoalNet(o); }
        void IGameHost.PowerChanged(int zone, float v) { if (zone < power.Count) power[zone] = Quantise(v); }
        private RpcParams To(int seat) => seat > 0 && RoomState.Instance.Seat(seat, out PlayerRow r) ? RpcTarget.Single(r.client, RpcTargetUse.Temp) : RpcTarget.ClientsAndHost;
        void IGameHost.Cue(Fx k, Vector3 pos, int n, int zone, int about, int onlyTo) => CueRpc(k, pos, (short)n, (byte)zone, (byte)about, To(onlyTo));
        void IGameHost.Teleport(int pid, Vector3 head, float yaw) => CagedRpc(head, yaw, To(pid));
        void IGameHost.Caught(int pid, int monster) { RoomState.Instance.SetStatus(pid, Status.Caught); CaughtRpc((byte)pid); }
        void IGameHost.Freed(int pid, int by) { RoomState.Instance.SetStatus(pid, Status.Alive); FreedRpc((byte)pid, (byte)by); }
        void IGameHost.Escaped(int pid) { RoomState.Instance.SetStatus(pid, Status.Escaped); EscapedRpc((byte)pid); }
        public void Retired(int pid) { RoomState.Instance.SetStatus(pid, Status.Out); RetiredRpc(To(pid)); }
        void IGameHost.MonsterAppeared(Monster m) { NetworkObject o = Instantiate(monsterPrefabs[(int)m.Kind], m.pos, Quaternion.Euler(0, m.yaw * Mathf.Rad2Deg, 0)); MonsterActor a = o.GetComponent<MonsterActor>(); actors[m.id] = a; a.Drive(m); o.Spawn(true); }
        void IGameHost.Finished(bool win, List<ResultRow> rows, Dictionary<int, List<string>> tapes) => RoomState.Instance.Finish(win, rows, tapes, game.Time);

        [Rpc(SendTo.SpecifiedInParams)] private void CueRpc(Fx k, Vector3 pos, short n, byte zone, byte about, RpcParams to = default) => Cued?.Invoke(k, pos, n, zone, about);
        [Rpc(SendTo.SpecifiedInParams)] private void CagedRpc(Vector3 head, float yaw, RpcParams to = default) => Expedition.Caged(head, yaw);
        [Rpc(SendTo.ClientsAndHost)] private void CaughtRpc(byte seat) => Expedition.Caught(seat);
        [Rpc(SendTo.ClientsAndHost)] private void FreedRpc(byte seat, byte by) => Expedition.Freed(seat, by);
        [Rpc(SendTo.ClientsAndHost)] private void EscapedRpc(byte seat) => Expedition.Escaped(seat);
        [Rpc(SendTo.SpecifiedInParams)] private void RetiredRpc(RpcParams to = default) => Expedition.Retired();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Clear() => Instance = null;
    }
}
