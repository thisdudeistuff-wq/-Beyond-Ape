using System;
using System.Collections.Generic;
using BeyondApe.Core;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BeyondApe
{
    /// <summary>
    /// The lobby everyone is in: who is here, who leads, what the troop voted for, and whether an expedition is running.
    /// The host's copy decides; everyone else's copy is kept in step by Netcode.
    /// </summary>
    public sealed class RoomState : NetworkBehaviour
    {
        public static RoomState Instance { get; private set; }
        /// <summary>Anything about the room or its players changed.</summary>
        public static event Action Changed;

        [Tooltip("Spawned by the host in each map to run the expedition.")] public NetworkObject directorPrefab;
        /// <summary>The monsters that may be waiting in the maps.</summary>
        public System.Collections.Generic.IEnumerable<GameObject> Beasts { get { GameDirector d = directorPrefab ? directorPrefab.GetComponent<GameDirector>() : null; if (d) foreach (NetworkObject o in d.monsterPrefabs) if (o) yield return o.gameObject; } }

        private readonly NetworkVariable<RoomInfo> info = new NetworkVariable<RoomInfo>(new RoomInfo { count = -1 });
        private readonly NetworkList<PlayerRow> rows = new NetworkList<PlayerRow>();

        public RoomInfo Info => info.Value;
        public int Count => rows.Count;
        public bool Leader => IsSpawned && info.Value.leader == NetworkManager.LocalClientId;
        public ResultNet[] Results { get; private set; }
        public bool Won { get; private set; }
        public float ResultsUntil { get; private set; }
        public float ExpeditionTime { get; private set; }
        /// <summary>An invitation waiting for an answer.</summary>
        public (string party, string from)? Invite { get; private set; }
        public event Action ResultsIn;
        public event Action<ulong, string> Emoted;

        /// <summary>Votes so far for each map, or in a Party Room for each game; for each difficulty, or in the Night House for each kind of hunt; and there for how hard it gets.</summary>
        public readonly int[] mapVotes = new int[Mathf.Max(Catalog.Maps.Length, Mathf.Max(Catalog.PartyGames.Length, Catalog.Hunts.Length))], levelVotes = new int[Mathf.Max(Catalog.Difficulty.Length, Catalog.HuntModes.Length)], scareVotes = new int[Catalog.Difficulty.Length];
        /// <summary>How many things there are to choose between here.</summary>
        public int Choices => info.Value.Hall ? Catalog.PartyGames.Length : info.Value.Lair ? Catalog.Hunts.Length : Catalog.Maps.Length;
        private int Kinds => info.Value.Lair ? Catalog.HuntModes.Length : Catalog.Difficulty.Length;
        /// <summary>Has this player said everything the vote asks for? In a Party Room that is the game. How hard it gets is extra.</summary>
        public bool Decided(in PlayerRow r) => r.mapVote > 0 && (r.levelVote > 0 || info.Value.Hall);
        /// <summary>How many players are done voting.</summary>
        public int Voted { get; private set; }

        // ---- host only
        private float countAt, homeAt, leaveAt, pingAt, openBy; private string destination, opening; private int tries; private readonly Rng luck = new Rng(Environment.TickCount);
        private readonly Dictionary<string, int> strikes = new Dictionary<string, int>();
        private readonly Dictionary<string, HashSet<string>> reports = new Dictionary<string, HashSet<string>>();
        private readonly HashSet<ulong> arrived = new HashSet<ulong>();
        public readonly Guard guard = new Guard(); private readonly Dictionary<ulong, Bank.Card> cards = new Dictionary<ulong, Bank.Card>(); private readonly Dictionary<ulong, Introduction> claims = new Dictionary<ulong, Introduction>(); private readonly HashSet<ulong> asking = new HashSet<ulong>(); private Introduction said;

        // ================================================================================================ life
        public override void OnNetworkSpawn()
        {
            Instance = this; DontDestroyOnLoad(gameObject); info.OnValueChanged += Info_; rows.OnListChanged += Rows_; Profile.Changed += Introduce;
            if (IsServer) { NetworkManager.OnClientDisconnectCallback += Left; SceneManager.sceneLoaded += Loaded; }
            Tally(); Introduce(); Changed?.Invoke();
        }
        public override void OnNetworkDespawn()
        {
            Profile.Changed -= Introduce; SceneManager.sceneLoaded -= Loaded; if (NetworkManager) NetworkManager.OnClientDisconnectCallback -= Left; if (Instance == this) Instance = null; Changed?.Invoke();
        }
        private void Info_(RoomInfo was, RoomInfo now)
        {
            if (IsServer && was.phase != now.phase) Session.Instance.PhaseChanged(); Changed?.Invoke();
        }
        private void Rows_(NetworkListEvent<PlayerRow> e) { Tally(); Changed?.Invoke(); }
        private void Tally()
        {
            Ballot.Count(Votes(0), mapVotes); Ballot.Count(Votes(1), levelVotes); Ballot.Count(Votes(2), scareVotes); int n = 0; for (int i = 0; i < rows.Count; i++) if (Decided(rows[i])) n++; Voted = n;
            IEnumerable<byte> Votes(int what) { for (int i = 0; i < rows.Count; i++) yield return what == 0 ? rows[i].mapVote : what == 1 ? rows[i].levelVote : rows[i].scareVote; }
        }
        /// <summary>Called once by the host, right after opening the lobby. A lobby made for a hunt starts in the map, waiting for others. A Party Room is a lobby like the first one: it waits for people to vote.</summary>
        public void Open(string code, bool open, HuntPlan? hunt = null)
        {
            var i = new RoomInfo { code = new FixedString32Bytes(code), open = open, count = -1, leader = NetworkManager.ServerClientId };
            if (hunt.HasValue) i = Planned(i, hunt.Value); info.Value = i;
        }
        /// <summary>The lobby as it is once everybody is on the way to something. A lobby to stand around in waits for a vote, and everything else waits a moment for people to arrive.</summary>
        private static RoomInfo Planned(RoomInfo i, HuntPlan h)
        {
            i.mode = h.mode; bool rest = Catalog.Resting(i.mode); i.map = Catalog.Fits(i.mode, h.map) ? h.map : i.Hall ? MapId.Party : i.Lair ? MapId.Night : i.mode == GameMode.Sandbox ? MapId.Sandbox : i.Party ? Catalog.ArenaOf(i.mode) : rest ? MapId.Yellow : MapId.Sanctuary; i.difficulty = h.difficulty;
            i.phase = rest ? Phase.Lobby : Phase.Gather; i.count = rest ? (sbyte)-1 : i.mode == GameMode.Sandbox ? (sbyte)1 : i.Party ? (sbyte)PartyFor : (sbyte)GatherFor; return i;
        }
        /// <summary>How long a hunt waits for others to join before it begins, and how long everybody gets to look around before a party game does.</summary>
        public const int GatherFor = 25, PartyFor = 10;

        // ================================================================================================ looking things up
        public PlayerRow Row(int i) => rows[i];
        public bool Find(ulong client, out PlayerRow r) { for (int i = 0; i < rows.Count; i++) if (rows[i].client == client) { r = rows[i]; return true; } r = default; return false; }
        public bool Seat(int seat, out PlayerRow r) { for (int i = 0; i < rows.Count; i++) if (rows[i].seat == seat) { r = rows[i]; return true; } r = default; return false; }
        public string NameOf(int seat) => Seat(seat, out PlayerRow r) ? r.name.ToString() : "Someone";
        public bool Me(out PlayerRow r) { if (IsSpawned) return Find(NetworkManager.LocalClientId, out r); r = default; return false; }
        public int MySeat => Me(out PlayerRow r) ? r.seat : 0;
        /// <summary>Best explorers first: level, then escapes, then name.</summary>
        public List<PlayerRow> Ranked()
        {
            var l = new List<PlayerRow>(); for (int i = 0; i < rows.Count; i++) l.Add(rows[i]);
            l.Sort((a, b) => a.level != b.level ? b.level - a.level : a.escapes != b.escapes ? b.escapes - a.escapes : string.CompareOrdinal(a.name.ToString(), b.name.ToString())); return l;
        }
        private int Index(ulong client) { for (int i = 0; i < rows.Count; i++) if (rows[i].client == client) return i; return -1; }
        private void Edit(ulong client, Func<PlayerRow, PlayerRow> f) { int i = Index(client); if (i < 0) return; PlayerRow r = f(rows[i]); if (!r.Equals(rows[i])) rows[i] = r; }
        private void Room(Func<RoomInfo, RoomInfo> f) => info.Value = f(info.Value);

        // ================================================================================================ coming and going
        private void Introduce()
        {
            if (!IsSpawned) return; Account p = Profile.Data;
            var w = new Introduction { proof = new FixedString64Bytes(Bank.Proof(info.Value.code.ToString())), id = new FixedString64Bytes(p.id), name = new FixedString64Bytes(p.name), look = new FixedString128Bytes(p.look), level = (ushort)Profile.Level, escapes = (ushort)Mathf.Min(65535, p.escapes), party = new FixedString32Bytes(Party.Code), kind = Profile.Monster, pick = (byte)p.pick, pack = (byte)p.pack, gallery = (byte)p.gallery, paint = (byte)Wares.PaintOf(p.finish), mods = (byte)(p.ModTier | (Mods.Trail ? 4 : 0)), mate = (byte)Wares.MateOf(p.mate) }; if (w.Same(said)) return; said = w; IntroduceRpc(w);
        }
        [Rpc(SendTo.Server)]
        private void IntroduceRpc(Introduction w, RpcParams q = default)
        {
            ulong c = q.Receive.SenderClientId; if (c != NetworkManager.ServerClientId && !guard.Fair(c, Guard.Kind.Room, Time.time)) return; claims[c] = w; Introduced(c, w); Verify(c);
        }
        /// <summary>Write down who somebody is: what they say, as far as the account server agrees.</summary>
        private void Introduced(ulong c, Introduction w)
        {
            if (c != NetworkManager.ServerClientId && Bank.Trusted) { if (cards.TryGetValue(c, out Bank.Card k) && k != null) { w.level = (ushort)Mathf.Min(w.level, k.level); w.escapes = (ushort)Mathf.Min(w.escapes, k.escapes); w.look = new FixedString128Bytes(k.look); w.pick = (byte)Mathf.Min(w.pick, k.pick); w.pack = (byte)Mathf.Min(w.pack, k.pack); w.gallery = (byte)Mathf.Min(w.gallery, k.gallery); w.paint = (byte)k.paint; w.mate = (byte)k.mate; w.mods = (byte)(Mathf.Min(w.mods & 3, k.mod) | w.mods & 4); } else { w.level = (ushort)Mathf.Min(w.level, Wares.BeastLevels[1] - 1); w.pick = w.pack = w.gallery = w.paint = w.mods = w.mate = 0; } }
            string name = Words.Name(w.name.ToString()); int i = Index(c); PlayerRow r;
            if (i < 0)
            {
                Yield(); int seat = 1; while (Seat(seat, out _)) seat++; r = new PlayerRow { client = c, seat = (byte)seat, id = w.id, status = info.Value.phase is Phase.Game or Phase.Gather ? Status.Alive : Status.Lobby };
                if (c != NetworkManager.ServerClientId) SayRpc(new FixedString128Bytes(name + " joined"), (byte)Tone.Dim, RpcTarget.ClientsAndHost);
            }
            else r = rows[i];
            r.name = new FixedString64Bytes(name); r.look = w.look; r.level = w.level; r.escapes = w.escapes; r.party = w.party; r.pick = (byte)Mathf.Min(w.pick, Wares.Picks.Length - 1); r.pack = (byte)Mathf.Min(w.pack, Wares.Packs.Length - 1); r.gallery = (byte)Mathf.Min(w.gallery, Wares.Galleries.Length - 1); r.paint = (byte)Mathf.Min(w.paint, Wares.Finishes.Length); r.mate = (byte)Mathf.Min(w.mate, Wares.Mates.Length - 1); r.mods = (byte)(((w.mods & 3) == 0 ? 0 : w.mods & 7) | r.mods & 56); if (!r.beast) r.kind = Catalog.Allowed(w.kind, w.level); if (i < 0) rows.Add(r); else if (!r.Equals(rows[i])) rows[i] = r;
        }
        /// <summary>Host only: put a backpack from the Mods page on somebody’s back, counted from 1, or take it off with 0.</summary>
        public void Lend(int seat, int bag) { for (int i = 0; IsServer && i < rows.Count; i++) { PlayerRow r = rows[i]; if (r.seat != seat || r.Lent == bag) continue; r.Lent = bag; rows[i] = r; } }
        /// <summary>
        /// Ask the account server what is true about somebody. Until it has answered, and for anybody it does not know, only the levels that everybody
        /// starts out with count. A lobby without an account server believes what it is told, which only matters among friends.
        /// </summary>
        private async void Verify(ulong c)
        {
            if (c == NetworkManager.ServerClientId || !Bank.Trusted || !asking.Add(c)) return; try
            {
                while (this && IsSpawned && claims.TryGetValue(c, out Introduction w))
                {
                    Bank.Card k = await Bank.Look(w.id.ToString(), info.Value.code.ToString(), w.proof.ToString()); if (!this || !IsSpawned || Index(c) < 0) return; if (k != null) { cards[c] = k; if (claims.TryGetValue(c, out Introduction n)) Introduced(c, n); }
                    await System.Threading.Tasks.Task.Delay(k == null ? 15000 : 4000); if (claims.TryGetValue(c, out Introduction again) && again.Same(w) && k != null) return;
                }
            }
            catch (Exception e) { Debug.LogException(e); } finally { asking.Remove(c); }
        }
        /// <summary>Host only: where somebody is now. Whoever owns an official mod menu may fly in a lobby, and everybody may in the sandbox. Nobody may anywhere else.</summary>
        public void Watch(NetPlayer p, Vector3 head)
        {
            ulong c = p.OwnerClientId; float now = Time.time; PlayerRow r = p.Row; bool game = info.Value.phase == Phase.Game; if (info.Value.mode == GameMode.Sandbox || !(game ? r.status == Status.Alive && !Killing.Bound(p.Seat) : Level.Current && Level.Current.lobby && arrived.Contains(c) && (r.mods & 3) == 0)) { guard.Forgive(c, now); return; }
            if (!r.beast && guard.Due(c, now) && guard.Hung(c, Adrift(p, head), now)) { Expose(p, "is flying with a mod that isn't ours"); return; } if (!game) return;
            float push = r.beast ? Catalog.Beasts[(int)r.kind].push * (1 + (p.Size - 1) * 0.42f) : 1; if (guard.Moved(c, head, 6.8f * push, now)) Expose(p, "moved faster than anybody can, again and again");
        }
        /// <summary>Nothing within reach of them: no wall, no floor, no water, nobody else who could be carrying them.</summary>
        private static bool Adrift(NetPlayer p, Vector3 head)
        {
            if (!PhysicsWorld.Ready || PhysicsWorld.Instance.Closest(head, Guard.Near * Mathf.Max(1, p.Size), out _) || WaterVolume.HeightAt(head) > head.y - 1.5f) return false; foreach (NetPlayer q in NetPlayer.All) if (q != p && q.HasPose && (q.Latest.head - head).sqrMagnitude < 12) return false; return true;
        }
        private void Expose(NetPlayer p, string what)
        {
            string name = p.Row.name.ToString(); Debug.LogWarning($"{name} {what}."); SayRpc(new FixedString128Bytes($"{name} was banned for cheating"), (byte)Tone.Bad, RpcTarget.ClientsAndHost); Session.Instance.Ban(p.Row.id.ToString()); NetworkManager.DisconnectClient(p.OwnerClientId, Session.Cheat);
        }
        /// <summary>A real player is coming in: one of the strays makes room for them.</summary>
        private void Yield()
        {
            if (!info.Value.Hunt && !info.Value.Party || info.Value.mode == GameMode.Sandbox && rows.Count < Catalog.MaxPlayers) return; int best = -1; for (int i = 0; i < rows.Count; i++) if (rows[i].stray && (best < 0 || !rows[i].beast && rows[best].beast || rows[i].beast == rows[best].beast && rows[i].status == Status.Alive)) best = i;
            if (best < 0 || rows[best].beast && rows.Count < Catalog.MaxPlayers) return; int seat = rows[best].seat; rows.RemoveAt(best); if (GameDirector.Instance) GameDirector.Instance.Remove(seat); NetPlayer.Dismiss(seat);
        }
        private void Left(ulong c)
        {
            if (!IsServer || !Find(c, out PlayerRow r)) return; rows.RemoveAt(Index(c)); arrived.Remove(c); guard.Forgo(c); cards.Remove(c); claims.Remove(c); if (GameDirector.Instance) { int s = GameDirector.Instance.StrikesOf(r.seat); if (s > 0) strikes[r.id.ToString()] = s; GameDirector.Instance.Remove(r.seat); }
            SayRpc(new FixedString128Bytes(r.name + " left"), (byte)Tone.Dim, RpcTarget.ClientsAndHost); if (info.Value.leader == c) Room(v => { v.leader = NetworkManager.ServerClientId; return v; }); if (info.Value.phase == Phase.Lobby) Enough(); else if (info.Value.phase == Phase.Vote) AllIn();
        }

        /// <summary>Tell the host this player is standing in the place it loaded.</summary>
        [Rpc(SendTo.Server)]
        public void ArrivedRpc(RpcParams q = default)
        {
            ulong c = q.Receive.SenderClientId; arrived.Add(c); if (info.Value.phase != Phase.Game || !Find(c, out PlayerRow r) || !GameDirector.Instance) return;
            strikes.TryGetValue(r.id.ToString(), out int had); GameDirector.Instance.Admit(r.seat, r.name.ToString(), had);
        }
        public bool Here(ulong client) => arrived.Contains(client);
        public void SetStatus(int seat, Status s) { if (Seat(seat, out PlayerRow r)) Edit(r.client, x => { x.status = s; return x; }); }
        /// <summary>Host only: a player's part in the hunt.</summary>
        public void SetRole(int seat, bool beast, bool masked, int face, BeastKind kind) { if (Seat(seat, out PlayerRow r)) Edit(r.client, x => { x.beast = beast; if (beast) x.kind = kind; x.masked = masked; x.face = (byte)face; return x; }); }

        // ================================================================================================ requests from anyone, checked by the host
        private bool FromLeader(RpcParams q, string what)
        {
            if (q.Receive.SenderClientId == info.Value.leader) return true; SayRpc(new FixedString128Bytes("Only the lobby leader can " + what + "."), (byte)Tone.Bad, RpcTarget.Single(q.Receive.SenderClientId, RpcTargetUse.Temp)); return false;
        }
        /// <summary>Say you want to go. When more than half of the troop is ready, the vote starts by itself.</summary>
        [Rpc(SendTo.Server)]
        public void ReadyRpc(bool on, RpcParams q = default)
        {
            Edit(q.Receive.SenderClientId, r => { r.ready = on; r.status = info.Value.phase is Phase.Game or Phase.Gather ? r.status : on ? Status.Ready : Status.Lobby; return r; }); Enough();
        }
        /// <summary>The leader starts the vote at once, whoever is ready.</summary>
        [Rpc(SendTo.Server)] public void StartRpc(RpcParams q = default) { if (info.Value.phase == Phase.Gather) { if (FromLeader(q, "start now") && info.Value.count > 3) { countAt = Time.time; Room(v => { v.count = 3; return v; }); } } else if (info.Value.phase == Phase.Lobby && FromLeader(q, "start the vote now")) Poll(); }
        /// <summary>
        /// Vote for a map, a difficulty or both, counted from 1, or 0 to leave that one as it is. You can change your mind until time is up.
        /// In a Party Room it is a game instead of a map. In the Night House it is a map and a kind of hunt, and how hard it gets is a third. In both the first pick starts the clock for everybody.
        /// </summary>
        [Rpc(SendTo.Server)]
        public void VoteRpc(byte map, byte level, byte scare = 0, RpcParams q = default)
        {
            if (map > Choices || level > Kinds || scare > scareVotes.Length || destination != null) return; bool lair = info.Value.Lair; if (info.Value.Votes && info.Value.phase == Phase.Lobby && (map > 0 || lair && level > 0) && Find(q.Receive.SenderClientId, out PlayerRow w)) { Poll(); Announce(!lair ? $"{w.name} picked a game. Everybody votes now." : map > 0 ? $"{w.name} picked a map. Everybody votes now." : $"{w.name} picked a hunt. Everybody votes now.", Tone.Good); } if (info.Value.phase != Phase.Vote) return;
            Edit(q.Receive.SenderClientId, r => { if (map > 0) r.mapVote = map; if (level > 0) r.levelVote = level; if (scare > 0) r.scareVote = scare; return r; }); AllIn();
        }
        [Rpc(SendTo.Server)]
        public void CancelRpc(RpcParams q = default)
        {
            if (info.Value.phase != Phase.Vote && info.Value.phase != Phase.Countdown || !FromLeader(q, "call this off")) return; Stop(); Announce("The leader called it off.", Tone.Dim);
        }
        [Rpc(SendTo.Server)] public void OpenRpc(bool on, RpcParams q = default) { if (FromLeader(q, "do that")) ShowOpen(on); }
        /// <summary>Host only: list this lobby publicly, or stop listing it.</summary>
        public void ShowOpen(bool on) { if (!IsServer) return; Room(v => { v.open = on; return v; }); Session.Instance.SetOpen(on); }
        [Rpc(SendTo.Server)]
        public void KickRpc(ulong who, RpcParams q = default)
        {
            if (!FromLeader(q, "do that") || who == q.Receive.SenderClientId || who == NetworkManager.ServerClientId || !Find(who, out PlayerRow r) || r.stray) return; Session.Instance.Ban(r.id.ToString()); NetworkManager.DisconnectClient(who, "The lobby leader removed you.");
        }
        [Rpc(SendTo.Server)]
        public void PromoteRpc(ulong who, RpcParams q = default)
        {
            if (!FromLeader(q, "do that") || !Find(who, out PlayerRow r) || r.stray) return; Room(v => { v.leader = who; return v; }); SayRpc(new FixedString128Bytes(r.name + " is now the leader"), (byte)Tone.Good, RpcTarget.ClientsAndHost);
        }
        [Rpc(SendTo.ClientsAndHost)] public void EmoteRpc(FixedString32Bytes what, RpcParams q = default) => Emoted?.Invoke(q.Receive.SenderClientId, what.ToString());
        [Rpc(SendTo.SpecifiedInParams, InvokePermission = RpcInvokePermission.Server)] private void SayRpc(FixedString128Bytes msg, byte tone, RpcParams to = default) => App.Say(msg.ToString(), (Tone)tone);
        /// <summary>Host only: a line of text on everyone's view.</summary>
        public void Announce(string msg, Tone tone) => SayRpc(new FixedString128Bytes(msg), (byte)tone, RpcTarget.ClientsAndHost);

        // ================================================================================================ reports
        /// <summary>Something said into a microphone cannot be unsaid, so three separate reports from half the lobby switch it off at once.</summary>
        [Rpc(SendTo.Server)]
        public void ReportRpc(ulong who, byte reason, RpcParams q = default)
        {
            ulong from = q.Receive.SenderClientId; if (from == who || reason >= Catalog.ReportReasons.Length || !Find(who, out PlayerRow r) || r.stray || !Find(from, out PlayerRow f)) return;
            string key = r.id.ToString(); if (!reports.TryGetValue(key, out HashSet<string> by)) reports[key] = by = new HashSet<string>(); if (!by.Add(f.id.ToString())) return;
            Reports.Record(new ReportRecord { reason = Catalog.ReportReasons[reason], room = info.Value.code.ToString(), place = SceneManager.GetActiveScene().name, from = f.id.ToString(), fromName = f.name.ToString(), target = key, targetName = r.name.ToString(), keptBy = "host" }, false);
            if (reason == 3 && by.Count >= 3 && by.Count * 2 >= rows.Count - 1 && !r.silenced) { Edit(who, x => { x.silenced = true; return x; }); SayRpc(new FixedString128Bytes("Your microphone was switched off after several reports."), (byte)Tone.Bad, RpcTarget.Single(who, RpcTargetUse.Temp)); }
        }

        // ================================================================================================ parties
        [Rpc(SendTo.Server)]
        public void InviteRpc(ulong who, FixedString32Bytes party, RpcParams q = default) { if (Find(q.Receive.SenderClientId, out PlayerRow f) && Find(who, out PlayerRow w) && !w.stray) InvitedRpc(party, f.name, RpcTarget.Single(who, RpcTargetUse.Temp)); }
        [Rpc(SendTo.SpecifiedInParams, InvokePermission = RpcInvokePermission.Server)]
        private void InvitedRpc(FixedString32Bytes party, FixedString64Bytes from, RpcParams to = default)
        {
            Invite = (party.ToString(), from.ToString()); App.Say($"{from} invited you to a party. Open your menu to join.", Tone.Good); Sound.Ui("ui_info"); Changed?.Invoke();
        }
        public void Answer(bool yes) { if (Invite.HasValue && yes) Party.Join(Invite.Value.party, false); Invite = null; Changed?.Invoke(); }
        [Rpc(SendTo.Server)] public void PartyKickRpc(ulong who, FixedString32Bytes party) { if (Find(who, out PlayerRow r) && !r.stray && r.party == party) PartyOutRpc(RpcTarget.Single(who, RpcTargetUse.Temp)); }
        [Rpc(SendTo.SpecifiedInParams, InvokePermission = RpcInvokePermission.Server)] private void PartyOutRpc(RpcParams to = default) { Party.Leave(); App.Say("You were removed from the party.", Tone.Bad); }
        /// <summary>The leader of a party is moving to another lobby: everyone in the party goes too.</summary>
        [Rpc(SendTo.NotMe)]
        public void FollowRpc(FixedString32Bytes party, FixedString32Bytes code) { if (Party.Code.Length > 0 && Party.Code == party.ToString() && !Party.Leading) Party.Follow(code.ToString()); }
        /// <summary>
        /// The whole lobby goes somewhere together: to the Party Room, the Night House, the sandbox, a hunt, or home. It stays the same lobby with the same code and the same people, so nobody is left behind and nobody ends up with strangers.
        /// In a lobby that is open to everybody only its leader decides that. Anybody else there goes on their own.
        /// </summary>
        [Rpc(SendTo.Server)]
        public void TakeRpc(GameMode mode, MapId map, byte level, RpcParams q = default)
        {
            ulong c = q.Receive.SenderClientId; if (destination != null || opening != null || !Find(c, out PlayerRow w) || !Takes(c) || mode > GameMode.NightHouse || level >= Catalog.Difficulty.Length) return;
            if (info.Value.phase is not (Phase.Lobby or Phase.Vote)) { SayRpc(new FixedString128Bytes("Everyone is about to leave already."), (byte)Tone.Bad, RpcTarget.Single(c, RpcTargetUse.Temp)); return; }
            if (Commons.Instance) Commons.Instance.Clear(); strikes.Clear(); Wipe(Catalog.Resting(mode) ? Status.Lobby : Status.Alive);
            RoomInfo to = Planned(info.Value, new HuntPlan { mode = mode, map = map, difficulty = level }); countAt = Time.time; Room(_ => to); string where = mode == GameMode.Expedition ? "the Canopy" : mode == GameMode.PartyRoom ? "the Party Games" : mode == GameMode.NightHouse ? "the Night House" : mode == GameMode.Sandbox ? "the sandbox" : $"{Catalog.Modes[(int)mode].title} in {Catalog.Place(to.map).title}";
            if (rows.Count > 1) Announce($"{w.name} takes everyone to {where}.", Tone.Good); Depart(Catalog.Resting(mode) ? Catalog.HomeScene(mode) : Catalog.Place(to.map).scene);
        }
        /// <summary>Does everybody come along when this player goes somewhere?</summary>
        public bool Takes(ulong client) => !info.Value.open || client == info.Value.leader || client == NetworkManager.ServerClientId;
        /// <summary>Someone here went somewhere else on their own. Everyone they left behind can follow them.</summary>
        [Rpc(SendTo.NotMe)]
        public void HuntRpc(FixedString32Bytes code, GameMode mode, MapId map, FixedString64Bytes who)
        {
            bool sand = mode == GameMode.Sandbox, hall = mode == GameMode.PartyRoom, lair = mode == GameMode.NightHouse; Hunt = (code.ToString(), mode, map, who.ToString(), Time.realtimeSinceStartup + (sand || hall || lair ? 1200 : GatherFor + 8));
            App.Say(hall ? $"{who} went to the Party Games. Follow them at the machine." : sand ? $"{who} went to the sandbox. Follow them at the red button." : $"{who} went to the Night House. Follow them in the Den.", lair ? Tone.Bad : Tone.Good); Changed?.Invoke();
        }
        /// <summary>The last hunt somebody left this lobby for, while it can still be joined before it begins.</summary>
        public (string code, GameMode mode, MapId map, string who, float until)? Hunt { get; private set; }

        // ================================================================================================ match flow, host only
        /// <summary>Back to standing around in the lobby: nobody is ready and nobody has voted.</summary>
        private void Stop() { for (int i = rows.Count - 1; i >= 0; i--) if (rows[i].stray) rows.RemoveAt(i); NetPlayer.DismissAll(); Wipe(Status.Lobby); Room(v => { v.phase = Phase.Lobby; v.count = -1; v.mode = Catalog.Home(v.mode); if (v.Votes) v.map = v.Hall ? MapId.Party : MapId.Night; return v; }); }
        private void Wipe(Status now) { for (int i = 0; i < rows.Count; i++) { PlayerRow r = rows[i]; r.ready = false; r.mapVote = r.levelVote = r.scareVote = 0; r.beast = r.masked = r.chosen = false; r.face = 0; r.status = now; if (!r.Equals(rows[i])) rows[i] = r; } }
        private void Enough()
        {
            if (info.Value.phase != Phase.Lobby) return; int here = 0, ready = 0; for (int i = 0; i < rows.Count; i++) if (Here(rows[i].client)) { here++; if (rows[i].ready) ready++; } if (Ballot.Enough(ready, here)) Poll();
        }
        private void Poll() { Wipe(Status.Lobby); countAt = Time.time; Room(v => { v.phase = Phase.Vote; v.count = Ballot.Seconds; return v; }); }
        /// <summary>Once everyone here has voted there is nothing to wait for, apart from a moment to change your mind.</summary>
        private void AllIn()
        {
            int here = 0, done = 0; for (int i = 0; i < rows.Count; i++) if (Here(rows[i].client)) { here++; if (Decided(rows[i])) done++; }
            if (here > 0 && done == here && info.Value.count > Ballot.Hurry) { countAt = Time.time; Room(v => { v.count = Ballot.Hurry; return v; }); }
        }
        private void Close()
        {
            Tally(); Verdict m = Ballot.Decide(mapVotes, luck), l = Ballot.Decide(levelVotes, luck); if (m.choice < 0 && l.choice < 0) { Stop(); Announce("Nobody voted, so everyone stays here.", Tone.Dim); return; }
            int pick = m.choice < 0 ? luck.Range(Choices) : m.choice; bool hall = info.Value.Hall, lair = info.Value.Lair; GameMode mode = hall ? Catalog.PartyGames[pick] : lair ? Catalog.HuntModes[l.choice < 0 ? luck.Range(Kinds) : l.choice] : info.Value.mode; MapId map = hall ? Catalog.ArenaOf(mode) : lair ? Catalog.Hunts[pick] : Catalog.Trips[pick]; byte level = l.choice < 0 ? info.Value.difficulty : (byte)l.choice;
            if (lair) { int s = Ballot.Decide(scareVotes, luck).choice; level = s < 0 ? (byte)1 : (byte)s; Draw(mode); }
            countAt = Time.time; Room(v => { v.mode = mode; v.map = map; v.difficulty = level; v.phase = Phase.Countdown; v.count = (sbyte)(lair ? DrawFor : 5); return v; }); DecidedRpc(mode, map, level, (byte)m.votes, (byte)m.cast, m.tie);
        }
        [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Server)] private void DecidedRpc(GameMode mode, MapId map, byte level, byte votes, byte cast, bool tie) => App.Title(Catalog.Party(mode) ? Catalog.Modes[(int)mode].title : Catalog.Place(map).title, $"{(Catalog.Hunting(mode) ? Catalog.Modes[(int)mode].title : Catalog.Difficulty[level])}. {Ballot.Why(votes, cast, tie, Catalog.Party(mode) ? "game" : "map")}".Trim(), 2.6f);
        /// <summary>How long it takes to draw the monster, once the vote is over; and how long a hunt waits for everybody to look around before it lets go.</summary>
        public const int DrawFor = 9, HideFor = 6; private readonly HashSet<ulong> last = new HashSet<ulong>();
        /// <summary>Draw who the monster is. Nobody can ask for it, and a device that says it was chosen is not believed: only the host writes this.</summary>
        private void Draw(GameMode mode)
        {
            var here = new List<ulong>(); for (int i = 0; i < rows.Count; i++) if (!rows[i].stray && Here(rows[i].client)) here.Add(rows[i].client); List<ulong> won = Lots.Draw(here, last, Lots.Need(mode, here.Count), luck); for (int i = 0; i < rows.Count; i++) { PlayerRow r = rows[i]; r.chosen = won.Contains(r.client); if (!r.Equals(rows[i])) rows[i] = r; }
        }
        private void Update()
        {
            if (!IsServer || !IsSpawned) return; float t = Time.time;
            if (info.Value.phase == Phase.Gather && arrived.Count == 0) countAt = t; // the clock starts when somebody is there to see it
            if (info.Value.phase is Phase.Vote or Phase.Countdown or Phase.Gather && t - countAt >= 1) { countAt += 1; if (info.Value.count > 1) Room(v => { v.count--; return v; }); else if (info.Value.phase == Phase.Vote) Close(); else if (info.Value.phase == Phase.Gather) Release(); else Launch(); }
            if (info.Value.phase == Phase.Results && t >= homeAt && destination == null) Depart(Home);
            if (destination != null && t >= leaveAt)
            {
                if (tries == 0) { arrived.Clear(); if (Catalog.IsHome(destination)) Stop(); }
                Open(destination);
            }
            if (opening != null && t > openBy) { string to = opening; opening = null; Directly(to, "nothing opened"); }
            if (t > pingAt) { pingAt = t + 3; for (int i = 0; i < rows.Count; i++) { PlayerRow r = rows[i]; if (r.stray) continue; ushort p = r.client == NetworkManager.ServerClientId ? (ushort)0 : (ushort)Mathf.Min(999, NetworkManager.NetworkConfig.NetworkTransport.GetCurrentRtt(r.client)); if (Mathf.Abs(p - r.ping) > 12) { r.ping = p; rows[i] = r; } } }
        }
        /// <summary>Ask Netcode to take everyone to a scene. It can say no, for one while it is still busy with the last one, so ask again rather than leave the troop in the loading room.</summary>
        private void Open(string scene)
        {
            SceneEventProgressStatus s; try { s = NetworkManager.SceneManager.LoadScene(scene, LoadSceneMode.Single); } catch (Exception e) { Debug.LogException(e); s = SceneEventProgressStatus.InternalNetcodeError; }
            if (s == SceneEventProgressStatus.Started) { destination = null; tries = 0; opening = scene; openBy = Time.time + 40; return; }
            if (tries++ == 0) Debug.LogWarning($"Beyond Ape: {scene} did not open ({s}). Trying again."); leaveAt = Time.time + 0.5f; if (tries < 6) return;
            tries = 0; destination = null; Directly(scene, s.ToString());
        }
        /// <summary>Netcode will not open a scene. On your own, Unity can open it instead; with friends here, everyone stays where they are.</summary>
        private void Directly(string scene, string why)
        {
            bool alone = NetworkManager.ConnectedClientsIds.Count <= 1; Debug.LogWarning($"Beyond Ape: Netcode would not open {scene} ({why}). " + (alone ? "Opening it without Netcode." : "Everyone stays here.")); if (!alone) { Stop(); StayRpc(); return; }
            foreach (NetworkObject o in new List<NetworkObject>(NetworkManager.SpawnManager.SpawnedObjectsList)) if (o && !o.transform.parent) { if (o.DestroyWithScene) o.Despawn(); else DontDestroyOnLoad(o.gameObject); }
            SceneManager.LoadScene(scene);
        }
        [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Server)] private void StayRpc() => App.Instance.Stay();
        private void Launch()
        {
            bool party = info.Value.Party, hunt = Catalog.Hunting(info.Value.mode); var drawn = new HashSet<ulong>(); for (int i = 0; i < rows.Count; i++) if (rows[i].chosen) drawn.Add(rows[i].client); strikes.Clear(); if (Commons.Instance) Commons.Instance.Clear(); countAt = Time.time + 1; Room(v => { v.phase = party || hunt ? Phase.Gather : Phase.Game; v.count = party ? (sbyte)PartyFor : hunt ? (sbyte)HideFor : (sbyte)0; return v; }); Wipe(Status.Alive); for (int i = 0; i < rows.Count; i++) if (drawn.Contains(rows[i].client)) { PlayerRow r = rows[i]; r.chosen = true; rows[i] = r; } // a party game begins once everybody has had a look at the place, and with strays in the empty places
            Depart(Catalog.Place(info.Value.map).scene);
        }
        /// <summary>The lobby this troop belongs to: the Canopy, a Party Room when they play party games, or the Night House when they hunt each other.</summary>
        private string Home => Catalog.HomeScene(info.Value.mode);
        private void Depart(string scene) { destination = scene; leaveAt = Time.time + 1.1f; DepartRpc(new FixedString32Bytes(scene)); }
        [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Server)] private void DepartRpc(FixedString32Bytes scene) { if (!Catalog.IsHome(scene.ToString())) Results = null; App.Instance.Depart(scene.ToString()); }
        private void Loaded(Scene s, LoadSceneMode m)
        {
            if (s.name == opening) opening = null; if (!IsServer || info.Value.phase != Phase.Game || s.name != Catalog.Place(info.Value.map).scene) return;
            Direct(null);
        }
        /// <summary>Set the rules going in the map that is open now.</summary>
        private void Direct(List<int> beasts)
        {
            Scene s = SceneManager.GetActiveScene(); GameDirector g = null; try { NetworkObject d = Instantiate(directorPrefab); g = d.GetComponent<GameDirector>(); g.Prepare(info.Value.map, info.Value.difficulty, info.Value.mode, beasts); d.Spawn(true); } catch (Exception e) { Debug.LogException(e); }
            if (g && g.Running) return; Debug.LogError($"Beyond Ape: the round in {s.name} could not start, so everyone goes back to the lobby."); SayRpc(new FixedString128Bytes("That couldn't start. Going back."), (byte)Tone.Bad, RpcTarget.ClientsAndHost); Depart(Home); leaveAt = Time.time + 3;
        }

        /// <summary>The waiting is over: decide who hunts, fill the empty places with strays, and begin.</summary>
        private void Release()
        {
            RoomInfo q = info.Value; ModeInfo m = Catalog.Modes[(int)q.mode]; if (SceneManager.GetActiveScene().name != Catalog.Place(q.map).scene) { countAt = Time.time; return; }
            int people = 0; for (int i = 0; i < rows.Count; i++) if (!rows[i].stray) people++; int need = Lots.Need(q.mode, people); var beasts = new List<int>(); var others = new List<int>();
            for (int i = 0; i < rows.Count; i++) { if (rows[i].stray) continue; if (rows[i].chosen && beasts.Count < need) beasts.Add(rows[i].seat); else others.Add(rows[i].seat); } // whoever was drawn in the Night House, and somebody else when they have left since
            while (beasts.Count < need && others.Count > 1) { int k = luck.Range(others.Count); beasts.Add(others[k]); others.RemoveAt(k); }
            var spare = new List<string>(Stray.Names); luck.Shuffle(spare); int seat = 1; while (rows.Count < Catalog.MaxPlayers && (beasts.Count < need || others.Count < m.crowd))
            {
                while (Seat(seat, out _)) seat++; string name = spare[rows.Count % spare.Count]; var look = new FixedString128Bytes(Look.Random(luck).Pack());
                int level = 1 + luck.Range(12); rows.Add(new PlayerRow { client = StrayId(seat), seat = (byte)seat, id = new FixedString64Bytes("stray" + seat), name = new FixedString64Bytes(name), look = look, level = (ushort)level, status = Status.Alive, stray = true, kind = Catalog.Allowed((BeastKind)luck.Range(Catalog.Beasts.Length), level) }); if (beasts.Count < need) beasts.Add(seat); else others.Add(seat); NetPlayer.Summon(NetworkManager, seat);
            }
            Room(v => { v.phase = Phase.Game; v.count = 0; return v; }); last.Clear(); for (int i = 0; i < rows.Count; i++) { PlayerRow w = rows[i]; if (!w.stray && beasts.Contains(w.seat)) last.Add(w.client); w.ready = w.chosen = false; w.status = Status.Alive; if (!w.Equals(rows[i])) rows[i] = w; } Direct(beasts);
        }
        /// <summary>Host only: somebody nobody is playing takes a seat in the middle of a round. Returns the seat, or 0 when there is none.</summary>
        public int Newcomer(BeastKind? kind)
        {
            if (rows.Count >= Catalog.MaxPlayers) return 0; int seat = 1; while (Seat(seat, out _)) seat++; var names = new List<string>(Stray.Names); for (int i = 0; i < rows.Count; i++) names.Remove(rows[i].name.ToString()); string name = names.Count > 0 ? names[luck.Range(names.Count)] : "Stray";
            rows.Add(new PlayerRow { client = StrayId(seat), seat = (byte)seat, id = new FixedString64Bytes("stray" + seat), name = new FixedString64Bytes(name), look = new FixedString128Bytes(Look.Random(luck).Pack()), level = (ushort)(1 + luck.Range(12)), status = Status.Alive, stray = true, kind = kind ?? BeastKind.Howler, beast = kind.HasValue }); NetPlayer.Summon(NetworkManager, seat); return seat;
        }
        /// <summary>Host only: and leaves again.</summary>
        public void Send(int seat) { for (int i = 0; i < rows.Count; i++) if (rows[i].seat == seat && rows[i].stray) { rows.RemoveAt(i); break; } NetPlayer.Dismiss(seat); }
        /// <summary>Strays have a line on the board but no device, so they get numbers no real connection has.</summary>
        public static ulong StrayId(int seat) => ulong.MaxValue - (ulong)seat;

        /// <summary>Host only: the round is over.</summary>
        public void Finish(bool win, List<ResultRow> list, Dictionary<int, List<string>> tapes, float seconds)
        {
            var o = new ResultNet[list.Count]; for (int i = 0; i < o.Length; i++) o[i] = new ResultNet(list[i]); homeAt = Time.time + 14; Room(v => { v.phase = Phase.Results; return v; }); ResultsRpc(o, win, seconds);
            foreach (KeyValuePair<int, List<string>> t in tapes) if (t.Value.Count > 0 && Seat(t.Key, out PlayerRow r) && !r.stray) TapesRpc(new FixedString512Bytes(string.Join(",", t.Value)), RpcTarget.Single(r.client, RpcTargetUse.Temp));
        }
        [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Server)]
        private void ResultsRpc(ResultNet[] list, bool win, float seconds)
        {
            Results = list; Won = win; ResultsUntil = Time.time + 14; ExpeditionTime = seconds; int me = MySeat;
            foreach (ResultNet r in list) if (r.seat == me && Profile.Reward(r.coins, r.xp, Info.Party ? 0 : r.rescues, r.escaped && !Info.Party, seconds)) { App.Say($"Level {Profile.Level}!", Tone.Good, "level"); for (int i = 1; i < Catalog.Beasts.Length; i++) if (Profile.News(i)) App.Say($"New monster unlocked: {Catalog.Beasts[i].The}", Tone.Good, "unlock"); }
            ResultsIn?.Invoke(); Changed?.Invoke();
        }
        [Rpc(SendTo.SpecifiedInParams, InvokePermission = RpcInvokePermission.Server)] private void TapesRpc(FixedString512Bytes ids, RpcParams to = default) { foreach (string id in ids.ToString().Split(',')) Profile.Tape(id); }
        /// <summary>Host only: end the expedition early and take everybody home.</summary>
        [Rpc(SendTo.Server)] public void AbandonRpc(RpcParams q = default) { if (info.Value.phase == Phase.Game && FromLeader(q, "end this early") && GameDirector.Instance) { if (info.Value.mode != GameMode.Sandbox) GameDirector.Instance.Abandon(); else if (destination == null) Depart(Home); } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Clear() { Instance = null; Changed = null; }
    }

    /// <summary>
    /// A party sticks together: when its leader goes to another lobby, everyone in it follows. It lives on each member's own device,
    /// so it survives changing lobbies.
    /// </summary>
    public static class Party
    {
        public static string Code { get; private set; } = "";
        public static bool Leading { get; private set; }
        public static bool In => Code.Length > 0;
        public static event Action Changed;
        private static float followAt;

        public static void Create() { if (In) return; Code = Words.NewCode(new Rng(Environment.TickCount), 5); Leading = true; Tell(); }
        public static void Join(string code, bool leading) { Code = code; Leading = leading; Tell(); Sound.Ui("ui_good"); }
        public static void Leave() { if (!In) return; Code = ""; Leading = false; Tell(); }
        private static void Tell() { Changed?.Invoke(); Profile.Tell(); }
        public static void Invite(PlayerRow who) { Create(); RoomState.Instance.InviteRpc(who.client, new FixedString32Bytes(Code)); App.Say($"Invited {who.name}", Tone.Good); }
        /// <summary>Tell the party where its leader is going, just before leaving.</summary>
        public static void Lead(string code) { if (In && Leading && RoomState.Instance && RoomState.Instance.IsSpawned) RoomState.Instance.FollowRpc(new FixedString32Bytes(Code), new FixedString32Bytes(code)); }
        /// <summary>On the way to wherever the leader said.</summary>
        public static bool Following => Time.realtimeSinceStartup < followAt;
        /// <summary>Give the leader a moment to open the new lobby, then join it.</summary>
        public static async void Follow(string code)
        {
            if (Time.realtimeSinceStartup < followAt) return; followAt = Time.realtimeSinceStartup + 6; App.Say("Following your party", Tone.Dim); await System.Threading.Tasks.Task.Delay(4500); if (Session.Instance && Session.Instance.Code != code) Session.Instance.Join(code, true);
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Clear() { Code = ""; Leading = false; Changed = null; followAt = 0; }
    }
}
