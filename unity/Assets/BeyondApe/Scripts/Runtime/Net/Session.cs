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
using UnityEngine;

namespace BeyondApe
{
    /// <summary>A public lobby somebody could join.</summary>
    public struct OpenLobby { public string code; public int count; public bool busy; public GameMode mode; public MapId map; }

    /// <summary>
    /// Getting into a lobby together. Every player is always in one: alone in their own private lobby until somebody types the same code.
    /// With an online service (see OnlineService), a code works from anywhere: the host puts the lobby on the service's list, and the others look it up there and connect to the host.
    /// Without one, or when it can't be reached, the same codes work between devices on one Wi-Fi network.
    /// </summary>
    [RequireComponent(typeof(NetworkManager), typeof(UnityTransport))]
    public sealed class Session : MonoBehaviour
    {
        public static Session Instance { get; private set; }

        [Tooltip("Spawned by the host: the player list, leader controls and match flow.")] public NetworkObject roomPrefab;
        public const string Version = "15";

        /// <summary>Reaches the internet, not just this Wi-Fi.</summary>
        public bool Online => service != null && service.SignedIn;
        /// <summary>This lobby can be joined from anywhere, not only from this Wi-Fi.</summary>
        public bool Everywhere => distant;
        /// <summary>Why there is no internet play, in words a player can use.</summary>
        public string OfflineReason { get; private set; } = "";
        /// <summary>The same in a few words, for a small sign. Empty while nothing is wrong.</summary>
        public string Trouble { get; private set; } = "";
        public string Code { get; private set; } = "";
        public bool Busy { get; private set; }
        public bool InRoom => net && net.IsListening && (net.IsServer || net.IsConnectedClient);
        /// <summary>Going somewhere else: fade out now.</summary>
        public event Action Leaving;
        /// <summary>A code or a public lobby could not be joined, and why.</summary>
        public event Action<string> Refused;
        public event Action Changed;

        private NetworkManager net; private UnityTransport wire; private FarWire far; private OnlineService service; private bool distant; private readonly Lan lan = new Lan(); private readonly Rng rng = new Rng(Environment.TickCount); private ushort port = 7777; private bool open, quitting; private string denied; private int place; private float backAt = -99; private Task last = Task.CompletedTask;
        private readonly HashSet<string> banned = new HashSet<string>();

        private void Awake()
        {
            if (Instance && Instance != this) { Destroy(gameObject); return; }
            Instance = this; net = GetComponent<NetworkManager>(); wire = GetComponent<UnityTransport>(); far = gameObject.AddComponent<FarWire>(); service = OnlineService.Off ? null : OnlineService.Available; lan.Describe = Describe;
        }
        private void OnEnable() => RoomState.Changed += Count;
        private void OnDisable() => RoomState.Changed -= Count;
        private void OnDestroy() { if (Instance != this) return; Instance = null; lan.Dispose(); if (service != null) service.Close(); }
        private void OnApplicationQuit() { quitting = true; if (far) far.Shutdown(); if (service != null) service.Close(); }
        private void OnApplicationPause(bool asleep) { if (service != null) service.Asleep(asleep); }
        private void Update()
        {
            lan.Poll(); Advertise(); Return(); if (wanted == null || Busy || !App.Instance || !App.Instance.There) return; string code = wanted; wanted = null; if (code != Code) Join(code, wantedKind.HasValue, wantedKind);
        }
        private string wanted; private GameMode? wantedKind;
        /// <summary>The kind of lobby this player is in or on the way to. Whatever lobby this device has to open by itself, for a new code or after losing a host, is of the same kind.</summary>
        private GameMode home = GameMode.Expedition; 
        /// <summary>The plan for a lobby of that kind, or null for the Canopy, which needs none.</summary>
        private static HuntPlan? Rest(GameMode kind) => kind == GameMode.PartyRoom ? new HuntPlan { mode = kind, map = MapId.Party, difficulty = 1 } : kind == GameMode.NightHouse ? new HuntPlan { mode = kind, map = MapId.Night, difficulty = 1 } : (HuntPlan?)null;

