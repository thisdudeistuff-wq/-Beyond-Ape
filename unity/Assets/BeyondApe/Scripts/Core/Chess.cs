using System;
using System.Collections.Generic;
using System.Text;

namespace BeyondApe.Core
{
    public enum Man : byte { None, Pawn, Knight, Bishop, Rook, Queen, King }
    public enum ChessEnd : byte { None, Mate, Stalemate, Material, Threefold, FiftyMoves, Resigned, Agreed, Left }

    /// <summary>One move, small enough to send: from, to, and what a pawn becomes.</summary>
    public readonly struct ChessMove : IEquatable<ChessMove>
    {
        public readonly byte from, to; public readonly Man into; public ChessMove(int from, int to, Man into = Man.None) { this.from = (byte)from; this.to = (byte)to; this.into = into; }
        public ushort Pack() => (ushort)(from | to << 6 | (int)into << 12); public static ChessMove Unpack(ushort v) => new ChessMove(v & 63, v >> 6 & 63, (Man)(v >> 12 & 7));
        public bool Equals(ChessMove o) => from == o.from && to == o.to && into == o.into; public override bool Equals(object o) => o is ChessMove m && Equals(m); public override int GetHashCode() => Pack();
        public override string ToString() => Chess.Name(from) + Chess.Name(to) + (into == Man.None ? "" : " nbrq"[(int)into - 1].ToString());
    }

    /// <summary>A game of chess with all of its rules. Squares count from a1 = 0 along the row to h8 = 63. White is 0 and black is 1.</summary>
    public sealed class Chess
    {
        public const string Start = "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1"; private const string Letters = " pnbrqk";
        /// <summary>One byte a square: 0 is empty, else the man plus 8 for black.</summary>
        private readonly byte[] board = new byte[64]; private int castle, passing = -1, quiet; private readonly Dictionary<string, int> seen = new Dictionary<string, int>(); private readonly List<ChessMove> legal = new List<ChessMove>();
        public int Turn { get; private set; } public int Moves { get; private set; } public ChessEnd End { get; private set; } public ChessMove Last { get; private set; } public bool Check { get; private set; }
        /// <summary>Who won, or -1 for a draw or a game that is still going.</summary>
        public int Winner { get; private set; } = -1;
        public IReadOnlyList<ChessMove> Legal => legal;

        public Chess(string position = Start) { Load(position); }
        public Man At(int square) => (Man)(board[square] & 7); public int Side(int square) => board[square] == 0 ? -1 : board[square] >> 3;
        public static string Name(int s) => $"{(char)('a' + (s & 7))}{(s >> 3) + 1}";

        /// <summary>Make a move. Nothing happens, and the answer is false, unless the rules allow it.</summary>
        public bool Play(ChessMove m)
        {
            if (End != ChessEnd.None || !legal.Contains(m)) return false; bool took = board[m.to] != 0 || At(m.from) == Man.Pawn; Do(m); Last = m; quiet = took ? 0 : quiet + 1; if (Turn == 1) Moves++; Turn ^= 1; if (took) seen.Clear(); Look(); return true;
        }
        /// <summary>What a pawn that reaches the end asks for: a queen, unless something else was chosen.</summary>
        public bool Find(int from, int to, Man into, out ChessMove move) { foreach (ChessMove m in legal) if (m.from == from && m.to == to && (m.into == Man.None || m.into == (into == Man.None ? Man.Queen : into))) { move = m; return true; } move = default; return false; }
        public void Stop(ChessEnd why, int winner) { if (End != ChessEnd.None || why == ChessEnd.None) return; End = why; Winner = winner; legal.Clear(); }

