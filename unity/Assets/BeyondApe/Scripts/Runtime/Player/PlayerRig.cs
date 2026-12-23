using System;
using BeyondApe.Core;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;

namespace BeyondApe
{
    /// <summary>
    /// The person playing. Reads the headset and controllers, lets the arm solver push a real Rigidbody around the world,
    /// and works out where the head, hands, lamp and view effects end up. Lives for the whole session, across scenes.
    /// </summary>
    [DefaultExecutionOrder(-60), RequireComponent(typeof(Rigidbody), typeof(XROrigin))]
    public sealed class PlayerRig : MonoBehaviour
    {
        public static PlayerRig Instance { get; private set; }

        public InputActionAsset actions;
        public Camera eyes;
        public SphereCollider headBall;
        public CapsuleCollider torso;
        public Renderer veil;
        public ArmTuning feel = new ArmTuning();

        public readonly HandControls[] controls = new HandControls[2];
        public ArmSolver Solver { get; private set; }
        public Rigidbody Body { get; private set; }
        public DeskControls Desk { get; } = new DeskControls();
        public bool InHeadset { get; private set; }
        /// <summary>Metres travelled since arriving somewhere.</summary>
        public float Travelled { get; private set; }

        // ---- where everything is, in the world, after physics
        public Vector3 Head { get; private set; }
        public Quaternion HeadRot { get; private set; } = Quaternion.identity;
        public Vector3 Forward => HeadRot * Vector3.forward;
        public float Heading { get { Vector3 f = Forward; return Mathf.Atan2(f.x, f.z); } }
        public readonly Vector3[] hands = new Vector3[2], tips = new Vector3[2], handVel = new Vector3[2];
        public readonly Quaternion[] handRots = { Quaternion.identity, Quaternion.identity };
        public readonly Swing[] swing = { new Swing(), new Swing() };
        public Vector3 Velocity { get; private set; }
        public Vector3 Aim { get; private set; } = Vector3.forward;
        public bool Grounded { get; private set; }

        // ---- what the game decides
        [NonSerialized] public bool held, torch;
        [NonSerialized] public readonly bool[] carrying = new bool[2];
        [NonSerialized] public float fade = 1, fadeTo = 1, fadeRate = 3, hurt;
        public bool Placed { get; private set; }
        /// <summary>The view has been blacked out on purpose, and stays that way. A fade that is on its way back to clear does not count.</summary>
        private bool Dark => fade >= 0.98f && fadeTo >= 0.98f;
        /// <summary>Why the hands cannot push this player around right now, in plain words. Empty when they can.</summary>
        public string Blocked => !Placed ? "you had not been put anywhere" : held ? "something was holding you" : Dark ? "the view was black" : "";

        public event Action<Contact> Slapped;
        /// <summary>Hit something with the body: how hard, and what it was.</summary>
        public event Action<float, Surface> Landed;

        private static readonly int Vig = Shader.PropertyToID("_Vignette"), Fad = Shader.PropertyToID("_Fade"), Hur = Shader.PropertyToID("_Hurt");
        private static readonly Vector3[] Palm = { Vector3.right, Vector3.left };
        private readonly float[] palm = new float[2];
        private Material veilMat; private InputAction headState;
        private readonly Stillness worn = new Stillness(); private bool turned, springy; private float vign, safeAt, landedAt, toldAt = -99; private Vector3 lastLocal, safe;

        private void Awake()
        {
            if (Instance && Instance != this) { Destroy(gameObject); return; }
            Instance = this; Body = GetComponent<Rigidbody>(); Body.isKinematic = true; actions.Enable(); controls[0] = new HandControls(actions, false); controls[1] = new HandControls(actions, true); headState = actions.FindActionMap("Head", true).FindAction("Tracking State", true);
            Solver = new ArmSolver(PhysicsWorld.Instance, feel); veilMat = veil.material; Time.maximumDeltaTime = 0.05f; if (DeskControls.Allowed && Headset.Skip && Headset.Running) Headset.Stop(eyes);
        }
        private void OnDestroy() { if (Instance == this) Instance = null; if (veilMat) Destroy(veilMat); }

        // ================================================================================================ placing
        /// <summary>Put the player's head somewhere, looking in a direction, with nothing left of how they were moving.</summary>
        public void Teleport(Vector3 head, float heading)
        {
            float yaw = heading; Vector3 local = HeadLocal();
            if (InHeadset) { Vector3 f = eyes.transform.localRotation * Vector3.forward; yaw = heading - Mathf.Atan2(f.x, f.z); } else { Desk.yaw = heading * Mathf.Rad2Deg; Desk.pitch = 0; yaw = 0; }
            Solver.Teleport(head, yaw, local); transform.SetPositionAndRotation(Solver.rig, Quaternion.Euler(0, Solver.yaw * Mathf.Rad2Deg, 0)); Body.position = Solver.rig; Body.rotation = transform.rotation;
            if (!Body.isKinematic) Body.linearVelocity = Vector3.zero;
            foreach (Swing s in swing) s.Clear(); Head = safe = head; Velocity = Vector3.zero; Placed = true; Travelled = 0; Physics.SyncTransforms();
        }
        /// <summary>Stand on a spawn point.</summary>
        public void Spawn(Vector3 ground, float heading) => Teleport(ground + Vector3.up * 0.75f, heading);
        public void Recentre() => Teleport(Head, Heading);
        /// <summary>Take the player out of the world while a place loads.</summary>
        public void Lift() { Placed = false; Body.isKinematic = true; }

