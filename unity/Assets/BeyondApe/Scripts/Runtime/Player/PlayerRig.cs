using System;
using BeyondApe.Core;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;

namespace BeyondApe
{
    /// <summary>
    /// The person playing. Reads the headset and controllers, lets the arm solver push the body around the world,
    /// and works out where the head, hands, lamp and view effects end up. Lives for the whole session, across scenes.
    /// The Rigidbody only tells the rest of Unity where the player is. It never moves them: that works even when Unity's physics does not.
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
        /// <summary>How often the player had to be brought back into the map.</summary>
        public int PutBack { get; private set; }
        /// <summary>Metres the arms have carried the player since arriving somewhere. Leaning and walking about the room do not count.</summary>
        public float Travelled { get; private set; }
        /// <summary>Metres the hands have worked against something solid since arriving somewhere.</summary>
        public float Worked { get; private set; }

        // ---- where everything is, in the world, after physics
        public Vector3 Head { get; private set; }
        public Quaternion HeadRot { get; private set; } = Quaternion.identity;
        public Vector3 Forward => HeadRot * Vector3.forward;
        public float Heading { get { Vector3 f = Forward; return Mathf.Atan2(f.x, f.z); } }
        public readonly Vector3[] hands = new Vector3[2], tips = new Vector3[2], handVel = new Vector3[2];
        /// <summary>The end of each index finger, exactly as it is drawn. Keys and screens are pressed with this.</summary>
        public readonly Vector3[] points = new Vector3[2];
        public readonly Quaternion[] handRots = { Quaternion.identity, Quaternion.identity };
        public readonly Swing[] swing = { new Swing(), new Swing() };
        public Vector3 Velocity { get; private set; }
        public Vector3 Aim { get; private set; } = Vector3.forward;
        public bool Grounded { get; private set; }

        // ---- what the game decides
        [NonSerialized] public bool held, torch;
        [NonSerialized] public readonly bool[] carrying = new bool[2];
        [NonSerialized] public float fade = 1, fadeTo = 1, fadeRate = 3, hurt;
        /// <summary>1 while dead: the world goes cold and pale. Dazed: seconds until a stunned beast can push again.</summary>
        [NonSerialized] public float spirit, dazed; private bool thrown;
        /// <summary>Seconds until a hand that was hit can push again, and until a head that was hit is clear.</summary>
        [NonSerialized] public readonly float[] numb = new float[2]; [NonSerialized] public float ringing;
        /// <summary>Drops of somebody else's blood at the edges of the view.</summary>
        [NonSerialized] public float spatter;
        /// <summary>How big this player is. A beast is larger, and so are its reach and its strength.</summary>
        public float Size { get; private set; } = 1;
        /// <summary>Which monster this player is shaped like right now, or nothing.</summary>
        [NonSerialized] public BeastInfo form;
        public bool Placed { get; private set; }
        /// <summary>The view has been blacked out on purpose, and stays that way. A fade that is on its way back to clear does not count.</summary>
        private bool Dark => fade >= 0.98f && fadeTo >= 0.98f;
        /// <summary>Why the hands cannot push this player around right now, in plain words. Empty when they can.</summary>
        public string Blocked => !Placed ? "you had not been put anywhere" : held ? "something was holding you" : Dark ? "the view was black" : dazed > 0 ? "something had just hit you" : "";

        public event Action<Contact> Slapped;
        /// <summary>Hit something with the body: how hard, and what it was.</summary>
        public event Action<float, Surface> Landed;

        private static readonly int Vig = Shader.PropertyToID("_Vignette"), Fad = Shader.PropertyToID("_Fade"), Hur = Shader.PropertyToID("_Hurt"), Spi = Shader.PropertyToID("_Spirit"), Bea = Shader.PropertyToID("_Beast"), Spa = Shader.PropertyToID("_Spatter");
        private static readonly Vector3[] Palm = { Vector3.right, Vector3.left };
        private readonly float[] palm = new float[2];
        private Material veilMat; private InputAction headState;
        private readonly Stillness worn = new Stillness(); private bool turned; private float vign, safeAt, landedAt, toldAt = -99, putAt = -99, lostAt = -99, lookAt, hang, rub; private Vector3 lastLocal, safe, mark; private readonly Vector3[] lastHand = new Vector3[2];

