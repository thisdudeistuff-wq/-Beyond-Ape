using BeyondApe.Core;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>A monster that is not really there. It stands and stares, and is gone a moment after you look at it.</summary>
    [RequireComponent(typeof(MonsterBody))]
    public sealed class Phantom : MonoBehaviour
    {
        private MonsterBody body; private float seen, until; private Vector3 at; private bool bather;
        private void Awake() { body = GetComponent<MonsterBody>(); bather = body is BatherBody; at = transform.position; until = Time.time + 7; }
        private void Update()
        {
            PlayerRig p = PlayerRig.Instance; if (!p) return; Vector3 to = at + Vector3.up * 1.8f - p.Head; float d = to.magnitude; float yaw = Angle.Towards(at, p.Head); transform.rotation = Quaternion.Euler(0, yaw * Mathf.Rad2Deg, 0); body.Set(bather ? MonsterState.Frozen : MonsterState.Stalk, at, yaw, p.Head, 0, 0, 2, false);
            if (Vector3.Dot(to / d, p.Forward) > 0.86f) seen += Time.deltaTime; if (seen < 0.75f && d > 4.5f && Time.time < until) return;
            if (seen > 0.2f && Level.Current) { Sound.Play("phantom", at, Settings.Data.softScares ? 0.3f : 0.8f, 1, 5, 40); Level.Current.Flicker(Level.Current.Nav.ZoneAt(at), 0.7f); } Destroy(gameObject);
        }
    }
}
