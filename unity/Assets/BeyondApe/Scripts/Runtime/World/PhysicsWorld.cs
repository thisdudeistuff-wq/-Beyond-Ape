using BeyondApe.Core;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>Answers the rules, the monsters and the arm movement with Unity's own physics.</summary>
    [DisallowMultipleComponent]
    public sealed class PhysicsWorld : MonoBehaviour, IWorldQuery
    {
        private static PhysicsWorld instance;
        public static PhysicsWorld Instance
        {
            get
            {
                if (instance) return instance;
                var g = new GameObject("Physics Probe") { hideFlags = HideFlags.DontSave }; if (Application.isPlaying) DontDestroyOnLoad(g);
                return instance = g.AddComponent<PhysicsWorld>();
            }
        }

        private readonly Collider[] near = new Collider[24];
        private SphereCollider ball;

        private SphereCollider Ball(float radius)
        {
            if (!this) return Instance.Ball(radius); // the arm solver keeps hold of the first one for the whole game
            if (!ball)
            {
                // Only ever used to measure overlaps: it sits on its own layer, far away, and never takes part in the simulation.
                ball = gameObject.AddComponent<SphereCollider>(); ball.isTrigger = true; gameObject.layer = Layers.Mirror; transform.position = new Vector3(0, -900, 0);
            }
            ball.radius = radius; return ball;
        }

        public bool Sweep(Vector3 from, float radius, Vector3 motion, float extra, out SweepHit hit)
        {
            hit = default; float len = motion.magnitude, max = len + extra;
            if (len < 1e-6f || max <= 0) return false;
            Vector3 dir = motion / len; RaycastHit h;
            if (radius <= 0)
            {
                if (!Physics.Raycast(from, dir, out h, max, Layers.Solid, QueryTriggerInteraction.Ignore)) return false;
                hit = From(h); return true;
            }
            // Unity's sphere cast says nothing useful about things it already touches, so those are measured first.
            Vector3 start = from; int n = Physics.OverlapSphereNonAlloc(from, radius, near, Layers.Solid, QueryTriggerInteraction.Ignore);
            if (n > 0)
            {
                float deepest = 0; SphereCollider b = Ball(radius);
                for (int i = 0; i < n; i++)
                {
                    Collider c = near[i]; Transform t = c.transform;
                    if (!Physics.ComputePenetration(b, from, Quaternion.identity, c, t.position, t.rotation, out Vector3 away, out float depth)) continue;
                    if (Vector3.Dot(away, dir) < -1e-3f)
                    {
                        if (depth <= deepest) continue;
                        deepest = depth; hit.distance = 0; hit.normal = away; hit.point = from - away * (radius - depth); hit.surface = SurfaceTag.Of(c, out hit.body);
                    }
                    else start += away * (depth + 0.0005f);
                }
                if (deepest > 0) return true;
            }
            if (!Physics.SphereCast(start, radius, dir, out h, max, Layers.Solid, QueryTriggerInteraction.Ignore)) return false;
            hit = From(h); return true;
        }

        private static SweepHit From(in RaycastHit h) { var s = new SweepHit { distance = h.distance, point = h.point, normal = h.normal }; s.surface = SurfaceTag.Of(h.collider, out s.body); return s; }

        public bool ClosestClimb(Vector3 at, float reach, out SweepHit hit) => Closest(at, reach, true, out hit);
        /// <summary>Nearest solid thing within reach of a point, whatever it is made of.</summary>
        public bool Closest(Vector3 at, float reach, out SweepHit hit) => Closest(at, reach, false, out hit);

        private bool Closest(Vector3 at, float reach, bool climb, out SweepHit hit)
        {
            hit = default; hit.distance = float.MaxValue; int n = Physics.OverlapSphereNonAlloc(at, reach, near, Layers.Solid, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                Collider c = near[i]; if (climb && !SurfaceTag.Is(c, Surface.Climb)) continue;
                Transform t = c.transform;
                if (!Physics.ComputePenetration(Ball(reach), at, Quaternion.identity, c, t.position, t.rotation, out Vector3 away, out float depth)) continue;
                float d = Mathf.Max(0, reach - depth); if (d >= hit.distance) continue;
                hit.distance = d; hit.normal = away; hit.point = at - away * d; hit.surface = SurfaceTag.Of(c, out hit.body);
            }
            return hit.distance < float.MaxValue;
        }

        public bool Sees(Vector3 a, Vector3 b) => !Physics.Linecast(a, b, Layers.Opaque, QueryTriggerInteraction.Ignore);
    }
}