        // ---- the position as text, for somebody who comes to watch -------------------------------------------------------------
        public string Save()
        {
            string s = Placing() + $" {quiet} {Moves}"; if (Moves > 1 || Turn == 1 || quiet > 0) s += $" {Last.Pack()}"; else s += " 0"; return s;
        }
        private string Placing()
        {
            var b = new StringBuilder(); for (int r = 7; r >= 0; r--) { int gap = 0; for (int f = 0; f < 8; f++) { byte p = board[r * 8 + f]; if (p == 0) { gap++; continue; } if (gap > 0) b.Append(gap); gap = 0; char c = Letters[p & 7]; b.Append(p < 8 ? char.ToUpperInvariant(c) : c); } if (gap > 0) b.Append(gap); if (r > 0) b.Append('/'); }
            b.Append(Turn == 0 ? " w " : " b "); if (castle == 0) b.Append('-'); else for (int i = 0; i < 4; i++) if ((castle & 1 << i) != 0) b.Append("KQkq"[i]); return b.Append(' ').Append(passing < 0 ? "-" : Name(passing)).ToString();
        }
        private void Load(string s)
        {
            string[] p = s.Split(' '); Array.Clear(board, 0, 64); int r = 7, f = 0; foreach (char c in p[0]) { if (c == '/') { r--; f = 0; } else if (char.IsDigit(c)) f += c - '0'; else board[r * 8 + f++] = (byte)(Letters.IndexOf(char.ToLowerInvariant(c)) | (char.IsLower(c) ? 8 : 0)); }
            Turn = p[1] == "b" ? 1 : 0; castle = 0; foreach (char c in p[2]) if (c != '-') castle |= 1 << "KQkq".IndexOf(c); passing = p[3] == "-" ? -1 : p[3][0] - 'a' + (p[3][1] - '1') * 8; quiet = p.Length > 4 ? int.Parse(p[4]) : 0; Moves = p.Length > 5 ? int.Parse(p[5]) : 1; Last = p.Length > 6 ? ChessMove.Unpack(ushort.Parse(p[6])) : default; seen.Clear(); End = ChessEnd.None; Winner = -1; Look();
        }

        // ---- the rules ---------------------------------------------------------------------------------------------------------
        /// <summary>What can be done from here, and whether the game is over.</summary>
        private void Look()
        {
            Gather(legal); Check = Hit(King(Turn), Turn ^ 1); string now = Placing(); seen.TryGetValue(now, out int times); seen[now] = ++times;
            if (legal.Count == 0) { End = Check ? ChessEnd.Mate : ChessEnd.Stalemate; Winner = Check ? Turn ^ 1 : -1; } else if (Bare()) End = ChessEnd.Material; else if (times >= 3) End = ChessEnd.Threefold; else if (quiet >= 100) End = ChessEnd.FiftyMoves; if (End != ChessEnd.None) legal.Clear();
        }
        private int King(int side) { byte k = (byte)((int)Man.King | side << 3); for (int i = 0; i < 64; i++) if (board[i] == k) return i; return -1; }
        /// <summary>Neither side has enough left to win: bare kings, one knight or bishop, or bishops that all stand on the same colour.</summary>
        private bool Bare() { int minor = 0, light = 0, dark = 0; for (int i = 0; i < 64; i++) { Man m = At(i); if (m == Man.None || m == Man.King) continue; if (m != Man.Knight && m != Man.Bishop) return false; minor++; if (m == Man.Bishop) { if ((i + (i >> 3) & 1) == 0) dark++; else light++; } } return minor < 2 || light == minor || dark == minor; }