        // ================================================================================================ signing in
        /// <summary>Sign in to whatever services this copy of the game has, then open a private lobby.</summary>
        public async Task Begin()
        {
            net.ConnectionApprovalCallback = Approve; net.OnClientDisconnectCallback += Gone; net.OnTransportFailure += Broken; Task accounts = Accounts();
            await Reach(9); await accounts; lan.Listen(); await Go(Words.NewCode(rng), false, false); Warn();
        }
        /// <summary>The game starts without the internet. That has to be said out loud: otherwise a friend somewhere else types the code and nobody knows why they don't meet.</summary>
        private async void Warn()
        {
            if (!await Wait(() => !this || quitting || App.Instance && App.Instance.There, 90)) return; await Task.Delay(2500); if (!this || quitting || Everywhere || Trouble.Length == 0) return;
            App.Say("Only people on your Wi-Fi can join. " + Trouble + (service != null ? "" : Application.isEditor ? " In Unity: Beyond Ape > Online Play." : " It has to be built again."), Tone.Bad);
        }
        /// <summary>The account server is there when the project is linked to Unity Cloud.</summary>
        private static async Task Accounts()
        {
            if (string.IsNullOrEmpty(Application.cloudProjectId)) return;
            try
            {
                var o = new InitializationOptions(); o.SetProfile("ape" + ((uint)Application.dataPath.GetHashCode()).ToString("x8")); Task t = SignIn(o); if (await Task.WhenAny(t, Task.Delay(9000)) != t) throw new TimeoutException("Signing in took too long.");
                await t; await Task.WhenAny(Bank.SignedIn(), Task.Delay(4000));
            }
            catch (Exception e) when (e is ServicesInitializationException || e is RequestFailedException || e is TimeoutException) { Debug.LogWarning("Playing without the account server: " + e.Message); }
        }
        private static async Task SignIn(InitializationOptions o) { await UnityServices.InitializeAsync(o); if (!AuthenticationService.Instance.IsSignedIn) await AuthenticationService.Instance.SignInAnonymouslyAsync(); }

        private float reachAt; private const string Near = " Codes only work on this Wi-Fi.";
        /// <summary>Sign in to the online service, unless that is done already or was tried a moment ago. Without it there is still this Wi-Fi.</summary>
        private async Task<bool> Reach(float patience)
        {
            if (service == null) { Trouble = OnlineService.Lacks ?? "The game has to be started again."; string all = (OnlineService.Off ? "Internet play is switched off." : "Internet play isn\u2019t set up. " + Trouble) + Near; if (OfflineReason != all) Debug.LogWarning("Beyond Ape: " + all + " In Unity, Beyond Ape > Online Play shows what to do. A finished build has to be built again after that."); OfflineReason = all; return false; }
            if (service.SignedIn) { Trouble = ""; return true; } if (Time.realtimeSinceStartup < reachAt) return false; string why;
            try { Task<string> t = service.SignIn(Profile.Data.name); why = await Task.WhenAny(t, Task.Delay((int)(patience * 1000))) == t ? await t : "The internet is slow to answer."; }
            catch (Exception e) { Debug.LogException(e); why = "Epic\u2019s files don\u2019t work on this device."; } // whatever goes wrong in there, there is still a game to play
            if (why != null && why != Trouble) Debug.LogWarning("Beyond Ape: no internet play. " + why + " The game keeps trying."); reachAt = Time.realtimeSinceStartup + 20; Trouble = why ?? ""; OfflineReason = why == null ? "" : why + Near; Changed?.Invoke(); return why == null;
        }

