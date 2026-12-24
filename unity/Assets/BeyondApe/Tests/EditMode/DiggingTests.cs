using System.Collections.Generic;
using BeyondApe.Core;
using NUnit.Framework;
using UnityEngine;

namespace BeyondApe.Tests
{
    /// <summary>What the host makes of blows on the rocks of the mine.</summary>
    public sealed class DiggingTests
    {
        private static Digging Mine(int seed = 1, int rocks = 12, int area = 0) { var at = new List<KeyValuePair<Vector3, int>>(); for (int i = 0; i < rocks; i++) at.Add(new KeyValuePair<Vector3, int>(new Vector3(i * 10, 1, 0), area)); return new Digging(at, new Rng(seed)); }
        private static int Easy(Digging d) { for (int i = 0; i < d.veins.Count; i++) if (d.veins[i].left > 0 && Wares.Ores[d.veins[i].ore].power <= Wares.Picks[0].power) return i; return -1; }

        [Test] public void EnoughBlowsGiveALumpAndTheRockRunsOut()
        {
            Digging d = Mine(); int v = Easy(d), lumps = 0; float t = 0; Vector3 head = d.veins[v].at + Vector3.forward; for (int i = 0; i < 400; i++, t += Wares.Picks[0].gap) { Knock k = d.Strike(1, v, 0, 0, head, t); if (k == Knock.Lump) lumps++; if (k == Knock.Broke) { lumps++; break; } }
            Assert.AreEqual(Digging.Lumps, lumps); Assert.AreEqual(0, d.veins[v].left); Assert.AreEqual(Knock.Nothing, d.Strike(1, v, 0, 0, head, t + 5)); var grown = new List<int>(); Assert.IsFalse(d.Tick(t, grown)); Assert.IsTrue(d.Tick(t + 10000, grown)); Assert.Contains(v, grown); Assert.AreEqual(Digging.Lumps, d.veins[v].left);
        }
        [Test] public void AFasterHandIsNoFaster()
        {
            Digging a = Mine(), b = Mine(); int v = Easy(a); Vector3 head = a.veins[v].at + Vector3.forward; int slow = 0, fast = 0; for (float t = 0; t < 6; t += Wares.Picks[0].gap) if (a.Strike(1, v, 0, 0, head, t) != Knock.Nothing) slow++; for (float t = 0; t < 6; t += 0.01f) if (b.Strike(1, v, 0, 0, head, t) != Knock.Nothing) fast++; Assert.LessOrEqual(fast, slow * 1.2f + 2);
        }
        [Test] public void FromFarAwayNothingHappens() { Digging d = Mine(); int v = Easy(d); Assert.AreEqual(Knock.Nothing, d.Strike(1, v, 0, 0, d.veins[v].at + Vector3.forward * (Digging.Reach + 0.5f), 1)); Assert.AreEqual(Knock.Nothing, d.Strike(1, -1, 0, 0, Vector3.zero, 1)); Assert.AreEqual(Knock.Nothing, d.Strike(1, 99, 0, 0, Vector3.zero, 1)); }
        [Test] public void ALockedGalleryStaysLocked() { Digging d = Mine(3, 6, 1); Assert.AreEqual(Knock.Nothing, d.Strike(1, 0, 5, 0, d.veins[0].at, 1)); Assert.AreNotEqual(Knock.Nothing, d.Strike(1, 0, 5, 1, d.veins[0].at, 1)); }
        [Test] public void HardOreNeedsABetterPickaxe() { for (int s = 1; s < 60; s++) { Digging d = Mine(s, 6, 2); for (int i = 0; i < 6; i++) if (Wares.Ores[d.veins[i].ore].power > Wares.Picks[0].power) { Assert.AreEqual(Knock.Bounced, d.Strike(1, i, 0, 2, d.veins[i].at, 1)); Assert.AreNotEqual(Knock.Bounced, d.Strike(2, i, Wares.Picks.Length - 1, 2, d.veins[i].at, 1)); return; } } Assert.Fail("no hard ore anywhere"); }
        [Test] public void ThereIsAlwaysSomethingForTheFirstPickaxe() { for (int s = 1; s < 40; s++) { int n = 0; foreach (Digging.Vein v in Mine(s, 14).veins) if (Wares.Ores[v.ore].power <= Wares.Picks[0].power) n++; Assert.GreaterOrEqual(n, 5); } }
        [Test] public void NobodyLosesTheirWorkToSomebodyElse() { Digging d = Mine(); int v = Easy(d); Vector3 h = d.veins[v].at; d.Strike(1, v, 0, 0, h, 1); float mine = d.Done(1, v); d.Strike(2, v, 0, 0, h, 1); Assert.AreEqual(mine, d.Done(1, v)); d.Forget(1); Assert.AreEqual(0, d.Done(1, v)); }
    }
}
