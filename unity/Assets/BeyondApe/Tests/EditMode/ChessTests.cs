using BeyondApe.Core;
using NUnit.Framework;

namespace BeyondApe.Tests
{
    /// <summary>The chess rules against positions whose numbers are known.</summary>
    public sealed class ChessTests
    {
        private static long Count(string from, int deep) { var c = new Chess(from); if (deep == 1) return c.Legal.Count; long n = 0; foreach (ChessMove m in new System.Collections.Generic.List<ChessMove>(c.Legal)) { var d = new Chess(from); Assert.IsTrue(d.Play(m)); n += Count(d.Save(), deep - 1); } return n; }
        private static Chess Line(string moves, string from = Chess.Start) { var c = new Chess(from); foreach (string m in moves.Split(' ')) { int a = m[0] - 'a' + (m[1] - '1') * 8, b = m[2] - 'a' + (m[3] - '1') * 8; Assert.IsTrue(c.Find(a, b, m.Length > 4 ? m[4] == 'n' ? Man.Knight : Man.Rook : Man.None, out ChessMove x), m + " is not allowed"); Assert.IsTrue(c.Play(x)); } return c; }

        // These totals are well known; they only come out right if every rule does: castling, taking in passing, promotion, pins and checks.
        [TestCase(Chess.Start, 3, 8902)]
        [TestCase("r3k2r/p1ppqpb1/bn2pnp1/3PN3/1p2P3/2N2Q1p/PPPBBPPP/R3K2R w KQkq - 0 1", 2, 2039)]
        [TestCase("8/2p5/3p4/KP5r/1R3p1k/8/4P1P1/8 w - - 0 1", 3, 2812)]
        [TestCase("r3k2r/Pppp1ppp/1b3nbN/nP6/BBP1P3/q4N2/Pp1P2PP/R2Q1RK1 w kq - 0 1", 3, 9467)]
        [TestCase("rnbq1k1r/pp1Pbppp/2p5/8/2B5/8/PPP1NnPP/RNBQK2R w KQ - 1 8", 2, 1486)]
        public void EveryMoveIsThereAndNoOther(string from, int deep, long moves) => Assert.AreEqual(moves, Count(from, deep));

        [Test] public void NoReasonToStopChangesNothing() { var c = new Chess(); c.Stop(ChessEnd.None, 0); Assert.AreEqual(ChessEnd.None, c.End); Assert.AreEqual(20, c.Legal.Count); }
        [Test] public void TheFoolIsMated() { Chess c = Line("f2f3 e7e5 g2g4 d8h4"); Assert.AreEqual(ChessEnd.Mate, c.End); Assert.AreEqual(1, c.Winner); Assert.IsTrue(c.Check); Assert.AreEqual(0, c.Legal.Count); Assert.IsFalse(c.Play(new ChessMove(8, 16))); }
        [Test] public void NothingLeftToDoIsADraw() { var c = new Chess("7k/5Q2/6K1/8/8/8/8/8 b - - 0 1"); Assert.AreEqual(ChessEnd.Stalemate, c.End); Assert.AreEqual(-1, c.Winner); }
        [Test] public void TheSamePositionThreeTimesIsADraw() { Chess c = Line("g1f3 g8f6 f3g1 f6g8 g1f3 g8f6 f3g1"); Assert.AreEqual(ChessEnd.None, c.End); Assert.IsTrue(c.Find(45, 62, Man.None, out ChessMove m)); c.Play(m); Assert.AreEqual(ChessEnd.Threefold, c.End); }
        [Test] public void FiftyQuietMovesAreADraw() { var c = new Chess("7k/8/8/8/8/8/R7/K7 w - - 99 80"); Assert.AreEqual(ChessEnd.None, c.End); Assert.IsTrue(c.Play(new ChessMove(8, 9))); Assert.AreEqual(ChessEnd.FiftyMoves, c.End); }
        [TestCase("7k/8/8/8/8/8/8/K7 w - - 0 1", true)] [TestCase("7k/8/8/8/8/8/N7/K7 w - - 0 1", true)] [TestCase("7k/6b1/8/8/8/8/1B6/K7 w - - 0 1", true)] [TestCase("7k/5b2/8/8/8/8/1B6/K7 w - - 0 1", false)] [TestCase("7k/7p/8/8/8/8/8/K7 w - - 0 1", false)] [TestCase("7k/8/8/8/8/8/R7/K7 w - - 0 1", false)]
        public void TooLittleToWinIsADraw(string from, bool over) => Assert.AreEqual(over ? ChessEnd.Material : ChessEnd.None, new Chess(from).End);
        [Test] public void APawnBecomesWhatWasAskedFor() { Assert.AreEqual(Man.Queen, Line("a7a8", "8/P6k/8/8/8/8/8/K7 w - - 0 1").At(56)); Assert.AreEqual(Man.Knight, Line("a7a8n", "8/P6k/8/8/8/8/7P/K7 w - - 0 1").At(56)); }
        [Test] public void NobodyMovesOutOfTurnOrThroughAnything() { var c = new Chess(); foreach (int s in new[] { 48, 52, 63 }) Assert.IsFalse(c.Find(s, s - 8, Man.None, out _)); Assert.IsFalse(c.Play(new ChessMove(0, 16))); Assert.IsFalse(c.Play(new ChessMove(4, 6))); Assert.IsFalse(c.Play(new ChessMove(63, 0, Man.King))); Assert.AreEqual(20, c.Legal.Count); }
        [Test] public void AGameCanBeSentAndGoesOnTheSame() { Chess c = Line("e2e4 e7e5 g1f3 b8c6 f1b5"); var d = new Chess(c.Save()); Assert.AreEqual(c.Save(), d.Save()); Assert.AreEqual(c.Last, d.Last); Assert.AreEqual(c.Legal.Count, d.Legal.Count); foreach (ChessMove m in c.Legal) { Assert.IsTrue(d.Find(m.from, m.to, m.into, out ChessMove x)); Assert.AreEqual(m, ChessMove.Unpack(x.Pack())); } Assert.Less(System.Text.Encoding.UTF8.GetByteCount(c.Save()), 120); }
        [Test] public void GivingUpEndsIt() { var c = new Chess(); c.Stop(ChessEnd.Resigned, 1); Assert.AreEqual(1, c.Winner); Assert.AreEqual(0, c.Legal.Count); c.Stop(ChessEnd.Agreed, -1); Assert.AreEqual(ChessEnd.Resigned, c.End); }
    }
}