        // ================================================================================================ going places
        /// <summary>Join the lobby with this code, or open it if nobody has.</summary>
        /// <param name="kind">What to open if it isn't there. The kind this player is in now, if it isn't said.</param>
        public void Join(string code, bool expected = false, GameMode? kind = null) { code = Words.Code(code); if (!Words.CodeAllowed(code)) { Refused?.Invoke("That code can't be used. Try another."); return; } if (InRoom && code == Code) { Refused?.Invoke("You're already in that lobby."); return; } if (Busy) { wanted = code; wantedKind = kind; return; } /* on the way somewhere: there first, then here */ silent.Clear(); Queue(async () => { if (kind.HasValue) Head(kind.Value); await Go(code, false, true, null, null, expected); if (Code == code && net.IsServer) Empty(code); }); }
        /// <summary>Somebody asked for this lobby and is the first one in it. They have to know that, and who can come: a friend who is alone in a lobby of the same name sees the same code.</summary>
        private async void Empty(string code)
        {
            await Wait(() => !this || App.Instance && App.Instance.There, 30); if (!this || quitting || Code != code || net.ConnectedClientsIds.Count > 1) return; App.Say(Words.Nobody(code, Everywhere ? null : OfflineReason), Everywhere ? Tone.Dim : Tone.Bad);
        }
        /// <summary>
        /// Two friends who type the same code at the same moment each find nobody and each open it, and the online service takes a few seconds to show a new lobby to others.
        /// Whoever is alone in a plain lobby they asked for keeps looking for the other one for a while.
        /// The same goes for two who look for any public lobby in the same moment.
        /// The fuller lobby stays. Of two empty ones the lower number stays, so that they never swap places.
        /// </summary>
        private async void Meet(string code, bool anyone = false)
        {
            bool far = distant, Alone = false; void See() => Alone = this && !quitting && !Busy && Code == code && net.IsServer && net.ConnectedClientsIds.Count == 1 && RoomState.Instance && RoomState.Instance.Info.phase == Phase.Lobby && RoomState.Instance.Info.mode == home;
            for (int i = 0; i < (anyone ? 12 : far ? 60 : 40); i++)
            {
                await Wait(() => !this || Code != code, far ? i < 4 ? 2.5f : i < 14 ? 6 : 15 : i < 4 ? 0.6f : 4); if (!this || quitting || Code != code || !net.IsServer || net.ConnectedClientsIds.Count > 1) return; See(); if (!Alone) continue;
                if (far)
                {
                    Listing there = Listing.Best(await (anyone ? Seek(null, home, false) : Seek(Words.Key(code), null, false)) ?? new List<Listing>(), x => x.Draws(service.Me) && x.count < Catalog.MaxPlayers); See(); if (there == null || !Alone) continue; Queue(() => Go(code, anyone, true, there, null, false, true)); return;
                }
                List<Lan.Found> l = await lan.Seek(code); See(); if (l.Count == 0 || !Alone) continue; Lan.Found f = l[0]; if (!Catalog.Resting(f.mode) || f.count > 1 || f.token < lan.token) { Queue(() => Go(code, false, true, null, f, false, true)); return; }
            }
        }
        private readonly HashSet<string> silent = new HashSet<string>();
        /// <summary>Lobbies on the online service, without this player's own and those that didn't answer. Null when the service can't be asked.</summary>
        private async Task<List<Listing>> Seek(string key, GameMode? mode, bool tell = true)
        {
            try { List<Listing> l = await service.Find(key, mode); l.RemoveAll(x => x.owner == service.Me || silent.Contains(x.id)); return l; }
            catch (OnlineException e) { Debug.LogWarning("Lobbies could not be looked up: " + e.Message); if (tell) OfflineReason = e.Message + Near; return null; }
        }
        /// <summary>Join the busiest public lobby with room, or open one.</summary>
        public void Quick() => Queue(QuickNow);
        /// <summary>Back to a private lobby of your own.</summary>
        public void Alone(string why = null) { if (why != null) App.Say(why, Tone.Bad); Queue(() => { home = GameMode.Expedition; return Go(Words.NewCode(rng), false, true); }); }
        /// <summary>
        /// The connection is gone, and nobody asked for that. Back to the same lobby if it is still there. If the host is what went missing, whoever is next in line opens it again and the others meet there.
        /// A connection that breaks again right after coming back is not getting better: then to a lobby of your own.
        /// </summary>
        private void Again(string why)
        {
            if (Party.Following || net.IsServer || Code.Length == 0 || Time.realtimeSinceStartup < backAt + 15) { Alone(why); return; }
            string old = Code; bool was = open, far = distant, over = this.far.Farewell; int wait = Mathf.Min(place, 5); App.Say(why + " Getting everyone back together.", Tone.Bad);
            Queue(async () =>
            {
                Busy = true; Changed?.Invoke(); Leaving?.Invoke(); await Stop();
                if (!far) { await Task.Delay(400 + wait * 2500); await Go(old, was, true); }
                else
                {
                    // it may only have been this player's own connection: then the lobby is still there. If not, everybody works out the same new code
                    Listing there = null; if (!over) for (int i = 0; i < 9 && !quitting; i++) { List<Listing> l = await Reach(6) ? await Seek(Words.Key(old), null) : null; if (l != null) { there = Listing.Best(l); break; } await Task.Delay(2500); }
                    if (there != null && await Dial(there, 8)) Arrive(old); else { if (wait > 0) await Task.Delay(2000 + wait * 1500); await Go(Words.After(old), was, true, null, null, wait > 0); }
                }
                backAt = Time.realtimeSinceStartup;
            });
        }
        /// <summary>How many others would open the lobby again before this player does.</summary>
        private void Count() { news = true; RoomState r = RoomState.Instance; if (!r || !r.IsSpawned || !net || net.ShutdownInProgress) return; if (!Busy) home = Catalog.Home(r.Info.mode); int n = 0; for (int i = 0; i < r.Count; i++) { PlayerRow p = r.Row(i); if (p.client == net.LocalClientId) { place = n; return; } if (p.client != NetworkManager.ServerClientId) n++; } }

