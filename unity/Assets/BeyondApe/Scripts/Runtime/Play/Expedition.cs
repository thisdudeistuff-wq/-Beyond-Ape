using System;
using BeyondApe.Core;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>What an expedition or a hunt looks, sounds and feels like from where this player is standing.</summary>
    public static class Expedition
    {
        private static readonly string[] Names = { "lank", "hark", "bather" };
        private static GameDirector d; private static PropSet props; private static float liftAt, heartAt; private static Phantom phantom;
        private static PlayerRig P => PlayerRig.Instance;
        public static PropSet Props => props;
        /// <summary>Which of the three a monster is: "lank", "hark" or "bather". In the sandbox all of them can be in one place.</summary>
        public static string Who(int monster) { foreach (MonsterActor m in MonsterActor.All) if (m.State.id == monster) return Names[Mathf.Clamp((int)m.kind, 0, 2)]; return Names[d ? Mathf.Clamp((int)d.Map, 0, 2) : 0]; }
        /// <summary>In the sandbox apes that nobody is playing come and go all the time, and nobody needs a message about each of them.</summary>
        private static bool Extra(int seat) => d && d.Sandbox && RoomState.Instance.Seat(seat, out PlayerRow r) && r.stray;
        /// <summary>Numbers found on the walls so far, in order; -1 where one is missing.</summary>
        public static readonly int[] Digits = { -1, -1, -1, -1 };

        public static void Begin(GameDirector g)
        {
            d = g; liftAt = 0; Killing.Clear(); backAt = 0; dread = 0; for (int i = 0; i < 4; i++) Digits[i] = -1; g.Cued += Cue; g.GoalUpdated += Goal; g.EntityUpdated += Entity; g.EntityAdded += Added; for (int i = 0; i < g.EntityCount; i++) Note(g.EntityAt(i));
            var o = new GameObject("Puzzle Parts"); props = o.AddComponent<PropSet>(); props.Build(g); App.Instance.StartCoroutine(Opening(g)); App.Instance.StartCoroutine(TornPiece.Prepare());
        }
        private static System.Collections.IEnumerator Opening(GameDirector g)
        {
            while (!App.Instance.There) yield return null; yield return new WaitForSeconds(g.Mode == GameMode.Expedition ? 2.6f : g.Sandbox ? 1.6f : 0.6f); if (!g || !g.IsSpawned) yield break; if (g.Sandbox) { App.Title(g.Goal.title.ToString(), g.Goal.hint.ToString(), 5); yield return new WaitForSeconds(6); if (g && g.IsSpawned && App.Instance.There) App.Say("The boards on the walls bring things in. The biggest one is in Control, right here."); yield break; } if (g.Mode == GameMode.Expedition) { App.Title(g.Goal.title.ToString(), g.Goal.hint.ToString(), 6); yield break; }
            Role(out string big, out string small); App.Title(big, small, 7); Sound.Ui(Hunter.Is ? "role_beast" : "role_prey", 0.9f);
        }
        /// <summary>What this player is in the hunt, and what that means.</summary>
        public static void Role(out string big, out string small)
        {
            GameMode m = d.Mode; Hunter.Me(out PlayerRow me); string wait = $"You are loose in {Mathf.CeilToInt(Hunter.Until)} seconds.";
            if (me.beast) { big = m == GameMode.Shapeshifter ? "You are the shapeshifter" : $"You are {Catalog.Of(me.kind).The}"; small = (m == GameMode.Shapeshifter ? "You look like one of them. Drop the disguise to kill." : m == GameMode.Infection ? "Close a hand on them. Whoever you kill joins you." : m == GameMode.TwoPlayers ? "There are two of you. Close a hand on them. Leave nobody." : "Close a hand on them. Leave nobody.") + (Hunter.Until > 1 ? " " + wait : ""); return; }
            big = m == GameMode.Shapeshifter ? "One of you is not an ape" : m == GameMode.TwoPlayers ? "Two of them are coming" : m == GameMode.Infection ? "Do not let them touch you" : Foe(out BeastInfo foe) ? $"{foe.The} is hunting you" : "It used to be one of you"; small = m == GameMode.Infection ? "Whoever dies gets up again on their side. Last three minutes." : m == GameMode.Shapeshifter ? "Hold your lamp on their eyes. If they shine, hit it. Find amber to call the lift." : m == GameMode.OnePlayer && Foe(out BeastInfo it) ? it.weak + ". Find amber to call the lift." : "Run. Find amber to call the lift.";
        }
        /// <summary>The monster everybody is running from.</summary>
        private static bool Foe(out BeastInfo b) { b = null; RoomState r = RoomState.Instance; for (int i = 0; i < r.Count; i++) if (r.Row(i).beast) { b = Catalog.Of(r.Row(i).kind); return true; } return false; }
        /// <summary>What to do right now, told from this player's side.</summary>
        public static void Goal(out string title, out string hint)
        {
            title = d.Goal.title.ToString(); hint = d.Goal.hint.ToString(); if (d.Mode == GameMode.Expedition || d.Sandbox || !Hunter.Is) return; int left = Left; string who = left == 1 ? "One is left." : left + " are left.";
            if (d.Goal.stage == 2) { title = "Guard the lift"; hint = who + " The doors are open."; } else if (d.Goal.stage == 1) { title = "The lift is coming"; hint = who + " They have to go there."; } else { title = d.Mode == GameMode.Infection ? "Turn them all" : "Hunt them down"; hint = d.Goal.total > 0 ? $"{who} They have {d.Goal.done} of {d.Goal.total} pieces of amber." : who; }
        }
        /// <summary>Apes that are still alive.</summary>
        public static int Left { get { int n = 0; RoomState r = RoomState.Instance; for (int i = 0; r && i < r.Count; i++) if (!r.Row(i).beast && r.Row(i).status is Status.Alive or Status.Dead) n++; return n; } }
        public static void End() { if (props) UnityEngine.Object.Destroy(props.gameObject); props = null; d = null; if (phantom) UnityEngine.Object.Destroy(phantom.gameObject); Killing.Clear(); backAt = 0; if (P) { P.held = false; P.spirit = 0; P.carrying[0] = P.carrying[1] = false; } }

        private static void Note(EntityNet e) { if (e.kind == EntityKind.Digit && e.state == 1 && e.index >= 0 && e.index < 4) Digits[e.index] = e.value; }
        private static void Entity(EntityNet e)
        {
            Note(e); if (e.kind == EntityKind.Tape && e.state != 0) { Catalog.Tape t = Catalog.Tapes[Mathf.Clamp(e.value, 0, Catalog.Tapes.Length - 1)]; Sound.Ui("tape_get", 0.8f); App.Title(t.title, t.text, 9); }
        }
        private static void Goal(GoalNet was, GoalNet now)
        {
            if (was.title != now.title) { Goal(out string t, out string h); App.Title(t, h, 5.5f); Sound.Ui("ui_info", 0.8f); } else if (now.done > was.done) Sound.Ui("ui_good", 0.6f);
        }

        // ================================================================================================ being caught
        private static float backAt, dread; private static Vector3 fellAt;
        /// <summary>Seconds until this player lives again by themselves. 0 when they will not, or do not need to.</summary>
        public static float BackIn => backAt > 0 ? Mathf.Max(0, backAt - Time.time) : 0;
        private static string Name(int seat) => RoomState.Instance.NameOf(seat);
        private static bool Me(int seat) => seat != 0 && seat == RoomState.Instance.MySeat;

        private static void Added(EntityNet e) { if (props) props.Add(e); }
        /// <summary>Something has closed its hands on somebody, or closed a second one.</summary>
        public static void Held(int seat, int monster, int beast, Grip l, Grip r)
        {
            bool again = held.TryGetValue(seat, out float since) && Time.time - since < 6 && Killing.By(beast, out _, out _); Killing.Hold(seat, monster, beast, l, r); if (again) return; held[seat] = Time.time; bool soft = Settings.Data.softScares; string who = beast > 0 ? NetPlayer.BySeat(beast)?.Form?.roar ?? "beast_roar" : Who(monster) + "_grab"; NetPlayer b = beast > 0 ? NetPlayer.BySeat(beast) : null, v = NetPlayer.BySeat(seat); Vector3 p = b && b.Seen ? b.Shown.head : v && v.HasShown ? v.Shown.head : P.Head;
            if (Me(seat)) { P.held = true; P.hurt = 1; props.DropAll(); App.Instance.wrist.Close(); Sound.Play(who, p, soft ? 0.3f : 1, 1, 3); P.Buzz(1, 0.4f); return; }
            Sound.Play(who, p, soft ? 0.35f : 0.9f, 1, 2, 45); if (Hunter.Is) { if (Me(beast)) P.Buzz(1, 0.3f); } else if (!Extra(seat)) App.Say($"{Name(seat)} has been grabbed. Hit it!", Tone.Bad);
        }
        private static readonly System.Collections.Generic.Dictionary<int, float> held = new System.Collections.Generic.Dictionary<int, float>();
        public static void Saved(int seat, int by)
        {
            Killing.Let(seat); held.Remove(seat); if (Me(seat)) { P.held = false; P.fadeTo = 0; P.hurt = 0.2f; App.Say(by != 0 ? $"{Name(by)} got it off you. Run." : "It let go. Run.", Tone.Good); } else if (Me(by)) App.Say($"You saved {Name(seat)}", Tone.Good); else if (!Hunter.Is && !Extra(seat)) App.Say($"{Name(seat)} got away", Tone.Good); if (Me(seat) || !Extra(seat)) Sound.Ui("freed", 1);
        }
        /// <summary>They were thrown, and they got away with it.</summary>
        public static void Landed(int seat, float speed) { Killing.Land(seat, speed); held.Remove(seat); if (Me(seat)) { P.held = false; P.fadeTo = 0; App.Say(speed > Toss.Hurts ? "That hurt. Once more and you will not get up." : "You are still alive. Run.", Tone.Bad); } }
        public static void Died(int seat, Vector3 at, float back)
        {
            Killing.End(seat, at); held.Remove(seat); if (!Me(seat)) { bool far = (P.Head - at).magnitude > 18; if (far) Sound.Play("scream" + seat % 3, at, 0.5f, 0.9f, 10, 90); if (!Extra(seat)) App.Say(Hunter.Is ? $"{Name(seat)} is dead" : back > 0 && d.Mode != GameMode.Infection ? $"{Name(seat)} is dead. Touch what is left to call them back." : $"{Name(seat)} is dead", Hunter.Is ? Tone.Good : Tone.Bad); return; }
            if (!d.Sandbox) Profile.Data.caught++; fellAt = at; backAt = back > 0 ? Time.time + back : 0; App.Instance.StartCoroutine(After(at, back));
        }
        /// <summary>Darkness, and then your own remains, seen from outside.</summary>
        private static System.Collections.IEnumerator After(Vector3 at, float back)
        {
            GameDirector g = d; P.fade = P.fadeTo = 1; bool rises = g.Mode == GameMode.Infection; yield return new WaitForSeconds(rises ? 0.7f : 1.5f); if (g != d || !P) yield break; if (RoomState.Instance.Me(out PlayerRow me) && me.status == Status.Alive) yield break;
            float yaw = P.Heading; Vector3 away = Angle.Forward(yaw) * -1.35f, from = at + Vector3.up * 0.85f; if (PhysicsWorld.Instance.Sweep(from, 0.16f, away, 0.02f, out SweepHit h)) away = away.normalized * Mathf.Max(0, h.distance - 0.05f); P.held = false; P.spirit = 1; P.Teleport(from + away, yaw); P.hurt = 0; P.fade = 1; P.fadeRate = 0.7f; P.fadeTo = 0;
            App.Title(rises ? "Something is wrong" : "You died", rises ? "It is getting into you." : g.Sandbox ? "Nobody is counting." : back > 0 ? RoomState.Instance.Count > 1 ? "A friend can call you back by touching what is left of you. Otherwise it takes a while." : "You are not finished yet." : "Nothing can see you now. Follow the others, or leave from your menu.", rises ? 2.4f : g.Sandbox ? 1.8f : 6);
        }
        public static void Returned(int seat, int by, Vector3 head, float yaw)
        {
            Killing.Let(seat);
            if (!Me(seat)) { if (d.Mode == GameMode.Infection) App.Say($"{Name(seat)} is one of them now", Hunter.Is ? Tone.Good : Tone.Bad); else if (Me(by)) App.Say($"You called {Name(seat)} back", Tone.Good); else if (by != 0) App.Say($"{Name(seat)} is back", Tone.Good); return; }
            backAt = 0; P.held = false; P.spirit = 0; P.hurt = 0; P.Teleport(head, yaw); P.fade = 1; P.fadeRate = 1.1f; P.fadeTo = 0; NetPlayer.Mine?.body.Snap(); if (d.Mode == GameMode.Infection) { Role(out string big, out string small); App.Title(big, small, 5); Sound.Ui("role_beast", 0.8f); return; }
            Sound.Ui("return", 1); if (d.Sandbox) return; App.Say(by != 0 ? $"{Name(by)} called you back" : "You're back. Stay close to the others.", Tone.Good);
        }
        public static void Escaped(int seat) { if (Me(seat)) P.fadeTo = 1; else if (d.Mode != GameMode.Expedition) App.Say($"{Name(seat)} got out", Hunter.Is ? Tone.Bad : Tone.Good); }

        /// <summary>Every frame while a round is on.</summary>
        private static float tidy;
        public static void Tick(float dt)
        {
            if (tidy > 0 && (tidy -= dt) <= 0 && Blood.Instance) Blood.Instance.ClearAll(); // what the last pieces dripped on their way out
            if (!d) return; Killing.Tick(dt); if (!RoomState.Instance || !RoomState.Instance.Me(out PlayerRow me)) return; if (dread > 0) { dread -= dt; P.torch = false; }
            if (me.status == Status.Dead && P.spirit > 0) App.Hint(backAt > 0 && d.Mode != GameMode.Infection ? $"You return in {Mathf.CeilToInt(BackIn)}" : "This was you", fellAt + Vector3.up * 0.75f);
            if (me.status is Status.Dead or Status.Out && !P.held && P.spirit == 0 && P.fade < 0.5f) P.spirit = 1;
        }

        // ================================================================================================ events
        private static void At(string id, Vector3 p, float gain = 0.9f, float max = 30, float near = 1.4f) => Sound.Play(id, p, gain, 1, near, max);
        private static void Cue(Fx k, Vector3 p, int n, int zone, int about)
        {
            int kind = Mathf.Clamp(n, 0, 2), me = RoomState.Instance.MySeat; bool mine = about != 0 && about == me, soft = Settings.Data.softScares, here = Level.Current && Level.Current.Here.id == zone; Effects fx = Effects.Instance;
            switch (k)
            {
                case Fx.Shatter: At("shatter", p, 1, 40, 2); fx.Shatter(p); break; case Fx.Clunk: At("clunk", p, Mathf.Min(1, n / 60f)); break; case Fx.Insert: At("insert", p, 1); fx.Sparks(p, 12); break; case Fx.Ready: At("ready", p, 1, 40, 3); break; case Fx.PowerUp: Sound.Ui("powerup", 1.4f); break;
                case Fx.Key: At("keytone" + n, p, 0.7f, 18); props.Keyed(n); break; case Fx.Denied: At("denied", p, 0.9f, 34, 2); break; case Fx.Valve: At("valve_done", p, 1, 34, 2); break;
                case Fx.Burst: At("burst", p, 1, 50, 3); for (int i = 0; i < 26; i++) fx.Steam(p, new Vector3(UnityEngine.Random.value - 0.5f, UnityEngine.Random.value * 0.6f, UnityEngine.Random.value - 0.5f) * 2, 1, 0.5f); break;
                case Fx.Lever: At("lever", p, 1, 40, 2); break; case Fx.Release: At("release", p, 1, 40, 2); break; case Fx.Tone: At("tone" + n, p, 0.95f, 40, 3); props.Tone(n); break; case Fx.Chime: At("chime", p, 0.9f, 40, 3); break; case Fx.Drain: At("drain", p, 1, 60, 6); break;
                case Fx.YourTurn: Sound.Ui("yourturn", 1.1f); App.Title("Your turn", "Press the same tiles in the same order.", 2.2f); break;
                case Fx.Lift: liftAt = Time.time; At("lift", p, 1, 60, 5); App.Say($"The lift arrives in {n} seconds"); break; case Fx.Doors: At("doors", p, 1, 60, 4); Sound.Ui("bell", 0.7f); break;
                case Fx.Departing: App.Say($"The lift leaves in {n} seconds", n < 5 ? Tone.Good : Tone.Bad); if (n < 5) At("lift", p, 1, 40, 4); break; case Fx.Scald: At("scald", p, 0.8f); if (mine) { P.hurt = 0.55f; P.Buzz(0.8f, 0.2f); } break;
                case Fx.Arrive: Sound.Play("arrive" + kind, p, soft ? 0.5f : 1, 1, 9, 90, 1); break; case Fx.Flicker: Level.Current.Flicker(zone, 0.5f + (n > 0 ? n : 2) * 0.35f); if (here) Sound.Ui("fuse_buzz", 1); break;
                case Fx.Blackout: if (here) { Sound.Ui("blackout", 1.2f); App.Say("The lights have gone out here", Tone.Bad); } break; case Fx.Relight: if (here) Sound.Ui("relight", 1); break; case Fx.Whisper: Sound.Play("whisper", p, soft ? 0.4f : 0.95f, 1, 1, 30, 0.2f); break;
                case Fx.Phantom: Appear(n, p); break; case Fx.Knock: At("knock", p, 0.9f, 40, 2.4f); break; case Fx.Drag: At("drag", p, 0.9f, 40, 2.4f); break; case Fx.Footsteps: At("footsteps", p, 0.9f, 40, 2.4f); break; case Fx.Phone: At("phone", p, 0.9f, 40, 2.4f); break; case Fx.Groan: At("groan", p, 0.9f, 40, 2.4f); break;
                case Fx.Splash: At("splash_big", p, 0.8f, 40, 2.4f); fx.Splash(p, 3); WaterVolume.Splash(p, 2); break; case Fx.Tannoy: Sound.Play("tannoy" + n, p, 0.8f, 1, 6, 60, 1); break;
                case Fx.Notice: At(kind == 0 ? "lank_notice" : kind == 1 ? "hark_listen" : "bather_freeze", p, 0.95f, 34, 2); break; case Fx.Withdraw: At(kind == 0 ? "lank_withdraw" : "hiss", p, 0.8f); break; case Fx.Charge: At(kind == 0 ? "lank_charge" : kind == 1 ? "hark_screech" : "bather_freeze", p, soft ? 0.5f : 1, 60, 4); break;
                case Fx.Lost: At(kind == 0 ? "lank_lost" : "hark_listen", p, 0.8f); break; case Fx.Screech: At("hark_screech", p, soft ? 0.5f : 1, 60, 4); break; case Fx.Listen: At("hark_listen", p, 0.95f, 30, 2); break;
                case Fx.Slam: At("hark_slam", p, 1, 45, 3); fx.Impact(p, Vector3.up, Footfall.Under(p + Vector3.up * 0.4f, p), 1); if ((p - P.Head).sqrMagnitude < 64) P.Buzz(0.5f, 0.09f); break; case Fx.Freeze: At("bather_freeze", p, 0.8f, 26, 1.6f); break; case Fx.Stun: At("stun", p, 0.95f, 40, 2.4f); if (mine) { P.Buzz(1, 0.5f); P.hurt = 0.7f; P.dazed = 3.6f; App.Say("You were hit. Wait for it to pass.", Tone.Bad); } break; case Fx.Smack: At("smack", p, 1, 34, 2); fx.Flesh(p, (p - P.Head).normalized, 1); break;
                case Fx.Loose: Hunter.Loose(d); Sound.Play("loose", p, soft ? 0.5f : 1, 1, 14, 120, 0.6f); if (Hunter.Is) App.Title("Hunt", "", 1.6f); else if (about != 0) App.Say("It is loose", Tone.Bad); else App.Say("One of you has stopped pretending inside", Tone.Bad); break;
                case Fx.Howl: Sound.Play("howl", p, soft ? 0.6f : 1.1f, 1, 9, 110, 0.5f); if (Hunter.Shows && (mine || d.Mode == GameMode.TwoPlayers || d.Mode == GameMode.Infection)) Hunter.Instance.Sense(n); if (!Hunter.Is && (p - P.Head).magnitude < 30) { P.Buzz(0.5f, 0.5f); P.hurt = Mathf.Max(P.hurt, 0.25f); } break;
                case Fx.Leap: BeastKind leaper = (BeastKind)Mathf.Clamp(n, 0, Catalog.Beasts.Length - 1); At(Catalog.Of(leaper).leap, p, leaper == BeastKind.Skulk ? 0.6f : 1, leaper == BeastKind.Skulk ? 18 : 40, 2.6f); if (mine) Hunter.Instance.Leap(leaper); fx.Impact(p + Vector3.down, Vector3.up, Footfall.Under(p, p + Vector3.down * 0.9f), 0.8f); break;
                case Fx.Dread: At("dread", p, soft ? 0.6f : 1, 45, 4); fx.Smoke(p, 26, 2.4f); if (!Hunter.Is && (p - P.Head).magnitude < 16) { if (P.torch) App.Say("Your lamp has died", Tone.Bad); dread = n; Sound.Ui("whisper", soft ? 0.2f : 0.6f); } break;
                case Fx.Mask: if (mine) App.Say("You look like one of them again"); break;
                case Fx.Reveal: NetPlayer.BySeat(about)?.Startle(); At("reveal", p, soft ? 0.5f : 1, 50, 3); break;
                case Fx.Eyes: NetPlayer.BySeat(about)?.Shine(n); At("eyes", p, 0.9f, 18, 1.4f); if (mine) App.Say("Your eyes are shining. Get away from the light.", Tone.Bad); break;
                case Fx.Vanish: NetPlayer.BySeat(about)?.Vanish(n); At("vanish", p, 0.8f, 16, 1.6f); fx.Smoke(p + Vector3.down * 0.3f, 12, 1.2f); if (mine) App.Say("They can hardly see you"); break;
                case Fx.Appear: NetPlayer.BySeat(about)?.Vanish(0); At("appear", p, 0.8f, 20, 1.6f); if (mine) App.Say("You can be seen again"); break;
                case Fx.Murmur: // only the Skulk and the one it found are told
                    if (mine) { Sound.Play("murmur", P.Head - P.Forward * 0.55f + Vector3.up * 0.05f, soft ? 0.5f : 1.1f, 1, 1.2f, 20, 0.2f); P.Buzz(0.35f, 0.5f); P.hurt = Mathf.Max(P.hurt, 0.3f); App.Say("It knows where you are", Tone.Bad); }
                    else if (Hunter.Instance) { Hunter.Instance.Know(about, n); Sound.Ui("murmur", 0.6f); App.Say($"{Name(about)} is {Mathf.RoundToInt((p - P.Head).magnitude)} metres away", Tone.Good); }
                    break;
                case Fx.Quake:
                    Sound.Play("quake", p, soft ? 0.7f : 1.25f, 1, 7, 85, 0.6f); Surface ground = Footfall.Under(p + Vector3.up * 0.6f, p + Vector3.up * 0.1f); fx.Impact(p, Vector3.up, ground, 1); for (int i = 0; i < 14; i++) { Vector3 way = Angle.Forward(i * Mathf.PI / 7); fx.Dust(p + way * 1.1f + Vector3.up * 0.1f, (way + Vector3.up * 0.35f).normalized, 3.4f, Effects.DustOf(ground)); }
                    float off = (p - P.Head).magnitude; if (off < 18) P.Buzz(1 - off / 24, 0.35f); if (off < 12 && !mine) P.Jolt(Vector3.down); Level.Current.Flicker(Level.Current.Nav.ZoneAt(p + Vector3.up), 0.6f);
                    if (Hunter.Shows && (mine || d.Mode is GameMode.TwoPlayers or GameMode.Infection)) foreach (NetPlayer q in NetPlayer.All) if (q.HasShown && !q.Row.beast && (q.Shown.head - p).magnitude < 14) Hunter.Instance.Know(q.Seat, 4);
                    break;
                case Fx.Shaken: float hard = n / 100f; Vector3 from = P.Head - p; from.y = 0; from = from.sqrMagnitude < 0.01f ? P.Forward : from.normalized; P.Throw(from * (4.6f * hard) + Vector3.up * (3.4f * hard)); P.dazed = 0.45f + hard; P.hurt = Mathf.Max(P.hurt, 0.5f); P.Buzz(1, 0.4f); Sound.Ui("shaken", 0.9f); App.Say("The ground threw you. Get up and run.", Tone.Bad); break;
                case Fx.Rage: NetPlayer.BySeat(about)?.Rage(n); Sound.Play("rage", p, soft ? 0.6f : 1.2f, 1, 8, 90, 0.5f); if (mine) { App.Title("Rage", "Nothing can make you let go.", 1.8f); P.Buzz(1, 0.6f); } else if (!Hunter.Is && (p - P.Head).magnitude < 26) { P.Buzz(0.5f, 0.5f); App.Say("It is raging. Hitting it will not help.", Tone.Bad); } break;
                case Fx.Shrug: At("shrug", p, 1, 34, 2.4f); if (mine) P.Buzz(0.8f, 0.2f); if (n == 0) { if (mine) App.Say("One more hit and you will let go", Tone.Bad); else if (!Hunter.Is && (p - P.Head).magnitude < 14) App.Say("It hardly noticed. Hit it again!", Tone.Bad); } break;
                case Fx.Bowl: At("slam_body", p, 0.9f, 34, 2); fx.Flesh(p, Vector3.up, 1); if (Blood.Instance && !soft) Blood.Instance.Burst(p, Vector3.up, 8, 1.4f); break;
                case Fx.Pelt: At("splat" + UnityEngine.Random.Range(0, 3), p, 1, 30, 2); if (Blood.Instance && !soft) { Blood.Instance.Burst(p, (p - P.Head).normalized * 1.2f + Vector3.up, 14, 1.8f); Blood.Instance.Splash(p, Vector3.down, 4, 1); } if (mine) { P.Buzz(1, 0.15f); P.hurt = Mathf.Max(P.hurt, 0.3f); if (Gore.OnView) P.spatter = Mathf.Max(P.spatter, 0.8f); } break;
                case Fx.Feat: Cheer((Feat)(n >> 8), n & 255, p); break;
                case Fx.Turn: if (!mine) break; Hunter.Me(out PlayerRow now); if (n == 0) { App.Say("You are an ape again", Tone.Good); break; } BeastInfo form = Catalog.Beasts[Mathf.Clamp(n - 1, 0, Catalog.Beasts.Length - 1)]; App.Title("You are " + form.The, "Close a hand on somebody. Squeeze, swing and let go to throw them.", 5); Sound.Ui("role_beast", 0.7f); break;
                case Fx.Press: PressRam.Instance?.Go(); break; case Fx.Cannon: CannonPart.Instance?.Fire(p, n); break; case Fx.Pad: if (n >= 0 && n < LaunchPad.All.Count) foreach (LaunchPad pad in LaunchPad.All) if (pad.index == n) pad.Kick(); break;
                case Fx.Blast: P.Throw(CannonPart.Instance ? CannonPart.Instance.Way * (n / 10f) : Vector3.up * 6); P.dazed = 0.35f; P.hurt = 0.4f; P.Buzz(1, 0.5f); App.Say("You are the cannonball", Tone.Good); break;
                case Fx.PopIn: At("popin", p, n > 0 ? 1 : 0.7f, 26, 2); fx.Smoke(p + Vector3.up * (n > 0 ? 0.9f : 0.5f), n > 0 ? 26 : 12, 1.3f); break; case Fx.PopOut: At("vanish", p, 0.6f, 20, 1.6f); fx.Smoke(p, n > 0 ? 24 : 12, 1.2f); break;
                case Fx.Full: App.Say(n == 0 ? $"{Game.MostMonsters} monsters at once is all this place can take" : "All twelve places are taken. Send somebody away first", Tone.Bad); break;
                case Fx.Switch: Sound.Play("lever", p, 0.5f, 1.2f, 3, 30); App.Say(Switches[Mathf.Clamp(n, 0, Switches.Length - 1)], n % 2 == 1 ? Tone.Good : Tone.Dim); break;
                case Fx.Tidy: fx.ClearAll(); tidy = 0.8f; foreach (NetPlayer q in NetPlayer.All) { q.body.gore = Vector4.zero; q.body.ink[0] = q.body.ink[1] = 0; } P.spatter = 0; PressRam.Instance?.Wipe(); Sound.Ui("ui_good", 0.8f); break;
                case Fx.Rise: At("rise", p, soft ? 0.5f : 1, 45, 3); fx.Smoke(p + Vector3.up * 0.4f, 20, 1.6f); break;
            }
        }
        /// <summary>What the switches of the sandbox say, off and on, in the order of SandFlag.</summary>
        private static readonly string[] Switches = { "Everything moves again", "Everything holds still", "Normal speed", "Slow motion", "Normal gravity", "Low gravity", "The lights are back", "Lights out", "Powers take their time again", "Powers are ready at once", "The dead stay dead", "The dead are replaced" };
        /// <summary>Somebody did something worth shouting about, and only they hear it.</summary>
        private static void Cheer(Feat f, int n, Vector3 p)
        {
            string text = f switch { Feat.Throw => n + " metres", Feat.Splat => n >= 13 ? "Paste" : n >= 10 ? "Splat" : "Crunch", Feat.Bowling => n == 1 ? "Knocked down" : n == 2 ? "Two down" : "Strike", Feat.Double => "Double kill", Feat.Parts => "Spare parts", _ => "Rescue" }; App.Cheer(text, p + Vector3.up * 0.55f, f is Feat.Splat or Feat.Double ? Tone.Bad : Tone.Dim); Sound.Ui(f is Feat.Bowling or Feat.Double ? "cheer1" : "cheer0", 0.7f, 1 + 0.06f * Mathf.Min(6, n));
        }
        /// <summary>A glimpse of something at the end of a corridor that is gone when you look properly. Only the player it was meant for sees it.</summary>
        private static void Appear(int kind, Vector3 at) { if (phantom) UnityEngine.Object.Destroy(phantom.gameObject); phantom = UnityEngine.Object.Instantiate(Library.Active.Prop("phantom_" + Names[Mathf.Clamp(kind, 0, 2)]), at, Quaternion.identity).GetComponent<Phantom>(); }

        // ================================================================================================ music that knows how close it is
        public static void Music(float q)
        {
            if (!d || !P) return; float near = 99, chased = 0; int me = RoomState.Instance ? RoomState.Instance.MySeat : 0;
            bool safe = d.Ghost(me); if (safe) return; if (d.Mode != GameMode.Expedition && !Hunter.Is) foreach (NetPlayer m in NetPlayer.All) if (!m.Local && m.HasShown && m.Row.Shows) { float r = Vector3.Distance(m.Shown.head, P.Head); near = Mathf.Min(near, r); if (r < 13) chased = Mathf.Max(chased, r < 7 ? 1 : 0.5f); }
            foreach (MonsterActor m in MonsterActor.All) { if (m.Hidden) continue; float r = Vector3.Distance(m.transform.position, P.Head); near = Mathf.Min(near, r); if (m.State.state == MonsterState.Chase) chased = Mathf.Max(chased, m.State.target == me ? 1 : r < 14 ? 0.45f : 0); }
            bool hold = liftAt > 0 && props && !props.DoorsOpen; Sound.Layer("m_tension", Mathf.Clamp01((18 - near) / 14) * 0.7f * (1 - chased) * q); Sound.Layer("m_chase", chased * 0.75f * q); if (hold && chased == 0) Sound.Layer("m_hold", 0.5f * q);
            if (near < 11 && Time.time > heartAt && RoomState.Instance && RoomState.Instance.Info.phase == Phase.Game) { float k = 1 - near / 11; heartAt = Time.time + 1.15f - k * 0.55f; Sound.Ui("heart", 0.35f + k * 1.05f); }
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Clear() { d = null; props = null; phantom = null; liftAt = heartAt = backAt = dread = 0; }
    }
}
