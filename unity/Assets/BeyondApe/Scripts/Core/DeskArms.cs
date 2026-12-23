using UnityEngine;

namespace BeyondApe.Core
{
    /// <summary>
    /// The pair of simulated arms the keyboard drives when there is no headset. They paddle and push off through the same physics as real hands.
    /// Positions are relative to the rig.
    /// </summary>
    public sealed class DeskArms
    {
        public const float Eye = 0.6f;
        private const float Low = -0.56f;
        public static Vector3 Head => new Vector3(0, Eye, 0);

        /// <summary>Where each hand is, and how far it is stretched out to grab: 0 at rest, 1 fully out.</summary>
        public readonly Vector3[] pos = new Vector3[2];
        public readonly float[] reach = new float[2];
        private readonly Vector3[] pose = { new Vector3(-0.22f, -0.3f, 0.2f), new Vector3(0.22f, -0.3f, 0.2f) };
        private float phase, jumpT = -1;

        /// <summary>One frame. x and f are the way to go, sideways and forwards; heading and pitch are in degrees.</summary>
        public void Step(float dt, float x, float f, bool fast, bool jump, bool grabL, bool grabR, float yaw, float pitch, float clearance, float ahead, bool grounded)
        {
            float l = Mathf.Sqrt(x * x + f * f); if (l > 1) { x /= l; f /= l; }
            float go = Mathf.Min(1, l), run = fast ? 1 : 0.62f;
            if (jump && jumpT < 0 && grounded) jumpT = 0;
            if (jumpT >= 0) { jumpT += dt; if (jumpT > 0.36f) jumpT = -1; }
            if (go > 0.05f) phase = (phase + dt * (1.5f + run * 1.35f)) % 1; else phase += (Mathf.Round(phase * 2) / 2 - phase) * Mathf.Min(1, dt * 8);

            for (int i = 0; i < 2; i++)
            {
                float s = i == 1 ? 1 : -1, p = (phase + (i == 1 ? 0.5f : 0)) % 1, fx = 0, fz = 0, y = Low;
                if (go > 0.05f) { bool st = p < 0.55f; float u = st ? p / 0.55f : (p - 0.55f) / 0.45f, a = st ? 0.5f - u : -0.5f + u, amp = 0.52f * run; fx = x * a * amp * 1.6f; fz = f * a * amp * 1.6f; y = st ? Low : Low + Mathf.Sin(u * Mathf.PI) * 0.2f; }
                var t = new Vector3(s * 0.21f + fx, y, 0.12f + fz);
                if (jumpT >= 0) { float u = jumpT, up = u < 0.12f ? 0.22f * (u / 0.12f) : 0.22f - 0.62f * Mathf.Min(1, (u - 0.12f) / 0.11f), back = (u < 0.12f ? -0.1f : 0.36f) * go; t = new Vector3(s * 0.2f - x * back, Mathf.Max(Low + up, -0.78f), 0.1f - f * back); }
                else if (!grounded && go < 0.05f && clearance > 1.05f) t = new Vector3(s * 0.26f, -0.3f, 0.24f);
                reach[i] += (((i == 1 ? grabR : grabL) ? 1 : 0) - reach[i]) * Mathf.Min(1, dt * 14); pose[i] = Vector3.Lerp(pose[i], t, Mathf.Min(1, dt * 30));
                pos[i] = Turned(pose[i], 0, yaw) + Head;
                if (reach[i] > 0.01f) pos[i] = Vector3.Lerp(pos[i], Head + Turned(new Vector3(s * 0.09f, -0.07f, Mathf.Clamp(ahead - 0.02f, 0.2f, 0.74f)), pitch, yaw), reach[i]);
            }
        }

        /// <summary>Tip a direction up by pitch, then swing it round to a heading.</summary>
        private static Vector3 Turned(Vector3 v, float pitch, float yaw)
        {
            float a = -pitch * Mathf.Deg2Rad, b = yaw * Mathf.Deg2Rad, y = v.y * Mathf.Cos(a) - v.z * Mathf.Sin(a), z = v.y * Mathf.Sin(a) + v.z * Mathf.Cos(a);
            return new Vector3(v.x * Mathf.Cos(b) + z * Mathf.Sin(b), y, z * Mathf.Cos(b) - v.x * Mathf.Sin(b));
        }
    }
}