        /// <summary>Open a new lobby and go there.</summary>
        public void Fresh(bool open) => Queue(() => Go(Words.NewCode(rng), open, true));

        /// <summary>
        /// Go to the Party Room, the Night House, the sandbox or a hunt. Your own lobby comes with you: everybody in it, and its code. Only a guest in a lobby that is open to everybody cannot take the others anywhere,
        /// and goes alone: into a lobby that is waiting there for players if there is one, or else, and always when it should be a fresh one, into a new one.
        /// </summary>
        public void Hunt(HuntPlan plan, bool fresh)
        {
            if (Busy) return; if (Together) { RoomState.Instance.TakeRpc(plan.mode, plan.map, plan.difficulty); return; } Queue(async () =>
            {
                Busy = true; Changed?.Invoke(); string code = null; Listing there = null; Lan.Found? near = null; bool hall = Catalog.Resting(plan.mode); bool Same(GameMode m) => hall ? Catalog.Home(m) == plan.mode : m == plan.mode; if (hall) Head(plan.mode);
                if (!fresh)
                {
                    if (Online) { there = Listing.Best(await Seek(null, hall ? (GameMode?)null : plan.mode) ?? new List<Listing>(), x => Same(x.mode) && x.code != Code && x.count < Catalog.MaxPlayers); if (there != null) code = there.code; }
                    else foreach (Lan.Found f in await lan.Seek("*")) if (Same(f.mode) && f.code != Code) { near = f; code = f.code; break; }
                }
                bool opens = code == null; code ??= Words.NewCode(rng); RoomState r = RoomState.Instance; if ((opens || hall) && r && r.IsSpawned) r.HuntRpc(new FixedString32Bytes(code), plan.mode, plan.map, new FixedString64Bytes(Profile.Data.name));
                if (opens) going = plan; try { await Go(code, true, true, there, near); } finally { going = null; }
            });
        }
        /// <summary>Join a hunt somebody from this lobby just left for.</summary>
        public void Hunt(string code, GameMode? kind = null) { Queue(() => { if (kind.HasValue) Head(kind.Value); return Go(code, false, true, null, null, true); }); }
        /// <summary>When this player goes somewhere, the whole lobby does, and keeps its code. That is so in every lobby of your own and in every lobby among friends.</summary>
        public bool Together => InRoom && RoomState.Instance && RoomState.Instance.IsSpawned && RoomState.Instance.Takes(net.LocalClientId);
        /// <summary>To one of the other two lobbies: the Party Room or the Night House.</summary>
        public void ToHall(GameMode kind) { HuntPlan? p = Rest(kind); if (p.HasValue) Hunt(p.Value, false); }
        /// <summary>From one of those back to the Canopy: everybody together if this device keeps the lobby open, or else on your own.</summary>
        public void ToCanopy() { if (!Busy && net.IsServer && Together) RoomState.Instance.TakeRpc(GameMode.Expedition, MapId.Yellow, 1); else Alone(); }
        private HuntPlan? going;
        /// <summary>The place other than the Canopy that this player is on the way to open.</summary>
        public HuntPlan? Going => going ?? (bound ? Rest(home) : null);
        /// <summary>On the way to a Party Room or a Night House for certain. Somebody who types a code finds out when they get there.</summary>
        private bool bound;

