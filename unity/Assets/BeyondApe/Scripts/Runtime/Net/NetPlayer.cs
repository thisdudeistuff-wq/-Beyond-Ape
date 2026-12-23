using System;
using System.Collections.Generic;
using BeyondApe.Core;
using Unity.Netcode;
using UnityEngine;
using Random = UnityEngine.Random;

namespace BeyondApe
{
    /// <summary>
    /// One ape in the lobby. On your own device it follows the headset and sends your pose thirty times a second;
    /// on everyone else's it plays that back smoothly.
    /// </summary>
    [DefaultExecutionOrder(0)]
    public sealed class NetPlayer : NetworkBehaviour
    {
        public static readonly List<NetPlayer> All = new List<NetPlayer>();
        public static NetPlayer Mine { get; private set; }
        private const float Rate = 1f / 30;

        [Tooltip("The ape, and the monster it can become. Only one is awake at a time.")] public ApeBody ape; public ApeBody beast; public NameTag tag; public VoiceOut mouth;
        [Tooltip("Two points of light, for eyes that catch a lamp the wrong way.")] public GameObject glare;
        /// <summary>Whichever body this player has right now.</summary>
        public ApeBody body => big ? beast : ape;
        /// <summary>Has the shape of a monster.</summary>
        public bool Big => big;
        public bool HasShown { get; private set; }

        public PoseTrack Track { get; } = new PoseTrack();
        /// <summary>What the host last heard from this player, for the rules.</summary>
        public BodyPose Latest { get; private set; }
        public bool HasPose { get; private set; }
        public BodyPose Shown { get; private set; }
        public bool Seen { get; private set; }
        public int Seat { get; private set; }
        public PlayerRow Row { get; private set; }
        public bool Talking => Local ? MicCapture.Instance && MicCapture.Instance.Talking : mouth.Live;
        /// <summary>The person at this device. The host also owns the strays, and those are nobody.</summary>
        public bool Local => IsOwner && stray.Value == 0;
        public bool IsStray => stray.Value != 0;
        /// <summary>What this player is called in the room's list.</summary>
        public ulong Client => IsStray ? RoomState.StrayId(stray.Value) : OwnerClientId;
        private readonly NetworkVariable<byte> stray = new NetworkVariable<byte>(); private byte wantStray;
        public readonly float[] handSpeed = new float[2];
        private readonly Vector3[] lastHand = new Vector3[2]; private float acc; private string dressed; private bool ghost, big, startled; private float turnAt = -9, shineUntil; private bool turning; private const float Slow = 1.5f, Quick = 0.75f; private readonly FriendSteps steps = new FriendSteps();

        public override void OnNetworkSpawn()
        {
            if (IsServer && wantStray != 0) stray.Value = wantStray; All.Add(this); if (!IsStray) DontDestroyOnLoad(gameObject); if (Local) { Mine = this; ape.MakeOwn(); beast.MakeOwn(); } beast.gameObject.SetActive(false); if (glare) glare.SetActive(false); ape.Shown = beast.Shown = false; tag.gameObject.SetActive(!Local); RoomState.Changed += Refresh; Refresh();
        }
        public override void OnNetworkDespawn() { All.Remove(this); if (Mine == this) Mine = null; RoomState.Changed -= Refresh; }

