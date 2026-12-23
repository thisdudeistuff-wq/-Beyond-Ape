using BeyondApe.Core;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>A named spot in a map. Move it in the Scene view and the game follows: spawn points, puzzle parts, tapes, screens.</summary>
    public sealed class LevelMarker : MonoBehaviour
    {
        public string kind;
        public int index;
        public string id;
        [Tooltip("What this means depends on the kind: the size of a doorway, a mirror or a board.")] public Vector3 size;

        public float Yaw => transform.eulerAngles.y * Mathf.Deg2Rad;
        public Marker Data => new Marker { kind = kind, pos = transform.position, yaw = Yaw, index = index, id = id, size = size };

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            Gizmos.color = kind == "spawn" ? Color.green : kind == "shard" ? new Color(1, 0.6f, 0.1f) : new Color(0.4f, 0.8f, 1); Gizmos.DrawWireSphere(transform.position, 0.09f); Gizmos.DrawRay(transform.position, (kind == "spawn" || kind == "monster" ? 0.35f : -0.35f) * transform.forward); // people face +Z, things on walls face -Z like Unity UI
        }
#endif
    }
}
