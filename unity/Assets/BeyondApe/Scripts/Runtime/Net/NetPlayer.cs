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

        [Tooltip("The ape, and the three monsters it can become. Only one is awake at a time, and a monster nobody has been yet costs nothing.")] public ApeBody ape; public ApeBody[] beasts = new ApeBody[3]; public NameTag tag; public VoiceOut mouth;
        [Tooltip("Two points of light, for eyes that catch a lamp the wrong way.")] public GameObject glare;
        /// <summary>Whichever body this player has right now.</summary>
        public ApeBody body => big ? beasts[(int)shape] : ape;
        /// <summary>Which monster this body is right now, or nothing for an ape.</summary>
        public BeastInfo Form => big ? Catalog.Of(shape) : null;
        public float Size => big ? Catalog.Of(shape).size : 1;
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
        private readonly Vector3[] lastHand = new Vector3[2]; private float acc; private string dressed; private bool ghost, big, startled; private BeastKind shape; private float turnAt = -9, shineUntil, work; private bool turning; private const float Slow = 1.5f, Quick = 0.75f; private readonly FriendSteps steps = new FriendSteps();

        public override void OnNetworkSpawn()
        {
            if (IsServer && wantStray != 0) stray.Value = wantStray; All.Add(this); if (IsStray) Killing.Let(stray.Value); else DontDestroyOnLoad(gameObject); if (Local) { Mine = this; ape.MakeOwn(); } foreach (ApeBody b in beasts) b.gameObject.SetActive(false); if (glare) glare.SetActive(false); ape.Shown = false; tag.gameObject.SetActive(!Local); RoomState.Changed += Refresh; Refresh();
        }
        public override void OnNetworkDespawn() { All.Remove(this); if (Mine == this) Mine = null; RoomState.Changed -= Refresh; }

        private void Refresh()
        {
            if (!RoomState.Instance || !RoomState.Instance.Find(Client, out PlayerRow r)) return; Row = r; Seat = r.seat; if (!r.id.Equals(idOf)) { idOf = r.id; id = r.id.ToString(); } ghost = r.status is Status.Out or Status.Dead; mouth.Off = r.silenced;
            // A monster in disguise borrows somebody's name and fur along with their shape.
            PlayerRow face = r.masked && RoomState.Instance.Seat(r.face, out PlayerRow f) ? f : r; tag.Set(face); string look = Local && Preview != null ? Preview : face.look.ToString(); if (look != dressed) { dressed = look; ape.Dress(Look.Unpack(look)); if (big) body.Dress(Look.Unpack(r.look.ToString())); }
            if (!Right(r) && !turning) { turning = true; turnAt = Time.time; Vector3 at = Local && PlayerRig.Instance ? PlayerRig.Instance.Head : Shown.head; if (r.Shows && HasShown) Sound.Play("turn", at, startled ? 0.7f : 1, startled ? 1.4f : 1, 2, 40); }
        }
        // ---- becoming the other thing
        /// <summary>This one looks like a monster, and its right arm is a blade.</summary>
        public bool Bladed => big && Form.arms == Arms.Blade;
        /// <summary>Does the body fit the part? One monster can also turn into another.</summary>
        private bool Right(in PlayerRow r) => r.Shows == big && (!big || r.kind == shape);
        /// <summary>The change is being forced, or is meant to frighten: make it a fast one.</summary>
        public void Startle() => startled = true;
        /// <summary>Eyes that give a disguise away.</summary>
        public void Shine(float seconds) => shineUntil = Time.time + seconds;
        /// <summary>How hard this monster is working right now, from 0 to 1. It wears off in a second or two.</summary>
        public float Busy => work;
        public void Work(float k) => work = Mathf.Max(work, k);
        private void Turn(float dt)
        {
            work = Mathf.MoveTowards(work, big && Killing.By(Seat, out _, out _) ? 0.8f : 0, dt * 0.7f);
            bool shine = HasShown && Seen && (big || Time.time < shineUntil); if (glare && glare.activeSelf != shine) glare.SetActive(shine); if (shine) { Vector3 e = (body.eyeL.position + body.eyeR.position) / 2; glare.transform.SetPositionAndRotation(e, body.headRot); glare.transform.localScale = Vector3.one * (body.size * (big ? 1 : 0.8f + 0.2f * Mathf.Sin(Time.time * 9))); }
            body.snarl = big ? 0.12f + 0.06f * Mathf.Sin(Time.time * 1.9f + Seat) + 0.5f * work : 0; body.tremble = 0; if (!turning) return; float t = Time.time - turnAt, full = startled || !Row.Shows ? Quick : Slow; body.tremble = Row.Shows ? Mathf.Clamp01(t / full) : 0.3f; if (Row.Shows) body.snarl = Mathf.Clamp01(t / full);
            Effects fx = Effects.Instance; if (fx && Seen && Random.value < dt * 26) fx.Smoke(Shown.head + Vector3.down * 0.35f, 1, 0.8f); if (t < full) return;
            ApeBody old = body; big = Row.Shows; if (big) shape = (BeastKind)Mathf.Min((int)Row.kind, beasts.Length - 1); turning = startled = false; old.Shown = false; old.gameObject.SetActive(false); body.gameObject.SetActive(true); if (big) { if (Local && !body.own) body.MakeOwn(); body.Dress(Look.Unpack(Row.look.ToString())); } body.Snap(); body.Shown = Seen; if (fx && HasShown) { fx.Smoke(Shown.head + Vector3.down * 0.3f, 22, 1.5f); if (big && Blood.Instance) Blood.Instance.Burst(Shown.head + Vector3.down * 0.4f, Vector3.up, 7, 0.9f); } if (big && HasShown) { Sound.Play(Form.roar, Shown.head, Settings.Data.softScares ? 0.4f : 0.9f, 1, 3, 60); if (Bladed) Sound.Play("draw", Shown.right, 0.8f, 0.9f, 1.6f, 24); }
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
            Vector3 right = s.hands[1]; Quaternion turn = Flat(1); if (s.armed)
            {
                // Held up beside it, then brought across in one long stroke, or driven straight in.
                Quaternion q = Quaternion.Euler(0, s.yaw * Mathf.Rad2Deg, 0); float k = Mathf.Clamp01(s.Swing), u = k * k * (3 - 2 * k), z = big ? Size : 1.42f; bool cuts = k < 1; g &= ~PoseFlags.TouchR; right = s.head + q * (cuts && s.thrust ? new Vector3(0.24f, -0.24f, 0.05f + 0.55f * Mathf.Sin(u * Mathf.PI)) : cuts ? new Vector3(Mathf.Lerp(0.52f, -0.38f, u), Mathf.Lerp(0.05f, -0.34f, u), 0.30f + 0.22f * Mathf.Sin(u * Mathf.PI)) : new Vector3(0.40f, -0.26f, 0.24f)) * z; Vector3 point = q * (cuts && s.thrust ? new Vector3(0.05f, 0.08f, 1) : cuts ? new Vector3(Mathf.Lerp(0.9f, -1.1f, u), Mathf.Lerp(0.75f, -0.1f, u), 0.75f) : new Vector3(0.25f, 0.9f, 0.35f)).normalized; turn = Blade.Along(point, q * Vector3.right);
            }
            var p = new BodyPose { head = s.head, headRot = Quaternion.LookRotation(s.fwd), left = s.hands[0], right = right, leftRot = Flat(0), rightRot = turn, velocity = s.vel, c0 = s.down[0] ? 0.05f : 0.35f, c1 = s.down[0] ? 0.05f : 0.4f, c2 = s.down[1] ? 0.05f : 0.35f, c3 = s.down[1] ? 0.05f : 0.4f, flags = g };
            Latest = p; HasPose = true; ushort now = Stamp; Track.Push(now, p, Time.realtimeSinceStartupAsDouble * 1000); PoseRpc(new PosePacket(p, now));
        }

        private static ushort Stamp => (ushort)((long)(Time.realtimeSinceStartupAsDouble * 1000) & 0xffff);

        [Rpc(SendTo.NotMe, Delivery = RpcDelivery.Unreliable, InvokePermission = RpcInvokePermission.Owner)]
        private void PoseRpc(PosePacket p) { BodyPose b = p.Read(); if (Track.Push(p.time, b, Time.realtimeSinceStartupAsDouble * 1000) && IsServer) { Latest = b; HasPose = true; if (!IsStray && !Local) RoomState.Instance.Watch(this, b.head); } }

        private void LateUpdate()
        {
            if (!IsSpawned) return; float dt = PlayerRig.Tick; if (Right(Row)) turning = false; if (Local) Own(dt); else Friend(dt); Turn(dt);
        }

        private void Own(float dt)
        {
            PlayerRig rig = PlayerRig.Instance; if (!rig) return; ArmSolver s = rig.Solver; PoseFlags f = PoseFlags.None;
            for (int i = 0; i < 2; i++) { HandState h = s.hands[i]; if (h.touching && !h.latched) f |= i == 0 ? PoseFlags.TouchL : PoseFlags.TouchR; if (h.latched || rig.carrying[i]) f |= i == 0 ? PoseFlags.LatchL : PoseFlags.LatchR; }
            MicCapture mic = MicCapture.Instance; if (rig.torch) f |= PoseFlags.Torch; if (s.submerged > 0.3f) f |= PoseFlags.Water; if (mic && mic.Talking) f |= PoseFlags.Speaking; if (!rig.InHeadset) f |= PoseFlags.Desk; if (!big && Miner.Instance && Miner.Instance.Drawn >= 0) f |= Miner.Instance.Drawn == 0 ? PoseFlags.ArmL : PoseFlags.ArmR;
            var p = new BodyPose { head = rig.Head, headRot = rig.HeadRot, left = rig.hands[0], right = rig.hands[1], leftRot = rig.handRots[0], rightRot = rig.handRots[1], velocity = rig.Velocity, c0 = rig.controls[0].curlIndex, c1 = rig.controls[0].curlRest, c2 = rig.controls[1].curlIndex, c3 = rig.controls[1].curlRest, voice = mic ? mic.Level : 0, flags = f };
            Apply(p, dt); HasShown = rig.Placed; body.aim = rig.Aim; body.Shown = Seen = rig.Placed && !ghost && !Killing.Gone(Seat); body.watchOn = rig.InHeadset && GameDirector.Instance && rig.Placed;
            Latest = p; HasPose = rig.Placed; if (!rig.Placed) return; acc += dt; if (acc < Rate) return; acc = Mathf.Min(acc - Rate, Rate); PoseRpc(new PosePacket(p, Stamp));
        }

        /// <summary>The middle of a palm, as seen from the hand that is drawn: where to hang something from.</summary>
        public Vector3 Palm(int i) { Transform t = body.arms[i * 3 + 2]; Vector3 at = i == 0 ? Shown.left : Shown.right; Quaternion q = i == 0 ? Shown.leftRot : Shown.rightRot; return Quaternion.Inverse(t.rotation) * (at + q * ((i == 0 ? Vector3.right : Vector3.left) * 0.045f + Vector3.forward * 0.03f) * Size - t.position); }
        /// <summary>Something else decides where this body is right now. What the network said stays as it was.</summary>
        public void Repose(in BodyPose p) => Apply(p, 0);

        private Unity.Collections.FixedString64Bytes idOf; private string id = "";
        private void Friend(float dt)
        {
            bool on = Track.Sample(Time.realtimeSinceStartupAsDouble * 1000, out BodyPose p) && !ghost && !Killing.Gone(Seat); Seen = HasShown = on; body.Shown = on; tag.gameObject.SetActive(on && Settings.Data.names && !Row.Shows); steps.Tick(p, handSpeed, Form, on, dt, body); if (!on) return;
            PlayerRig rig = PlayerRig.Instance; Vector3 me = rig ? rig.Head : p.head; p.voice = mouth.Place(p.head + p.headRot * new Vector3(0, -0.05f, 0.12f), Profile.Muted(id), dt);
            for (int i = 0; i < 2; i++) { Vector3 h = i == 0 ? p.left : p.right; if (dt > 0) handSpeed[i] = Mathf.Lerp(handSpeed[i], (h - lastHand[i]).magnitude / dt, 0.4f); lastHand[i] = h; }
            body.lookAt = (me - p.head).sqrMagnitude < 36 ? me : (Vector3?)null; Apply(p, dt); body.aim = (p.headRot * Vector3.forward + Vector3.down * 0.06f).normalized; body.beamAllowed = BeamBudget.Allows(this, me); tag.Follow(p.head, me, mouth.Live, Profile.Muted(id)); body.who = Seat; body.every = Turns.Every((p.head - me).magnitude / Size, body.Watched, Quality.Strain);
        }

        private void Apply(in BodyPose p, float dt)
        {
            Shown = p; body.headPos = p.head; body.headRot = p.headRot; body.hands[0] = p.left; body.hands[1] = p.right; body.handRots[0] = p.leftRot; body.handRots[1] = Bladed ? Blade.Rest(p.right, p.rightRot, Size) : p.rightRot; body.velocity = p.velocity; body.flags = p.flags; body.voice = p.voice; body.lips = Local ? MicCapture.Instance ? MicCapture.Instance.Lips : null : mouth.Lips; body.curl[0] = p.c0; body.curl[1] = p.c1; body.curl[2] = p.c2; body.curl[3] = p.c3;
        }

        private const int Voices = 6; private float spokeAt = -9;
        /// <summary>Host only: how many others who are talking right now are nearer to this listener than this one is.</summary>
        private int Nearer(NetPlayer o) { float d = (o.Latest.head - Latest.head).sqrMagnitude; int n = 0; foreach (NetPlayer t in All) if (t != this && t != o && Time.time - t.spokeAt < 0.3f && (t.Latest.head - o.Latest.head).sqrMagnitude < d) n++; return n; }
        // ---- voice travels through the player it belongs to; the host passes it on to those close enough to hear
        [Rpc(SendTo.Server, Delivery = RpcDelivery.Unreliable, InvokePermission = RpcInvokePermission.Owner)]
        public void SpeakRpc(byte seq, byte[] frame, RpcParams q = default)
        {
            if (q.Receive.SenderClientId != OwnerClientId || frame == null || frame.Length > 420 || Row.silenced || !HasPose || !RoomState.Instance.guard.Fair(OwnerClientId, Guard.Kind.Voice, Time.time)) return; bool Gone(NetPlayer p) => p.Row.status is Status.Dead or Status.Out; bool quiet = RoomState.Instance.Info.Hunt && RoomState.Instance.Info.mode != GameMode.Sandbox && Gone(this); // in a hunt the dead only have each other to talk to
            // Nobody can follow more than a few voices at once, so each player gets the nearest ones. It keeps a full, loud lobby from choking the host's connection.
            spokeAt = Time.time; foreach (NetPlayer o in All) if (o != this && !o.IsStray && o.HasPose && (!quiet || Gone(o)) && (o.Latest.head - Latest.head).sqrMagnitude < 26 * 26 && Nearer(o) < Voices) HearRpc(seq, frame, RpcTarget.Single(o.OwnerClientId, RpcTargetUse.Temp));
        }
        [Rpc(SendTo.SpecifiedInParams, Delivery = RpcDelivery.Unreliable, InvokePermission = RpcInvokePermission.Server)] private void HearRpc(byte seq, byte[] frame, RpcParams to = default) => mouth.Receive(seq, frame);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Clear() { All.Clear(); Mine = null; }
    }

    /// <summary>Only the nearest few friends' lamps cast real light, so a full lobby in the dark stays smooth.</summary>
    public static class BeamBudget
    {
        public static int Max = 3; private static readonly List<(float d, NetPlayer p)> lit = new List<(float, NetPlayer)>(); private static int frame = -1; private static readonly System.Comparison<(float d, NetPlayer p)> Nearest = (a, b) => a.d.CompareTo(b.d);
        public static bool Allows(NetPlayer who, Vector3 me)
        {
            if (frame != Time.frameCount) { frame = Time.frameCount; lit.Clear(); foreach (NetPlayer p in NetPlayer.All) if (!p.Local && p.Seen && (p.Shown.flags & PoseFlags.Torch) != 0) { float d = (p.Shown.head - me).sqrMagnitude; if (d < 22 * 22) lit.Add((d, p)); } if (lit.Count > 1) lit.Sort(Nearest); int near = 0; foreach (NetPlayer p in NetPlayer.All) if (!p.Local && p.Seen && (p.Shown.head - me).sqrMagnitude < 81) near++; foreach (MonsterActor m in MonsterActor.All) if (m && (m.transform.position - me).sqrMagnitude < 81) near++; Quality.Crowd(near); }
            for (int i = 0; i < lit.Count && i < Max; i++) if (lit[i].p == who) return true; return false;
        }
    }
}