        private void Refresh()
        {
            if (!RoomState.Instance || !RoomState.Instance.Find(Client, out PlayerRow r)) return; Row = r; Seat = r.seat; ghost = r.status is Status.Out or Status.Dead; mouth.Off = r.silenced;
            // A monster in disguise borrows somebody's name and fur along with their shape.
            PlayerRow face = r.masked && RoomState.Instance.Seat(r.face, out PlayerRow f) ? f : r; tag.Set(face); string look = Local && Preview != null ? Preview : face.look.ToString(); if (look != dressed) { dressed = look; ape.Dress(Look.Unpack(look)); beast.Dress(Look.Unpack(r.look.ToString())); }
            if (r.Shows != big && !turning) { turning = true; turnAt = Time.time; Vector3 at = Local && PlayerRig.Instance ? PlayerRig.Instance.Head : Shown.head; if (r.Shows && HasShown) Sound.Play("turn", at, startled ? 0.7f : 1, startled ? 1.4f : 1, 2, 40); }
        }
        // ---- becoming the other thing
        /// <summary>The change is being forced, or is meant to frighten: make it a fast one.</summary>
        public void Startle() => startled = true;
        /// <summary>Eyes that give a disguise away.</summary>
        public void Shine(float seconds) => shineUntil = Time.time + seconds;
        private void Turn(float dt)
        {
            bool shine = HasShown && Seen && (big || Time.time < shineUntil); if (glare && glare.activeSelf != shine) glare.SetActive(shine); if (shine) { Vector3 e = (body.eyeL.position + body.eyeR.position) / 2; glare.transform.SetPositionAndRotation(e, body.headRot); glare.transform.localScale = Vector3.one * (body.size * (big ? 1 : 0.8f + 0.2f * Mathf.Sin(Time.time * 9))); }
            body.snarl = big ? 0.12f + 0.06f * Mathf.Sin(Time.time * 1.9f + Seat) : 0; body.tremble = 0; if (!turning) return; float t = Time.time - turnAt, full = startled || !Row.Shows ? Quick : Slow; body.tremble = Row.Shows ? Mathf.Clamp01(t / full) : 0.3f; if (Row.Shows) body.snarl = Mathf.Clamp01(t / full);
            Effects fx = Effects.Instance; if (fx && Seen && Random.value < dt * 26) fx.Smoke(Shown.head + Vector3.down * 0.35f, 1, 0.8f); if (t < full) return;
            ApeBody old = body; big = Row.Shows; turning = startled = false; old.Shown = false; old.gameObject.SetActive(false); body.gameObject.SetActive(true); body.Snap(); body.Shown = Seen; if (fx && HasShown) { fx.Smoke(Shown.head + Vector3.down * 0.3f, 22, 1.5f); if (big) fx.Blood(Shown.head + Vector3.down * 0.4f, Vector3.up, 5); } if (big && HasShown) Sound.Play("beast_roar", Shown.head, Settings.Data.softScares ? 0.4f : 0.9f, 1, 3, 60);
        }
        /// <summary>Something being tried on in the shop, seen only by you until it is bought.</summary>
        public string Preview { get => preview; set { if (preview == value) return; preview = value; Refresh(); } }
        private string preview;

        /// <summary>The place changed: forget where everyone was.</summary>
        public static void ForgetAll() { foreach (NetPlayer p in All) { p.Track.Reset(); p.HasPose = p.Seen = p.HasShown = false; p.body.Snap(); p.body.Shown = false; } }
        public static NetPlayer BySeat(int seat) { foreach (NetPlayer p in All) if (p.Seat == seat) return p; return null; }

        // ---- strays: apes the host moves, for places nobody took
        /// <summary>Host only: bring in a stray for a seat that already has a line on the board.</summary>
        public static void Summon(NetworkManager net, int seat) { NetPlayer p = Instantiate(net.NetworkConfig.PlayerPrefab).GetComponent<NetPlayer>(); p.wantStray = (byte)seat; p.NetworkObject.Spawn(true); }
        public static void Dismiss(int seat) { foreach (NetPlayer p in All) if (p.stray.Value == seat && seat != 0 && p.IsSpawned) { p.NetworkObject.Despawn(); return; } }
        public static void DismissAll() { for (int i = All.Count - 1; i >= 0; i--) if (All[i].IsStray && All[i].IsSpawned) All[i].NetworkObject.Despawn(); }
        /// <summary>Host only: where a stray is now. It goes out like anyone's pose, and the host watches it the same way everyone else does.</summary>
        public void Drive(Stray s)
        {
            Vector3 f = Angle.Forward(s.yaw); Quaternion Flat(int i) => s.down[i] ? Quaternion.LookRotation(f, i == 0 ? Vector3.Cross(f, Vector3.down) : Vector3.Cross(f, Vector3.up)) : Quaternion.LookRotation((f + Vector3.down * 0.5f).normalized, i == 0 ? Vector3.Cross(f, Vector3.down) : Vector3.Cross(f, Vector3.up)); PoseFlags g = PoseFlags.None; if (s.down[0]) g |= PoseFlags.TouchL; if (s.down[1]) g |= PoseFlags.TouchR; if (s.torch) g |= PoseFlags.Torch;
            var p = new BodyPose { head = s.head, headRot = Quaternion.LookRotation(s.fwd), left = s.hands[0], right = s.hands[1], leftRot = Flat(0), rightRot = Flat(1), velocity = s.vel, c0 = s.down[0] ? 0.05f : 0.35f, c1 = s.down[0] ? 0.05f : 0.4f, c2 = s.down[1] ? 0.05f : 0.35f, c3 = s.down[1] ? 0.05f : 0.4f, flags = g };
            Latest = p; HasPose = true; ushort now = Stamp; Track.Push(now, p, Time.realtimeSinceStartupAsDouble * 1000); PoseRpc(new PosePacket(p, now));
        }