        private readonly List<OpenLobby> found = new List<OpenLobby>(); private bool looking;
        /// <summary>Public lobbies as of the last look, fullest first.</summary>
        public IReadOnlyList<OpenLobby> Lobbies => found;
        /// <summary>Look for public lobbies. The answer arrives through Changed.</summary>
        public async void Look()
        {
            if (looking || Busy) return; looking = true; var l = new List<OpenLobby>();
            if (Online) { foreach (Listing i in await Seek(null, null) ?? new List<Listing>()) l.Add(new OpenLobby { code = i.code, count = i.count, mode = i.mode, map = i.map }); }
            else { _ = Reach(9); foreach (Lan.Found f in await lan.Seek("*")) l.Add(new OpenLobby { code = f.code, count = f.count, busy = f.busy, mode = f.mode, map = f.map }); }
            looking = false; if (!this) return;
            l.RemoveAll(x => x.code == Code); l.Sort((a, b) => b.count - a.count); found.Clear(); found.AddRange(l); Changed?.Invoke();
        }
        /// <summary>Move everyone's shared code to a public listing, or take it off.</summary>
        public void SetOpen(bool on) { open = on; if (distant) far.Hide(on); news = true; Changed?.Invoke(); }
        private bool Listed => open && RoomState.Instance && (RoomState.Instance.Info.phase is Phase.Lobby or Phase.Vote or Phase.Gather || RoomState.Instance.Info.mode == GameMode.Sandbox);
        /// <summary>The match started or ended, so the public listing should stop or start showing this lobby.</summary>
        public void PhaseChanged() => news = true;

        private float returnAt = 30;
        /// <summary>The game started without the internet, and it is there by now: whoever is still alone in their lobby gets one that friends can find from anywhere, with the same code.</summary>
        private async void Return()
        {
            if (service == null || distant || Time.realtimeSinceStartup < returnAt) return; returnAt = Time.realtimeSinceStartup + 25; bool Waiting() => this && !quitting && !Busy && !distant && net.IsServer && net.IsListening && net.ConnectedClientsIds.Count == 1 && App.Instance && App.Instance.There && RoomState.Instance && RoomState.Instance.Info.phase == Phase.Lobby && RoomState.Instance.Info.mode == home;
            string at = Code; if (!Waiting() || !await Reach(20) || !Waiting() || Code != at) return; App.Say("Internet play is back. Your code now works from anywhere."); bool was = open; Queue(() => Go(at, was, true, null, null, false, true));
        }

        private bool news, telling; private float tellAt, toldAt; private int unheard; private string told;
        /// <summary>The host keeps the lobby's entry at the online service up to date: at once when something changes, and once a minute so that it comes back by itself after the internet was gone.</summary>
        private async void Advertise()
        {
            if (!distant || !net.IsServer || !net.IsListening || Busy || telling || Time.realtimeSinceStartup < tellAt || !news && Time.realtimeSinceStartup < tellAt + 55) return; RoomState r = RoomState.Instance; if (!r || !r.IsSpawned) return; string at = Code; var l = new Listing { door = far.Door, key = Words.Key(Code), code = Code, open = open, shown = Listed, count = Mathf.Max(1, r.Count), mode = r.Info.mode, map = r.Info.map };
            string now = $"{l.door} {l.open} {l.shown} {l.count} {l.mode} {l.map}"; news = false; if (now == told && Time.realtimeSinceStartup < toldAt + 55) return; telling = true;
            string why = service.SignedIn || await Reach(9) ? await service.Show(l) : OfflineReason; telling = false; tellAt = Time.realtimeSinceStartup + 3; if (!this || quitting) return;
            if (!distant || !net.IsServer) { _ = service.Hide(); return; } if (why == null) { unheard = 0; told = now; toldAt = Time.realtimeSinceStartup; return; } news = true; tellAt += 5; if (++unheard == 2 && Code == at) App.Say("Friends can\u2019t find this lobby right now. " + why, Tone.Bad);
        }
        public void Ban(string id) => banned.Add(id);
        /// <summary>What a host says to somebody it caught cheating. Whoever hears it gets to see the ban screen.</summary>
        public const string Cheat = "You were banned from that lobby for cheating.";

        private void Queue(Func<Task> what)
        {
            if (Busy || quitting) return; last = Run(what);
        }
        private async Task Run(Func<Task> what)
        {
            try { await what(); }
            catch (Exception e) { Debug.LogException(e); Busy = false; if (!quitting && !InRoom) { try { await Host(Words.NewCode(rng), false); } catch (Exception x) { Debug.LogException(x); } } }
        }

