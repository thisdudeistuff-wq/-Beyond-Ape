using System.Collections.Generic;
using UnityEngine;

namespace BeyondApe.Core
{
    /// <summary>A way out of one doorway, past a spot that somebody can see, and into another. Short, and hidden at both ends.</summary>
    public static class Crossing
    {
        public const float Longest = 13, Reach = 9;

        /// <summary>False when there is nowhere near that spot to come from.</summary>
        public static bool Plan(LevelNav nav, Vector3 eye, Vector3 mid, Rng r, List<Vector3> path, out Vector3 from)
        {
            path.Clear(); from = mid; var part = new List<Vector3>(); bool Hid(Vector3 q) => !nav.Sees(eye, q + Vector3.up * 1.5f) && !nav.Sees(eye, q + Vector3.up * 0.6f);
            bool Way(Vector3 p, Vector3 q) { part.Clear(); if (!nav.Path(p.x, p.z, q.x, q.z, part)) return false; float l = 0; Vector3 was = p; foreach (Vector3 x in part) { l += (x - was).magnitude; was = x; } return l < Longest; }
            for (int go = 0; go < 4; go++)
            {
                Vector3? a = nav.Spot(r, mid, 1.5f, Reach, Hid, 30); if (a == null || !Way(a.Value, mid)) continue; from = a.Value; path.AddRange(part); bool on = false;
                for (int k = 0; k < 3 && !on; k++) { Vector3? b = nav.Spot(r, mid, 1.5f, Reach, q => Hid(q) && (q - a.Value).magnitude > 3, 30); on = b.HasValue && Way(mid, b.Value); }
                if (!on) { part.Clear(); for (int k = path.Count - 2; k >= 0; k--) part.Add(path[k]); part.Add(from); } path.AddRange(part); return true;
            }
            return false;
        }
    }
}
