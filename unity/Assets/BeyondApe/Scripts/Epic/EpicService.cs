using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using BeyondApe.Core;
using global::Epic.OnlineServices;
using global::Epic.OnlineServices.Connect;
using global::Epic.OnlineServices.Lobby;
using global::Epic.OnlineServices.P2P;
using global::Epic.OnlineServices.Platform;
using UnityEngine;
using UnityEngine.Scripting;

[assembly: AlwaysLinkAssembly]

namespace BeyondApe.Epic
{
    /// <summary>
    /// Lobbies and connections through Epic Online Services. Players don't need an Epic account: the device signs itself in.
    /// The host puts its lobby on Epic's list, others look it up by its code or among the public ones, and Epic finds a way between the two.
    /// </summary>
    [Preserve]
    public sealed class EpicService : OnlineService
    {
        private const string Key = "KEY", Code = "CODE", Shown = "SHOWN", Open = "OPEN", Mode = "MODE", Map = "MAP", Count = "COUNT", Door = "DOOR";
        private const string Bucket = "beyondape:" + Session.Version;

        [Preserve, RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register() { Offer(); OnlineKeys k = OnlineKeys.Load(); Available = k != null ? new EpicService(k) : null; }
#if UNITY_EDITOR
        [UnityEditor.InitializeOnLoadMethod]
#endif
        private static void Offer() => Maker = k => new EpicService(k);

        private readonly OnlineKeys keys; private PlatformInterface platform; private ConnectInterface connect; private LobbyInterface lobbies; private P2PInterface wire; private ProductUserId me; private string myName = "Ape", signedAs;
        private ulong expires, status, knocks, closes; private bool closed, relayed, relaySet; private Task<string> signing;
        private readonly Dictionary<IntPtr, string> names = new Dictionary<IntPtr, string>(); private readonly Dictionary<string, ProductUserId> ids = new Dictionary<string, ProductUserId>();
        private EpicService(OnlineKeys k) { keys = k; }

        public override bool SignedIn => me != null && !closed;
        public override string Me => signedAs;

        // ================================================================================================ starting and signing in
        private string Start()
        {
            try { return StartUp(); }
            catch (Exception e) when (e is AndroidJavaException || e is DllNotFoundException || e is EntryPointNotFoundException || e is BadImageFormatException || e is TypeInitializationException) { Debug.LogWarning("Epic's library could not be used: " + e); return "Epic\u2019s files are missing or don\u2019t fit this device."; }
        }
        private string StartUp()
        {
            if (platform != null) return null; if (closed) return "The game is closing.";
            string no = EpicLibrary.Load(); if (no != null) return no;
#if UNITY_ANDROID && !UNITY_EDITOR
            var o = new AndroidInitializeOptions { ProductName = "Beyond Ape", ProductVersion = Application.version, SystemInitializeOptions = new AndroidInitializeOptionsSystemInitializeOptions() };
#else
            var o = new InitializeOptions { ProductName = "Beyond Ape", ProductVersion = Application.version };
#endif
            Result r = PlatformInterface.Initialize(ref o); if (r != Result.Success && r != Result.AlreadyConfigured) return Why(r, "start"); // in the Editor it is still running from the last time somebody pressed Play
            var p = new Options { ProductId = keys.product.Trim(), SandboxId = keys.sandbox.Trim(), DeploymentId = keys.deployment.Trim(), ClientCredentials = new ClientCredentials { ClientId = keys.client.Trim(), ClientSecret = keys.secret.Trim() }, IsServer = false, CacheDirectory = Application.temporaryCachePath, TickBudgetInMilliseconds = 0,
                Flags = PlatformFlags.DisableOverlay | PlatformFlags.DisableSocialOverlay | (Application.isEditor ? PlatformFlags.LoadingInEditor : PlatformFlags.None) };
            platform = PlatformInterface.Create(ref p); if (platform == null) return "Epic doesn\u2019t accept the online keys.";
            platform.SetApplicationStatus(ApplicationStatus.Foreground); platform.SetNetworkStatus(NetworkStatus.Online); connect = platform.GetConnectInterface(); lobbies = platform.GetLobbyInterface(); wire = platform.GetP2PInterface();
            var room = new SetPacketQueueSizeOptions { IncomingPacketQueueMaxSizeBytes = 8 << 20, OutgoingPacketQueueMaxSizeBytes = 8 << 20 }; wire.SetPacketQueueSize(ref room);
            var a = new AddNotifyAuthExpirationOptions(); expires = connect.AddNotifyAuthExpiration(ref a, null, (ref AuthExpirationCallbackInfo i) => _ = Login()); // a sign-in lasts about an hour. Epic says so in time to do it again
            var s = new AddNotifyLoginStatusChangedOptions(); status = connect.AddNotifyLoginStatusChanged(ref s, null, (ref LoginStatusChangedCallbackInfo i) => { if (i.CurrentStatus == LoginStatus.NotLoggedIn) { me = null; mine = null; } }); return null;
        }

        public override Task<string> SignIn(string name)
        {
            if (!string.IsNullOrWhiteSpace(name)) myName = name.Length > 32 ? name.Substring(0, 32) : name; if (SignedIn) return Task.FromResult<string>(null); if (signing == null || signing.IsCompleted) signing = First(); return signing;
        }
        private async Task<string> First()
        {
            string no = Start(); if (no != null) return no;
            var made = Asked(); string model = SystemInfo.deviceModel; var o = new CreateDeviceIdOptions { DeviceModel = string.IsNullOrEmpty(model) ? "Headset" : model.Length > 60 ? model.Substring(0, 60) : model };
            connect.CreateDeviceId(ref o, null, (ref CreateDeviceIdCallbackInfo i) => { if (Done(i.ResultCode)) made.TrySetResult(i.ResultCode); }); Result r = await Soon(made); if (r != Result.Success && r != Result.DuplicateNotAllowed) return Why(r, "sign in"); // the second one means this device already has one, which is what we want
            return await Login();
        }
        private async Task<string> Login()
        {
            if (closed || connect == null) return "The game is closing."; ContinuanceToken fresh = null; ProductUserId who = null; var t = Asked();
            var o = new LoginOptions { Credentials = new Credentials { Type = ExternalCredentialType.DeviceidAccessToken, Token = null }, UserLoginInfo = new UserLoginInfo { DisplayName = myName } };
            connect.Login(ref o, null, (ref LoginCallbackInfo i) => { if (!Done(i.ResultCode)) return; who = i.LocalUserId; fresh = i.ContinuanceToken; t.TrySetResult(i.ResultCode); }); Result r = await Soon(t);
            if (r == Result.InvalidUser && fresh != null)
            {
                var c = Asked(); var n = new CreateUserOptions { ContinuanceToken = fresh }; connect.CreateUser(ref n, null, (ref CreateUserCallbackInfo i) => { if (!Done(i.ResultCode)) return; who = i.LocalUserId; c.TrySetResult(i.ResultCode); }); r = await Soon(c); // the first time on this device
            }
            if (r != Result.Success || who == null) return Why(r, "sign in"); me = who; signedAs = Name(who); return null;
        }

        /// <summary>What comes after an answer runs a little later, and not in the middle of Epic telling us about it.</summary>
        private static TaskCompletionSource<Result> Asked() => new TaskCompletionSource<Result>(TaskCreationOptions.RunContinuationsAsynchronously);
        private static bool Done(Result r) => Common.IsOperationComplete(r);
        /// <summary>The answer, or TimedOut. Epic gives up on its own long before that, unless the headset was asleep.</summary>
        private static async Task<Result> Soon(TaskCompletionSource<Result> t, int ms = 15000) { await Task.WhenAny(t.Task, Task.Delay(ms)); return t.Task.IsCompleted ? t.Task.Result : Result.TimedOut; }
        /// <summary>What went wrong, for players, and in the log for whoever set this up.</summary>
        private static string Why(Result r, string what)
        {
            Debug.LogWarning($"Epic Online Services could not {what}: {r}");
            return r switch
            {
                Result.NoConnection or Result.TimedOut => "Can\u2019t reach the internet.",
                Result.InvalidCredentials or Result.InvalidAuth or Result.InvalidSandbox or Result.InvalidSandboxId or Result.InvalidDeployment or Result.InvalidProduct or Result.AuthApplicationNotFound => "Epic doesn\u2019t accept the online keys.",
                Result.AccessDenied or Result.MissingPermissions => "The online keys may not open lobbies.",
                Result.TooManyRequests => "Epic asks for a short break. Try again in a minute.",
                _ => $"Epic\u2019s service didn\u2019t answer ({r})."
            };
        }

        public override void Tick() { if (platform != null) platform.Tick(); }
        public override void Asleep(bool asleep) { if (platform != null) platform.SetApplicationStatus(asleep ? ApplicationStatus.BackgroundSuspended : ApplicationStatus.Foreground); }
        public override void Close()
        {
            if (closed) return; Task bye = platform != null && me != null && mine != null ? Hide() : Task.CompletedTask; closed = true; if (platform == null) return;
            for (int i = 0; i < 60 && (i < 12 || !bye.IsCompleted && !gone); i++) { platform.Tick(); Thread.Sleep(10); } // the last words go out, and the lobby comes off the list
            Deaf(); connect.RemoveNotifyAuthExpiration(expires); connect.RemoveNotifyLoginStatusChanged(status); platform.Release(); platform = null; connect = null; lobbies = null; wire = null; me = null;
#if !UNITY_EDITOR
            PlatformInterface.Shutdown();
#endif
        }

        // ================================================================================================ lobbies
        private string mine; private bool gone; private readonly SemaphoreSlim turn = new SemaphoreSlim(1, 1); private readonly Queue<float> asked = new Queue<float>();
        private readonly Dictionary<string, string> told = new Dictionary<string, string>();

        /// <summary>Epic allows thirty searches a minute. Whoever is about to go over that waits a little.</summary>
        private async Task Pace() { for (; ; ) { while (asked.Count > 0 && asked.Peek() < Time.realtimeSinceStartup - 60) asked.Dequeue(); if (asked.Count < 27) break; await Task.Delay(500); } asked.Enqueue(Time.realtimeSinceStartup); }

        public override async Task<List<Listing>> Find(string key, GameMode? mode)
        {
            if (!SignedIn) throw new OnlineException("Not signed in to the online service."); await Pace(); if (!SignedIn) throw new OnlineException("Not signed in to the online service.");
            var o = new CreateLobbySearchOptions { MaxResults = 50 }; Result r = lobbies.CreateLobbySearch(ref o, out LobbySearch search); if (r != Result.Success) throw new OnlineException(Why(r, "look for lobbies"));
            try
            {
                Where(search, LobbyInterface.SEARCH_BUCKET_ID, Bucket); if (key != null) Where(search, Key, key); else Where(search, Shown, "yes"); if (mode.HasValue) Where(search, Mode, mode.Value.ToString());
                var t = Asked(); var f = new LobbySearchFindOptions { LocalUserId = me }; search.Find(ref f, null, (ref LobbySearchFindCallbackInfo i) => { if (Done(i.ResultCode)) t.TrySetResult(i.ResultCode); }); r = await Soon(t);
                var l = new List<Listing>(); if (r == Result.NotFound || closed) return l; if (r != Result.Success) throw new OnlineException(Why(r, "look for lobbies"));
                var c = new LobbySearchGetSearchResultCountOptions(); uint n = search.GetSearchResultCount(ref c);
                for (uint i = 0; i < n; i++) { var w = new LobbySearchCopySearchResultByIndexOptions { LobbyIndex = i }; if (search.CopySearchResultByIndex(ref w, out LobbyDetails d) != Result.Success || d == null) continue; try { Listing x = Read(d); if (x != null) l.Add(x); } finally { d.Release(); } }
                return l;
            }
            finally { if (!closed) search.Release(); }
        }
        private static void Where(LobbySearch s, Utf8String key, string value) { var p = new LobbySearchSetParameterOptions { Parameter = new AttributeData { Key = key, Value = value }, ComparisonOp = ComparisonOp.Equal }; s.SetParameter(ref p); }
        private Listing Read(LobbyDetails d)
        {
            var o = new LobbyDetailsCopyInfoOptions(); if (d.CopyInfo(ref o, out LobbyDetailsInfo? info) != Result.Success || !info.HasValue || info.Value.LobbyOwnerUserId == null) return null;
            string Of(string key) { var a = new LobbyDetailsCopyAttributeByKeyOptions { AttrKey = key }; return d.CopyAttributeByKey(ref a, out global::Epic.OnlineServices.Lobby.Attribute? v) == Result.Success && v.HasValue && v.Value.Data.HasValue ? v.Value.Data.Value.Value.AsUtf8 : null; }
            var l = new Listing { id = info.Value.LobbyId, owner = Name(info.Value.LobbyOwnerUserId), door = Of(Door) ?? "", key = Of(Key) ?? "", code = Words.Code(Of(Code)), open = Of(Open) == "yes", shown = Of(Shown) == "yes" }; if (l.door.Length == 0 || l.door.Length > 32) return null; // it is only just being made
            if (int.TryParse(Of(Count), out int n)) l.count = Mathf.Clamp(n, 1, Catalog.MaxPlayers); if (Enum.TryParse(Of(Mode), out GameMode m) && Enum.IsDefined(typeof(GameMode), m)) l.mode = m; if (Enum.TryParse(Of(Map), out MapId a2) && Enum.IsDefined(typeof(MapId), a2)) l.map = a2; return l;
        }

        public override async Task<string> Show(Listing l)
        {
            if (!SignedIn) return "Not signed in to the online service."; await turn.WaitAsync();
            try
            {
                if (closed) return null; Result r; var now = new Dictionary<string, string> { [Door] = l.door, [Key] = l.key, [Code] = l.open ? l.code : "", [Shown] = l.shown ? "yes" : "no", [Open] = l.open ? "yes" : "no", [Mode] = l.mode.ToString(), [Map] = l.map.ToString(), [Count] = l.count.ToString() };
                for (int go = 0; ; go++)
                {
                    if (mine != null && told.TryGetValue(Door, out string was) && was != l.door) await Drop(); // a new lobby gets an entry of its own
                    if (mine == null) { string no = await Make(); if (no != null) return no; }
                    r = await Tell(now); if (r == Result.Success || r == Result.NoChange) return null; if (go > 0 || r != Result.NotFound && r != Result.LobbyNotOwner) return Why(r, "list this lobby"); mine = null; told.Clear(); // it was gone, after the connection to Epic was lost for a while. Make it again
                }
            }
            finally { turn.Release(); }
        }
        private async Task<string> Make()
        {
            string id = null; var t = Asked(); told.Clear();
            var o = new CreateLobbyOptions { LocalUserId = me, MaxLobbyMembers = Catalog.MaxPlayers, PermissionLevel = LobbyPermissionLevel.Publicadvertised, PresenceEnabled = false, AllowInvites = false, BucketId = Bucket, DisableHostMigration = true, EnableRTCRoom = false, EnableJoinById = false };
            lobbies.CreateLobby(ref o, null, (ref CreateLobbyCallbackInfo i) => { if (!Done(i.ResultCode)) return; id = i.LobbyId; t.TrySetResult(i.ResultCode); }); Result r = await Soon(t); if (r != Result.Success || id == null) return Why(r, "open a lobby"); mine = id; gone = false; return null;
        }
        private async Task<Result> Tell(Dictionary<string, string> now)
        {
            var o = new UpdateLobbyModificationOptions { LocalUserId = me, LobbyId = mine }; Result r = lobbies.UpdateLobbyModification(ref o, out LobbyModification change); if (r != Result.Success) return r;
            try
            {
                foreach (KeyValuePair<string, string> k in now) { var a = new LobbyModificationAddAttributeOptions { Attribute = new AttributeData { Key = k.Key, Value = k.Value }, Visibility = LobbyAttributeVisibility.Public }; r = change.AddAttribute(ref a); if (r != Result.Success) return r; }
                var t = Asked(); var u = new UpdateLobbyOptions { LobbyModificationHandle = change }; lobbies.UpdateLobby(ref u, null, (ref UpdateLobbyCallbackInfo i) => { if (Done(i.ResultCode)) t.TrySetResult(i.ResultCode); }); r = await Soon(t);
                if (r == Result.Success || r == Result.NoChange) foreach (KeyValuePair<string, string> k in now) told[k.Key] = k.Value; return r;
            }
            finally { if (!closed) change.Release(); }
        }
        public override async Task Hide() { if (mine == null || !SignedIn) return; if (closed) return; await turn.WaitAsync(); try { if (mine != null && !closed) await Drop(); } finally { turn.Release(); } }
        private async Task Drop()
        {
            var t = Asked(); var o = new DestroyLobbyOptions { LocalUserId = me, LobbyId = mine }; mine = null; told.Clear(); lobbies.DestroyLobby(ref o, null, (ref DestroyLobbyCallbackInfo i) => { if (!Done(i.ResultCode)) return; gone = true; t.TrySetResult(i.ResultCode); }); await Soon(t);
        }

        // ================================================================================================ packets
        /// <summary>Epic hands out the same object for the same player every time, so its name has to be asked for only once.</summary>
        private string Name(ProductUserId id)
        {
            if (names.TryGetValue(id.InnerHandle, out string s)) return s; s = id.ToString(); if (string.IsNullOrEmpty(s)) return ""; names[id.InnerHandle] = s; ids[s] = new ProductUserId(id.InnerHandle); return s;
        }
        private ProductUserId Id(string who) { if (ids.TryGetValue(who, out ProductUserId id)) return id; id = ProductUserId.FromString(who); if (id != null) ids[who] = id; return id; }
        private void Relay(bool hidden)
        {
            if (relaySet && relayed == hidden) return; var o = new SetRelayControlOptions { RelayControl = hidden ? RelayControl.ForceRelays : RelayControl.AllowRelays }; if (wire.SetRelayControl(ref o) == Result.Success) { relaySet = true; relayed = hidden; }
        }
        private void Watch()
        {
            if (closes != 0) return; var o = new AddNotifyPeerConnectionClosedOptions { LocalUserId = me }; closes = wire.AddNotifyPeerConnectionClosed(ref o, null, (ref OnRemoteConnectionClosedInfo i) => { if (i.RemoteUserId != null && i.SocketId.HasValue) Gone(Name(i.RemoteUserId), i.SocketId.Value.SocketName); });
        }
        private string listening;
        public override void Listen(string door, bool hidden)
        {
            if (!SignedIn) return; Relay(hidden); Watch(); if (listening == door) return; Unlisten(); listening = door; var o = new AddNotifyPeerConnectionRequestOptions { LocalUserId = me, SocketId = new SocketId { SocketName = door } };
            knocks = wire.AddNotifyPeerConnectionRequest(ref o, null, (ref OnIncomingConnectionRequestInfo i) => { if (i.RemoteUserId == null || listening != door) return; var y = new AcceptConnectionOptions { LocalUserId = me, RemoteUserId = i.RemoteUserId, SocketId = new SocketId { SocketName = door } }; wire.AcceptConnection(ref y); });
        }
        private void Unlisten() { if (knocks != 0 && wire != null) wire.RemoveNotifyPeerConnectionRequest(knocks); knocks = 0; listening = null; }
        public override void Deaf() { Unlisten(); if (closed && closes != 0 && wire != null) { wire.RemoveNotifyPeerConnectionClosed(closes); closes = 0; } }
        public override void Dial(string who, string door, bool hidden)
        {
            if (!SignedIn) return; Relay(hidden); Watch(); ProductUserId id = Id(who); if (id == null) return; var y = new AcceptConnectionOptions { LocalUserId = me, RemoteUserId = id, SocketId = new SocketId { SocketName = door } }; wire.AcceptConnection(ref y);
        }

        private SocketId outDoor, inDoor; private string outName; private ProductUserId from;
        public override bool Send(string who, string door, byte[] packet, int length, bool sure)
        {
            if (!SignedIn) return false; ProductUserId id = Id(who); if (id == null) return true; if (outName != door) { outName = door; outDoor = new SocketId { SocketName = door }; }
            var o = new SendPacketOptions { LocalUserId = me, RemoteUserId = id, SocketId = outDoor, Channel = 0, Data = new ArraySegment<byte>(packet, 0, length), AllowDelayedDelivery = sure, Reliability = sure ? PacketReliability.ReliableOrdered : PacketReliability.UnreliableUnordered, DisableAutoAcceptConnection = true };
            Result r = wire.SendPacket(ref o); return r != Result.LimitExceeded && r != Result.NoConnection || !sure;
        }
        public override bool Receive(byte[] into, out int length, out string who)
        {
            length = 0; who = null; if (!SignedIn) return false; var o = new ReceivePacketOptions { LocalUserId = me, MaxDataSizeBytes = (uint)into.Length, RequestedChannel = null };
            if (wire.ReceivePacket(ref o, ref from, ref inDoor, out _, new ArraySegment<byte>(into), out uint n) != Result.Success || from == null) return false; length = (int)n; who = Name(from); return true;
        }
        public override void Hang(string who, string door)
        {
            if (wire == null || me == null) return; ProductUserId id = Id(who); if (id == null) return; var o = new CloseConnectionOptions { LocalUserId = me, RemoteUserId = id, SocketId = new SocketId { SocketName = door } }; wire.CloseConnection(ref o);
        }
    }
}