        private async Task QuickNow()
        {
            Busy = true; Changed?.Invoke(); string code = null; Listing there = null; Lan.Found near = default; bool local = false;
            if (Online || await Reach(6)) { there = Listing.Best(await Seek(null, home) ?? new List<Listing>(), x => x.code != Code && x.count < Catalog.MaxPlayers); if (there != null) code = there.code; }
            else { List<Lan.Found> l = await lan.Seek("*"); l.RemoveAll(f => f.code == Code || f.mode != home); l.Sort((a, b) => b.count - a.count); if (l.Count > 0) { near = l[0]; code = near.code; local = true; } }
            if (code == null && InRoom && net.IsServer) { Busy = false; if (open) Refused?.Invoke("No other public lobby yet. Yours is open to everyone."); else { SetOpen(true); if (RoomState.Instance) RoomState.Instance.ShowOpen(true); if (distant) Meet(Code, true); } Changed?.Invoke(); return; } // nobody else is waiting: be the one they find
            string to = code ?? Words.NewCode(rng); await Go(to, true, true, there, local ? near : (Lan.Found?)null); if (distant && net.IsServer && Code == to) Meet(to, true);
        }

        /// <summary>Leave this lobby for another one, or for a new one if there is no such lobby.</summary>
        /// <param name="there">Where it is, if that is known already.</param>
        /// <param name="expected">Somebody is opening it right now, so it is worth looking twice.</param>
        /// <param name="keep">Open a lobby with this code even if the other one doesn't answer.</param>
        private async Task Go(string code, bool openNew, bool announce, Listing there = null, Lan.Found? known = null, bool expected = false, bool keep = false)
        {
            Busy = true; Changed?.Invoke(); denied = null; if (announce) { Party.Lead(code); Leaving?.Invoke(); await Task.Delay(650); }
            await Stop(); bool sought = false, ok = false, silence = false, again = true;
            for (int go = 0; go < 3 && again; go++)
            {
                if (go > 0) { there = null; known = null; await Task.Delay(1200); } again = false; // whoever was there may just have moved to somebody else with the same code
                if (known == null && (Online || announce && await Reach(6)))
                {
                    for (int i = 0; there == null && announce && i < (expected ? 4 : 1); i++) { if (i > 0) await Task.Delay(1700); List<Listing> l = await Seek(Words.Key(code), null); if (l == null) break; there = Listing.Best(l); sought = true; }
                    if (there != null) { ok = await Dial(there, 16); again = silence = !ok && denied == null; }
                }
                if (ok || there != null || !announce) continue; if (known == null) { List<Lan.Found> l = await lan.Seek(code); if (l.Count > 0) known = l[0]; else sought = true; }
                if (known != null) { ok = await Connect(known.Value); again = !ok && denied == null; if (go == 2) silence |= again; }
            }
            if (ok) { Arrive(there != null && there.code.Length > 0 ? there.code : code); return; }
            if (denied != null || silence && !keep) { Refused?.Invoke(denied ?? "That lobby didn\u2019t answer."); code = Words.NewCode(rng); sought = false; } else if (silence) sought = true; denied = null;
            await Host(code, openNew); if (sought) Meet(code);
        }
        private void Head(GameMode kind) { home = kind; bound = kind != GameMode.Expedition; }
        private void Arrive(string code) { Code = code; Busy = bound = false; Count(); Changed?.Invoke(); App.Instance.Joined(); }

        /// <summary>Connect to a lobby somewhere on the internet.</summary>
        private async Task<bool> Dial(Listing there, float patience)
        {
            open = there.open; net.NetworkConfig.ConnectionData = Payload(); far.Aim(service, there); net.NetworkConfig.NetworkTransport = far; distant = true;
            if (net.StartClient() && await Admitted(patience)) return true; if (denied == null) silent.Add(there.id); await Stop(); return false;
        }

