using System;
using System.Collections.Generic;
using System.Linq;
using BeyondApe.Core;
using NUnit.Framework;

namespace BeyondApe.Tests
{
    /// <summary>What players tell each other over the internet arrives whole, in order where that matters, and nothing a stranger sends can break the game.</summary>
    public sealed class ParcelTests
    {
        private static byte[] Message(int n, int seed) { var b = new byte[n]; new System.Random(seed).NextBytes(b); return b; }
        private static ArraySegment<byte> All(byte[] b) => new ArraySegment<byte>(b);
        /// <summary>Everything one side sends, as packets.</summary>
        private static List<(byte[] p, bool sure)> Cut(Parcels from, byte[] m, bool sure, bool newest) { var l = new List<(byte[], bool)>(); Assert.IsTrue(from.Send(All(m), sure, newest, (p, n, s) => { Assert.LessOrEqual(n, Parcels.Longest); l.Add((p.Take(n).ToArray(), s)); return true; })); return l; }

        [Test]
        public void MessagesOfAnySizeArriveWhole()
        {
            var a = new Parcels(7); var b = new Parcels(7); int[] sizes = { 0, 1, 500, 1165, 1166, 1167, 1296, 2324, 2325, 5000, 90000 };
            foreach (bool sure in new[] { true, false }) foreach (int n in sizes)
            {
                if (!sure && n > 9000) continue; byte[] m = Message(n, n + 1); List<(byte[] p, bool sure)> l = Cut(a, m, sure, false); Assert.IsTrue(l.All(x => x.sure == sure)); int whole = 0;
                foreach ((byte[] p, bool _) in l) if (b.Take(p, p.Length, out ArraySegment<byte> got)) { whole++; Assert.IsTrue(m.SequenceEqual(got), $"{n} bytes"); } Assert.AreEqual(1, whole, $"{n} bytes");
            }
        }
        [Test]
        public void PartsThatArriveMixedUpStillFitTogether()
        {
            var a = new Parcels(1); var b = new Parcels(1); byte[] x = Message(3000, 1), y = Message(2800, 2); List<(byte[] p, bool)> l = Cut(a, x, false, false); l.AddRange(Cut(a, y, false, false)); l.Reverse(); var got = new List<byte[]>();
            foreach ((byte[] p, bool _) in l) { if (b.Take(p, p.Length, out ArraySegment<byte> m)) got.Add(m.ToArray()); Assert.IsFalse(b.Take(p, p.Length, out _) && got.Count > 2); } Assert.IsTrue(got.Any(g => g.SequenceEqual(x)) && got.Any(g => g.SequenceEqual(y)));
        }
        [Test]
        public void ALostPartLosesOnlyItsOwnMessage()
        {
            var a = new Parcels(1); var b = new Parcels(1); int got = 0; for (int i = 0; i < 60; i++) { byte[] m = Message(2000, i); List<(byte[] p, bool)> l = Cut(a, m, false, false); if (i % 3 == 0) l.RemoveAt(i % 2); foreach ((byte[] p, bool _) in l) if (b.Take(p, p.Length, out ArraySegment<byte> r)) { got++; Assert.IsTrue(m.SequenceEqual(r)); } } Assert.AreEqual(40, got);
        }
        [Test]
        public void OnlyTheNewestCounts()
        {
            var a = new Parcels(1); var b = new Parcels(1); var sent = new List<byte[]>(); for (int i = 0; i < 70000; i++) { List<(byte[] p, bool)> l = Cut(a, new[] { (byte)i, (byte)(i >> 8), (byte)(i >> 16) }, false, true); sent.Add(l[0].p); if (i >= 65530 && i < 65545 || i < 40) continue; sent.Clear(); if (i % 1000 != 0) continue; Assert.IsTrue(b.Take(l[0].p, l[0].p.Length, out _)); Assert.IsFalse(b.Take(l[0].p, l[0].p.Length, out _), "twice"); }
            byte[] late = Cut(a, new byte[] { 1 }, false, true)[0].p, late2 = Cut(a, new byte[] { 2 }, false, true)[0].p; Assert.IsTrue(b.Take(late2, late2.Length, out _)); Assert.IsFalse(b.Take(late, late.Length, out _));
        }
        [Test]
        public void AnEarlierVisitIsNotMistakenForThisOne()
        {
            var old = new Parcels(9); var now = new Parcels(10); byte[] p = Cut(old, Message(20, 1), true, false)[0].p; Assert.IsFalse(now.Take(p, p.Length, out _));
        }
        [Test]
        public void NonsenseFromOutsideDoesNoHarm()
        {
            var b = new Parcels(3); var r = new System.Random(4); for (int i = 0; i < 200000; i++) { var p = new byte[Parcels.Longest]; int n = r.Next(0, Parcels.Longest + 1); if (i % 4 == 0) r.NextBytes(p); else for (int k = 0; k < 12; k++) p[k] = (byte)r.Next(0, k == 0 ? 14 : 12); p[1] = 3; if (b.Take(p, n, out ArraySegment<byte> m)) Assert.LessOrEqual(m.Offset + m.Count, m.Array.Length); }
            var flood = new byte[Parcels.Longest]; flood[0] = (byte)Parcel.SureMore; flood[1] = 3; for (int i = 0; i < 9000; i++) Assert.IsFalse(b.Take(flood, flood.Length, out _)); flood[0] = (byte)Parcel.Sure; b.Take(flood, 10, out _); byte[] fine = Message(2000, 8); var a = new Parcels(3); bool got = false; foreach ((byte[] p, bool _) in Cut(a, fine, true, false)) if (b.Take(p, p.Length, out ArraySegment<byte> m)) got = fine.SequenceEqual(m); Assert.IsTrue(got, "works again afterwards");
        }
        [Test]
        public void TwoFriendsWithOneCodeEndUpTogether()
        {
            var a = new Listing { owner = "a", count = 1 }; var b = new Listing { owner = "b", count = 1 }; Assert.IsTrue(a.Draws("b")); Assert.IsFalse(b.Draws("a")); b.count = 3; Assert.IsTrue(b.Draws("a")); Assert.IsFalse(b.Draws("b")); b.count = Catalog.MaxPlayers; Assert.IsFalse(b.Draws("a"));
            Assert.AreSame(a, Listing.Best(new List<Listing> { b, a })); b.count = 2; Assert.AreSame(b, Listing.Best(new List<Listing> { a, b })); b.count = 1; Assert.AreSame(a, Listing.Best(new List<Listing> { b, a })); Assert.IsNull(Listing.Best(new List<Listing>()));
            Assert.AreEqual(Words.Key("APES"), Words.Key("APES")); Assert.AreNotEqual(Words.Key("APES"), Words.Key("APE5")); Assert.IsFalse(Words.Key("APES").Contains("APES"));
        }
    }
}