        private static readonly int[] Knights = { 1, 2, 2, 1, 2, -1, 1, -2, -1, -2, -2, -1, -2, 1, -1, 2 }, Around = { 1, 0, -1, 0, 0, 1, 0, -1, 1, 1, 1, -1, -1, 1, -1, -1 };
        /// <summary>Can this side take on that square?</summary>
        private bool Hit(int s, int by)
        {
            if (s < 0) return false; int f = s & 7, r = s >> 3, own = by << 3; int Is(int x, int y) => x < 0 || y < 0 || x > 7 || y > 7 ? 0 : board[y * 8 + x]; int back = by == 0 ? -1 : 1; if (Is(f - 1, r + back) == (own | 1) || Is(f + 1, r + back) == (own | 1)) return true;
            for (int i = 0; i < 16; i += 2) if (Is(f + Knights[i], r + Knights[i + 1]) == (own | 2) || Is(f + Around[i], r + Around[i + 1]) == (own | 6)) return true;
            for (int i = 0; i < 16; i += 2) for (int k = 1; k < 8; k++) { int x = f + Around[i] * k, y = r + Around[i + 1] * k; if (x < 0 || y < 0 || x > 7 || y > 7) break; int p = board[y * 8 + x]; if (p == 0) continue; if (p >> 3 == by && ((p & 7) == 5 || (p & 7) == (i < 8 ? 4 : 3))) return true; break; }
            return false;
        }
        private void Gather(List<ChessMove> into)
        {
            into.Clear(); var all = new List<ChessMove>(64); int own = Turn; void Add(int a, int b) { if (At(a) == Man.Pawn && (b >> 3 == 0 || b >> 3 == 7)) for (Man m = Man.Queen; m >= Man.Knight; m--) all.Add(new ChessMove(a, b, m)); else all.Add(new ChessMove(a, b)); }
            for (int s = 0; s < 64; s++)
            {
                if (Side(s) != own) continue; int f = s & 7, r = s >> 3; Man man = At(s); if (man == Man.Pawn)
                {
                    int up = own == 0 ? 8 : -8, t = s + up; if (board[t] == 0) { Add(s, t); if (r == (own == 0 ? 1 : 6) && board[t + up] == 0) Add(s, t + up); } for (int d = -1; d <= 1; d += 2) if (f + d >= 0 && f + d < 8 && (Side(t + d) == (own ^ 1) || t + d == passing)) Add(s, t + d); continue;
                }
                int[] way = man == Man.Knight ? Knights : Around; int from = man == Man.Bishop ? 8 : 0, to = man == Man.Rook ? 8 : 16, far = man == Man.Knight || man == Man.King ? 1 : 7;
                for (int i = from; i < to; i += 2) for (int k = 1; k <= far; k++) { int x = f + way[i] * k, y = r + way[i + 1] * k; if (x < 0 || y < 0 || x > 7 || y > 7) break; int t = y * 8 + x; if (Side(t) == own) break; Add(s, t); if (board[t] != 0) break; }
                if (man != Man.King) continue; int foe = own ^ 1, home = own * 56; if (s != home + 4 || Hit(s, foe)) continue;
                if ((castle & 1 << own * 2) != 0 && board[home + 5] == 0 && board[home + 6] == 0 && !Hit(home + 5, foe)) Add(s, home + 6); if ((castle & 2 << own * 2) != 0 && board[home + 3] == 0 && board[home + 2] == 0 && board[home + 1] == 0 && !Hit(home + 3, foe)) Add(s, home + 2);
            }
            var kept = new byte[64]; Array.Copy(board, kept, 64); int c = castle, p = passing; foreach (ChessMove m in all) { Do(m); if (!Hit(King(own), own ^ 1)) into.Add(m); Array.Copy(kept, board, 64); castle = c; passing = p; }
        }
        /// <summary>Put the pieces where the move takes them. Whose turn it is stays as it was.</summary>
        private void Do(ChessMove m)
        {
            byte p = board[m.from]; Man man = (Man)(p & 7); int side = p >> 3; board[m.from] = 0; if (man == Man.Pawn && m.to == passing) board[m.to + (side == 0 ? -8 : 8)] = 0; board[m.to] = m.into == Man.None ? p : (byte)((int)m.into | side << 3);
            if (man == Man.King && Math.Abs(m.to - m.from) == 2) { bool near = m.to > m.from; int home = side * 56; board[near ? home + 5 : home + 3] = board[near ? home + 7 : home]; board[near ? home + 7 : home] = 0; }
            passing = man == Man.Pawn && Math.Abs(m.to - m.from) == 16 ? (m.from + m.to) / 2 : -1; if (man == Man.King) castle &= ~(3 << side * 2); foreach (int s in new[] { (int)m.from, m.to }) castle &= ~(s == 7 ? 1 : s == 0 ? 2 : s == 63 ? 4 : s == 56 ? 8 : 0);
            // A pawn that went two steps can only be taken in passing if somebody stands next to it, so that the same position counts as the same.
            if (passing >= 0) { bool can = false; for (int d = -1; d <= 1; d += 2) { int x = (m.to & 7) + d; if (x >= 0 && x < 8 && board[(m.to >> 3) * 8 + x] == (byte)(1 | (side ^ 1) << 3)) can = true; } if (!can) passing = -1; }
        }
    }
}