        /// <summary>Open a lobby that others can find: from anywhere when the online service is there, or else on this Wi-Fi.</summary>
        private async Task Host(string code, bool openNew)
        {
            open = openNew; net.NetworkConfig.ConnectionData = Payload(); bool up = false;
            if (Online) { far.Open(service, openNew); net.NetworkConfig.NetworkTransport = far; distant = true; up = net.StartHost(); if (!up) { net.Shutdown(true); await Wait(() => !net.ShutdownInProgress && !net.IsListening, 2); } }
            if (!up) { distant = false; net.NetworkConfig.NetworkTransport = wire; }
            for (int i = 0; i < 12 && !up; i++) { port = (ushort)(7777 + i); wire.SetConnectionData("127.0.0.1", port, "0.0.0.0"); up = net.StartHost(); if (!up) { net.Shutdown(true); await Wait(() => !net.ShutdownInProgress && !net.IsListening, 2); } }
            if (!up) { Busy = false; App.Say("No network port was free. Restart the game.", Tone.Bad); return; }
            Ready(code);
        }
        private void Ready(string code)
        {
            Code = code; banned.Clear(); news = true; tellAt = 0; unheard = 0; NetworkObject r = Instantiate(roomPrefab); r.Spawn(false); HuntPlan? to = going ?? Rest(home); r.GetComponent<RoomState>().Open(code, open, to); Busy = bound = false; Changed?.Invoke();
            net.SceneManager.LoadScene(to.HasValue ? Catalog.Place(to.Value.map).scene : Catalog.LobbyScene, UnityEngine.SceneManagement.LoadSceneMode.Single);
        }

        private async Task<bool> Connect(Lan.Found f)
        {
            open = f.open; net.NetworkConfig.ConnectionData = Payload(); distant = false; net.NetworkConfig.NetworkTransport = wire; wire.SetConnectionData(f.address, f.port); if (!net.StartClient()) return false;
            if (await Admitted(9)) return true; await Stop(); return false;
        }

        /// <summary>
        /// Let in, and standing in the same scene as everybody else. The host answers within seconds, but it can be a whole map that has to be read from disk before Netcode calls this device connected.
        /// </summary>
        private async Task<bool> Admitted(float patience)
        {
            if (!await Wait(() => net.LocalClientId != 0 || net.IsConnectedClient || !net.IsListening, patience)) return false; await Wait(() => net.IsConnectedClient || !net.IsListening, 75); return net.IsConnectedClient;
        }

        private async Task Stop()
        {
            if (net.IsListening && !net.ShutdownInProgress) net.Shutdown(); await Wait(() => !net.ShutdownInProgress && !net.IsListening, 4);
            if (distant) { distant = false; _ = service.Hide(); }
        }
        private static async Task<bool> Wait(Func<bool> until, float seconds) { float end = Time.realtimeSinceStartup + seconds; while (!until()) { if (Time.realtimeSinceStartup > end) return false; await Task.Yield(); } return true; }

        // ================================================================================================ the door
        private static byte[] Payload() => Encoding.UTF8.GetBytes(Version + "\n" + Profile.Data.id);
        private void Approve(NetworkManager.ConnectionApprovalRequest q, NetworkManager.ConnectionApprovalResponse r)
        {
            string[] p = q.Payload != null && q.Payload.Length < 200 ? Encoding.UTF8.GetString(q.Payload).Split('\n') : new string[0]; string why = null;
            if (q.ClientNetworkId != NetworkManager.ServerClientId)
                why = p.Length < 2 || p[0] != Version ? "That lobby runs a different version of the game." : banned.Contains(p[1]) ? "You can't go back to that lobby." : net.ConnectedClientsIds.Count >= Catalog.MaxPlayers ? "That lobby is full." : null;
            r.Approved = why == null; r.Reason = why; r.CreatePlayerObject = r.Approved; r.Pending = false;
        }
        private void Gone(ulong client)
        {
            if (net.IsServer || client != net.LocalClientId && net.IsConnectedClient) return; string why = net.DisconnectReason;
            if (string.IsNullOrEmpty(why) || why[0] == '[') why = null; // Netcode's own notes start with a bracket and are not meant for players
            if (Busy) { denied = why; return; } if (quitting) return; if (why == Cheat) { BanScreen.Show("Somebody saw your ape do things no ape can do. That only happens with a mod that isn't ours, so you can't go back to that lobby."); Alone(); return; } if (why != null) Alone(why); else Again("The connection to that lobby was lost.");
        }
        private void Broken() { if (!Busy && !quitting) Again("The connection broke."); }
        private Lan.Found? Describe()
        {
            if (!net || !net.IsServer || !net.IsListening || distant || !RoomState.Instance) return null;
            return new Lan.Found { code = Code, port = port, count = net.ConnectedClientsIds.Count, open = open, busy = !(RoomState.Instance.Info.phase is Phase.Lobby or Phase.Vote or Phase.Gather) && RoomState.Instance.Info.mode != GameMode.Sandbox, mode = RoomState.Instance.Info.mode, map = RoomState.Instance.Info.map };
        }
    }
}