        private void Awake()
        {
            if (Instance && Instance != this) { Destroy(gameObject); return; }
            Instance = this; Body = GetComponent<Rigidbody>(); Body.isKinematic = true; actions.Enable(); controls[0] = new HandControls(actions, false); controls[1] = new HandControls(actions, true); headState = actions.FindActionMap("Head", true).FindAction("Tracking State", true);
            Solver = new ArmSolver(senses, feel); veilMat = veil.material; Time.maximumDeltaTime = 0.05f; if (DeskControls.Allowed && Headset.Skip && Headset.Running) Headset.Stop(eyes);
        }
        private void OnDestroy() { if (Instance == this) Instance = null; if (veilMat) Destroy(veilMat); }
        /// <summary>What the arms feel of the world. Only the official mod menus change it.</summary>
        public readonly Senses senses = new Senses(); private float armsBy = 1, pushBy = 1, topBy = 1, fallBy = 1;
        /// <summary>Kept in the air on purpose, so nothing is wrong.</summary>
        [NonSerialized] public bool floating;
        /// <summary>In a shaft of rising air.</summary>
        public bool Aloft => Weight.Column != null && Placed && Weight.Column.Holds(Solver.head);
        /// <summary>Arms wide, and the air carries them up. Arms tucked in, and they sink. They drift to whichever side the hands are held.</summary>
        private void Glide(float dt)
        {
            float span = 1; Vector3 lean; if (InHeadset) { span = Mathf.InverseLerp(0.40f, 1.15f, Vector3.Distance(hands[0], hands[1]) / Size); lean = (hands[0] + hands[1]) / 2 - Head; } else lean = Forward * 0.4f; lean.y = 0; Solver.velocity += (Weight.Lift(Solver.head, Solver.velocity, span) + Vector3.ClampMagnitude(lean / Size, 0.5f) * 7) * dt; Vector3 side = Solver.velocity; side.y = 0; Solver.velocity -= side * Mathf.Min(1, dt * 0.7f);
        }
        private float ghostly, beastly; private readonly ArmTuning small = new ArmTuning(); private bool measured; private float cramped;

        // ================================================================================================ placing
        /// <summary>Put the player's head somewhere, looking in a direction, with nothing left of how they were moving.</summary>
        public void Teleport(Vector3 head, float heading)
        {
            float yaw = heading; Vector3 local = HeadLocal();
            if (InHeadset) { Vector3 f = eyes.transform.localRotation * Vector3.forward; yaw = heading - Mathf.Atan2(f.x, f.z); } else { Desk.yaw = heading * Mathf.Rad2Deg; Desk.pitch = 0; yaw = 0; }
            Solver.Teleport(head, yaw, local); transform.SetPositionAndRotation(Solver.rig, Quaternion.Euler(0, Solver.yaw * Mathf.Rad2Deg, 0)); 
            foreach (Swing s in swing) s.Clear(); Head = safe = head; Velocity = Vector3.zero; Placed = true; ringing = numb[0] = numb[1] = 0; Travelled = Worked = hang = rub = 0; mark = Solver.rig;
        }
        /// <summary>Stand on a spawn point.</summary>
        public void Spawn(Vector3 ground, float heading) => Teleport(ground + Vector3.up * (0.75f * Size), heading);
        public void Recentre() => Teleport(Head, Heading);
        /// <summary>Take the player out of the world while a place loads.</summary>
        public void Lift() => Placed = false;

        private Vector3 HeadLocal() => (InHeadset ? eyes.transform.localPosition : Desk.HeadPos) * Size;

