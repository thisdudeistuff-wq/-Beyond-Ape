using UnityEngine;

namespace BeyondApe
{
    /// <summary>Two-bone arms and legs that reach a point. Limbs stretch slightly past full reach instead of popping.</summary>
    public sealed class Limb
    {
        private readonly Transform upper, lower, end;
        private readonly Vector3 u0, l0, pole0;

        /// <param name="pole">Which way the joint bends in the rest pose.</param>
        public Limb(Transform upper, Transform lower, Transform end, Vector3 pole)
        {
            this.upper = upper; this.lower = lower; this.end = end; u0 = lower.localPosition; l0 = end.localPosition; pole0 = pole.normalized;
        }

        public void Reach(Vector3 target, Vector3 pole)
        {
            Vector3 s = upper.position, t = target - s; float a = u0.magnitude, b = l0.magnitude, d = Mathf.Max(t.magnitude, 0.02f), full = (a + b) * 0.995f, k = d > full ? d / full : 1; a *= k; b *= k;
            Vector3 dir = t / d, p = pole - dir * Vector3.Dot(pole, dir); if (p.sqrMagnitude < 1e-6f) p = Vector3.down + dir * dir.y; p.Normalize();
            float x = Mathf.Clamp((a * a - b * b + d * d) / (2 * d), -a, a), y = Mathf.Sqrt(Mathf.Max(0, a * a - x * x)); Vector3 elbow = s + dir * x + p * y;
            upper.rotation = Between(u0, pole0, elbow - s, p); lower.localPosition = u0 * k; lower.rotation = Between(l0, pole0, target - elbow, p); end.localPosition = l0 * k;
        }

        /// <summary>The rotation that carries one direction and up-hint onto another.</summary>
        public static Quaternion Between(Vector3 from, Vector3 fromUp, Vector3 to, Vector3 toUp) => Quaternion.LookRotation(to, toUp) * Quaternion.Inverse(Quaternion.LookRotation(from, fromUp));
    }

    /// <summary>
    /// Rotations as the characters were authored: x to the right, y up, and turning by the right-hand rule about each axis with z towards the viewer.
    /// </summary>
    public static class Turn
    {
        public static Quaternion X(float a) => Quaternion.AngleAxis(-a * Mathf.Rad2Deg, Vector3.right);
        public static Quaternion Y(float a) => Quaternion.AngleAxis(-a * Mathf.Rad2Deg, Vector3.up);
        public static Quaternion Z(float a) => Quaternion.AngleAxis(a * Mathf.Rad2Deg, Vector3.forward);
        public static Quaternion XYZ(float x, float y, float z) => X(x) * Y(y) * Z(z);
        public static Quaternion YXZ(float x, float y, float z) => Y(y) * X(x) * Z(z);
        public static Quaternion Axis(Vector3 axis, float a) => Quaternion.AngleAxis(a * Mathf.Rad2Deg, axis);
        /// <summary>How far to move towards a target this frame, for a given speed.</summary>
        public static float Ease(float dt, float rate) => 1 - Mathf.Exp(-dt * rate);
    }
}
