using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using BeyondApe.Core;
using Unity.Collections;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Multiplayer;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>A public lobby somebody could join.</summary>
    public struct OpenLobby { public string code; public int count; public bool busy; public GameMode mode; public MapId map; }

    /// <summary>
    /// Getting into a lobby together. Every player is always in one: alone in their own private lobby until somebody types the same code.
    /// With the project linked to Unity Cloud, lobbies work over the internet through Unity's Lobby and Relay services.
    /// Without it, the same codes work between devices on one Wi-Fi network.
    /// </summary>
    [RequireComponent(typeof(NetworkManager), typeof(UnityTransport))]
    public sealed class Session : MonoBehaviour
    {
        public static Session Instance { get; private set; }

        [Tooltip("Spawned by the host: the player list, leader controls and match flow.")] public NetworkObject roomPrefab;
        public const string Version = "7";
        /// <summary>This player would like to be the monster in the hunt they are going to.</summary>
        public static bool WantsBeast { get; set; }

        /// <summary>Reaches the internet, not just this Wi-Fi.</summary>
        public bool Online { get; private set; }
        /// <summary>This lobby can be joined from anywhere, not only from this Wi-Fi.</summary>
        public bool Everywhere => session != null;
        /// <summary>Why there is no internet play, in words a player can use.</summary>
        public string OfflineReason { get; private set; } = "";
        public string Code { get; private set; } = "";
        public bool Busy { get; private set; }
        public bool InRoom => net && net.IsListening && (net.IsServer || net.IsConnectedClient);
        /// <summary>Going somewhere else: fade out now.</summary>
        public event Action Leaving;
        /// <summary>A code or a public lobby could not be joined, and why.</summary>
        public event Action<string> Refused;
        public event Action Changed;

        private NetworkManager net; private UnityTransport wire; private ISession session; private readonly Lan lan = new Lan(); private readonly Rng rng = new Rng(Environment.TickCount); private ushort port = 7777; private bool open, quitting; private string denied, arrived; private int place; private float backAt = -99; private Task last = Task.CompletedTask;
        private readonly HashSet<string> banned = new HashSet<string>();

        private void Awake()
        {
            if (Instance && Instance != this) { Destroy(gameObject); return; }
            Instance = this; net = GetComponent<NetworkManager>(); wire = GetComponent<UnityTransport>(); lan.Describe = Describe;
        }
        private void OnEnable() => RoomState.Changed += Count;
        private void OnDisable() => RoomState.Changed -= Count;
        private void OnDestroy() { if (Instance != this) return; Instance = null; lan.Dispose(); }
        private void OnApplicationQuit() { quitting = true; if (session != null) _ = session.LeaveAsync(); }
        private void Update()
        {
            lan.Poll(); if (wanted == null || Busy || !App.Instance || !App.Instance.There) return; string code = wanted; wanted = null; if (code != Code) Join(code);
        }
        private string wanted;

        // ================================================================================================ signing in
        /// <summary>Sign in to Unity's services if this project has them, then open a private lobby.</summary>
        public async Task Begin()
        {
            net.ConnectionApprovalCallback = Approve; net.OnClientDisconnectCallback += Gone; net.OnTransportFailure += Broken;
            if (string.IsNullOrEmpty(Application.cloudProjectId)) OfflineReason = "Internet play is off. Codes only work on this Wi-Fi.";
            else
            {
                try
                {
                    var o = new InitializationOptions(); o.SetProfile("ape" + ((uint)Application.dataPath.GetHashCode()).ToString("x8")); Task t = SignIn(o); if (await Task.WhenAny(t, Task.Delay(9000)) != t) throw new TimeoutException("Signing in took too long.");
                    await t; Online = true; await Task.WhenAny(Bank.SignedIn(), Task.Delay(4000));
                }
                catch (Exception e) when (e is ServicesInitializationException || e is RequestFailedException || e is TimeoutException) { Debug.LogWarning("Playing on the local network only: " + e.Message); OfflineReason = "Can't reach the internet. Codes only work on this Wi-Fi."; }
            }
            lan.Listen(); await Go(Words.NewCode(rng), false, false);
        }
        private static async Task SignIn(InitializationOptions o) { await UnityServices.InitializeAsync(o); if (!AuthenticationService.Instance.IsSignedIn) await AuthenticationService.Instance.SignInAnonymouslyAsync(); }

        // ================================================================================================ going places
        /// <summary>Join the lobby with this code, or open it if nobody has.</summary>
        public void Join(string code) { code = Words.Code(code); if (!Words.CodeAllowed(code)) { Refused?.Invoke("That code can't be used. Try another."); return; } if (InRoom && code == Code) { Refused?.Invoke("You're already in that lobby."); return; } if (Busy) { wanted = code; return; } /* on the way somewhere: there first, then here */ Queue(async () => { await Go(code, false, true); if (Code == code && net.IsServer) Empty(code); }); }
        /// <summary>Somebody asked for this lobby and is the first one in it. They have to know that, and who can come: a friend who is alone in a lobby of the same name sees the same code.</summary>
        private async void Empty(string code)
        {
            await Wait(() => !this || App.Instance && App.Instance.There, 30); if (!this || quitting || Code != code || net.ConnectedClientsIds.Count > 1) return; App.Say(Words.Nobody(code, Everywhere ? null : OfflineReason), Everywhere ? Tone.Dim : Tone.Bad);
        }
        /// <summary>
        /// Two friends on one Wi-Fi who type the same code at the same moment each find nobody and each open it. Whoever is alone in a plain lobby keeps looking for the other one for a while.
        /// The fuller lobby stays. Of two empty ones the lower number stays, so that they never swap places.
        /// </summary>
        private async void Meet(string code)
        {
            bool Alone() => this && !quitting && !Busy && Code == code && session == null && net.IsServer && net.ConnectedClientsIds.Count == 1 && RoomState.Instance && RoomState.Instance.Info.phase == Phase.Lobby && RoomState.Instance.Info.mode == GameMode.Expedition;
            for (int i = 0; i < 40; i++)
            {
                await Wait(() => !this || Code != code, i < 4 ? 0.6f : 4); if (!this || quitting || Code != code || !net.IsServer || net.ConnectedClientsIds.Count > 1) return; if (!Alone()) continue;
                List<Lan.Found> l = await lan.Seek(code); if (l.Count == 0 || !Alone()) continue; Lan.Found f = l[0]; if (f.mode != GameMode.Expedition || f.count > 1 || f.token < lan.token) { Queue(() => Go(code, false, true, null, f)); return; }
            }
        }
        /// <summary>Join the busiest public lobby with room, or open one.</summary>
        public void Quick() => Queue(QuickNow);
        /// <summary>Back to a private lobby of your own.</summary>
        public void Alone(string why = null) { if (why != null) App.Say(why, Tone.Bad); Queue(() => Go(Words.NewCode(rng), false, true)); }
        /// <summary>
        /// The connection is gone, and nobody asked for that. Back to the same lobby if it is still there. If the host is what went missing, whoever is next in line opens it again and the others meet there.
        /// A connection that breaks again right after coming back is not getting better: then to a lobby of your own.
        /// </summary>
        private void Again(string why)
        {
            if (Party.Following || net.IsServer || Code.Length == 0 || Time.realtimeSinceStartup < backAt + 15) { Alone(why); return; }
            string old = Code; bool was = open; int wait = Mathf.Min(place, 5); WantsBeast = false; App.Say(why + " Getting everyone back together.", Tone.Bad);
            Queue(async () =>
            {
                Busy = true; Changed?.Invoke(); Leaving?.Invoke(); await Stop();
                if (Online) await Go(Words.After(old), was, true, Id(old)); else { await Task.Delay(400 + wait * 2500); await Go(old, was, true); }
                backAt = Time.realtimeSinceStartup;
            });
        }
        /// <summary>How many others would open the lobby again before this player does.</summary>
        private void Count() { RoomState r = RoomState.Instance; if (!r || !r.IsSpawned || !net || net.ShutdownInProgress) return; int n = 0; for (int i = 0; i < r.Count; i++) { PlayerRow p = r.Row(i); if (p.client == net.LocalClientId) { place = n; return; } if (p.client != NetworkManager.ServerClientId) n++; } }
        private static string Id(string code) => "beyond-ape-" + Version + "-" + code;

        /// <summary>Open a new lobby and go there.</summary>
        public void Fresh(bool open) => Queue(() => Go(Words.NewCode(rng), open, true));

        /// <summary>
        /// Leave for a hunt in a lobby of its own: one that is waiting for players if there is one, or a new one.
        /// A monster always opens a new lobby, because a hunt that is waiting already has its monster.
        /// </summary>
        public void Hunt(HuntPlan plan, bool beast)
        {
            WantsBeast = beast; Queue(async () =>
            {
                Busy = true; Changed?.Invoke(); string code = null, id = null; Lan.Found? near = null;
                if (!beast) try
                {
                    if (Online) { foreach (ISessionInfo s in await Listing(plan.mode)) if (Mode(s) == plan.mode && s.Properties["code"].Value != Code) { id = s.Id; code = s.Properties["code"].Value; break; } }
                    else foreach (Lan.Found f in await lan.Seek("*")) if (f.mode == plan.mode && f.code != Code) { near = f; code = f.code; break; }
                }
                catch (Exception e) when (e is SessionException || e is RequestFailedException) { Debug.LogWarning("Hunts could not be listed: " + e.Message); }
                if (code != null) { await Go(code, true, true, id, near); return; }
                code = Words.NewCode(rng); RoomState r = RoomState.Instance; bool along = net.IsServer && net.ConnectedClientsIds.Count > 1, friends = along && !open; if (r && r.IsSpawned) r.HuntRpc(new FixedString32Bytes(code), plan.mode, plan.map, new FixedString64Bytes(Profile.Data.name), along); going = plan; bool show = plan.mode == GameMode.Sandbox ? open : !friends; try { await Go(code, show, true); /* a private lobby that moves together stays private, and so does a sandbox */ } finally { going = null; }
            });
        }
        /// <summary>Join a hunt somebody from this lobby just left for.</summary>
        public void Hunt(string code, bool beast) { WantsBeast = beast; Queue(() => Go(code, false, true)); }
        private HuntPlan? going;
        /// <summary>The hunt this player is on the way to open.</summary>
        public HuntPlan? Going => going;
        private static GameMode Mode(ISessionInfo s) => s.Properties.TryGetValue("mode", out SessionProperty p) && Enum.TryParse(p.Value, out GameMode m) ? m : GameMode.Expedition;
        private static MapId MapOf(ISessionInfo s) => s.Properties.TryGetValue("map", out SessionProperty p) && Enum.TryParse(p.Value, out MapId m) ? m : MapId.Yellow;

        private readonly List<OpenLobby> found = new List<OpenLobby>(); private bool looking;
        /// <summary>Public lobbies as of the last look, fullest first.</summary>
        public IReadOnlyList<OpenLobby> Lobbies => found;
        /// <summary>Look for public lobbies. The answer arrives through Changed.</summary>
        public async void Look()
        {
            if (looking || Busy) return; looking = true; var l = new List<OpenLobby>();
            try { if (Online) { foreach (ISessionInfo i in await Listing()) l.Add(new OpenLobby { code = i.Properties["code"].Value, count = i.MaxPlayers - i.AvailableSlots, mode = Mode(i), map = MapOf(i) }); } else foreach (Lan.Found f in await lan.Seek("*")) l.Add(new OpenLobby { code = f.code, count = f.count, busy = f.busy, mode = f.mode, map = f.map }); }
            catch (Exception e) when (e is SessionException || e is RequestFailedException) { Debug.LogWarning("Public lobbies could not be listed: " + e.Message); }
            finally { looking = false; }
            l.RemoveAll(x => x.code == Code); l.Sort((a, b) => b.count - a.count); found.Clear(); found.AddRange(l); Changed?.Invoke();
        }
        /// <summary>Public lobbies of this version with room in them, from Unity's service.</summary>
        private static async Task<List<ISessionInfo>> Listing(GameMode? only = null)
        {
            var q = new QuerySessionsOptions { Count = 20 }; q.FilterOptions.Add(new FilterOption(FilterField.StringIndex1, "yes", FilterOperation.Equal)); if (only.HasValue) q.FilterOptions.Add(new FilterOption(FilterField.StringIndex2, only.Value.ToString(), FilterOperation.Equal)); q.FilterOptions.Add(new FilterOption(FilterField.AvailableSlots, "0", FilterOperation.Greater)); q.SortOptions.Add(new SortOption(SortOrder.Ascending, SortField.AvailableSlots));
            var l = new List<ISessionInfo>(); foreach (ISessionInfo s in (await MultiplayerService.Instance.QuerySessionsAsync(q)).Sessions) if (s.Properties != null && s.Properties.TryGetValue("version", out SessionProperty v) && v.Value == Version && s.Properties.ContainsKey("code")) l.Add(s); return l;
        }
        /// <summary>Move everyone's shared code to a public listing, or take it off.</summary>
        public void SetOpen(bool on)
        {
            open = on; Changed?.Invoke(); if (session is { IsHost: true }) _ = Publish();
        }
        private async Task Publish()
        {
            try { IHostSession h = session.AsHost(); h.IsPrivate = !open; h.SetProperty("open", new SessionProperty(Listed ? "yes" : "no", VisibilityPropertyOptions.Public, PropertyIndex.String1)); h.SetProperty("mode", new SessionProperty((RoomState.Instance ? RoomState.Instance.Info.mode : GameMode.Expedition).ToString(), VisibilityPropertyOptions.Public, PropertyIndex.String2)); await h.SavePropertiesAsync(); }
            catch (SessionException e) { Debug.LogWarning("The public listing could not be updated: " + e.Message); }
        }
        private bool Listed => open && RoomState.Instance && (RoomState.Instance.Info.phase is Phase.Lobby or Phase.Vote or Phase.Gather || RoomState.Instance.Info.mode == GameMode.Sandbox);
        /// <summary>The match started or ended, so the public listing should stop or start showing this lobby.</summary>
        public void PhaseChanged() { if (open && session is { IsHost: true }) _ = Publish(); }
        public void Ban(string id) => banned.Add(id);

        private void Queue(Func<Task> what)
        {
            if (Busy || quitting) return; last = Run(what);
        }
        private async Task Run(Func<Task> what)
        {
            try { await what(); }
            catch (Exception e) { Debug.LogException(e); Busy = false; if (!quitting && !InRoom) { try { await Host(Words.NewCode(rng), false, false); } catch (Exception x) { Debug.LogException(x); } } }
        }

        private async Task QuickNow()
        {
            Busy = true; Changed?.Invoke(); string code = null, id = null; Lan.Found near = default; bool local = false;
            if (Online)
            {
                try
                {
                    foreach (ISessionInfo s in await Listing(GameMode.Expedition)) if (s.Properties["code"].Value != Code) { id = s.Id; code = s.Properties["code"].Value; break; }
                }
                catch (SessionException e) { Debug.LogWarning("Public lobbies could not be listed: " + e.Message); }
            }
            else { List<Lan.Found> l = await lan.Seek("*"); l.RemoveAll(f => f.code == Code || f.mode != GameMode.Expedition); l.Sort((a, b) => b.count - a.count); if (l.Count > 0) { near = l[0]; code = near.code; local = true; } }
            if (code == null && InRoom && net.IsServer) { Busy = false; if (open) Refused?.Invoke("No other public lobby yet. Yours is open to everyone."); else { SetOpen(true); if (RoomState.Instance) RoomState.Instance.ShowOpen(true); } Changed?.Invoke(); return; } // nobody else is waiting: be the one they find
            await Go(code ?? Words.NewCode(rng), true, true, id, local ? near : (Lan.Found?)null);
        }

        private async Task Go(string code, bool openNew, bool announce, string id = null, Lan.Found? known = null)
        {
            Busy = true; Changed?.Invoke(); denied = arrived = null; if (announce) { Party.Lead(code); Leaving?.Invoke(); await Task.Delay(650); }
            await Stop(); bool ok = false;
            if (Online) ok = await GoOnline(code, openNew, id); bool sought = false;
            if (!ok)
            {
                if (denied != null) { denied = null; code = Words.NewCode(rng); known = null; }
                Lan.Found? f = known; if (f == null && announce) { List<Lan.Found> l = await lan.Seek(code); if (l.Count > 0) f = l[0]; else sought = true; }
                if (f != null) { ok = await Connect(f.Value); if (!ok) { Refused?.Invoke(denied ?? "That lobby didn't answer."); code = Words.NewCode(rng); } }
            }
            if (!ok) { await Host(code, openNew, false); if (sought) Meet(code); return; } Code = arrived ?? code; Busy = false; Changed?.Invoke(); if (!net.IsServer) App.Instance.Joined();
        }

        private async Task<bool> GoOnline(string code, bool openNew, string id)
        {
            string why = null; for (int attempt = 0; attempt < 2; attempt++)
            {
                if (attempt > 0) await Task.Delay(1500);
                try
                {
                    open = openNew; net.NetworkConfig.ConnectionData = Payload(); var o = new SessionOptions { Name = "Beyond Ape " + code, MaxPlayers = Catalog.MaxPlayers, IsPrivate = !openNew }.WithRelayNetwork();
                    o.SessionProperties["code"] = new SessionProperty(code); o.SessionProperties["version"] = new SessionProperty(Version); o.SessionProperties["mode"] = new SessionProperty((going?.mode ?? GameMode.Expedition).ToString(), VisibilityPropertyOptions.Public, PropertyIndex.String2); o.SessionProperties["map"] = new SessionProperty((going?.map ?? MapId.Yellow).ToString());
                    o.SessionProperties["open"] = new SessionProperty(openNew ? "yes" : "no", VisibilityPropertyOptions.Public, PropertyIndex.String1);
                    session = id != null && attempt == 0 ? await MultiplayerService.Instance.JoinSessionByIdAsync(id) : await MultiplayerService.Instance.CreateOrJoinSessionAsync(Id(code), o);
                    session.RemovedFromSession += Dropped; session.Deleted += Dropped;
                    string there = session.Properties != null && session.Properties.TryGetValue("code", out SessionProperty at) ? at.Value : code;
                    if (!net.IsListening) await Wait(() => net.IsListening, 15); /* whoever opened it a moment ago is still setting up the connection, and it starts by itself */ if (net.IsServer) Ready(there); else if (!await Admitted()) throw new TimeoutException(denied ?? "That lobby didn't answer."); arrived = there;
                    return true;
                }
                catch (Exception e) when (e is SessionException || e is RequestFailedException || e is TimeoutException || e is InvalidOperationException)
                {
                    Debug.LogWarning("Could not join " + code + ": " + e.Message); if (e is SessionException { Error: SessionError.Forbidden } || e.Message.IndexOf("forbidden", StringComparison.OrdinalIgnoreCase) >= 0) why = "Lobby and Relay are still off in the Unity dashboard."; await Stop(); bool full = e is SessionException { Error: SessionError.SessionNotFound } == false && e.Message.IndexOf("full", StringComparison.OrdinalIgnoreCase) >= 0;
                    if (denied != null || full) { Refused?.Invoke(denied ?? "That lobby is full."); code = Words.NewCode(rng); id = null; }
                }
            }
            OfflineReason = (why ?? "The online service didn't answer.") + " Codes only work on this Wi-Fi."; Refused?.Invoke(OfflineReason); return false;
        }

        /// <summary>Open a lobby that others on this Wi-Fi can find.</summary>
        private async Task Host(string code, bool openNew, bool _)
        {
            open = openNew; net.NetworkConfig.ConnectionData = Payload(); bool up = false;
            for (int i = 0; i < 12 && !up; i++) { port = (ushort)(7777 + i); wire.SetConnectionData("127.0.0.1", port, "0.0.0.0"); up = net.StartHost(); if (!up) { net.Shutdown(true); await Wait(() => !net.ShutdownInProgress && !net.IsListening, 2); } }
            if (!up) { Busy = false; App.Say("No network port was free. Restart the game.", Tone.Bad); return; }
            Ready(code);
        }
        private void Ready(string code)
        {
            Code = code; banned.Clear(); NetworkObject r = Instantiate(roomPrefab); r.Spawn(false); r.GetComponent<RoomState>().Open(code, open, going); Busy = false; Changed?.Invoke();
            net.SceneManager.LoadScene(going.HasValue ? Catalog.Place(going.Value.map).scene : Catalog.LobbyScene, UnityEngine.SceneManagement.LoadSceneMode.Single);
        }

        private async Task<bool> Connect(Lan.Found f)
        {
            open = f.open; net.NetworkConfig.ConnectionData = Payload(); wire.SetConnectionData(f.address, f.port); if (!net.StartClient()) return false;
            if (await Admitted()) return true; await Stop(); return false;
        }

        /// <summary>
        /// Let in, and standing in the same scene as everybody else. The host answers within seconds, but it can be a whole map that has to be read from disk before Netcode calls this device connected.
        /// </summary>
        private async Task<bool> Admitted()
        {
            if (!await Wait(() => net.LocalClientId != 0 || net.IsConnectedClient || !net.IsListening, 9)) return false; await Wait(() => net.IsConnectedClient || !net.IsListening, 75); return net.IsConnectedClient;
        }

        private async Task Stop()
        {
            if (session != null) { ISession s = session; session = null; s.RemovedFromSession -= Dropped; s.Deleted -= Dropped; try { Task t = s.LeaveAsync(); await Task.WhenAny(t, Task.Delay(4000)); } catch (SessionException e) { Debug.LogWarning("Leaving the online lobby: " + e.Message); } }
            if (net.IsListening && !net.ShutdownInProgress) net.Shutdown(); await Wait(() => !net.ShutdownInProgress && !net.IsListening, 4);
        }
        private static async Task<bool> Wait(Func<bool> until, float seconds) { float end = Time.realtimeSinceStartup + seconds; while (!until()) { if (Time.realtimeSinceStartup > end) return false; await Task.Yield(); } return true; }

        // ================================================================================================ the door
        private static byte[] Payload() => Encoding.UTF8.GetBytes(Version + "\n" + Profile.Data.id);
        private void Approve(NetworkManager.ConnectionApprovalRequest q, NetworkManager.ConnectionApprovalResponse r)
        {
            string[] p = q.Payload != null && q.Payload.Length < 200 ? Encoding.UTF8.GetString(q.Payload).Split('\n') : new string[0]; string why = null;
            if (q.ClientNetworkId != NetworkManager.ServerClientId)
                why = p.Length < 2 || p[0] != Version ? "That lobby runs a different version of the game." : banned.Contains(p[1]) ? "You were removed from that lobby." : net.ConnectedClientsIds.Count >= Catalog.MaxPlayers ? "That lobby is full." : null;
            r.Approved = why == null; r.Reason = why; r.CreatePlayerObject = r.Approved; r.Pending = false;
        }
        private void Gone(ulong client)
        {
            if (net.IsServer || client != net.LocalClientId && net.IsConnectedClient) return; string why = net.DisconnectReason;
            if (string.IsNullOrEmpty(why) || why[0] == '[') why = null; // Netcode's own notes start with a bracket and are not meant for players
            if (Busy) { denied = why; return; } if (quitting) return; if (why != null) Alone(why); else Again("The connection to that lobby was lost.");
        }
        private void Dropped() { if (!Busy && !quitting && session != null && !net.IsServer) Again("That lobby closed."); }
        private void Broken() { if (!Busy && !quitting) Again("The connection broke."); }
        private Lan.Found? Describe()
        {
            if (!net || !net.IsServer || !net.IsListening || Online && session != null || !RoomState.Instance) return null;
            return new Lan.Found { code = Code, port = port, count = net.ConnectedClientsIds.Count, open = open, busy = !(RoomState.Instance.Info.phase is Phase.Lobby or Phase.Vote or Phase.Gather) && RoomState.Instance.Info.mode != GameMode.Sandbox, mode = RoomState.Instance.Info.mode, map = RoomState.Instance.Info.map };
        }
    }
}