        // ================================================================================================ being something else
        /// <summary>Is there space around this player to be that big?</summary>
        public bool Room(float size) { float up = Mathf.Max(0, (size - Size) * 0.7f); return !PhysicsWorld.Instance.Sweep(Head, feel.headRadius, Vector3.up * (up + 0.12f), 0, out _); }
        /// <summary>Grow or shrink towards a size, a little every frame. Growing waits until there is room overhead.</summary>
        public void Resize(float want, float dt)
        {
            if (Mathf.Abs(want - Size) < 1e-3f) { cramped = 0; return; } Measure(); float next = Mathf.MoveTowards(Size, want, dt * 0.85f); if (!Placed) next = want;
            else if (next > Size && !Room(next)) { cramped += dt; if (cramped > 1) { cramped = -4; App.Say("There is no room to change. Move into the open.", Tone.Bad); } return; }
            Vector3 head = Head + Vector3.up * ((next - Size) * 0.7f); Size = next; Tune(armsBy, pushBy, topBy, fallBy); transform.localScale = Vector3.one * Size; if (Placed) { Vector3 local = HeadLocal(); Vector3 keep = Solver.velocity; Solver.Teleport(head, Solver.yaw, local); Solver.velocity = keep; transform.position = Solver.rig; }
        }
        private void Measure() { if (measured) return; measured = true; Copy(feel, small, 1); }
        /// <summary>Longer arms, stronger pushes, a higher top speed and another weight, all as a share of normal.</summary>
        public void Tune(float arms, float push, float top, float fall)
        {
            Measure(); armsBy = arms; pushBy = push; topBy = top; fallBy = fall; Copy(small, feel, Size); feel.maxArmLength *= arms; feel.maxHandSpeed *= arms; feel.launchMultiplier *= push; feel.maxLaunchSpeed *= top; feel.gravity = small.gravity * fall;
        }
        private void Copy(ArmTuning from, ArmTuning to, float k)
        {
            float push = form == null ? 1 : Mathf.Lerp(1, form.push, Mathf.InverseLerp(1, form.size, k)), strong = (1 + (k - 1) * 0.42f) * push; to.handRadius = from.handRadius * k; to.headRadius = from.headRadius * k; to.maxArmLength = from.maxArmLength * k; to.torsoRadius = from.torsoRadius * k; to.torsoDrop = from.torsoDrop * k; to.gripReach = from.gripReach * k; to.maxLaunchSpeed = from.maxLaunchSpeed * strong; to.launchMultiplier = from.launchMultiplier * (1 + (push - 1) * 0.6f); to.maxHandSpeed = from.maxHandSpeed * k;
        }
        /// <summary>Thrown by something other than their own arms.</summary>
        public void Throw(Vector3 v) { if (!Placed) return; for (int i = 0; i < 2; i++) Solver.hands[i].touching = false; Solver.velocity = v; thrown = true; }
        /// <summary>Take some of their speed away, without taking their hands away.</summary>
        public void Slow(Vector3 less) { if (Placed) Solver.velocity -= less; }
        /// <summary>
        /// Being pulled along by whatever is holding them. Small gaps are closed without going through anything; whoever is left further behind than an arm is long, behind a table or
        /// round a corner, is simply brought along, because the place they are held in is free. On a flat screen the view turns to face it too.
        /// </summary>
        public void Drag(Vector3 to, Vector3 face, float dt)
        {
            if (!Placed || !held) return; float far = (to - Head).magnitude; Vector3 d = (to - Head) * (1 - Mathf.Exp(-dt * (10 + 20 * Mathf.Clamp01(far - 0.25f)))); float m = d.magnitude; if (m > 1e-4f) { if (far < 0.7f && PhysicsWorld.Instance.Sweep(Head, feel.headRadius, d, 0.01f, out SweepHit h)) d *= Mathf.Max(0, h.distance - 0.01f) / m; Solver.rig = transform.position += d; }
            if (InHeadset) return; Vector3 f = face - Head; float yaw = Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg, pitch = Mathf.Asin(Mathf.Clamp(f.normalized.y, -1, 1)) * Mathf.Rad2Deg, k = 1 - Mathf.Exp(-dt * 10); Desk.yaw += Mathf.DeltaAngle(Desk.yaw, yaw) * k; Desk.pitch += (pitch - Desk.pitch) * k;
        }
        /// <summary>Flying along a path that has been worked out, with no say in it.</summary>
        public void Ride(Vector3 to, float dt)
        {
            if (!Placed || !held) return; Vector3 d = to - Head; float m = d.magnitude; riding = 0.15f; if (m < 1e-4f) return; if (m < 1.2f && PhysicsWorld.Instance.Sweep(Head, feel.headRadius * 0.8f, d, 0.01f, out SweepHit h)) d *= Mathf.Max(0, h.distance - 0.01f) / m; Solver.rig = transform.position += d;
        }
        private float riding;
        /// <summary>Turn once, at once, to have something in front. A blink hides it.</summary>
        public void FaceTo(Vector3 p) { if (!InHeadset || !Placed) return; Vector3 d = p - Head; float a = Angle.Wrap(Mathf.Atan2(d.x, d.z) - Heading); if (Mathf.Abs(a) < 0.6f) return; fade = 0.95f; fadeTo = 0; fadeRate = 4; Pivot(a, HeadLocal()); }
        /// <summary>A knock that moves the view a few centimetres.</summary>
        public void Jolt(Vector3 way) { float k = InHeadset ? 0.018f : 0.05f; if (!Placed || PhysicsWorld.Instance.Sweep(Head, feel.headRadius, way * k, 0, out _)) return; Solver.rig = transform.position += way * k; if (!InHeadset) { Desk.pitch += UnityEngine.Random.Range(-5f, 5f); Desk.yaw += UnityEngine.Random.Range(-6f, 6f); } }

