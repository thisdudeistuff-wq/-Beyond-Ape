using System;
using System.Collections.Generic;
using BeyondApe.Core;
using Unity.Netcode;
using UnityEngine;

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

        public ApeBody body; public NameTag tag; public VoiceOut mouth;

        public PoseTrack Track { get; } = new PoseTrack();
        /// <summary>What the host last heard from this player, for the rules.</summary>
        public BodyPose Latest { get; private set; }
        public bool HasPose { get; private set; }
        public BodyPose Shown { get; private set; }
        public bool Seen { get; private set; }
        public int Seat { get; private set; }
        public PlayerRow Row { get; private set; }
        public bool Talking => IsOwner ? MicCapture.Instance && MicCapture.Instance.Talking : mouth.Live;
        public readonly float[] handSpeed = new float[2];
        private readonly Vector3[] lastHand = new Vector3[2]; private float acc; private string dressed; private bool ghost;

        public override void OnNetworkSpawn()
        {
            All.Add(this); DontDestroyOnLoad(gameObject); if (IsOwner) { Mine = this; body.MakeOwn(); } body.Shown = false; tag.gameObject.SetActive(!IsOwner); RoomState.Changed += Refresh; Refresh();
        }
        public override void OnNetworkDespawn() { All.Remove(this); if (Mine == this) Mine = null; RoomState.Changed -= Refresh; }

        private void Refresh()
        {
            if (!RoomState.Instance || !RoomState.Instance.Find(OwnerClientId, out PlayerRow r)) return; Row = r; Seat = r.seat; ghost = r.status == Status.Out; tag.Set(r); mouth.Off = r.silenced;
            string look = IsOwner && Preview != null ? Preview : r.look.ToString(); if (look != dressed) { dressed = look; body.Dress(Look.Unpack(look)); }
        }
        /// <summary>Something being tried on in the shop, seen only by you until it is bought.</summary>
        public string Preview { get => preview; set { if (preview == value) return; preview = value; Refresh(); } }
        private string preview;

        /// <summary>The place changed: forget where everyone was.</summary>
        public static void ForgetAll() { foreach (NetPlayer p in All) { p.Track.Reset(); p.HasPose = p.Seen = false; p.body.Snap(); p.body.Shown = false; } }
        public static NetPlayer BySeat(int seat) { foreach (NetPlayer p in All) if (p.Seat == seat) return p; return null; }

        private static ushort Stamp => (ushort)((long)(Time.realtimeSinceStartupAsDouble * 1000) & 0xffff);

        [Rpc(SendTo.NotMe, Delivery = RpcDelivery.Unreliable)]
        private void PoseRpc(PosePacket p) { BodyPose b = p.Read(); if (Track.Push(p.time, b, Time.realtimeSinceStartupAsDouble * 1000) && IsServer) { Latest = b; HasPose = true; } }

        private void LateUpdate()
        {
            if (!IsSpawned) return; float dt = Time.deltaTime; if (IsOwner) Own(dt); else Friend(dt);
        }

        private void Own(float dt)
        {
            PlayerRig rig = PlayerRig.Instance; if (!rig) return; ArmSolver s = rig.Solver; PoseFlags f = PoseFlags.None;
            for (int i = 0; i < 2; i++) { HandState h = s.hands[i]; if (h.touching && !h.latched) f |= i == 0 ? PoseFlags.TouchL : PoseFlags.TouchR; if (h.latched || rig.carrying[i]) f |= i == 0 ? PoseFlags.LatchL : PoseFlags.LatchR; }
            MicCapture mic = MicCapture.Instance; if (rig.torch) f |= PoseFlags.Torch; if (s.submerged > 0.3f) f |= PoseFlags.Water; if (mic && mic.Talking) f |= PoseFlags.Speaking;
            var p = new BodyPose { head = rig.Head, headRot = rig.HeadRot, left = rig.hands[0], right = rig.hands[1], leftRot = rig.handRots[0], rightRot = rig.handRots[1], velocity = rig.Velocity, c0 = rig.controls[0].curlIndex, c1 = rig.controls[0].curlRest, c2 = rig.controls[1].curlIndex, c3 = rig.controls[1].curlRest, voice = mic ? mic.Level : 0, flags = f };
            Apply(p, dt); body.aim = rig.Aim; body.Shown = Seen = rig.Placed && !ghost; body.watchOn = rig.InHeadset && GameDirector.Instance && rig.Placed;
            Latest = p; HasPose = rig.Placed; if (!rig.Placed) return; acc += dt; if (acc < Rate) return; acc = Mathf.Min(acc - Rate, Rate); PoseRpc(new PosePacket(p, Stamp));
        }

        private void Friend(float dt)
        {
            bool on = Track.Sample(Time.realtimeSinceStartupAsDouble * 1000, out BodyPose p) && !ghost; Seen = on; body.Shown = on; tag.gameObject.SetActive(on && Settings.Data.names); if (!on) return;
            PlayerRig rig = PlayerRig.Instance; Vector3 me = rig ? rig.Head : p.head; p.voice = mouth.Place(p.head + p.headRot * new Vector3(0, -0.05f, 0.12f), Profile.Muted(Row.id.ToString()), dt);
            for (int i = 0; i < 2; i++) { Vector3 h = i == 0 ? p.left : p.right; if (dt > 0) handSpeed[i] = Mathf.Lerp(handSpeed[i], (h - lastHand[i]).magnitude / dt, 0.4f); lastHand[i] = h; }
            body.lookAt = (me - p.head).sqrMagnitude < 36 ? me : (Vector3?)null; Apply(p, dt); body.aim = (p.headRot * Vector3.forward + Vector3.down * 0.06f).normalized; body.beamAllowed = BeamBudget.Allows(this, me); tag.Follow(p.head, me, mouth.Live, Profile.Muted(Row.id.ToString()));
        }

        private void Apply(in BodyPose p, float dt)
        {
            Shown = p; body.headPos = p.head; body.headRot = p.headRot; body.hands[0] = p.left; body.hands[1] = p.right; body.handRots[0] = p.leftRot; body.handRots[1] = p.rightRot; body.velocity = p.velocity; body.flags = p.flags; body.voice = p.voice; body.curl[0] = p.c0; body.curl[1] = p.c1; body.curl[2] = p.c2; body.curl[3] = p.c3;
        }

        // ---- voice travels through the player it belongs to; the host passes it on to those close enough to hear
        [Rpc(SendTo.Server, Delivery = RpcDelivery.Unreliable)]
        public void SpeakRpc(byte seq, byte[] frame, RpcParams q = default)
        {
            if (q.Receive.SenderClientId != OwnerClientId || frame == null || frame.Length > 420 || Row.silenced || !HasPose) return;
            foreach (NetPlayer o in All) if (o != this && o.HasPose && (o.Latest.head - Latest.head).sqrMagnitude < 26 * 26) HearRpc(seq, frame, RpcTarget.Single(o.OwnerClientId, RpcTargetUse.Temp));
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
            if (frame != Time.frameCount) { frame = Time.frameCount; lit.Clear(); foreach (NetPlayer p in NetPlayer.All) if (!p.IsOwner && p.Seen && (p.Shown.flags & PoseFlags.Torch) != 0) { float d = (p.Shown.head - me).sqrMagnitude; if (d < 22 * 22) lit.Add((d, p)); } lit.Sort((a, b) => a.d.CompareTo(b.d)); }
            for (int i = 0; i < lit.Count && i < Max; i++) if (lit[i].p == who) return true; return false;
        }
    }
}
