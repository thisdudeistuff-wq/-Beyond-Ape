using BeyondApe.Core;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>The world as the player's own arms feel it. The official mod menus can make every wall something to hold on to, or let the player pass through.</summary>
    public sealed class Senses : IWorldQuery
    {
        public bool sticky, ghost;
        public bool Sweep(Vector3 from, float radius, Vector3 motion, float extra, out SweepHit hit) { if (!ghost) return PhysicsWorld.Instance.Sweep(from, radius, motion, extra, out hit); hit = default; return false; }
        public bool ClosestClimb(Vector3 at, float reach, out SweepHit hit) { if (ghost) { hit = default; return false; } return sticky ? PhysicsWorld.Instance.Closest(at, reach, out hit) : PhysicsWorld.Instance.ClosestClimb(at, reach, out hit); }
        public bool Overlap(Vector3 at, float radius, out Vector3 away, out float depth) { if (!ghost) return PhysicsWorld.Instance.Overlap(at, radius, out away, out depth); away = Vector3.zero; depth = 0; return false; }
        public bool Sees(Vector3 a, Vector3 b) => PhysicsWorld.Instance.Sees(a, b);
    }
}