        private Vector3 HeadLocal() => InHeadset ? eyes.transform.localPosition : Desk.HeadPos;

        // ================================================================================================ input and pushing
        private void Update()
        {
            float dt = Time.deltaTime; bool was = InHeadset; fade = Mathf.MoveTowards(fade, fadeTo, dt * fadeRate); hurt = Mathf.Max(0, hurt - dt * 0.7f); // first, so that nothing further on can leave the view, or the player, stuck
            if (DeskControls.Allowed && Headset.Running && DeskControls.Pressed) KeysWhileInVr();
            InHeadset = XRSettings.isDeviceActive && (was || ((InputTrackingState)headState.ReadValue<int>() & InputTrackingState.Rotation) != 0); if (InHeadset != was) Application.targetFrameRate = -1;
            Vector3 local;
            if (InHeadset)
            {
                foreach (HandControls h in controls) h.Read(); local = eyes.transform.localPosition; worn.See(local, eyes.transform.localRotation * Vector3.forward, Time.unscaledTime);
                // Putting the headset on, or resetting its centre, must not fling the player across the room.
                if (Placed && (!was || (lastLocal - local).magnitude > 0.6f)) Teleport(Head, was ? Heading : Desk.yaw * Mathf.Deg2Rad); lastLocal = local; Turn(dt, local);
            }
            else
            {
                float down = Physics.SphereCast(Head, 0.05f, Vector3.down, out RaycastHit a, 2, Layers.Solid) ? a.distance : 2, ahead = Physics.SphereCast(Head, 0.05f, Forward, out RaycastHit b, 1.2f, Layers.Solid) ? b.distance : 1.2f;
                // A near-empty scene can run at a thousand frames a second here, too thin a slice to push off in.
                if (Application.targetFrameRate != 120 && !Application.isMobilePlatform) Application.targetFrameRate = 120;
                if (DeskControls.Allowed) Desk.Read(controls, dt, down, ahead, Grounded || Solver.hands[0].touching || Solver.hands[1].touching);
                eyes.transform.SetLocalPositionAndRotation(Desk.HeadPos, Desk.HeadRot); local = Desk.HeadPos;
            }
            bool free = Blocked.Length == 0; if (Body.isKinematic == free) { Body.isKinematic = !free; if (free) Body.linearVelocity = Vector3.zero; }
            Solver.enabled = free; Solver.rig = transform.position; Solver.velocity = free ? Body.linearVelocity : Vector3.zero;
            Solver.Fall(dt, Grounded && !springy); if (WaterVolume.Any || Solver.submerged > 0) Solver.Swim(dt, WaterVolume.HeightAt(Solver.head));
            Solver.Step(dt, local, controls[0].ToSolver(carrying[0]), controls[1].ToSolver(carrying[1]));
            transform.SetPositionAndRotation(Solver.rig, Quaternion.Euler(0, Solver.yaw * Mathf.Rad2Deg, 0)); Body.position = Solver.rig; Body.rotation = transform.rotation; if (free) Body.linearVelocity = Solver.velocity;
            headBall.center = local; torso.center = new Vector3(local.x, local.y - feel.torsoDrop, local.z);
            for (int i = 0; i < Solver.contactCount; i++) { Contact c = Solver.contacts[i]; controls[c.hand].Pulse(Mathf.Min(1, 0.15f + c.speed * 0.14f), 0.018f + Mathf.Min(0.04f, c.speed * 0.007f)); if (Placed) try { Slapped?.Invoke(c); } catch (Exception e) { Debug.LogException(e); } } // sounds and dust follow from moving; if one fails, moving carries on
        }

        /// <summary>
        /// Someone is using the keyboard although VR is running. If nobody is wearing the headset, VR makes way for the keyboard
        /// until the game is next started. If somebody is, tell them why the keys do nothing.
        /// </summary>
        private void KeysWhileInVr()
        {
            if (InHeadset && !worn.Still(Time.unscaledTime))
            {
                if (LobbyComputer.Hears || Time.unscaledTime - toldAt < 8) return; toldAt = Time.unscaledTime; App.Say("The headset is on, so your hands move you. Lay it down to use the keyboard."); return;
            }
            float heading = Placed ? Heading : 0; Vector3 head = Head; Headset.Stop(eyes); InHeadset = false; Desk.pitch = 0; if (Placed) Teleport(head, heading);
            Debug.Log("Beyond Ape: nobody is wearing the headset, so VR is off and the keyboard moves you. Press Play again to use the headset."); App.Say("Using the keyboard. Stop and press Play again to use your headset.");
        }