        private static ushort Stamp => (ushort)((long)(Time.realtimeSinceStartupAsDouble * 1000) & 0xffff);

        [Rpc(SendTo.NotMe, Delivery = RpcDelivery.Unreliable)]
        private void PoseRpc(PosePacket p) { BodyPose b = p.Read(); if (Track.Push(p.time, b, Time.realtimeSinceStartupAsDouble * 1000) && IsServer) { Latest = b; HasPose = true; } }

        private void LateUpdate()
        {
            if (!IsSpawned) return; float dt = Time.deltaTime; if (Row.Shows == big) turning = false; if (Local) Own(dt); else Friend(dt); Turn(dt);
        }

        private void Own(float dt)
        {
            PlayerRig rig = PlayerRig.Instance; if (!rig) return; ArmSolver s = rig.Solver; PoseFlags f = PoseFlags.None;
            for (int i = 0; i < 2; i++) { HandState h = s.hands[i]; if (h.touching && !h.latched) f |= i == 0 ? PoseFlags.TouchL : PoseFlags.TouchR; if (h.latched || rig.carrying[i]) f |= i == 0 ? PoseFlags.LatchL : PoseFlags.LatchR; }
            MicCapture mic = MicCapture.Instance; if (rig.torch) f |= PoseFlags.Torch; if (s.submerged > 0.3f) f |= PoseFlags.Water; if (mic && mic.Talking) f |= PoseFlags.Speaking;
            var p = new BodyPose { head = rig.Head, headRot = rig.HeadRot, left = rig.hands[0], right = rig.hands[1], leftRot = rig.handRots[0], rightRot = rig.handRots[1], velocity = rig.Velocity, c0 = rig.controls[0].curlIndex, c1 = rig.controls[0].curlRest, c2 = rig.controls[1].curlIndex, c3 = rig.controls[1].curlRest, voice = mic ? mic.Level : 0, flags = f };
            Apply(p, dt); HasShown = rig.Placed; body.aim = rig.Aim; body.Shown = Seen = rig.Placed && !ghost; body.watchOn = rig.InHeadset && GameDirector.Instance && rig.Placed;
            Latest = p; HasPose = rig.Placed; if (!rig.Placed) return; acc += dt; if (acc < Rate) return; acc = Mathf.Min(acc - Rate, Rate); PoseRpc(new PosePacket(p, Stamp));
        }

        private void Friend(float dt)
        {
            bool on = Track.Sample(Time.realtimeSinceStartupAsDouble * 1000, out BodyPose p) && !ghost; Seen = HasShown = on; body.Shown = on; tag.gameObject.SetActive(on && Settings.Data.names && !Row.Shows); steps.Tick(p, handSpeed, big ? Beast.Size : 1, on, dt); if (!on) return; Fight(ref p, dt);
            PlayerRig rig = PlayerRig.Instance; Vector3 me = rig ? rig.Head : p.head; p.voice = mouth.Place(p.head + p.headRot * new Vector3(0, -0.05f, 0.12f), Profile.Muted(Row.id.ToString()), dt);
            for (int i = 0; i < 2; i++) { Vector3 h = i == 0 ? p.left : p.right; if (dt > 0) handSpeed[i] = Mathf.Lerp(handSpeed[i], (h - lastHand[i]).magnitude / dt, 0.4f); lastHand[i] = h; }
            body.lookAt = (me - p.head).sqrMagnitude < 36 ? me : (Vector3?)null; Apply(p, dt); body.aim = (p.headRot * Vector3.forward + Vector3.down * 0.06f).normalized; body.beamAllowed = BeamBudget.Allows(this, me); tag.Follow(p.head, me, mouth.Live, Profile.Muted(Row.id.ToString()));
        }

