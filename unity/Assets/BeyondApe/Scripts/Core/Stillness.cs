using UnityEngine;

namespace BeyondApe.Core
{
    /// <summary>
    /// Tells a headset on somebody's head from one lying on a desk. Nobody can hold their head perfectly still,
    /// so one that has not moved a few millimetres for a couple of seconds is not being worn.
    /// </summary>
    public sealed class Stillness
    {
        public const float Seconds = 2, Metres = 0.004f, Degrees = 0.4f;
        private Vector3 at, ahead = Vector3.forward; private float since; private bool any;

        /// <summary>Where it is now, which way it faces, and the time.</summary>
        public void See(Vector3 pos, Vector3 forward, float now)
        {
            float turn = Mathf.Sin(Degrees * Mathf.Deg2Rad); if (any && (pos - at).sqrMagnitude < Metres * Metres && (forward - ahead).sqrMagnitude < turn * turn) return;
            any = true; at = pos; ahead = forward; since = now;
        }
        public bool Still(float now) => !any || now - since > Seconds;
    }
}
