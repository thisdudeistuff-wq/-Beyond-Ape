using System;
using BeyondApe.Core;
using NUnit.Framework;

namespace BeyondApe.Tests
{
    /// <summary>The part that keeps frames on time, played against pretend headsets of every speed.</summary>
    public sealed class GovernorTests
    {
        /// <summary>A headset: how long the full picture takes to draw, how long the processor needs, both in milliseconds, and whether it says how long drawing took.</summary>
        private sealed class Rig
        {
            public readonly Governor g; public double draw, think; public bool tells = true; public double hz = 72; private readonly Random dice = new Random(5); public int frames, late, steps; public Rig(Machine d, double draw, double think) { g = new Governor(d); this.draw = draw; this.think = think; }
            public Rig Run(double seconds)
            {
                frames = late = steps = 0; double goal = 1 / hz; for (double t = 0; t < seconds;)
                {
                    Load l = Governor.At(g.Device, g.Rung); double noise = 0.96 + 0.08 * dice.NextDouble(), gpu = draw / 1000 * (0.25 + 0.75 * l.view * l.view * (1 - 0.25 * l.fovea) / (1 - 0.25 * Governor.At(g.Device, 0).fovea)) * noise, cpu = think / 1000 * (1 - 0.15 * g.Strain) * noise;
                    double took = goal * Math.Max(1, Math.Ceiling(Math.Max(gpu, cpu) / goal - 1e-6)); t += took; frames++; if (took > goal * 1.1) late++; if (g.Frame((float)took, (float)goal, tells ? (float)gpu : 0)) steps++;
                }
                return this;
            }
            public double Late => (double)late / frames;
        }

        [TestCase(Machine.Quest2)] [TestCase(Machine.Quest3S)] [TestCase(Machine.Quest3)] [TestCase(Machine.Pc)]
        public void WithRoomToSpareEverythingIsOn(Machine d) { foreach (bool tells in new[] { true, false }) { var r = new Rig(d, 8, 6) { tells = tells }; r.Run(60); Assert.AreEqual(0, r.g.Rung); Assert.AreEqual(0, r.g.Strain); Assert.AreEqual(0, r.late); r.Run(300); Assert.AreEqual(0, r.steps); } }

        [TestCase(Machine.Quest2, 15.5)] [TestCase(Machine.Quest2, 18)] [TestCase(Machine.Quest3S, 15.5)] [TestCase(Machine.Quest3S, 18)] [TestCase(Machine.Quest3, 17)] [TestCase(Machine.Pc, 18)]
        public void TooMuchToDrawIsPutRightWithinSeconds(Machine d, double draw)
        {
            foreach (bool tells in new[] { true, false })
            {
                var r = new Rig(d, draw, 7) { tells = tells }; r.Run(12); Assert.Less(r.g.Rung, Governor.Lowest + 1); r.Run(600); Assert.Less(r.Late, 0.02, $"{d} {draw} ms, tells {tells}: rung {r.g.Rung}"); Assert.Less(r.steps, 16, "it goes up and down all the time");
            }
        }

        [Test] public void ALateProcessorDoesNotBlurThePicture() { var r = new Rig(Machine.Quest2, 7, 15.5); r.Run(40); Assert.LessOrEqual(r.g.Rung, 1); Assert.Greater(r.g.Strain, 0); r.Run(120); Assert.Less(r.Late, 0.06); }
        [Test] public void AfterTheCrowdHasGoneTheSharpPictureComesBack() { var r = new Rig(Machine.Quest2, 18, 8); r.Run(20); Assert.Greater(r.g.Rung, 1); r.draw = 9; r.Run(200); Assert.AreEqual(0, r.g.Rung); }

        [Test]
        public void HeatIsTakenSeriouslyAndForgiven()
        {
            var r = new Rig(Machine.Quest3S, 8, 6); r.Run(30); Assert.IsTrue(r.g.Heat(1)); Assert.AreEqual(2, r.g.Rung); r.Run(200); Assert.AreEqual(2, r.g.Rung, "it may not climb while it is warm"); Assert.IsTrue(r.g.Heat(2)); Assert.AreEqual(Governor.Lowest, r.g.Rung); Assert.IsFalse(r.g.Heat(2)); r.g.Heat(0); r.Run(200); Assert.AreEqual(0, r.g.Rung); Assert.AreEqual(0, r.g.Strain);
        }

        [Test] public void LoadingSaysNothing() { var g = new Governor(Machine.Quest2); g.Forget(); for (int i = 0; i < 40; i++) Assert.IsFalse(g.Frame(0.05f, 1 / 72f, 0)); for (int i = 0; i < 9; i++) Assert.IsFalse(g.Frame(0.9f, 1 / 72f, 0)); Assert.AreEqual(1, g.Rung); }

        [Test]
        public void EveryStepDownIsSmallAndNeverAsksForMore()
        {
            foreach (Machine d in Enum.GetValues(typeof(Machine))) for (int r = 1; r <= Governor.Lowest; r++)
            {
                Load a = Governor.At(d, r - 1), b = Governor.At(d, r); Assert.Less(b.view, a.view); Assert.Less(a.view - b.view, 0.08f, "a jump that size can be seen"); Assert.Greater(b.view, 0.69f); Assert.GreaterOrEqual(b.fovea, a.fovea); Assert.LessOrEqual(b.lod, a.lod); Assert.LessOrEqual(b.beams, a.beams); Assert.GreaterOrEqual(b.beams, 1); Assert.LessOrEqual(b.shadows, a.shadows);
            }
            Assert.Greater(Governor.Bits(Machine.Quest2, 0), Governor.Bits(Machine.Quest2, 2)); Assert.Greater(Governor.Bits(Machine.Quest2, Governor.Busiest), 0.35f);
        }

        [Test]
        public void EverybodyGetsATurnAndNotAllAtOnce()
        {
            foreach (float d in new[] { 1f, 8f, 30f }) foreach (bool seen in new[] { true, false }) for (int s = 0; s <= Governor.Busiest; s++) { int n = Turns.Every(d, seen, s), most = 0; for (int f = 0; f < 60; f++) { int now = 0; for (int who = 0; who < 12; who++) if (Turns.Mine(f, who, n)) now++; most = Math.Max(most, now); } for (int who = 0; who < 12; who++) { int had = 0; for (int f = 0; f < n; f++) if (Turns.Mine(f, who, n)) had++; Assert.AreEqual(1, had); } Assert.LessOrEqual(most, 12 / n + 2); }
            Assert.AreEqual(1, Turns.Every(2, true, 0)); Assert.AreEqual(1, Turns.Crowd(2)); Assert.Less(Turns.Crowd(9), 0.65f);
        }
    }
}
