using System.Collections.Generic;
using System.IO;
using BeyondApe.Core;
using NUnit.Framework;
using UnityEngine;

namespace BeyondApe.Tests
{
    /// <summary>A body that is cut anywhere, at any angle, stays solid: both sides are closed, and together they are exactly what was there before.</summary>
    public sealed class SlicerTests
    {
        private static Anatomy Ape() => new Anatomy(File.ReadAllBytes(Path.Combine(System.Environment.GetEnvironmentVariable("BEYOND_ASSETS") ?? "Assets/BeyondApe", "Art/Meshes/Characters/Cut.bytes")));
        private static float Volume(Slicer s) { double v = 0; foreach (List<int> l in new[] { s.skin, s.open }) for (int i = 0; i < l.Count; i += 3) v += Vector3.Dot(s.at[l[i]], Vector3.Cross(s.at[l[i + 1]], s.at[l[i + 2]])); return (float)(v / 6); }
        private static Slice Any(Rng r) { float R() => r.Next() * 2 - 1; int part = r.Range(4) % 3; Vector3 n = new Vector3(R(), R(), R()).normalized, p = part == 0 ? new Vector3(R() * 0.15f, -0.2f + R() * 0.33f, -0.05f + R() * 0.08f) : Slice.On(part, 0.1f + r.Next() * 0.65f); return Slice.Clean(new Slice(part, n, Vector3.Dot(n, p))); }

        [Test]
        public void NothingIsLostAtAnyAngle()
        {
            var s = new Slicer(Ape()); var r = new Rng(5); Fragment all = Fragment.Of((ulong[])null); for (int l = 0; l < Anatomy.Levels; l++)
            {
                s.Build(all, l); Assert.AreEqual(0, s.open.Count); float whole = Volume(s); Assert.Greater(whole, 0.04f); for (int k = 0; k < 40; k++)
                {
                    Assert.IsTrue(all.Split(Any(r), out Fragment a, out Fragment b)); s.Build(a, l); Assert.Greater(s.open.Count, 0); float x = Volume(s); s.Build(b, l); float y = Volume(s); Assert.Greater(x, 0); Assert.Greater(y, 0); Assert.AreEqual(whole, x + y, whole * 0.002f);
                    for (int i = 0; i < s.at.Count; i++) { BoneWeight w = s.weight[i]; Assert.AreEqual(1, w.weight0 + w.weight1 + w.weight2 + w.weight3, 1e-3f); Assert.Less(w.boneIndex0, Anatomy.Bones); Assert.IsFalse(float.IsNaN(s.at[i].x + s.facing[i].x + s.uv[i].x)); }
                }
            }
        }
        [Test]
        public void APieceCanBeCutUpFurther()
        {
            var s = new Slicer(Ape()); var r = new Rng(9); for (int k = 0; k < 12; k++)
            {
                var l = new List<Fragment> { Fragment.Of((ulong[])null) }; s.Build(l[0], 1); float whole = Volume(s), sum = 0; for (int q = 0; q < Fragment.Most; q++) { int i = r.Range(l.Count); if (!l[i].Split(Any(r), out Fragment a, out Fragment b)) continue; l[i] = a; l.Add(b); } foreach (Fragment f in l) { s.Build(f, 1); sum += Volume(s); var d = new Ragdoll(f); Assert.GreaterOrEqual(d.Count, 3); } Assert.AreEqual(whole, sum, whole * 0.01f);
            }
        }
        [Test]
        public void ACutIsTheSameForEverybody()
        {
            var r = new Rng(2); for (int k = 0; k < 300; k++) { Slice a = Any(r), b = Slice.Unpack(a.Pack()); Assert.AreEqual(a.Pack(), b.Pack()); Assert.AreEqual(a.part, b.part); Assert.Less((a.n - b.n).magnitude, 0.002f); }
            foreach (Vector3 n in new[] { Vector3.zero, new Vector3(float.NaN, 0, 0), new Vector3(float.PositiveInfinity, 1, 0) }) for (int part = 0; part < 3; part++) Assert.IsTrue(Fragment.Of((ulong[])null).Split(Slice.Clean(new Slice(part, n, 5)), out _, out _), "nonsense becomes a cut that makes sense");
        }
    }
}
