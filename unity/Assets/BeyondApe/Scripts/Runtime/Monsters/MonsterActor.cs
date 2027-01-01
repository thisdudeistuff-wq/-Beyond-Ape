using System;
using System.Collections.Generic;
using BeyondApe.Core;
using Unity.Netcode;
using UnityEngine;

namespace BeyondApe
{
    public struct MonsterNet : INetworkSerializable, IEquatable<MonsterNet>
    {
        public MonsterState state; public byte id, target, victim, pose; public Half speed; public Vector3 look;
        public void NetworkSerialize<T>(BufferSerializer<T> s) where T : IReaderWriter { s.SerializeValue(ref state); s.SerializeValue(ref id); s.SerializeValue(ref target); s.SerializeValue(ref victim); s.SerializeValue(ref pose); s.SerializeValue(ref speed.bits); s.SerializeValue(ref look); }
        public bool Equals(MonsterNet o) => state == o.state && id == o.id && target == o.target && victim == o.victim && pose == o.pose && speed.bits == o.speed.bits && look == o.look;
        /// <summary>A speed in centimetres a second.</summary>
        public struct Half { public ushort bits; public float Value { get => bits / 100f; set => bits = (ushort)Mathf.Clamp(value * 100, 0, 65535); } }
    }

    /// <summary>
    /// A monster as everyone sees it. The host's rules move it; a NetworkTransform carries it to the other players.
    /// This part gives it a voice and lets it be hit, and hands its state to the body that animates it.
    /// </summary>
    [RequireComponent(typeof(MonsterBody))]
    public sealed class MonsterActor : NetworkBehaviour
    {
        public static readonly List<MonsterActor> All = new List<MonsterActor>();
        public MonsterKind kind;
        private readonly NetworkVariable<MonsterNet> net = new NetworkVariable<MonsterNet>();
        private static readonly string[] Breath = { "lank_breath", "hark_click", "bather_hum", "", "", "husk_breath" };

        public MonsterNet State => net.Value; public MonsterBody Body { get; private set; }
        public bool Hidden => net.Value.state == MonsterState.Hidden;
        /// <summary>It looks like a friend, and nothing in the game may give it away.</summary>
        public bool Disguised => Body is DoubleBody b ? !b.Open : kind == MonsterKind.Husk && net.Value.state == MonsterState.Idle;
        private Loop voice, scrape; private float hitAt; private MonsterNet want; private float sendAt; private bool pending;

        private void Awake() => Body = GetComponent<MonsterBody>();
        public override void OnNetworkSpawn()
        {
            All.Add(this); if (IsServer && pending) net.Value = want; if (kind != MonsterKind.Duplicate) voice = Sound.Loop(Breath[(int)kind], transform.position, 0.6f, 1.8f, 26, 0.7f); if (kind == MonsterKind.Bather) scrape = Sound.Loop("bather_scrape", transform.position, 0, 1.4f, 20);
        }
        public override void OnNetworkDespawn() { All.Remove(this); voice?.Stop(0.4f); scrape?.Stop(0.4f); }

        /// <summary>Host only: follow the rules.</summary>
        public void Drive(Monster m)
        {
            transform.SetPositionAndRotation(m.pos, Quaternion.Euler(0, m.yaw * Mathf.Rad2Deg, 0));
            var n = new MonsterNet { state = m.state, id = (byte)m.id, target = (byte)m.target, victim = (byte)m.victim, pose = (byte)m.pose, look = m.look }; n.speed.Value = m.speed; want = n; if (!IsSpawned) { pending = true; return; }
            if (n.state != net.Value.state || n.target != net.Value.target || n.victim != net.Value.victim || n.pose != net.Value.pose || Time.time >= sendAt) { sendAt = Time.time + 1f / 15; net.Value = n; }
        }

        private void Update()
        {
            if (!IsSpawned) return; MonsterNet n = net.Value; bool hidden = Hidden; Body.id = n.id; Body.Set(n.state, transform.position, transform.eulerAngles.y * Mathf.Deg2Rad, n.look, n.speed.Value, n.target > 0 ? n.target : n.victim, n.pose, hidden);
            if (voice != null) { voice.pos = transform.position + Vector3.up * (kind == MonsterKind.Hark ? 1.3f : 1.7f); voice.gain = hidden || n.state == MonsterState.Idle ? 0 : n.state == MonsterState.Loom ? 0 : n.state == MonsterState.Stalk ? 0.25f : n.state == MonsterState.Chase ? 1.1f : n.state == MonsterState.Frozen ? kind == MonsterKind.Bather ? 0 : 0.5f : 0.7f; voice.rate = n.state == MonsterState.Chase ? 1.35f : 1; }
            if (scrape != null) { scrape.pos = transform.position; scrape.gain = hidden || n.state == MonsterState.Frozen ? 0 : Mathf.Min(0.8f, n.speed.Value * 0.3f); }
            Struck();
        }

        /// <summary>Slapping one works, and it is how you save a friend.</summary>
        private void Struck()
        {
            PlayerRig p = PlayerRig.Instance; if (Hidden || !p || p.held || Time.time - hitAt < 0.45f || !GameDirector.Instance || !RoomState.Instance.Me(out PlayerRow me) || me.status != Status.Alive) return; Vector3 a = transform.position;
            for (int i = 0; i < 2; i++) { Vector3 h = p.hands[i]; float v = p.handVel[i].magnitude; if (Angle.Flat(h, a) < 0.62f && h.y > a.y - 0.2f && h.y < a.y + (kind == MonsterKind.Duplicate ? 1.2f : kind == MonsterKind.Hark ? 1.9f : 2.4f) && v > 2.2f) { hitAt = Time.time; GameDirector.Instance.HitRpc(net.Value.id, v); p.Buzz(i, 1, 0.12f); return; } }
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Clear() => All.Clear();
    }
}
