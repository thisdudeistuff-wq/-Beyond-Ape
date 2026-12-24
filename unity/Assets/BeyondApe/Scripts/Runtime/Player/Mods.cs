using System;
using BeyondApe.Core;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>In the order of the lists in <see cref="Wares.Mods"/>: four for each of the three official menus.</summary>
    public enum Mod { Arms, Jumps, Trail, Eyes, Steps, Moon, Sticky, Speed, Fly, Grapple, Draw, Ghost }

    /// <summary>
    /// What the three official mod menus can switch on. They only change the player who owns them, and they only work in the lobby and in the sandbox:
    /// anywhere else everything here is off, whatever the switches say, and comes back afterwards. The host knows who owns which.
    /// </summary>
    [DefaultExecutionOrder(7)]
    public sealed class Mods : MonoBehaviour
    {
        public static Mods Instance { get; private set; }
        public PlayerRig rig; [Tooltip("Two plates to stand on, one for each hand.")] public Transform[] steps = new Transform[2]; [Tooltip("What the rope of the grapple is made of.")] public Material glow;
        private LineRenderer rope; private readonly bool[] on = new bool[12]; private bool was; private float arms = 1, push = 1, top = 1, fall = 1, thrust, free, sent; private Vector3 anchor, good, last; private bool hooked, drawing; private readonly bool[] standing = new bool[2]; private bool lifting;
        public static event Action Switched;

        /// <summary>A place where official mod menus work. True for the host as well as for whoever uses one.</summary>
        public static bool Place => Level.Current && (Level.Current.lobby || GameDirector.Instance && GameDirector.Instance.IsSpawned && GameDirector.Instance.Sandbox);
        public static int Tier => Profile.Data.ModTier;
        public static bool Allowed => Tier > 0 && Place && !Hunter.Is;
        public static int TierOf(Mod m) => (int)m / 4 + 1;
        public static string Name(Mod m) => Wares.Mods[(int)m / 4].does[(int)m % 4];
        /// <summary>Is this switched on, and does it count right now?</summary>
        public static bool On(Mod m) => Instance && Instance.on[(int)m] && Allowed && Tier >= TierOf(m);
        /// <summary>Is the switch itself on?</summary>
        public static bool Set(Mod m) => Instance && Instance.on[(int)m];
        public static bool Trail => On(Mod.Trail);
        /// <summary>Which way each trigger is taken, so that a menu can say so.</summary>
        public static string Help(Mod m, PadStyle s) { bool d = s == PadStyle.Desk; return m switch { Mod.Steps => d ? "Hold Q in the air" : "Grip in the air", Mod.Sticky => d ? "Hold the mouse on any wall" : "Grip any wall", Mod.Fly => d ? "Hold G" : "Hold the left trigger", Mod.Grapple => d ? "Hold R" : "Hold the right trigger", Mod.Draw => d ? "Hold R" : "Hold the right trigger", Mod.Ghost => "Fly to move", _ => "" }; }

        private void Awake() { Instance = this; rope = new GameObject("Grapple").AddComponent<LineRenderer>(); rope.transform.SetParent(transform, false); rope.sharedMaterial = glow; rope.positionCount = 2; rope.startWidth = rope.endWidth = 0.022f; rope.startColor = rope.endColor = new Color(1, 0.72f, 0.3f, 0.9f); rope.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; rope.receiveShadows = false; rope.enabled = false; foreach (Transform s in steps) s.gameObject.SetActive(false); }
        private void OnDestroy() { if (Instance == this) Instance = null; }

        /// <summary>Flip a switch. Nothing happens for a menu that is not owned.</summary>
        public void Flip(Mod m, bool want)
        {
            int i = (int)m; if (on[i] == want || want && Tier < TierOf(m)) return; on[i] = want; if (want && m == Mod.Draw) on[(int)Mod.Grapple] = false; if (want && m == Mod.Grapple) on[(int)Mod.Draw] = false; if (want && m == Mod.Ghost) on[(int)Mod.Fly] = true; if (!want && m == Mod.Fly) on[(int)Mod.Ghost] = false;
            if (m == Mod.Trail) Profile.Tell(); Sound.Ui(want ? "mod_on" : "mod_off", 0.8f); Switched?.Invoke();
        }
        public void AllOff() { for (int i = 0; i < on.Length; i++) on[i] = false; Profile.Tell(); Switched?.Invoke(); }

        private void Update()
        {
            float dt = PlayerRig.Tick; bool ok = Allowed && rig.Placed && !rig.held; if (Allowed != was) { was = Allowed; Profile.Tell(); }
            Tune(ok && On(Mod.Arms) ? 1.45f : 1, ok ? (On(Mod.Jumps) ? 1.22f : 1) * (On(Mod.Speed) ? 1.22f : 1) : 1, ok ? (On(Mod.Jumps) ? 1.4f : 1) * (On(Mod.Speed) ? 1.35f : 1) : 1, ok && (On(Mod.Ghost) || lifting) ? 0 : ok && On(Mod.Moon) ? 0.3f : 1);
            rig.senses.sticky = ok && On(Mod.Sticky); Haunt(ok && On(Mod.Ghost), dt); if (!ok) { Drop(); lifting = false; rig.floating = false; for (int i = 0; i < 2; i++) Stand(i, false); return; }
            Fly(dt); Swing(dt); Ink(); for (int i = 0; i < 2; i++) Climb(i);
        }
        private void Tune(float a, float p, float t, float f) { if (a == arms && p == push && t == top && f == fall) return; arms = a; push = p; top = t; fall = f; rig.Tune(a, p, t, f); }

        // ---- the air is yours
        private void Fly(float dt)
        {
            HandControls c = rig.controls[0]; float want = On(Mod.Fly) && !HandPointer.Over(false) && !Miner.Holds(0) ? rig.InHeadset ? c.trigger > 0.15f ? c.trigger : 0 : rig.Desk.lift ? 1 : 0 : 0; bool ghost = On(Mod.Ghost);
            thrust = Mathf.MoveTowards(thrust, want, dt * 4); lifting = want > 0; rig.floating = lifting || ghost || hooked; if (thrust > 0.01f) { Vector3 way = rig.InHeadset ? rig.transform.rotation * c.rot * Vector3.forward : rig.HeadRot * Vector3.forward; rig.Solver.velocity = Vector3.Lerp(rig.Solver.velocity, way * (7.5f * thrust), 1 - Mathf.Exp(-dt * 5)); } else if (ghost) rig.Solver.velocity *= Mathf.Exp(-dt * 4);
        }
        /// <summary>Through walls and back. Whoever switches it off inside one is put where there was still room.</summary>
        private void Haunt(bool want, float dt)
        {
            if (want && !rig.senses.ghost) { good = rig.Head; rig.senses.ghost = true; } if (!rig.senses.ghost) return; Level l = Level.Current; bool room = l && l.Nav.Nearest(rig.Head.x, rig.Head.z, 0.6f) >= 0 && !PhysicsWorld.Instance.Overlap(rig.Head, rig.feel.headRadius + 0.05f, out _, out _); if (room && PhysicsWorld.Instance.Sweep(rig.Head, 0.05f, Vector3.down * 14, 0, out _)) good = rig.Head; else room = false;
            if (want) return; rig.senses.ghost = false; if (!room && rig.Placed) { rig.fade = 0.9f; rig.Teleport(good, rig.Heading); App.Say("There was no room to stand in there."); }
        }
        private void Swing(float dt)
        {
            HandControls c = rig.controls[1]; bool pull = rig.InHeadset ? c.trigger > 0.5f : rig.Desk.tug; if (!On(Mod.Grapple) || Miner.Holds(1)) { Drop(); return; }
            if (!hooked) { if (!(rig.InHeadset ? c.triggerDown : pull) || HandPointer.Over(true) || Time.time < free) return; Aim(out Vector3 o, out Vector3 d); if (!PhysicsWorld.Instance.Sweep(o, 0.04f, d * 28, 0, out SweepHit h)) { free = Time.time + 0.4f; Sound.Ui("ui_bad", 0.4f); return; } hooked = true; anchor = h.point; Sound.Play("grapple", rig.hands[1], 0.8f, 1, 1.5f, 24); if (Effects.Instance) Effects.Instance.Sparks(anchor, 6, false); rig.Buzz(1, 0.7f, 0.05f); }
            Vector3 to = anchor - rig.hands[1]; float m = to.magnitude; if (!pull || m < 0.7f) { Drop(); return; } rig.Solver.velocity = Vector3.ClampMagnitude(rig.Solver.velocity + to / m * (30 * dt), 11); rope.enabled = true; rope.SetPosition(0, rig.hands[1]); rope.SetPosition(1, anchor);
        }
        private void Drop() { if (!hooked) return; hooked = false; rope.enabled = false; free = Time.time + 0.15f; }
        private void Aim(out Vector3 from, out Vector3 way) { if (rig.InHeadset) { from = rig.hands[1]; way = rig.transform.rotation * rig.controls[1].rot * Vector3.forward; } else { from = rig.Head; way = rig.HeadRot * Vector3.forward; } }

        // ---- lines in the air: everybody sees them, and they fade
        private void Ink()
        {
            bool now = On(Mod.Draw) && !Miner.Holds(1) && !HandPointer.Over(true) && (rig.InHeadset ? rig.controls[1].trigger > 0.5f : rig.Desk.tug); Vector3 at = rig.InHeadset ? rig.tips[1] : rig.Head + rig.HeadRot * new Vector3(0, 0, 0.7f); if (!now) { drawing = false; return; }
            if (!drawing) { drawing = true; last = at; sent = Time.time; AirInk.Line(NetPlayer.Mine ? NetPlayer.Mine.Seat : 0, at, at, true); if (Commons.Instance) Commons.Instance.Draw(at, at, true); return; } if ((at - last).sqrMagnitude < 0.0009f || Time.time - sent < 0.05f) return; AirInk.Line(NetPlayer.Mine ? NetPlayer.Mine.Seat : 0, last, at, false); if (Commons.Instance) Commons.Instance.Draw(last, at, false); last = at; sent = Time.time;
        }

        // ---- something to stand on
        private void Climb(int i)
        {
            HandControls c = rig.controls[i]; bool can = On(Mod.Steps) && !Miner.Holds(i) && !rig.carrying[i] && !(i == 1 && !rig.InHeadset); if (standing[i]) { if (!can || !c.Holding) Stand(i, false); return; } HandState h = rig.Solver.hands[i]; if (!can || !c.gripDown || h.touching || h.latched || rig.Grounded && rig.hands[i].y < rig.Head.y - 0.45f * rig.Size) return;
            if (HandsOn.Instance && !HandsOn.Instance.Free(i)) return; Transform s = steps[i]; s.SetPositionAndRotation(rig.hands[i] + Vector3.down * (rig.feel.handRadius + 0.035f), Quaternion.Euler(0, rig.Heading * Mathf.Rad2Deg, 0)); Stand(i, true); Sound.Play("step_made", s.position, 0.6f, 1, 1.2f, 14); rig.Buzz(i, 0.6f, 0.04f); if (Commons.Instance) Commons.Instance.Step(s.position, s.rotation);
        }
        private void Stand(int i, bool up) { if (standing[i] == up) return; standing[i] = up; steps[i].SetParent(up ? null : rig.transform, true); steps[i].gameObject.SetActive(up); }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Clear() { Instance = null; Switched = null; }
    }
}
