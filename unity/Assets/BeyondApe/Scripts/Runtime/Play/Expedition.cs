using System;
using BeyondApe.Core;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>What an expedition looks, sounds and feels like from where this player is standing.</summary>
    public static class Expedition
    {
        private static readonly string[] Names = { "lank", "hark", "bather" };
        private static GameDirector d; private static PropSet props; private static float liftAt, heartAt; private static Phantom phantom;
        private static PlayerRig P => PlayerRig.Instance;
        public static PropSet Props => props;
        /// <summary>Numbers found on the walls so far, in order; -1 where one is missing.</summary>
        public static readonly int[] Digits = { -1, -1, -1, -1 };

        public static void Begin(GameDirector g)
        {
            d = g; liftAt = 0; for (int i = 0; i < 4; i++) Digits[i] = -1; g.Cued += Cue; g.GoalUpdated += Goal; g.EntityUpdated += Entity; for (int i = 0; i < g.EntityCount; i++) Note(g.EntityAt(i));
            var o = new GameObject("Puzzle Parts"); props = o.AddComponent<PropSet>(); props.Build(g); App.Instance.StartCoroutine(Opening(g));
        }
        private static System.Collections.IEnumerator Opening(GameDirector g) { while (!App.Instance.There) yield return null; yield return new WaitForSeconds(2.6f); if (g && g.IsSpawned) App.Title(g.Goal.title.ToString(), g.Goal.hint.ToString(), 6); }
        public static void End() { if (props) UnityEngine.Object.Destroy(props.gameObject); props = null; d = null; if (phantom) UnityEngine.Object.Destroy(phantom.gameObject); if (P) { P.held = false; P.carrying[0] = P.carrying[1] = false; } }

        private static void Note(EntityNet e) { if (e.kind == EntityKind.Digit && e.state == 1 && e.index >= 0 && e.index < 4) Digits[e.index] = e.value; }
        private static void Entity(EntityNet e)
        {
            Note(e); if (e.kind == EntityKind.Tape && e.state != 0) { Catalog.Tape t = Catalog.Tapes[Mathf.Clamp(e.value, 0, Catalog.Tapes.Length - 1)]; Sound.Ui("tape_get", 0.8f); App.Title(t.title, t.text, 9); }
        }
        private static void Goal(GoalNet was, GoalNet now)
        {
            if (was.title != now.title) { App.Title(now.title.ToString(), now.hint.ToString(), 5.5f); Sound.Ui("ui_info", 0.8f); } else if (now.done > was.done) Sound.Ui("ui_good", 0.6f);
        }

        // ================================================================================================ being caught
        public static void Caged(Vector3 head, float yaw)
        {
            P.held = false; P.Teleport(head, P.Heading); P.fade = 1; P.fadeTo = 0; P.fadeRate = 0.8f; NetPlayer.Mine?.body.Snap(); Sound.Play("cage_shut", head, 0.9f);
            App.Title("Caged", RoomState.Instance.Count > 1 ? "A teammate can open it from outside. Call out to them." : "The latch is loose. It will give in a few seconds.", 6);
        }
        public static void Caught(int seat)
        {
            bool soft = Settings.Data.softScares; if (seat == RoomState.Instance.MySeat) { Sound.Ui("caught", soft ? 0.5f : 1.2f); P.fadeTo = 1; P.fadeRate = 6; } else { App.Say($"{RoomState.Instance.NameOf(seat)} was taken to the cage", Tone.Bad); Sound.Ui("caught", 0.5f, 1.2f); }
        }
        public static void Freed(int seat, int by)
        {
            int me = RoomState.Instance.MySeat; string n = RoomState.Instance.NameOf(seat); if (seat == me) { P.held = false; P.fadeTo = 0; P.hurt = 0; App.Say(by != 0 && by != me ? $"{RoomState.Instance.NameOf(by)} got you out" : "You're free. Move.", Tone.Good); } else App.Say(by == me ? $"You freed {n}" : $"{n} is free", Tone.Good); Sound.Ui("freed", 1);
        }
        public static void Escaped(int seat) { if (seat == RoomState.Instance.MySeat) P.fadeTo = 1; }
        /// <summary>Caught three times: drift through the place unseen until the others are done.</summary>
        public static void Retired()
        {
            LevelMarker cage = Level.Current.One("cage"); P.held = false; P.Teleport(cage.transform.position + new Vector3(0, 0.8f, 0) - cage.transform.forward * 1.6f, P.Heading); P.fade = 1; P.fadeTo = 0; P.fadeRate = 0.8f;
            App.Title("You're a ghost now", "Three times is enough. Nothing can see you. Follow the others, or leave from your menu.", 7);
        }

        // ================================================================================================ events
        private static void At(string id, Vector3 p, float gain = 0.9f, float max = 30, float near = 1.4f) => Sound.Play(id, p, gain, 1, near, max);
        private static void Cue(Fx k, Vector3 p, int n, int zone, int about)
        {
            int kind = (int)d.Map, me = RoomState.Instance.MySeat; bool mine = about != 0 && about == me, soft = Settings.Data.softScares, here = Level.Current && Level.Current.Here.id == zone; string who = Names[kind]; Effects fx = Effects.Instance;
            switch (k)
            {
                case Fx.Grab:
                    if (mine) { P.held = true; P.hurt = 1; props.DropAll(); App.Instance.wrist.Close(); Sound.Play(who + "_grab", p, soft ? 0.3f : 1, 1, 3); P.Buzz(1, 0.4f); }
                    else { Sound.Play(who + "_grab", p, soft ? 0.35f : 0.9f, 1, 2, 45); App.Say($"{RoomState.Instance.NameOf(about)} has been grabbed. Hit it!", Tone.Bad); } break;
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
                case Fx.Slam: At("hark_slam", p, 1, 45, 3); fx.Dust(p, Vector3.up, 5, Effects.DustOf(Surface.Concrete)); if ((p - P.Head).sqrMagnitude < 64) P.Buzz(0.5f, 0.09f); break; case Fx.Freeze: At("bather_freeze", p, 0.8f, 26, 1.6f); break; case Fx.Stun: At("stun", p, 0.95f, 40, 2.4f); break; case Fx.Smack: At("smack", p, 1, 34, 2); fx.Sparks(p, 8); break;
            }
        }
        /// <summary>A glimpse of something at the end of a corridor that is gone when you look properly. Only the player it was meant for sees it.</summary>
        private static void Appear(int kind, Vector3 at) { if (phantom) UnityEngine.Object.Destroy(phantom.gameObject); phantom = UnityEngine.Object.Instantiate(Library.Active.Prop("phantom_" + Names[Mathf.Clamp(kind, 0, 2)]), at, Quaternion.identity).GetComponent<Phantom>(); }

        // ================================================================================================ music that knows how close it is
        public static void Music(float q)
        {
            if (!d || !P) return; float near = 99, chased = 0; int me = RoomState.Instance ? RoomState.Instance.MySeat : 0;
            foreach (MonsterActor m in MonsterActor.All) { if (m.Hidden) continue; float r = Vector3.Distance(m.transform.position, P.Head); near = Mathf.Min(near, r); if (m.State.state == MonsterState.Chase) chased = Mathf.Max(chased, m.State.target == me ? 1 : r < 14 ? 0.45f : 0); }
            bool hold = liftAt > 0 && props && !props.DoorsOpen; Sound.Layer("m_tension", Mathf.Clamp01((18 - near) / 14) * 0.7f * (1 - chased) * q); Sound.Layer("m_chase", chased * 0.75f * q); if (hold && chased == 0) Sound.Layer("m_hold", 0.5f * q);
            if (near < 11 && Time.time > heartAt && RoomState.Instance && RoomState.Instance.Info.phase == Phase.Game) { float k = 1 - near / 11; heartAt = Time.time + 1.15f - k * 0.55f; Sound.Ui("heart", 0.35f + k * 1.05f); }
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Clear() { d = null; props = null; phantom = null; liftAt = heartAt = 0; }
    }
}
