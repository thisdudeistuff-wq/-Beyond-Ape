using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using BeyondApe.Core;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>
    /// What everybody in the lobby shares besides each other: the rocks of the mine, the machine that crushes ore, and the chess boards.
    /// The host decides what a blow does and which moves count. Everybody else asks.
    /// </summary>
    public sealed class Commons : NetworkBehaviour
    {
        public static Commons Instance { get; private set; }
        public const int Tables = 2; private const float Near = 4.5f, Patience = 8;

        private readonly NetworkList<VeinNet> veins = new NetworkList<VeinNet>(); private readonly NetworkList<BoardNet> boards = new NetworkList<BoardNet>();
        /// <summary>A rock was hit: which, what it did, by whom, and where.</summary>
        public static event Action<int, Knock, int, Vector3> Struck;
        /// <summary>Somebody fed the machine: who, and how many lumps.</summary>
        public static event Action<int, int> Crushing;
        /// <summary>A line was drawn in the air, or somebody made a step to stand on.</summary>
        public static event Action<int, Vector3, Vector3, bool> Drawn; public static event Action<int, Vector3, Quaternion> Stepped;
        public static event Action Played;

        // ---- host only
        private Digging mine; private readonly List<int> grown = new List<int>(); private readonly Chess[] games = new Chess[Tables]; private readonly float[] thought = new float[Tables], away = new float[Tables * 2]; private readonly Task<ChessMove?>[] thinking = new Task<ChessMove?>[Tables]; private float look;

        public override void OnNetworkSpawn()
        {
            Instance = this; veins.OnListChanged += Changed; boards.OnListChanged += Moved; if (!IsServer) return; NetworkManager.OnClientDisconnectCallback += Gone; for (int i = 0; i < Tables; i++) { games[i] = new Chess(); boards.Add(new BoardNet { winner = -1, game = new FixedString128Bytes(games[i].Save()) }); }
        }
        public override void OnNetworkDespawn() { veins.OnListChanged -= Changed; boards.OnListChanged -= Moved; if (NetworkManager) NetworkManager.OnClientDisconnectCallback -= Gone; if (Instance == this) Instance = null; }
        private void Changed(NetworkListEvent<VeinNet> e) { } private void Moved(NetworkListEvent<BoardNet> e) => Played?.Invoke();

        /// <summary>What is in a rock right now. Says false before the host has filled the mine.</summary>
        public bool Vein(int i, out VeinNet v) { bool ok = IsSpawned && i >= 0 && i < veins.Count; v = ok ? veins[i] : default; return ok; }
        public bool Board(int i, out BoardNet b) { bool ok = IsSpawned && i >= 0 && i < boards.Count; b = ok ? boards[i] : default; return ok; }

        private void Update()
        {
            if (!IsSpawned || !IsServer || !Level.Current || !Level.Current.lobby) return; if (mine == null) Dig(); if (mine != null && mine.Tick(Time.time, grown)) foreach (int i in grown) Show(i); for (int i = 0; i < Tables; i++) Caretaker(i); if ((look -= Time.deltaTime) > 0) return; look = 1; Wandered();
        }

        // ================================================================================================ the mine
        private void Dig()
        {
            IReadOnlyList<LevelMarker> l = Level.Current.Markers("vein"); if (l.Count == 0) return; var at = new List<KeyValuePair<Vector3, int>>(); foreach (LevelMarker m in l) at.Add(new KeyValuePair<Vector3, int>(m.transform.position, (int)m.size.x)); mine = new Digging(at, new Rng(Environment.TickCount));
            veins.Clear(); foreach (Digging.Vein v in mine.veins) veins.Add(new VeinNet { ore = (byte)v.ore, left = (byte)v.left });
        }
        private void Show(int i) { Digging.Vein v = mine.veins[i]; veins[i] = new VeinNet { ore = (byte)v.ore, left = (byte)v.left }; }
        /// <summary>Say that my pickaxe hit a rock.</summary>
        public void Hit(int vein, Vector3 at) { if (IsSpawned) StrikeRpc((byte)vein, at); }
        [Rpc(SendTo.Server)]
        private void StrikeRpc(byte vein, Vector3 at, RpcParams q = default)
        {
            ulong c = q.Receive.SenderClientId; if (mine == null || vein >= mine.veins.Count || !Player(c, out PlayerRow r, out Vector3 head)) return; Digging.Vein v = mine.veins[vein]; int ore = v.ore; Knock b = mine.Strike(c, vein, r.pick, r.gallery, head, Time.time); if (b == Knock.Nothing) return;
            if (b == Knock.Lump || b == Knock.Broke) { Show(vein); GotRpc((byte)ore, vein, RpcTarget.Single(c, RpcTargetUse.Temp)); } StruckRpc(vein, (byte)b, r.seat, v.at + Vector3.ClampMagnitude(at - v.at, 0.8f));
        }
        [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Server)] private void StruckRpc(byte vein, byte what, byte seat, Vector3 at) => Struck?.Invoke(vein, (Knock)what, seat, at);
        [Rpc(SendTo.SpecifiedInParams, InvokePermission = RpcInvokePermission.Server)]
        private void GotRpc(byte ore, byte vein, RpcParams to = default) { if (Bank.Pocket(ore) && Miner.Instance) Miner.Instance.Got(ore, vein); }

        /// <summary>Tell everybody that my ore is going through the machine. What it pays is between me and the account.</summary>
        public void Crush(int lumps) { if (IsSpawned) CrushRpc((byte)Mathf.Clamp(lumps, 1, 99)); }
        [Rpc(SendTo.Server)] private void CrushRpc(byte lumps, RpcParams q = default) { if (Player(q.Receive.SenderClientId, out PlayerRow r, out _)) CrushedRpc(r.seat, lumps); }
        [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Server)] private void CrushedRpc(byte seat, byte lumps) => Crushing?.Invoke(seat, lumps);

        // ================================================================================================ what the official mod menus let others see
        /// <summary>Draw a line in the air. The host only passes it on for somebody who owns the menu it belongs to.</summary>
        public void Draw(Vector3 a, Vector3 b, bool starts) { if (IsSpawned) DrawRpc(a, b, starts); }
        [Rpc(SendTo.Server)] private void DrawRpc(Vector3 a, Vector3 b, bool starts, RpcParams q = default) { if (Modded(q, 3, out PlayerRow r) && (a - b).sqrMagnitude < 4) DrewRpc(r.seat, a, b, starts); }
        [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Server)] private void DrewRpc(byte seat, Vector3 a, Vector3 b, bool starts) => Drawn?.Invoke(seat, a, b, starts);
        public void Step(Vector3 at, Quaternion q) { if (IsSpawned) StepRpc(at, q); }
        [Rpc(SendTo.Server)] private void StepRpc(Vector3 at, Quaternion turn, RpcParams q = default) { if (Modded(q, 2, out PlayerRow r)) StepsRpc(r.seat, at, turn); }
        [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Server)] private void StepsRpc(byte seat, Vector3 at, Quaternion turn) => Stepped?.Invoke(seat, at, turn);
        private bool Modded(RpcParams q, int tier, out PlayerRow r) => Player(q.Receive.SenderClientId, out r, out _) && (r.mods & 3) >= tier && !r.beast && Mods.Place;

        /// <summary>Host only: somebody who really is here and is not talking too much.</summary>
        private bool Player(ulong c, out PlayerRow r, out Vector3 head)
        {
            head = default; r = default; RoomState room = RoomState.Instance; if (!room || !room.Find(c, out r) || r.stray || c != NetworkManager.ServerClientId && !room.guard.Fair(c, Guard.Kind.Room, Time.time)) return false; NetPlayer p = NetPlayer.BySeat(r.seat); if (!p || !p.HasPose) return false; head = p.Latest.head; return true;
        }

        // ================================================================================================ chess
        private void Put(int t, Func<BoardNet, BoardNet> f) { BoardNet b = f(boards[t]); b.game = new FixedString128Bytes(games[t].Save()); b.end = games[t].End; b.winner = (sbyte)games[t].Winner; boards[t] = b; }
        private bool At(int t, RpcParams q, out PlayerRow r, out BoardNet b, out int side)
        {
            side = -1; b = default; if (!Player(q.Receive.SenderClientId, out r, out _) || t < 0 || t >= Tables) return false; b = boards[t]; side = b.white == r.seat ? 0 : b.black == r.seat ? 1 : -1; return true;
        }
        private void Fresh(int t) { games[t] = new Chess(); thought[t] = Time.time; thinking[t] = null; away[t * 2] = away[t * 2 + 1] = 0; }
        /// <summary>Take a chair. When both are taken, a new game begins.</summary>
        public void Sit(int table, int side) => SitRpc((byte)table, (byte)side);
        [Rpc(SendTo.Server)]
        private void SitRpc(byte t, byte side, RpcParams q = default)
        {
            if (!At(t, q, out PlayerRow r, out BoardNet b, out int mine_) || side > 1 || mine_ >= 0 || b.Who(side) != 0 && b.Who(side) != BoardNet.Caretaker) return; for (int i = 0; i < Tables; i++) Rise(i, r.seat); b = boards[t]; bool full = b.Who(1 - side) != 0; if (full) Fresh(t); Put(t, x => { if (side == 0) x.white = r.seat; else x.black = r.seat; x.offer = 0; return x; }); if (full) RoomState.Instance.Announce($"{r.name} plays chess against {Name(b.Who(1 - side))}", Tone.Dim);
        }
        /// <summary>Nobody else wants to play: ask the Caretaker.</summary>
        public void Call(int table) => CallRpc((byte)table);
        [Rpc(SendTo.Server)] private void CallRpc(byte t, RpcParams q = default) { if (!At(t, q, out _, out BoardNet b, out int side) || side < 0 || b.Who(1 - side) != 0) return; Fresh(t); Put(t, x => { if (side == 0) x.black = BoardNet.Caretaker; else x.white = BoardNet.Caretaker; x.offer = 0; return x; }); }
        public void Leave(int table) => LeaveRpc((byte)table);
        [Rpc(SendTo.Server)] private void LeaveRpc(byte t, RpcParams q = default) { if (At(t, q, out PlayerRow r, out _, out int side) && side >= 0) Rise(t, r.seat); }
        /// <summary>Somebody gets up. Walking away from a game loses it.</summary>
        private void Rise(int t, int seat)
        {
            BoardNet b = boards[t]; int side = b.white == seat ? 0 : b.black == seat ? 1 : -1; if (side < 0) return; bool alone = b.Who(1 - side) == BoardNet.Caretaker; if (b.Full) games[t].Stop(ChessEnd.Left, 1 - side); Put(t, x => { if (side == 0) x.white = 0; else x.black = 0; if (alone) x.white = x.black = 0; x.offer = 0; return x; });
        }
        public void Move(int table, ChessMove m) => MoveRpc((byte)table, m.Pack());
        [Rpc(SendTo.Server)] private void MoveRpc(byte t, ushort move, RpcParams q = default) { if (!At(t, q, out _, out BoardNet b, out int side) || side < 0 || !b.Full || games[t].Turn != side) return; if (games[t].Play(ChessMove.Unpack(move))) { thought[t] = Time.time; Put(t, x => { x.offer = 0; return x; }); } else Played?.Invoke(); }
        public void Resign(int table) => ResignRpc((byte)table);
        [Rpc(SendTo.Server)] private void ResignRpc(byte t, RpcParams q = default) { if (!At(t, q, out _, out BoardNet b, out int side) || side < 0 || !b.Full) return; games[t].Stop(ChessEnd.Resigned, 1 - side); Put(t, x => x); }
        public void Offer(int table) => OfferRpc((byte)table);
        [Rpc(SendTo.Server)]
        private void OfferRpc(byte t, RpcParams q = default)
        {
            if (!At(t, q, out PlayerRow r, out BoardNet b, out int side) || side < 0 || !b.Full || games[t].End != ChessEnd.None) return; bool yes = b.offer == 2 - side || b.Who(1 - side) == BoardNet.Caretaker && games[t].Moves >= 40; if (yes) games[t].Stop(ChessEnd.Agreed, -1); Put(t, x => { x.offer = (byte)(yes ? 0 : side + 1); return x; });
        }
        public void Again(int table) => AgainRpc((byte)table);
        /// <summary>Another game, with the colours swapped.</summary>
        [Rpc(SendTo.Server)] private void AgainRpc(byte t, RpcParams q = default) { if (!At(t, q, out _, out BoardNet b, out int side) || side < 0 || !b.Full || games[t].End == ChessEnd.None) return; Fresh(t); Put(t, x => { (x.white, x.black) = (x.black, x.white); x.offer = 0; return x; }); }

        public static string Name(int who) => who == 0 ? "Nobody" : who == BoardNet.Caretaker ? "The Caretaker" : RoomState.Instance ? RoomState.Instance.NameOf(who) : "Someone";
        /// <summary>It thinks beside the game, and never answers so quickly that nobody sees it.</summary>
        private void Caretaker(int t)
        {
            BoardNet b = boards[t]; Chess g = games[t]; if (g.End != ChessEnd.None || !b.Full || b.Who(g.Turn) != BoardNet.Caretaker) { thinking[t] = null; return; }
            if (thinking[t] == null) { string at = g.Save(); int seed = Environment.TickCount; thinking[t] = Task.Run(() => ChessMind.Think(at, seed, 4000, out ChessMove m) ? m : (ChessMove?)null); return; } if (!thinking[t].IsCompleted || Time.time - thought[t] < 1.4f) return;
            ChessMove? best = thinking[t].Status == TaskStatus.RanToCompletion ? thinking[t].Result : null; thinking[t] = null; if (!best.HasValue || !g.Play(best.Value)) { if (g.Legal.Count > 0) g.Play(g.Legal[0]); } thought[t] = Time.time; Put(t, x => x);
        }
        /// <summary>Somebody who has been away from the table for a while has left it.</summary>
        private void Wandered()
        {
            IReadOnlyList<LevelMarker> l = Level.Current.Markers("chess"); for (int t = 0; t < Tables && t < l.Count; t++) for (int s = 0; s < 2; s++)
            {
                int who = boards[t].Who(s), k = t * 2 + s; if (who == 0 || who == BoardNet.Caretaker) { away[k] = 0; continue; } NetPlayer p = NetPlayer.BySeat(who); if (p && p.HasPose && (p.Latest.head - l[t].transform.position).sqrMagnitude < Near * Near) { away[k] = 0; continue; } away[k] += 1; if (away[k] < Patience) continue; away[k] = 0; Rise(t, who);
            }
        }
        private void Gone(ulong c) { mine?.Forget(c); for (int t = 0; t < Tables; t++) for (int s = 0; s < 2; s++) { int who = boards[t].Who(s); if (who != 0 && who != BoardNet.Caretaker && (!RoomState.Instance || !RoomState.Instance.Seat(who, out PlayerRow r) || r.client == c)) Rise(t, who); } }
        /// <summary>Host only: everybody is leaving for a map, so the boards are cleared.</summary>
        public void Clear() { if (!IsServer) return; for (int t = 0; t < Tables; t++) { if (boards[t].white == 0 && boards[t].black == 0) continue; Fresh(t); Put(t, x => { x.white = x.black = x.offer = 0; return x; }); } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Forget() { Instance = null; Struck = null; Crushing = null; Drawn = null; Stepped = null; Played = null; }
    }
}