        /// <summary>A beast at its victim's throat, and a victim who has stopped fighting. The real arms of either may be doing something else entirely.</summary>
        private void Fight(ref BodyPose p, float dt)
        {
            bool limp = Killing.Limp(Seat, out float gone); body.limp = Mathf.MoveTowards(body.limp, limp ? 1 : 0, dt * 2.5f); if (limp)
            {
                float jerk = Killing.Blow(gone); Quaternion q = p.headRot; p.headRot = q * Quaternion.Euler(35 * body.limp - jerk * 50, Mathf.Sin(gone * 5) * 14, 24 * body.limp * (Seat % 2 == 0 ? 1 : -1) + jerk * 18); Vector3 side = q * Vector3.right; side.y = 0; side.Normalize();
                p.left = Vector3.Lerp(p.left, p.head + new Vector3(0, -0.72f + jerk * 0.35f, 0) - side * (0.2f + jerk * 0.16f), body.limp); p.right = Vector3.Lerp(p.right, p.head + new Vector3(0, -0.74f + jerk * 0.3f, 0) + side * (0.2f + jerk * 0.2f), body.limp); p.flags &= ~(PoseFlags.TouchL | PoseFlags.TouchR | PoseFlags.LatchL | PoseFlags.LatchR); return;
            }
            if (!big || !Killing.By(Seat, out Vector3 prey, out float t)) return; Vector3 to = prey - p.head; if (to.magnitude > 3.2f) return; Vector3 fw = to.normalized, r = Vector3.Cross(Vector3.up, fw).normalized; p.headRot = Quaternion.Slerp(p.headRot, Quaternion.LookRotation(fw), 0.85f);
            float blow = t < 0 ? 0 : Killing.Blow(t); int hand = t < 0 ? -1 : t < 0.6f ? 0 : t < 1.2f ? 1 : 2; p.head += fw * (hand == 2 ? blow * 0.32f : blow * 0.1f); body.snarl = 1;
            for (int i = 0; i < 2; i++) { float s = i == 1 ? 1 : -1; bool swing = hand == i || hand == 2; Vector3 hold = prey + r * (s * 0.24f) + Vector3.down * 0.18f, up = prey + r * (s * 0.75f) + Vector3.up * 0.55f - fw * 0.5f, at = swing && t >= 0 ? Vector3.Lerp(up, hold - r * (s * 0.4f) + Vector3.down * 0.3f, blow) : hold; if (i == 0) { p.left = at; p.leftRot = Quaternion.LookRotation((prey - at + fw * 0.2f).normalized, Vector3.up); } else { p.right = at; p.rightRot = Quaternion.LookRotation((prey - at + fw * 0.2f).normalized, Vector3.up); } } p.c0 = p.c1 = p.c2 = p.c3 = 0.35f;
        }

        private void Apply(in BodyPose p, float dt)
        {
            Shown = p; body.headPos = p.head; body.headRot = p.headRot; body.hands[0] = p.left; body.hands[1] = p.right; body.handRots[0] = p.leftRot; body.handRots[1] = p.rightRot; body.velocity = p.velocity; body.flags = p.flags; body.voice = p.voice; body.curl[0] = p.c0; body.curl[1] = p.c1; body.curl[2] = p.c2; body.curl[3] = p.c3;
        }

        // ---- voice travels through the player it belongs to; the host passes it on to those close enough to hear
        [Rpc(SendTo.Server, Delivery = RpcDelivery.Unreliable)]
        public void SpeakRpc(byte seq, byte[] frame, RpcParams q = default)
        {
            if (q.Receive.SenderClientId != OwnerClientId || frame == null || frame.Length > 420 || Row.silenced || !HasPose) return; bool Gone(NetPlayer p) => p.Row.status is Status.Dead or Status.Out; bool quiet = RoomState.Instance.Info.Hunt && Gone(this); // in a hunt the dead only have each other to talk to
            foreach (NetPlayer o in All) if (o != this && !o.IsStray && o.HasPose && (!quiet || Gone(o)) && (o.Latest.head - Latest.head).sqrMagnitude < 26 * 26) HearRpc(seq, frame, RpcTarget.Single(o.OwnerClientId, RpcTargetUse.Temp));
        }
        [Rpc(SendTo.SpecifiedInParams, Delivery = RpcDelivery.Unreliable)] private void HearRpc(byte seq, byte[] frame, RpcParams to = default) => mouth.Receive(seq, frame);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Clear() { All.Clear(); Mine = null; }
    }

    /// <summary>Only the nearest few friends' lamps cast real light, so a full lobby in the dark stays smooth.</summary>
    public static class BeamBudget
    {
        public static int Max = 3; private static readonly List<(float d, NetPlayer p)> lit = new List<(float, NetPlayer)>(); private static int frame = -1;
        public static bool Allows(NetPlayer who, Vector3 me)
        {
            if (frame != Time.frameCount) { frame = Time.frameCount; lit.Clear(); foreach (NetPlayer p in NetPlayer.All) if (!p.Local && p.Seen && (p.Shown.flags & PoseFlags.Torch) != 0) { float d = (p.Shown.head - me).sqrMagnitude; if (d < 22 * 22) lit.Add((d, p)); } lit.Sort((a, b) => a.d.CompareTo(b.d)); }
            for (int i = 0; i < lit.Count && i < Max; i++) if (lit[i].p == who) return true; return false;
        }
    }
}
