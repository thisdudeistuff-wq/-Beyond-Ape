using System.Collections.Generic;
using UnityEngine;

namespace BeyondApe.Core
{
    /// <summary>
    /// Somebody thrown by a monster, from the moment they leave its hands until they hit something. Every device works out the same flight
    /// from the same start, so the wall that ends it is the same wall for everybody.
    /// </summary>
    public sealed class Toss
    {
        /// <summary>How thick a body is in the air, and how far its middle is below its eyes.</summary>
        public const float Girth = 0.21f, Below = 0.24f;
        /// <summary>Metres per second straight into something. From the first it hurts, from the second it kills, from the third there is not much left.</summary>
        public const float Hurts = 4.5f, Deadly = 7.4f, Bursts = 10.5f;
        /// <summary>The hardest a monster can throw, and the hardest anything can be thrown at all, which takes a cannon.</summary>
        public const float Fastest = 16, Limit = 22;
        private const float Step = 1f / 60; private const int Most = 480;

        /// <summary>Where the eyes were, and how fast they left.</summary>
        public readonly Vector3 from, vel;
        /// <summary>Seconds until it hits, how hard, where, and which way the surface faces.</summary>
        public readonly float time, speed; public readonly Vector3 at, normal; public readonly Surface surface;
        /// <summary>What is left of its speed after the hit, for somebody who lives through it.</summary>
        public readonly Vector3 after;
        /// <summary>How far they flew, as seen from above.</summary>
        public float Far => Angle.Flat(from, at);
        private readonly List<Vector3> way = new List<Vector3>(); internal List<Vector3> Way => way;

        public Toss(IWorldQuery w, Vector3 head, Vector3 v)
        {
            from = head; vel = v = Vector3.ClampMagnitude(v, Limit); Vector3 p = head + Vector3.down * Below; normal = Vector3.up; way.Add(p); int i = 0;
            // Whoever is let go right against a wall starts a little away from it.
            for (int k = 0; k < 3 && w.Overlap(p, Girth, out Vector3 off, out float deep); k++) p += off * (deep + 0.004f);
            for (; i < Most; i++)
            {
                v.y -= Weight.Pull * Step; if (Weight.Column != null) v += Weight.Lift(p, v) * Step; Vector3 m = v * Step; bool hit = w.Sweep(p, Girth, m, 0.003f, out SweepHit h); if (!hit) { p += m; way.Add(p); if (p.y < -30) break; continue; }
                p += m.normalized * Mathf.Max(0, h.distance - 0.003f); way.Add(p); float into = -Vector3.Dot(v, h.normal); normal = h.normal; surface = h.surface;
                if (into > 2.6f || h.normal.y > 0.55f) { speed = into; v += h.normal * (into * 1.28f); v *= 0.62f; i++; break; }
                v += h.normal * Mathf.Max(0, into); // brushing along something is not the end of it
            }
            time = Mathf.Max(1, i) * Step; at = p; after = v;
        }

        /// <summary>The middle of the body, some seconds into it.</summary>
        public Vector3 At(float t) { float k = Mathf.Clamp(t / Step, 0, way.Count - 1); int i = Mathf.Min((int)k, way.Count - 1), j = Mathf.Min(i + 1, way.Count - 1); return Vector3.Lerp(way[i], way[j], k - i); }
        /// <summary>How fast it is going, some seconds into it.</summary>
        public Vector3 Speed(float t) => (At(t + Step) - At(t)) / Step;
        /// <summary>Where the eyes are. They start where they were, whatever the walls say.</summary>
        public Vector3 Eyes(float t) => At(t) + Vector3.up * Below;
    }
}
