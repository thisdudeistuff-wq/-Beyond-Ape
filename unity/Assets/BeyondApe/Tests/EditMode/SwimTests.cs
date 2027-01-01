using System;
using BeyondApe.Core;
using NUnit.Framework;
using UnityEngine;

namespace BeyondApe.Tests
{
    public class SwimTests
    {
        /// <summary>Open water, without a wall or a floor anywhere.</summary>
        private sealed class Nothing : IWorldQuery
        {
            public bool Sweep(Vector3 from, float radius, Vector3 motion, float extra, out SweepHit hit) { hit = default; return false; }
            public bool ClosestClimb(Vector3 at, float reach, out SweepHit hit) { hit = default; return false; }
            public bool Overlap(Vector3 at, float radius, out Vector3 away, out float depth) { away = default; depth = 0; return false; }
            public bool Sees(Vector3 a, Vector3 b) => true;
        }
        private static ArmSolver Swimmer(out ArmTuning t) { t = new ArmTuning(); var s = new ArmSolver(new Nothing(), t) { enabled = true }; s.Teleport(new Vector3(0, 5, 0), 0, new Vector3(0, 1.2f, 0)); s.facing = Vector3.forward; return s; }
        /// <summary>A breast stroke: out in front, apart and back to the sides, and forward again close to the chest.</summary>
        private static Vector3 Hand(float s, float u) { float pull = Mathf.Clamp01(u / 0.5f), back = Mathf.Clamp01((u - 0.5f) / 0.5f); return u < 0.5f ? new Vector3(s * (0.12f + 0.4f * Mathf.Sin(pull * Mathf.PI)), -0.18f, Mathf.Lerp(0.5f, -0.1f, pull)) : new Vector3(s * 0.12f, -0.25f, Mathf.Lerp(-0.1f, 0.5f, back)); }
        private static void Swim(ArmSolver s, float seconds, float surface, Func<int, float, Vector3> hand, int fps = 72)
        {
            float dt = 1f / fps; Vector3 head = new Vector3(0, 1.2f, 0); for (int i = 0; i < seconds * fps; i++) { s.Fall(dt, false); s.Swim(dt, surface); HandInput H(int k) => new HandInput { pos = head + hand(k, i * dt), tracked = true }; s.Step(dt, head, H(0), H(1)); s.Carry(dt); }
        }

        [Test]
        public void SwimmingIsEasy()
        {
            foreach (int fps in new[] { 72, 90, 120 })
            {
                ArmSolver s = Swimmer(out _); Vector3 from = s.head; Swim(s, 6, 50, (k, t) => Hand(k == 1 ? 1 : -1, t / 1.1f % 1), fps); Vector3 went = s.head - from; float pace = went.z / 6; Console.WriteLine($"   {fps} a second: {pace:0.00} m/s over six seconds of easy strokes, drifted {went.y:0.00} m");
                Assert.Greater(pace, 1.9f, "an easy stroke gets somebody along"); Assert.Less(pace, 5, "without turning them into a torpedo"); Assert.Less(Mathf.Abs(went.x), 0.3f);
                float v = s.velocity.z; Swim(s, 1, 50, (k, t) => new Vector3(k == 1 ? 0.3f : -0.3f, -0.2f, 0.3f), fps); Assert.Greater(s.velocity.z, v * 0.45f, "arms that are only held out do not stop a glide");
            }
        }
        [Test]
        public void TheWaterCarriesWhoeverDoesNothing()
        {
            ArmSolver s = Swimmer(out _); Swim(s, 12, 5.6f, (k, t) => new Vector3(k == 1 ? 0.3f : -0.3f, -0.3f, 0.2f)); Console.WriteLine($"   floats with the eyes {s.head.y - 5.6f:0.00} m above the water, moving at {s.velocity.magnitude:0.00} m/s"); Assert.Greater(s.head.y, 5.3f); Assert.Less(s.head.y, 6.1f); Assert.Less(s.velocity.magnitude, 0.3f);
            // Straight down, and up again.
            float y = s.head.y; Swim(s, 3, 5.6f, (k, t) => { float u = t / 0.8f % 1; return new Vector3(k == 1 ? 0.25f : -0.25f, u < 0.5f ? Mathf.Lerp(-0.55f, 0.1f, u * 2) : Mathf.Lerp(0.1f, -0.55f, u * 2 - 1), 0.25f); }); Console.WriteLine($"   pushed {y - s.head.y:0.00} m down in three seconds"); Assert.Greater(y - s.head.y, 1);
        }
    }
}
