using BeyondApe.Core;
using NUnit.Framework;
using UnityEngine;

namespace BeyondApe.Tests
{
    public sealed class GuardTests
    {
        /// <summary>Go in one direction at this speed and say after how many seconds the host has had enough, or -1.</summary>
        private static float Run(float speed, float seconds, float fastest = 6.8f, System.Action<Guard, float> also = null) { var g = new Guard(); for (float t = 0; t < seconds; t += 0.05f) { also?.Invoke(g, t); if (g.Moved(1, new Vector3(speed * t, 0, 0), fastest, 100 + t)) return t; } return -1; }
        [Test] public void NobodyHonestIsEverSentAway() { Assert.AreEqual(-1, Run(6.8f, 600)); Assert.AreEqual(-1, Run(10.5f, 600)); }
        [Test] public void SomebodyWhoIsMuchTooFastIs() { float t = Run(20, 60); Assert.Greater(t, 5); Assert.Less(t, 12); }
        [Test] public void BeingThrownOrPutSomewhereIsForgiven() => Assert.AreEqual(-1, Run(20, 60, 6.8f, (g, t) => { if (t % 4 < 0.05f) g.Forgive(1, 100 + t); }));
        [Test] public void OneJumpAcrossTheMapNowAndThenIsNotEnough() { var g = new Guard(); for (int i = 0; i < 400; i++) Assert.IsFalse(g.Moved(1, new Vector3(i / 100 * 60, 0, 0), 6.8f, i)); }
        [Test] public void SilenceProvesNothing() { var g = new Guard(); for (int i = 0; i < 20; i++) Assert.IsFalse(g.Moved(1, new Vector3(i * 200, 0, 0), 6.8f, i * 8)); }
        [Test] public void AFloodIsCutOffAndEverydayPlayIsNot()
        {
            var g = new Guard(); for (int i = 0; i < 600; i++) Assert.IsTrue(g.Fair(1, Guard.Kind.Room, i / 10f)); int let = 0; for (int i = 0; i < 20000; i++) if (g.Fair(2, Guard.Kind.Room, i / 10000f)) let++; Assert.Less(let, 130); Assert.IsTrue(g.Fair(3, Guard.Kind.Room, 2)); for (int i = 0; i < 600; i++) Assert.IsTrue(g.Fair(1, Guard.Kind.Voice, 100 + i / 50f));
        }
    }
}