        // ================================================================================================ input and pushing
        private void Update()
        {
            float dt = Tick; bool was = InHeadset; fade = Mathf.MoveTowards(fade, fadeTo, dt * fadeRate); hurt = Mathf.Max(0, hurt - dt * 0.7f); spatter = Mathf.Max(0, spatter - dt * (Solver.submerged > 0.8f ? 2 : 0.16f)); dazed = Mathf.Max(0, dazed - dt); ringing = Mathf.Max(0, ringing - dt); for (int i = 0; i < 2; i++) numb[i] = Mathf.Max(0, numb[i] - dt); if (dazed <= 0) thrown = false; // first, so that nothing further on can leave the view, or the player, stuck
            if (DeskControls.Allowed && Headset.Running && DeskControls.Pressed) KeysWhileInVr();
            InHeadset = XRSettings.isDeviceActive && (was || ((InputTrackingState)headState.ReadValue<int>() & InputTrackingState.Rotation) != 0); if (InHeadset != was) Application.targetFrameRate = -1;
            Vector3 local;
            if (InHeadset)
            {
                foreach (HandControls h in controls) h.Read(); local = eyes.transform.localPosition; if (!Real(local)) eyes.transform.localPosition = local = lastLocal; worn.See(local, eyes.transform.localRotation * Vector3.forward, Time.unscaledTime);
                // Putting the headset on, or resetting its centre, must not fling the player across the room.
                // At most once a second, though: tracking that never settles must not nail them to the spot either.
                if (Placed && (!was || (lastLocal - local).magnitude > 0.6f && Time.unscaledTime - putAt > 1)) { putAt = Time.unscaledTime; Teleport(Head, was ? Heading : Desk.yaw * Mathf.Deg2Rad); } lastLocal = local; local *= Size; Turn(dt, local);
            }
            else
            {
                float down = PhysicsWorld.Instance.Sweep(Head, 0.05f, Vector3.down * (2 * Size), 0, out SweepHit a) ? a.distance : 2 * Size, ahead = PhysicsWorld.Instance.Sweep(Head, 0.05f, Forward * (1.2f * Size), 0, out SweepHit b) ? b.distance : 1.2f * Size;
                // A near-empty scene can run at a thousand frames a second here, too thin a slice to push off in.
                if (Application.targetFrameRate != 120 && !Application.isMobilePlatform) Application.targetFrameRate = 120;
                if (DeskControls.Allowed) Desk.Read(controls, dt, down / Size, ahead / Size, Grounded || Solver.hands[0].touching || Solver.hands[1].touching);
                eyes.transform.SetLocalPositionAndRotation(Desk.HeadPos, Desk.HeadRot); local = Desk.HeadPos * Size;
            }
            bool tumbling = thrown && dazed > 0 && Placed && !held && !Dark; Solver.enabled = tumbling || Blocked.Length == 0; if (!Solver.enabled) Solver.velocity = Vector3.zero; Solver.rig = transform.position;
            Vector3 look = eyes.transform.forward; look.y = 0; Solver.facing = InHeadset && look.sqrMagnitude > 0.04f ? look.normalized : Vector3.zero;
            Solver.Fall(dt, Solver.grounded && !Solver.springy); if (WaterVolume.Any || Solver.submerged > 0) Solver.Swim(dt, WaterVolume.HeightAt(Solver.head)); if (Aloft) Glide(dt);
            HandInput lh = controls[0].ToSolver(carrying[0], Size), rh = controls[1].ToSolver(carrying[1], Size); if (armsBy != 1) { lh.pos = local + (lh.pos - local) * armsBy; rh.pos = local + (rh.pos - local) * armsBy; } if (tumbling || numb[0] > 0) lh.tracked = false; if (tumbling || numb[1] > 0) rh.tracked = false; if (Hunter.Instance) { lh.swinging = Hunter.Instance.Punching(0); rh.swinging = Hunter.Instance.Punching(1); } lh.swinging |= Miner.Working(0); rh.swinging |= Miner.Working(1); // knocked off their hands: they fly and land, but cannot push or catch themselves
            Solver.Step(dt, local, lh, rh);
            Solver.Carry(dt); if (Solver.enabled) { Vector3 went = Solver.rig - transform.position; went.y = 0; Travelled += Mathf.Min(went.magnitude, 0.5f); } transform.SetPositionAndRotation(Solver.rig, Quaternion.Euler(0, Solver.yaw * Mathf.Rad2Deg, 0));
            headBall.center = local / Size; torso.center = new Vector3(local.x, local.y - feel.torsoDrop, local.z) / Size;
            for (int i = 0; i < Solver.contactCount; i++) { Contact c = Solver.contacts[i]; controls[c.hand].Pulse(Mathf.Min(1, 0.15f + c.speed * 0.14f), 0.018f + Mathf.Min(0.04f, c.speed * 0.007f)); if (Placed) try { Slapped?.Invoke(c); } catch (Exception e) { Debug.LogException(e); } } // sounds and dust follow from moving; if one fails, moving carries on
            if (Solver.impact > 2.4f && Placed && Time.time - landedAt > 0.12f) { landedAt = Time.time; try { Landed?.Invoke(Solver.impact, Solver.struck); } catch (Exception e) { Debug.LogException(e); } }
            Unstick(dt);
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

        /// <summary>The length of this frame. Never nothing: a game clock that has been stopped must not stop the player.</summary>
        /// <summary>Seconds since the last frame. When the sandbox slows the world down, real hands do not slow down with it, so neither does whoever they move.</summary>
        public static float Tick => Time.timeScale < 0.99f ? Mathf.Min(0.05f, Time.unscaledDeltaTime) : Time.deltaTime > 0 ? Time.deltaTime : Mathf.Min(0.05f, Time.unscaledDeltaTime);
        private static bool Real(Vector3 v) => !float.IsNaN(v.x + v.y + v.z) && !float.IsInfinity(v.x + v.y + v.z);

        /// <summary>
        /// The last word on being frozen, whatever the reason. Hanging in the air, or hands that work against the ground without moving anything,
        /// cannot happen when all is well. First stop believing Unity's physics, then stand the player on the nearest floor.
        /// </summary>
        private void Unstick(float dt)
        {
            bool touch = false; if (Placed && (lookAt -= dt) < 0) { lookAt = 0.4f; PhysicsWorld.Watch(Head); }
            for (int i = 0; i < 2; i++)
            {
                Vector3 at = controls[i].pos; if (Solver.hands[i].touching && Solver.enabled) { touch = true; float d = Mathf.Min(0.2f, (at - lastHand[i]).magnitude); if (d > 0.002f) { rub += d; Worked += d; } } lastHand[i] = at;
            }
            if (!Solver.enabled || floating || Aloft || (Solver.rig - mark).sqrMagnitude > 0.0016f) { mark = Solver.rig; hang = rub = 0; return; }
            hang = Solver.grounded || touch || Solver.submerged > 0 ? 0 : hang + Mathf.Min(0.05f, dt);
            if (hang < 1 && rub < 4) return; bool air = hang >= 1; string why = air ? "you were hanging in the air" : "your hands were pushing but you did not move";
            if (PhysicsWorld.TakeOver(why)) { hang = rub = 0; return; } if (!air) { rub = 0; return; } // leaning on a wall in a corner looks the same, and that is fine
            if (hang < 3) return; hang = 0; if (Ground(Head, out Vector3 floor)) { Debug.LogWarning($"Beyond Ape: {why}, so you have been put on the floor."); Teleport(floor + Vector3.up * (0.75f * Size), Heading); }
        }
        private static bool Ground(Vector3 near, out Vector3 floor)
        {
            floor = Vector3.zero; Level l = Level.Current; if (!l) return false; int c = l.Nav.Nearest(near.x, near.z, 8); if (c >= 0) { floor = l.Nav.CellPos(c); return true; }
            LevelMarker s = l.One("spawn"); if (s) floor = s.transform.position; return s;
        }

        // ================================================================================================ after physics
        private void LateUpdate()
        {
            float dt = Tick; Quaternion turn = transform.rotation; Vector3 drift = Solver.carried;
            Head = eyes.transform.position; HeadRot = eyes.transform.rotation; Velocity = Solver.velocity; Grounded = Solver.grounded;
            for (int i = 0; i < 2; i++)
            {
                HandState h = Solver.hands[i]; HandControls c = controls[i]; Quaternion q = turn * c.rot; palm[i] += ((h.touching && !h.latched && !(Hunter.Instance && Hunter.Instance.Edged(i)) ? 1 : 0) - palm[i]) * Mathf.Min(1, dt * 26);
                // Lay the palm onto the surface it is pressing instead of clipping through it. An arm that ends in a blade has no palm, and must point where it is pointed.
                if (palm[i] > 0.02f) { Vector3 p = q * Palm[i], into = -h.normal; if (Vector3.Dot(p, into) > 0.05f) q = Quaternion.Slerp(q, Quaternion.FromToRotation(p, into) * q, palm[i] * 0.85f); }
                Vector3 at = c.tracked ? h.pos + (h.touching ? Vector3.zero : drift) : Head + Quaternion.Euler(0, Heading * Mathf.Rad2Deg, 0) * new Vector3(i == 1 ? 0.22f : -0.22f, -0.42f, 0.05f) * Size;
                if (palm[i] > 0.02f) at -= h.normal * (0.026f * palm[i] * Size);
                hands[i] = at; handRots[i] = q; handVel[i] = h.velocity; tips[i] = at + q * new Vector3(0, 0, 0.092f * Size); points[i] = at + q * ((Vector3.forward * 0.126f + Vector3.up * 0.042f + Palm[i] * 0.014f) * Size); swing[i].Add(at, Time.unscaledTimeAsDouble);
            }
            Aim = Vector3.Slerp(Aim, Forward + Vector3.down * 0.06f, 1 - Mathf.Exp(-dt * 11)).normalized;
            Veil(dt); Keep(dt);
        }

        /// <summary>If anything ever puts a player outside the map, they come back to where they last stood.</summary>
        private void Keep(float dt)
        {
            Level l = Level.Current; if (!l || !Placed) return;
            bool broken = !Real(Head), over = Head.x < -1 || Head.z < -1 || Head.x > l.File.sizeX + 1 || Head.z > l.File.sizeZ + 1;
            if (broken || Head.y < l.Nav.bottom - 2 || over && !PhysicsWorld.Instance.Sweep(Head, 0, Vector3.down * 9, 0, out _)) // with ground below nobody is lost, whatever the numbers say
            {
                // Never more than once a second: somebody who is put back every frame is nailed to the spot.
                if (!broken && Time.unscaledTime - lostAt < 1) return; PutBack++;
                // Falling out twice in a row means the floor is not there for us, or the spot we go back to is no good.
                bool again = Time.unscaledTime - lostAt < 6; lostAt = Time.unscaledTime; if (again) { PhysicsWorld.TakeOver("you fell through the floor"); if (Ground(safe, out Vector3 floor)) safe = floor + Vector3.up * 0.75f; }
                Teleport(safe, float.IsNaN(Heading) ? 0 : Heading); return;
            }
            if ((safeAt -= dt) < 0 && (Grounded || Solver.hands[0].touching || Solver.hands[1].touching)) { safeAt = 0.5f; safe = Head; }
        }

        private void Veil(float dt)
        {
            riding = Mathf.Max(0, riding - dt); float want = InHeadset ? Settings.Data.vignette * (riding > 0 ? 1 : Mathf.Clamp01((Velocity.magnitude - 2.2f) / 6)) : 0; if (ringing > 0) want = Mathf.Max(want, Mathf.Min(0.85f, 0.35f + ringing)); vign += (want - vign) * Mathf.Min(1, dt * 6);
            veilMat.SetFloat(Vig, vign * 0.9f); veilMat.SetFloat(Fad, fade); veilMat.SetFloat(Hur, Mathf.Min(1, hurt)); ghostly = Mathf.MoveTowards(ghostly, spirit, dt); beastly = Mathf.MoveTowards(beastly, Size > 1.3f ? 1 : 0, dt); veilMat.SetFloat(Spi, ghostly); veilMat.SetFloat(Bea, beastly); veilMat.SetFloat(Spa, spatter); veil.enabled = spatter > 0.01f || vign > 0.01f || fade > 0.004f || hurt > 0.01f || ghostly > 0.01f || beastly > 0.01f;
        }

        public void Buzz(int hand, float strength, float seconds) => controls[hand].Pulse(strength, seconds);
        public void Buzz(float strength, float seconds) { Buzz(0, strength, seconds); Buzz(1, strength, seconds); }
    }
}
