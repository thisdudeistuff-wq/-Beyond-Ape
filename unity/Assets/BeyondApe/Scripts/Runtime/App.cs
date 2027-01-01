using System.Collections;
using BeyondApe.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BeyondApe
{
    /// <summary>
    /// The one object that lives for the whole game. Starts everything, takes the player from place to place,
    /// and turns buttons, movement and rooms into sound, light and messages.
    /// </summary>
    [DefaultExecutionOrder(30)]
    public sealed class App : MonoBehaviour
    {
        public static App Instance { get; private set; }

        [Tooltip("Everything the game can put in the world.")] public Library library;
        [Tooltip("Optional. Player reports are sent here as JSON; without it they are only saved on the reporter's and the host's devices.")] public string moderationUrl = "";
        [Header("Parts")]
        public Session session; public PlayerRig rig; public MicCapture mic; public Hud hud; public LoadingRoom loading; public WristMenu wrist; public VoteScreen vote; public ResultsScreen results; public WatchFace watch;

        private static readonly string[] Tips =
        {
            "Slap softly. Everything that lives here has ears, eyes or patience.", "Bottles make a better decoy than your friends do.", "Two hands down at once is a jump. Two hands on opposite walls is a ladder.",
            "Your lamp is on your chest, so your hands stay free. It also gives you away.", "If something grabs a friend, hit it. You only have a moment.", "Dead is dead. Nobody comes back until the next round.", "Whatever it is doing to somebody, it is not looking at you.",
            "Everything a monster leaves behind can be picked up. By the arms, if you like.", "As a monster, squeeze whoever you caught, swing, and let go.", "The red button in Departures opens the sandbox. Nothing in there counts.", "The Party Games machine takes you to the Party Room. It has its own codes, so friends can meet you there.",
        };
        /// <summary>Shown while loading and when asking for help, so nobody has to guess which copy of the game is running.</summary>
        public static string Version => "Version " + Application.version;
        public static string Tip => Tips[Random.Range(0, Tips.Length)];
        public bool InLobby => Level.Current && Level.Current.lobby;
        /// <summary>In the lobby where party games are voted on.</summary>
        public bool InHall => InLobby && Level.Current.map == MapId.Party;
        /// <summary>In the lobby where hunts are voted on, and where it is drawn who the monster is.</summary>
        public bool InLair => InLobby && Level.Current.map == MapId.Night;
        /// <summary>Standing in a place, rather than on the way to one.</summary>
        public bool There { get; private set; }

        private Coroutine trip, slow; private bool leaving, arriving, greeted; private float stuck; private float noiseAt, fiveAt, gloom; private int nudges; private Loop slide, wind, pant; private string pants; private float pushed = -9, jumped = -9, rose; private readonly float[] swished = new float[2]; private Surface on; private readonly bool[] wet = new bool[2]; private bool under;

        private void Awake()
        {
            if (Instance && Instance != this) { Destroy(gameObject); return; }
            Instance = this; Level.Settle(transform); DontDestroyOnLoad(gameObject); Faults.Watch(true); Library.Active = library; SceneManager.sceneLoaded += Loaded; rig.Slapped += Slap; rig.Landed += Land; session.Leaving += Away; session.Refused += m => Say(m, Tone.Bad); RoomState.Changed += Results; RoomState.Changed += Moments;
        }
        private void OnDestroy() { if (Instance != this) return; Faults.Watch(false); SceneManager.sceneLoaded -= Loaded; RoomState.Changed -= Results; RoomState.Changed -= Moments; Instance = null; }
        private ResultNet[] seen;
        /// <summary>The expedition ended: show how it went, once.</summary>
        private void Results() { RoomState r = RoomState.Instance; if (!r || r.Results == null || r.Results == seen || r.Info.phase != Phase.Results) return; seen = r.Results; There = There && !leaving; wrist.Close(); results.Show(); }

        private Phase phase; private int count = -1;
        /// <summary>The troop votes, then leaves together: the same moments for everyone, with the sounds that go with them.</summary>
        private void Moments()
        {
            RoomState r = RoomState.Instance; if (!r || !r.IsSpawned) { phase = Phase.Lobby; count = -1; vote.Close(); return; }
            RoomInfo q = r.Info; if (q.phase == phase && q.count == count) return; Phase was = phase; phase = q.phase; count = q.count; bool turned = phase != was;
            if (phase == Phase.Vote) { if (turned) Ask(); else if (count <= 5) Sound.Ui("count", 0.5f); return; }
            vote.Close(); if (phase == Phase.Gather) { if (count <= 3 && There && q.mode != GameMode.Sandbox) { Sound.Ui("count_last", 0.8f); Title(count.ToString(), Catalog.Modes[(int)q.mode].title, 1.1f); } return; } if (phase == Phase.Countdown) { Sound.Ui(count <= 3 ? "count_last" : "count", 0.8f); if (count <= 3) Title(count.ToString(), q.Party ? Catalog.Modes[(int)q.mode].title : Catalog.Place(q.map).title, 1.1f); } else if (was == Phase.Countdown && phase == Phase.Lobby) hud.Title("", "", 0);
        }
        /// <summary>A vote is running: put it in front of this player, unless they are still on their way in. In a Party Room the machines are the vote.</summary>
        private void Ask() { if (!There || !InLobby) return; if (InHall || InLair) { Sound.Ui("ui_info"); return; } wrist.Close(); vote.Open(); Sound.Ui("ui_info"); }

        private void Start()
        {
            Debug.Log($"Beyond Ape {Version.ToLowerInvariant()}, Unity {Application.unityVersion}."); rig.fade = rig.fadeTo = 0; loading.Open(RandomMap(), "Beyond Ape", Tip); string loader = Intruder.Find(); if (loader != null) { StartCoroutine(Caught(loader)); return; } slow = StartCoroutine(Slow()); if (Settings.Data.mic) mic.Enable(); StartCoroutine(Reports.Send()); _ = session.Begin();
        }
        /// <summary>This copy of the game has somebody else's mod loader in it. It never goes online: it loads for a moment, and then it seems to turn on whoever did that.</summary>
        private IEnumerator Caught(string loader)
        {
            Debug.LogWarning($"Beyond Ape found {loader} in this copy of the game and will not start with it."); for (float t = 0; t < 4; t += Mathf.Min(0.1f, Time.unscaledDeltaTime)) { loading.Progress(t / 6); yield return null; }
            BanScreen.Show($"This copy of the game has {loader} in it, which is used for mods that aren't ours. Take it out, or install the game again, and you can play.", true);
        }
        private string Progress() => $"Scene {SceneManager.GetActiveScene().name}; {(session.Busy ? "still connecting" : session.InRoom ? "connected" : "not connected")}; player {(NetPlayer.Mine ? "ready" : "missing")}, room {(RoomState.Instance ? "ready" : "missing")}.";
        /// <summary>
        /// Runs beside every journey. If it hangs, say so where it can be read, and if it never ends, start again in a fresh lobby.
        /// Counts frames, not the clock: Unity standing still while it reads a big map from disk is not a journey that hangs.
        /// </summary>
        private IEnumerator Slow()
        {
            float t = 0; for (; t < 30; t += Mathf.Min(0.1f, Time.unscaledDeltaTime)) { if (There) yield break; yield return null; }
            Debug.LogWarning("Beyond Ape is still loading after 30 seconds. " + Progress()); Say("This is taking longer than it should.", Tone.Bad);
            for (; t < 90 || session.Busy; t += Mathf.Min(0.1f, Time.unscaledDeltaTime)) { if (There) yield break; yield return null; }
            Debug.LogWarning("Beyond Ape: that place never opened, so here is a new lobby. " + Report()); slow = null; session.Alone("That place didn't open. Here is a new lobby.");
        }

        /// <summary>There is no walking in this game, so whoever has not moved yet is told how, until they do.</summary>
        private IEnumerator FirstSteps()
        {
            Level here = Level.Current; bool map = !InLobby; yield return new WaitForSeconds(map ? 9 : 1.5f); float again = 0, began = Time.time; bool wrote = false; int asked = 0;
            while (There && here && here == Level.Current && rig.Travelled < (map ? 0.5f : 1.5f))
            {
                if (!wrote && Time.time - began > 10) { wrote = true; Debug.LogWarning("Beyond Ape: you have not moved yet. If you can't, copy this message. " + Report()); }
                if (Time.time >= again)
                {
                    again = Time.time + 11; bool hands = rig.controls[0].tracked || rig.controls[1].tracked; if (wrote && ++asked % 2 == 1) { Say(Brief()); yield return null; continue; }
                    Say(!rig.InHeadset ? "Click the game picture, then hold W to move. Space pushes off." : hands ? "Your hands move you. Touch the floor in front of you, pull it back past you, lift that hand and swap." : "Pick up both controllers. Your hands move you.");
                }
                yield return null;
            }
        }
        private static MapId RandomMap()
        {
            int n = Catalog.Maps.Length, k = Random.Range(0, n); if (k == Settings.Data.lastLoading) k = (k + 1 + Random.Range(0, n - 1)) % n; Settings.Set(s => s.lastLoading = k); return Catalog.Trips[k];
        }

        // ================================================================================================ words on the player's view
        /// <summary>A short line of text, with a sound to match.</summary>
        public static void Say(string text, Tone tone = Tone.Dim, string sound = null)
        {
            if (!Instance) return; Instance.hud.Toast(text, tone); if (sound != null) Sound.Ui(sound); else if (tone != Tone.Dim) Sound.Ui(tone == Tone.Good ? "ui_good" : "ui_bad", 0.8f);
        }
        public static void Title(string big, string small = "", float seconds = 4) { if (Instance) Instance.hud.Title(big, small, seconds); }
        /// <summary>A word that pops up where something happened.</summary>
        public static void Cheer(string text, Vector3 at, Tone tone) { if (Instance) Instance.hud.Cheer(text, at, tone); }
        public static void Hint(string text, Vector3 at) { if (Instance) Instance.hud.Hint(text, at); }

        // ================================================================================================ going places
        /// <summary>Everyone is about to leave for another scene.</summary>
        public void Depart(string scene)
        {
            MapInfo m = null; int id = 0; for (int i = 0; i < Catalog.Maps.Length; i++) if (Catalog.Maps[i].scene == scene) { m = Catalog.Maps[i]; id = i; }
            if (scene == Catalog.Park.scene) { Sound.Ui("depart", 0.9f); Travel(MapId.Sanctuary, Catalog.Park.title); return; } if (scene == Catalog.Ground.scene) { Sound.Ui("depart", 0.9f); Travel(MapId.Sandbox, Catalog.Ground.title); return; } int game = Catalog.ArenaAt(scene); if (game >= 0) { Sound.Ui("depart", 0.9f); Travel((MapId)((int)MapId.Simon + game), Catalog.Modes[(int)Catalog.PartyGames[game]].title); return; } if (m != null) Sound.Ui("depart", 0.9f); Travel(m != null ? Catalog.Trips[id] : RandomMap(), m != null ? m.title : scene == Catalog.Hall.scene ? "To the Party Room" : scene == Catalog.Lair.scene ? "To the Night House" : "Going home");
        }
        private void Away() { HuntPlan? h = session.Going; if (h.HasValue) { Sound.Ui("depart", 0.9f); Travel(h.Value.map, h.Value.mode == GameMode.Sandbox ? Catalog.Ground.title : Catalog.Modes[(int)h.Value.mode].title); } else Travel(RandomMap(), "Beyond Ape"); }
        private void Travel(MapId show, string title) { Proving.Reset(); if (Catalog.TripOf(show) < 0) show = RandomMap(); if (trip != null) StopCoroutine(trip); arriving = opened = false; wrist.Close(); vote.Close(); results.Hide(); trip = StartCoroutine(Leave(show, title)); if (slow != null) StopCoroutine(slow); slow = StartCoroutine(Slow()); }
        private IEnumerator Leave(MapId show, string title)
        {
            There = false; leaving = true; rig.fadeRate = 3; rig.fadeTo = 1; yield return new WaitForSeconds(0.42f); hud.Title("", "", 0); loading.Open(show, title, Tip); rig.Lift(); NetPlayer.ForgetAll(); leaving = false; trip = null;
        }
        private bool opened;
        private void Loaded(Scene s, LoadSceneMode mode) { if (!FindAnyObjectByType<Level>()) return; opened = true; Stay(); }
        /// <summary>In somebody else's lobby now. Going from one lobby to another opens no new scene, because this one is already there: arrive in it all the same.</summary>
        public void Joined() { if (!opened && Level.Current) { opened = true; Stay(); } }
        /// <summary>Arrive in the place that is open now, whether it is new or could not be left.</summary>
        public void Stay() { if (trip != null) StopCoroutine(trip); leaving = false; trip = StartCoroutine(Arrive()); }

        /// <summary>One step of arriving. If it goes wrong, the Console says which one, and the rest still happens: a missing reflection is no reason to leave somebody in the loading room.</summary>
        private static void Step(string what, System.Action a) { try { a(); } catch (System.Exception e) { Debug.LogError($"Beyond Ape: {what} went wrong while arriving, so it was skipped. The next message says why."); Debug.LogException(e); } }
        private static LevelMarker Spot(Level l) { var s = l.Markers("spawn"); return s[Mathf.Max(0, RoomState.Instance.MySeat - 1) % s.Count]; }
        private void Stand(Level l) { LevelMarker at = Spot(l); rig.held = false; rig.torch = false; rig.hurt = rig.spirit = rig.dazed = 0; rig.Spawn(at.transform.position, at.Yaw); Step("telling the host", () => RoomState.Instance.ArrivedRpc()); hud.Title("", "", 0); }
        private void Enter(Level l)
        {
            if (Effects.Instance) Effects.Instance.ClearAll(); rig.fade = 1; rig.fadeRate = 1.3f; rig.fadeTo = 0; There = true; arriving = false; stuck = 0; trip = null; Step("the sound of the place", () => { Sound.Space(l.Here.reverb); Sound.Moved(); }); if (phase == Phase.Vote) Step("opening the vote", Ask);
        }

        /// <summary>The lobby is there and has a place for this player.</summary>
        private static bool Seated => NetPlayer.Mine && RoomState.Instance && RoomState.Instance.Me(out _);
        private IEnumerator Arrive()
        {
            There = false; arriving = true; stuck = 0; Step("the loading room", () => { if (!loading.On) { rig.fade = rig.fadeTo = 1; loading.Open(RandomMap(), "Beyond Ape", Tip); } }); rig.Lift(); Step("forgetting the last place", NetPlayer.ForgetAll); Level l = Level.Current; loading.Progress(0.6f); yield return null;
            float give = Time.realtimeSinceStartup + 20; while (!Seated) { if (Time.realtimeSinceStartup > give) { Debug.LogWarning($"Beyond Ape: {l.name} opened but the lobby did not let you in within 20 seconds, so a new one is being made. {Progress()}"); session.Alone("That lobby didn't answer."); yield break; } yield return null; }
            Vector3 at = Spot(l).transform.position; Step("lighting the rooms", () => l.Jump(at)); Step("the reflections", () => { ReflectionCapture shine = l.probe ? l.probe.GetComponent<ReflectionCapture>() : null; if (shine) shine.Take(at + Vector3.up * 1.4f); WaterMirror pools = l.GetComponentInChildren<WaterMirror>(); if (pools) pools.Take(); }); loading.Progress(0.9f);
            for (float t = 0; t < 8 && !PhysicsWorld.Ready; t += Time.unscaledDeltaTime) yield return null; Step("checking the floor", () => PhysicsWorld.Judge(at + Vector3.up * 0.75f, l.Nav)); loading.Progress(0.95f); yield return Rehearsal.Play(l, rig.eyes.transform); if (!l) yield break; loading.Progress(1);
            yield return loading.Settle(rig.InHeadset ? 4.2f : 1.5f); if (!l) yield break; if (!Seated) { trip = StartCoroutine(Arrive()); yield break; } /* the lobby closed in the meantime, or somebody else's took its place: wait for that one */ Stand(l); yield return loading.Close(); Enter(l);
            Debug.Log($"Beyond Ape: you are in {(l.lobby ? "the lobby" : l.map.ToString())}. " + (rig.InHeadset ? $"The headset moves you. Left controller {(rig.controls[0].tracked ? "on" : "not found")}, right controller {(rig.controls[1].tracked ? "on" : "not found")}." : DeskControls.Allowed ? "The keyboard moves you: click the game picture, then W A S D and Space." : "No headset found."));
            if (!l.lobby) yield return FirstSteps(); else if (!greeted) { greeted = true; yield return FirstSteps(); yield return new WaitForSeconds(1.5f); if (There && InLobby && !InHall && !InLair && Profile.Data.games == 0) Say("Step into one of the three doors to vote on where to go."); }
            if (InHall) yield return Hall(); else if (InLair) { yield return Lair(); yield return News(); } else if (l.lobby) yield return News();
        }
        private bool toured;
        /// <summary>The first time in the Party Room: what to do here, once.</summary>
        private IEnumerator Hall()
        {
            if (toured) yield break; toured = true; yield return new WaitForSeconds(1.2f); if (There && InHall && RoomState.Instance && RoomState.Instance.Info.phase == Phase.Lobby) Title("The Party Room", $"Vote for a game at one of the machines. The code here is {RoomState.Instance.Info.code}.", 6);
        }
        private bool warned;
        /// <summary>The first time in the Night House: what to do here, once.</summary>
        private IEnumerator Lair()
        {
            if (warned) yield break; warned = true; yield return new WaitForSeconds(1.2f); if (!There || !InLair || !RoomState.Instance || RoomState.Instance.Info.phase != Phase.Lobby) yield break; Title("The Night House", $"Vote for a hunt at one of the cages and for a map on the board. Then it picks one of you. The code here is {RoomState.Instance.Info.code}.", 7); yield return new WaitForSeconds(6);
        }
        /// <summary>A monster has been unlocked since the last time in the lobby. Say so where nobody can miss it.</summary>
        private IEnumerator News()
        {
            yield return new WaitForSeconds(1); if (!There || !InLobby) yield break; string who = Profile.Unlocked(); if (who == null) yield break; Title("New monster", $"{who} {(who.Contains(" and ") ? "are" : "is")} waiting in the Night House.", 6); Sound.Ui("unlock", 1);
        }

        // ================================================================================================ never stuck
        /// <summary>
        /// Nobody may be left unable to move. A journey that stopped halfway, a grab that never let go or a view that stayed black
        /// is ended here after a few seconds, and the Console says which it was.
        /// </summary>
        private void Rescue(float dt)
        {
            RoomState r = RoomState.Instance; Level l = Level.Current; if (!l || leaving || !NetPlayer.Mine || !r || !r.Me(out PlayerRow me)) { stuck = 0; return; }
            string why = There ? rig.Blocked : arriving ? "arriving stopped halfway" : ""; bool meant = There && (me.status == Status.Escaped || r.Info.phase == Phase.Results); if (why.Length == 0 || meant) { stuck = 0; return; }
            stuck += Mathf.Min(0.1f, dt); if (stuck < (!There ? 15 : Killing.Bound(me.seat) ? 14 : 9)) return; stuck = 0; Debug.LogWarning($"Beyond Ape: you could not move because {why}, so you have been freed. " + Report());
            if (!There || !rig.Placed) { if (trip != null) StopCoroutine(trip); Step("closing the loading room", loading.Shut); Stand(l); Enter(l); } else { rig.held = false; rig.dazed = 0; Killing.Let(me.seat); rig.fadeTo = 0; rig.fade = Mathf.Min(rig.fade, 0.9f); }
            Say("You were stuck. You can move now.", Tone.Good);
        }

        private static string Floor(Vector3 head) => PhysicsWorld.Instance.Sweep(head, 0, Vector3.down * 9, 0, out SweepHit f) ? f.distance.ToString("0.00") + " m below" : "not found";
        /// <summary>The same as the report, short enough to read inside the headset.</summary>
        private string Brief()
        {
            ArmSolver s = rig.Solver; string Hand(int i) => !rig.controls[i].tracked ? "not found" : (s.hands[i].touching ? "touching" : "on") + $" {(rig.Head - rig.hands[i]).y * 100:0} cm down" + (s.hands[i].buried > 0 ? $" and {s.hands[i].buried * 100:0} under" : "");
            return $"{Version}. Floor {Floor(rig.Head)}. Left hand {Hand(0)}, right hand {Hand(1)}. {(PhysicsWorld.Backup ? "Own floors" : "Unity floors")}. Put back {rig.PutBack} times. {(rig.Blocked.Length == 0 ? "Free to move" : "Stopped: " + rig.Blocked)}.";
        }

        /// <summary>Everything that decides whether you can move, in one piece of text, for when somebody says they can't.</summary>
        public string Report()
        {
            RoomState r = RoomState.Instance; ArmSolver s = rig.Solver; var b = new System.Text.StringBuilder(); string way = rig.InHeadset ? "headset (" + UnityEngine.XR.XRSettings.loadedDeviceName + ")" : "keyboard";
            b.Append($"[Report: {Version.ToLowerInvariant()}, {SceneManager.GetActiveScene().name}, Unity {Application.unityVersion} on {Application.platform}, moved by {way}. ");
            b.Append(There ? "In the place" : loading.On ? "In the loading room" : "On the way").Append($", {(session.Busy ? "connecting" : session.InRoom ? "connected" : "not connected")}, player {(NetPlayer.Mine ? "ready" : "missing")}, room {(r ? r.Info.phase + (r.Me(out PlayerRow me) ? " " + me.status : " without you") : "missing")}, expedition {(GameDirector.Instance ? GameDirector.Instance.Running ? "running" : "not running" : "none")}. ");
            b.Append(session.Everywhere ? "Codes work from anywhere. " : session.Online ? "Signed in, but this lobby is on the Wi-Fi only. " : $"Wi-Fi only: {(session.Trouble.Length > 0 ? session.Trouble : "no reason known.")} ");
            b.Append($"Free to move: {(rig.Blocked.Length == 0 ? "yes" : "no, " + rig.Blocked)}; fade {rig.fade:0.00} to {rig.fadeTo:0}, {(rig.Grounded ? "standing" : "in the air")}, head at {rig.Head}, speed {rig.Velocity.magnitude:0.0}, moved {rig.Travelled:0.0} m for {rig.Worked:0.0} m of pushing, put back {rig.PutBack} times, floor {Floor(rig.Head)}. ");
            b.Append($"Floors and walls: {(PhysicsWorld.Backup ? "the game's own" : "Unity's")}, {PhysicsWorld.Verdict}. Clock {Time.timeScale:0.##}, last frame {Time.deltaTime * 1000:0.0} ms. {Quality.Now}. ");
            for (int i = 0; i < 2; i++) b.Append($"{(i == 0 ? "Left" : "Right")} hand {(rig.controls[i].tracked ? "tracked" : "not tracked")}, {(rig.hands[i] - rig.Head).y:0.00} from the head{(s.hands[i].touching ? ", touching" : "")}{(s.hands[i].buried > 0 ? $", {s.hands[i].buried:0.00} m under the surface" : "")}{(rig.carrying[i] ? ", carrying" : "")}. ");
            return b.Append($"Sounds like a {Sound.Room.Kind}, {Sound.Room.tail:0.0} s. Frames {1 / Mathf.Max(0.001f, Time.smoothDeltaTime):0} a second. Errors: {Faults.Text}]").ToString();
        }

        // ================================================================================================ every frame
        private void Update()
        {
            Rescue(Time.unscaledDeltaTime);
            HandControls L = rig.controls[0], R = rig.controls[1], menu = Settings.Data.leftMenu ? L : R, other = Settings.Data.leftMenu ? R : L; DeskControls desk = rig.Desk; mic.pushed = other.low || desk.talk; if (!There) return;
            Expedition.Tick(Time.deltaTime); if (Hunter.Shows) { if (menu.lowDown || desk.menuDown && !rig.InHeadset) wrist.Toggle(); return; } // a monster has no lamp and needs none
            if (L.highDown || R.highDown || desk.lampDown && !rig.InHeadset) { rig.torch = !rig.torch; gloom = -60; Sound.Ui("torch", 0.8f); } if (menu.lowDown || desk.menuDown && !rig.InHeadset) { if (!rig.InHeadset) vote.Close(); wrist.Toggle(); }
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime; Level l = Level.Current; if (l && There) { l.Follow(rig.Head, dt); Sound.Space(l.Here.reverb); Dark(dt); HighFive(); if (Effects.Instance && !l.lobby && Random.value < dt * 7) Effects.Instance.Mote(rig.Head, l.Shown(l.Here.id) + (rig.torch ? 0.7f : 0)); }
            Motion(); Air(l); if (l && There) Haunting.Tick(l, rig.Head, Sound.Room, dt);
        }

        /// <summary>Seconds spent in the dark with the lamp off; a nudge follows, a few times at most.</summary>
        private void Dark(float dt)
        {
            if (InLobby || rig.torch || nudges > 2 || !NetPlayer.Mine || NetPlayer.Mine.Row.status != Status.Alive) return; gloom = NetPlayer.Mine.body.lighting.Brightness < 0.035f ? gloom + dt : Mathf.Max(Mathf.Min(gloom, 0), gloom - dt * 2);
            if (gloom < 1.6f) return; gloom = -25; nudges++; Say($"Too dark? {ControlNames.Lamp(rig.controls[0].style)} for your chest lamp.");
        }

        private void Slap(Contact c)
        {
            on = c.surface; float body = rig.Velocity.magnitude; Footfall.Step(c.surface, c.point, c.speed, body, rig.form, true); if (c.speed > 1.6f && Effects.Instance) { if (c.speed > 4.4f) Effects.Instance.Impact(c.point, c.normal, c.surface, (c.speed - 4) * 0.12f * rig.Size); else Effects.Instance.Dust(c.point, c.normal, c.speed * 0.6f, Effects.DustOf(c.surface)); }
            if (NetPlayer.Mine) Blood.Step(ref NetPlayer.Mine.body.ink[c.hand], c.hand, c.point, c.normal, rig.handRots[c.hand] * Vector3.forward, rig.Size);
            if (GameDirector.Instance && c.speed > 1.1f && Time.time - noiseAt > 0.09f) { noiseAt = Time.time; GameDirector.Instance.NoiseRpc(c.point, Mathf.Min(0.75f, (c.speed - 0.7f) * 0.115f)); }
        }
        private void Land(float speed, Surface s)
        {
            Footfall.Land(s, rig.Head + Vector3.down * (0.45f * rig.Size), speed, rig.form); if (speed > 4.5f && Effects.Instance) Effects.Instance.Impact(rig.Head + Vector3.down * (0.6f * rig.Size), Vector3.up, s, (speed - 4) * 0.12f); if (GameDirector.Instance) GameDirector.Instance.NoiseRpc(rig.Head, Mathf.Min(0.6f, speed * 0.06f));
        }
        public static void Splash(Vector3 p, float s)
        {
            float y = WaterVolume.HeightAt(p); if (float.IsNegativeInfinity(y)) return; p.y = y; Sound.Play(s > 1.5f ? "splash_big" : "splash_small", p, Mathf.Min(1, 0.3f + s * 0.3f)); if (Effects.Instance) Effects.Instance.Splash(p, s); WaterVolume.Splash(p, s);
        }

        /// <summary>Hands sliding, wind in the ears, going in and out of water.</summary>
        private void Motion()
        {
            ArmSolver s = rig.Solver; float sl = 0; int which = 0;
            for (int i = 0; i < 2; i++)
            {
                HandState h = s.hands[i]; if (h.inWater != wet[i]) { wet[i] = h.inWater; float v = h.velocity.magnitude; if (v > 0.8f && There) Splash(h.pos, Mathf.Min(2, v * 0.25f)); }
                if (h.touching && h.slideSpeed > sl) { sl = h.slideSpeed; which = i; }
            }
            bool pushing = s.hands[0].touching || s.hands[1].touching; if (pushing) pushed = Time.time; float up = rig.Velocity.y; if (There && !pushing && Time.time - pushed < 0.09f && up > 2.3f && up - rose > -0.6f && Time.time - jumped > 0.35f) { jumped = Time.time; Footfall.Jump(on, rig.Head + Vector3.down * (0.6f * rig.Size), up, rig.form); } rose = up;
            for (int i = 0; i < 2; i++) { float v = rig.handVel[i].magnitude; if (There && v > 5.2f && !s.hands[i].touching && Time.time - swished[i] > 0.4f) { swished[i] = Time.time; Sound.Play("swish", rig.hands[i], Mathf.Min(0.5f, (v - 4) * 0.08f), rig.Size > 1.2f ? 0.7f : 1, 1, 8, 0.2f); } }
            BeastInfo form = rig.form; if (form != null && pant == null) { pants = form.breath; pant = Sound.Loop(pants, rig.Head, 0, 1.2f, 6); } if (pant != null) { pant.pos = rig.Head + rig.Forward * 0.2f; pant.gain = There ? 0.22f + Mathf.Clamp01(rig.Velocity.magnitude / 7) * 0.2f : 0; if (form == null || form.breath != pants) { pant.Stop(0.5f); pant = null; } }
            bool u = s.submerged > 0.35f; if (u != under) { under = u; if (There) Splash(rig.Head, Mathf.Min(3, 0.8f + Mathf.Abs(rig.Velocity.y) * 0.4f)); }
            if (sl > 0.7f && slide == null) slide = Sound.Loop("slide", s.hands[which].pos, 0, 1.2f, 5); if (slide != null) { slide.gain = Mathf.Min(0.5f, Mathf.Max(0, sl - 0.5f) * 0.18f); slide.rate = 0.8f + sl * 0.08f; slide.pos = s.hands[which].pos; if (sl < 0.3f) { slide.Stop(0.1f); slide = null; } }
            float fast = rig.Velocity.magnitude; if (fast > 5.5f && wind == null) wind = Sound.Loop("wind", rig.Head, 0, 1.2f, 5, 0); if (wind != null) { wind.pos = rig.Head; wind.gain = Mathf.Min(0.55f, Mathf.Max(0, fast - 5) * 0.07f); wind.rate = 0.8f + fast * 0.03f; if (fast < 4.2f) { wind.Stop(0.4f); wind = null; } }
        }

        private void HighFive()
        {
            if (Time.time - fiveAt < 0.45f) return;
            foreach (NetPlayer f in NetPlayer.All)
            {
                if (f.Local || f.Row.beast || !f.Seen || (f.Shown.head - rig.Head).sqrMagnitude > 5.8f) continue;
                for (int i = 0; i < 2; i++) for (int j = 0; j < 2; j++)
                {
                    Vector3 a = rig.hands[i], b = j == 0 ? f.Shown.left : f.Shown.right; if ((a - b).sqrMagnitude > 0.0169f || rig.handVel[i].magnitude + f.handSpeed[j] < 1.5f) continue;
                    fiveAt = Time.time; Vector3 m = (a + b) / 2; Sound.Play("slap_wall", m, 1, 1.35f); if (Effects.Instance) Effects.Instance.Sparkle(m, new Color(1, 0.8f, 0.35f)); rig.Buzz(i, 1, 0.06f); return;
                }
            }
        }

        // ================================================================================================ background sound
        /// <summary>What each kind of room sounds like.</summary>
        private static void Bed(string kind, float q)
        {
            switch (kind)
            {
                case "dark": Sound.Layer("a_dark", 0.8f * q); break; case "red": Sound.Layer("a_red", 0.8f * q); break; case "den": Sound.Layer("a_red", 0.55f * q); Sound.Layer("a_dark", 0.35f * q); break; case "shaft": Sound.Layer("a_shaft", 0.8f * q); break; case "drip": Sound.Layer("a_drip", 0.7f * q); Sound.Layer("a_dark", 0.25f * q); break;
                case "machine": Sound.Layer("a_machine", 0.6f * q); break; case "night": Sound.Layer("a_night", 0.75f * q); break; case "crater": Sound.Layer("a_boiler", 0.55f * q); Sound.Layer("a_vast", 0.45f * q); break; case "pipes": Sound.Layer("a_pipes", 0.7f * q); break; case "boiler": Sound.Layer("a_boiler", 0.8f * q); break; case "baths": { float vast = Mathf.InverseLerp(150, 1500, Sound.Room.volume); Sound.Layer("a_pool", (0.55f + 0.35f * vast) * q); Sound.Layer("a_baths", 0.30f * q); Sound.Layer("a_vast", 0.75f * vast * q); break; } case "steam": Sound.Layer("a_steam", 0.5f * q); Sound.Layer("a_pool", 0.35f * q); break;
                case "corn": Sound.Layer("a_corn", 0.9f * q); break; case "lair": Sound.Layer("a_night", 0.30f * q); Sound.Layer("a_drip", 0.28f * q); Sound.Layer("a_dark", 0.20f * q); break; case "nook": Sound.Layer("a_nook", 0.55f * q); break; case "party": Sound.Layer("a_hum", 0.22f * q); Sound.Layer("a_dark", 0.12f * q); break; case "partyquiet": Sound.Layer("a_nook", 0.40f * q); break; case "partydark": Sound.Layer("a_dark", 0.55f * q); break; case "jungle": Sound.Layer("a_jungle", 0.7f * q); break; case "lobby": Sound.Layer("a_lobby", 0.6f * q); break; case "shop": Sound.Layer("a_lobby", 0.35f * q); break; case "portal": Sound.Layer("a_lobby", 0.35f * q); Sound.Layer("a_dark", 0.22f * q); break; default: Sound.Layer("a_hum", 0.55f * q); break;
            }
        }
        private void Air(Level l)
        {
            if (loading.On) { Bed(loading.Bed, 0.8f); return; } if (!l || !There) return; float q = 1 - rig.fade; Zone z = l.Here; Bed(l.Power(z.id) < 0.4f && z.ambience is "hum" or "machine" or "boiler" ? "dark" : z.ambience, q);
            if (InHall) Sound.Layer("m_party", Radio.Playing ? 0.03f : (z.ambience == "party" ? 0.30f : z.ambience == "partydark" ? 0.10f : 0.17f) * q); else if (InLair) { Sound.Layer("m_lobby", Radio.Playing ? 0.03f : 0); Sound.Layer("m_lair", 0.34f * q); } else if (l.lobby) { bool shop = z.ambience == "shop", radio = Radio.Playing; Sound.Layer("m_lobby", z.ambience == "mine" ? 0 : radio ? 0.04f : shop ? 0 : 0.24f * q); Sound.Layer("m_shop", shop && !radio ? 0.26f * q : 0); }
            else if (ContestStage.On) Sound.Layer("m_party", (l.map == MapId.Simon ? 0.16f : l.map == MapId.Diner ? 0.12f : 0) * q);
            else Expedition.Music(q);
        }
    }
}
