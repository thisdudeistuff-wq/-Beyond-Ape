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
        /// <summary>How many blows a whole rock takes. `aim` says which weak spot is hit, or -1 for a miss.</summary>
        private static int Blows(System.Func<int, int> aim) { Digging d = Mine(); int v = Easy(d); Vector3 h = d.veins[v].at; float t = 0; for (int i = 0; i < 400; i++, t += Wares.Picks[0].gap) if (d.Strike(1, v, 0, 0, h, t, aim(i)) == Knock.Broke) return i + 1; return 999; }
        [Test] public void AimingForTheWeakSpotIsMuchQuicker() { int blind = Blows(i => -1), sharp = Blows(i => i); Assert.Less(sharp, blind * 0.62f); Assert.AreEqual(blind, Blows(i => -1)); Assert.GreaterOrEqual(Blows(i => i % 2 == 0 ? i : -1), sharp); }
        [Test] public void TheSameWeakSpotCountsOnce() { Digging d = Mine(); int v = Easy(d); Vector3 h = d.veins[v].at; float g = Wares.Picks[0].gap; d.Strike(1, v, 0, 0, h, 1, 4); Assert.AreEqual(1, d.InARow(1)); d.Strike(1, v, 0, 0, h, 1 + g, 4); Assert.AreEqual(0, d.InARow(1)); d.Strike(1, v, 0, 0, h, 1 + 2 * g, 5); d.Strike(1, v, 0, 0, h, 1 + 3 * g, 6); Assert.AreEqual(2, d.InARow(1)); d.Strike(1, v, 0, 0, h, 1 + 3 * g + Digging.Patience + 1, 7); Assert.AreEqual(1, d.InARow(1), "a pause ends a streak"); }
        [Test] public void AStreakStopsGrowing() { float was = 0; for (int i = 0; i <= Digging.Row; i++) { Assert.Greater(Digging.Force(i), was); was = Digging.Force(i); } Assert.AreEqual(was, Digging.Force(Digging.Row + 20)); Assert.LessOrEqual(was, 2.6f); }
        [Test] public void EveryWeakSpotIsOnTheRockAndNeverInTheSamePlaceTwice() { for (int v = 0; v < 40; v++) for (int n = 0; n < 60; n++) { Assert.Less(Digging.Spot(v, n).magnitude, 0.25f); Assert.Greater((Digging.Spot(v, n) - Digging.Spot(v, n + 1)).magnitude, 0.10f); } }
        [Test] public void ARushComesWithWorkAndNotWithWaiting()
        {
            Digging d = Mine(); int v = Easy(d); Vector3 h = d.veins[v].at; float t = 0; for (; t < 2000; t += 1) Assert.IsFalse(d.Rush(t, 1), "nobody was digging"); float began = -1; for (float from = t; t < from + Digging.RushMax + 5 && began < 0; t += 1) { for (int i = 0; i < d.veins.Count; i++) if (d.veins[i].left > 0) { d.Strike(1, i, 0, 0, d.veins[i].at, t); break; } if (d.Rush(t, 1)) began = t; }
            Assert.Greater(began, 0); Assert.IsTrue(d.Rushing(began + 1)); Assert.IsFalse(d.Rushing(began + Digging.RushFor + 1)); var grown = new List<int>(); d.Tick(began, grown); foreach (Digging.Vein o in d.veins) Assert.Greater(o.left, 0, "everything is back when a rush begins"); Assert.IsFalse(d.Rush(began + 1, 1));
        }
    }
}
