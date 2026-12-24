using System.Collections.Generic;
using BeyondApe.Core;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>Stand: stares until you have had a proper look. Shy: gone the moment you turn to it. Dash: runs along a path. Told: something else moves it.</summary>
    public enum Haunt { Stand, Shy, Dash, Told }

    /// <summary>A monster that is not really there. It cannot touch anybody, and only this player's headset draws it.</summary>
    [RequireComponent(typeof(MonsterBody))]
    public sealed class Phantom : MonoBehaviour
    {
        [System.NonSerialized] public Haunt way; [System.NonSerialized] public readonly List<Vector3> path = new List<Vector3>();
        /// <summary>The player has looked straight at it for this many seconds.</summary>
        public float Seen { get; private set; }
        private MonsterBody body; private float until, yaw; private Vector3 at; private bool bather;
        private void Awake() { body = GetComponent<MonsterBody>(); bather = body is BatherBody; at = transform.position; until = Time.time + 7; }
        /// <summary>Be there now, without having walked.</summary>
        public void Put(Vector3 p) { at = p; until = Time.time + 7; }

        private void Update()
        {
            PlayerRig p = PlayerRig.Instance; if (!p) return; if (way == Haunt.Dash) { Run(p, Time.deltaTime); return; }
            Vector3 to = at + Vector3.up * 1.8f - p.Head; float d = Mathf.Max(0.01f, to.magnitude), look = Vector3.Dot(to / d, p.Forward); yaw = Angle.Towards(at, p.Head); Pose(bather ? MonsterState.Frozen : MonsterState.Stalk, p.Head, 0);
            if (look > 0.86f) Seen += Time.deltaTime; if (way == Haunt.Told) return;
            if (way == Haunt.Shy) { if (look < 0.78f && d > 3.2f && Time.time < until + 2) return; if (look >= 0.78f) Sound.Play("gone", at, 0.35f, 1.3f, 2, 24); Destroy(gameObject); return; }
            if (Seen < 0.75f && d > 4.5f && Time.time < until) return;
            if (Seen > 0.2f && Level.Current) { Sound.Play("phantom", at, Settings.Data.softScares ? 0.3f : 0.8f, 1, 5, 40); Level.Current.Flicker(Level.Current.Nav.ZoneAt(at), 0.7f); } Destroy(gameObject);
        }
        private void Run(PlayerRig p, float dt)
        {
            if (path.Count == 0) { Destroy(gameObject); return; } Vector3 d = path[0] - at; d.y = 0; float l = d.magnitude; if (l < 0.3f) { path.RemoveAt(0); return; }
            yaw = Angle.Wrap(yaw + Angle.Wrap(Mathf.Atan2(d.x, d.z) - yaw) * Mathf.Min(1, dt * 14)); at += d / l * Mathf.Min(l, dt * 9.5f); at.y = Mathf.Lerp(at.y, path[0].y, Mathf.Min(1, dt * 10)); Pose(MonsterState.Chase, at + Angle.Forward(yaw) * 6 + Vector3.up * 1.4f, 6.5f);
        }
        private void Pose(MonsterState s, Vector3 look, float speed) { transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw * Mathf.Rad2Deg, 0)); body.Set(s, at, yaw, look, speed, 0, 2, false); }
    }
}