        private void Turn(float dt, Vector3 local)
        {
            SettingsData s = Settings.Data; float x = controls[1].stick.x; if (s.turn == TurnStyle.Off || !Placed) return;
            if (s.turn == TurnStyle.Smooth) { if (Mathf.Abs(x) > 0.25f) Pivot(Mathf.Sign(x) * ((Mathf.Abs(x) - 0.25f) / 0.75f) * s.turnSpeed * Mathf.Deg2Rad * dt, local); }
            else if (Mathf.Abs(x) > 0.7f && !turned) { turned = true; Pivot(Mathf.Sign(x) * s.turnAngle * Mathf.Deg2Rad, local); vign = Mathf.Max(vign, s.vignette * 0.6f); }
            else if (Mathf.Abs(x) < 0.4f) turned = false;
        }
        private void Pivot(float angle, Vector3 local) { Solver.rig = transform.position; Solver.Turn(angle, local); transform.SetPositionAndRotation(Solver.rig, Quaternion.Euler(0, Solver.yaw * Mathf.Rad2Deg, 0)); }

        private void OnCollisionEnter(Collision c)
        {
            float v = c.relativeVelocity.magnitude; if (v < 2.6f || Time.time - landedAt < 0.12f || !Placed) return;
            landedAt = Time.time; Landed?.Invoke(v, SurfaceTag.Of(c.collider, out _));
        }

        // ================================================================================================ after physics
        private void LateUpdate()
        {
            float dt = Time.deltaTime; Quaternion turn = transform.rotation; Vector3 drift = transform.position - Solver.rig;
            Vector3 from = Head; Head = eyes.transform.position; if (Placed && !held) { Vector3 d = Head - from; d.y = 0; Travelled += Mathf.Min(d.magnitude, 0.5f); } HeadRot = eyes.transform.rotation; Velocity = Body.isKinematic ? Vector3.zero : Body.linearVelocity;
            Grounded = Physics.SphereCast(transform.TransformPoint(torso.center), torso.radius * 0.9f, Vector3.down, out RaycastHit under, torso.radius * 0.1f + 0.04f, Layers.Solid, QueryTriggerInteraction.Ignore) && under.normal.y > 0.55f; springy = Grounded && SurfaceTag.Is(under.collider, Surface.Bouncy);
            for (int i = 0; i < 2; i++)
            {
                HandState h = Solver.hands[i]; HandControls c = controls[i]; Quaternion q = turn * c.rot; palm[i] += ((h.touching && !h.latched ? 1 : 0) - palm[i]) * Mathf.Min(1, dt * 26);
                // Lay the palm onto the surface it is pressing instead of clipping through it.
                if (palm[i] > 0.02f) { Vector3 p = q * Palm[i], into = -h.normal; if (Vector3.Dot(p, into) > 0.05f) q = Quaternion.Slerp(q, Quaternion.FromToRotation(p, into) * q, palm[i] * 0.85f); }
                Vector3 at = c.tracked ? h.pos + (h.touching ? Vector3.zero : drift) : Head + Quaternion.Euler(0, Heading * Mathf.Rad2Deg, 0) * new Vector3(i == 1 ? 0.22f : -0.22f, -0.42f, 0.05f);
                if (palm[i] > 0.02f) at -= h.normal * (0.026f * palm[i]);
                hands[i] = at; handRots[i] = q; handVel[i] = h.velocity; tips[i] = at + q * new Vector3(0, 0, 0.092f); swing[i].Add(at, Time.timeAsDouble);
            }
            Aim = Vector3.Slerp(Aim, Forward + Vector3.down * 0.06f, 1 - Mathf.Exp(-dt * 11)).normalized;
            Veil(dt); Keep(dt);
        }

        /// <summary>If anything ever puts a player outside the map, they come back to where they last stood.</summary>
        private void Keep(float dt)
        {
            Level l = Level.Current; if (!l || !Placed) return;
            bool lost = Head.y < l.Nav.bottom - 2 || Head.x < -1 || Head.z < -1 || Head.x > l.File.sizeX + 1 || Head.z > l.File.sizeZ + 1 || float.IsNaN(Head.x);
            if (lost) { Teleport(safe, float.IsNaN(Heading) ? 0 : Heading); return; }
            if ((safeAt -= dt) < 0 && (Grounded || Solver.hands[0].touching || Solver.hands[1].touching)) { safeAt = 0.5f; safe = Head; }
        }

        private void Veil(float dt)
        {
            float want = InHeadset ? Settings.Data.vignette * Mathf.Clamp01((Velocity.magnitude - 2.2f) / 6) : 0; vign += (want - vign) * Mathf.Min(1, dt * 6);
            veilMat.SetFloat(Vig, vign * 0.9f); veilMat.SetFloat(Fad, fade); veilMat.SetFloat(Hur, Mathf.Min(1, hurt)); veil.enabled = vign > 0.01f || fade > 0.004f || hurt > 0.01f;
        }

        public void Buzz(int hand, float strength, float seconds) => controls[hand].Pulse(strength, seconds);
        public void Buzz(float strength, float seconds) { Buzz(0, strength, seconds); Buzz(1, strength, seconds); }
    }
}
