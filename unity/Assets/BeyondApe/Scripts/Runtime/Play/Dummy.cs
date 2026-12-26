using System.Collections.Generic;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>
    /// A plaster ape on a chair or in a corner. It never moves while you look at it. When you look away its head turns to follow you,
    /// and when you look back it is simply looking at you. Every player sees this happen to them, so nothing about it is sent to anybody.
    /// </summary>
    public sealed class Dummy : MonoBehaviour
    {
        public Transform head;
        [Tooltip("It stands with its face to a wall, and takes much longer to turn round.")] public bool wall;
        [Tooltip("A paper hat, for the birthday in the Party Room.")] public GameObject hat; public bool party;
        public static readonly List<Dummy> All = new List<Dummy>();
        private const float Near = 12, Neck = 118;
        private float unseen, wait; private Quaternion home; private int turned;

        private void Awake() { if (hat) hat.SetActive(party); home = head.localRotation; All.Add(this); wait = Random.Range(0.8f, 3f) * (wall ? 4 : 1); }
        private void OnDestroy() => All.Remove(this);
        public bool Watched(Vector3 eye, Vector3 way) => Vector3.Dot(way, (head.position - eye).normalized) > 0.42f;

        private void Update()
        {
            PlayerRig p = PlayerRig.Instance; if (!p) return; Vector3 eye = p.Head, d = eye - head.position; if (d.sqrMagnitude > Near * Near) { unseen = 0; return; }
            if (Watched(eye, p.Forward)) { unseen = 0; return; } if ((unseen += Time.deltaTime) < wait) return; unseen = 0; wait = Random.Range(0.6f, 2.2f) * (wall ? 3 : 1); Face(eye);
        }
        /// <summary>Look at a point, as far round as a neck goes and then a little further.</summary>
        public void Face(Vector3 at)
        {
            Vector3 d = head.parent.InverseTransformPoint(at) - head.localPosition; float yaw = Mathf.Clamp(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, -Neck, Neck), pitch = Mathf.Clamp(-Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg, -34, 40);
            Quaternion to = Quaternion.Euler(pitch, yaw, Mathf.Abs(yaw) > 80 ? Mathf.Sign(yaw) * 9 : 0) * home; if (Quaternion.Angle(to, head.localRotation) < 14) return; head.localRotation = to;
            if (++turned > 1 && (at - head.position).sqrMagnitude < 16) Sound.Play("bone" + Random.Range(0, 2), head.position, 0.22f, 0.7f + Random.value * 0.2f, 0.8f, 9);
        }
    }
}
