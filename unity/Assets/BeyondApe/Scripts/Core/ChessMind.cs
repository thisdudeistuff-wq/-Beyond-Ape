using System;
using System.Collections.Generic;

namespace BeyondApe.Core
{
    /// <summary>
    /// The Caretaker plays when nobody else sits down. It looks a few moves ahead, likes the middle of the board, and is not perfect on purpose.
    /// Plain C#, so that it can think beside the game instead of holding it up.
    /// </summary>
    public static class ChessMind
    {
        private static readonly int[] Worth = { 0, 100, 310, 325, 500, 900, 0 }; private const int Lost = 100000;

        /// <summary>The move it would make in this position, or nothing when the game is over.</summary>
        /// <param name="budget">The most positions to look at: more makes it stronger and slower.</param>
        public static bool Think(string position, int seed, int budget, out ChessMove best)
        {
            best = default; var game = new Chess(position); if (game.End != ChessEnd.None || game.Legal.Count == 0) return false; var luck = new Random(seed); int left = budget, top = -Lost * 2; string from = game.Save(); List<ChessMove> moves = Sorted(game);
            foreach (ChessMove m in moves)
            {
                var next = new Chess(from); next.Play(m); int v = -Look(next, 2, -Lost * 2, -(top - 26), ref left) + luck.Next(24); if (v <= top) continue; top = v; best = m;
            }
            return true;
        }
        private static int Look(Chess g, int depth, int low, int high, ref int left)
        {
            left--; if (g.End == ChessEnd.Mate) return -Lost - depth; if (g.End != ChessEnd.None) return 0; if (depth == 0 || left <= 0) return Weigh(g); string from = g.Save(); foreach (ChessMove m in Sorted(g)) { var next = new Chess(from); next.Play(m); int v = -Look(next, depth - 1, -high, -low, ref left); if (v > low) low = v; if (low >= high) break; } return low;
        }
        /// <summary>Taking something big with something small comes first, so that bad lines are dropped early.</summary>
        private static List<ChessMove> Sorted(Chess g) { var l = new List<ChessMove>(g.Legal); var k = new Dictionary<ChessMove, int>(); foreach (ChessMove m in l) k[m] = Worth[(int)g.At(m.to)] * 10 - (g.At(m.to) == Man.None ? 0 : Worth[(int)g.At(m.from)]) + Worth[(int)m.into] + Middle(m.to); l.Sort((a, b) => k[b] - k[a]); return l; }
        private static int Middle(int s) { int f = s & 7, r = s >> 3; return 6 - Math.Max(Math.Abs(2 * f - 7), Math.Abs(2 * r - 7)); }
        /// <summary>How good a position is for whoever is to move, in hundredths of a pawn.</summary>
        private static int Weigh(Chess g)
        {
            int v = 0; for (int s = 0; s < 64; s++) { Man m = g.At(s); if (m == Man.None) continue; int side = g.Side(s), row = side == 0 ? s >> 3 : 7 - (s >> 3), w = Worth[(int)m]; if (m == Man.Pawn) w += row * row * 2 + Middle(s) * 2; else if (m == Man.Knight || m == Man.Bishop) w += Middle(s) * 6 + (row == 0 ? -12 : 0); else if (m == Man.King) w += row == 0 ? 22 - Middle(s) * 2 : -row * 14; else w += Middle(s); v += side == g.Turn ? w : -w; }
            return v + g.Legal.Count * 2;
        }
    }
}
