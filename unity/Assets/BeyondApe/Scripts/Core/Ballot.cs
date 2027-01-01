using System;
using System.Collections.Generic;

namespace BeyondApe.Core
{
    /// <summary>How a vote ended. `choice` is -1 when nobody voted.</summary>
    public readonly struct Verdict
    {
        public readonly int choice, votes, cast; public readonly bool tie;
        public Verdict(int choice, int votes, int cast, bool tie) { this.choice = choice; this.votes = votes; this.cast = cast; this.tie = tie; }
    }

    /// <summary>
    /// How the troop decides where to go. One ape, one vote; the most votes win and luck settles a tie.
    /// A vote is stored as 1 for the first option, 2 for the second and so on; 0 means "has not voted".
    /// </summary>
    public static class Ballot
    {
        /// <summary>How long a vote lasts, and how much is left once everyone has voted, in seconds.</summary>
        public const int Seconds = 30, Hurry = 3;

        /// <summary>Counts votes per option into `into`. Returns how many counted.</summary>
        public static int Count(IEnumerable<byte> votes, int[] into)
        {
            Array.Clear(into, 0, into.Length); int cast = 0; foreach (byte v in votes) if (v > 0 && v <= into.Length) { into[v - 1]++; cast++; } return cast;
        }
        public static Verdict Decide(int[] tally, Rng luck)
        {
            int best = 0, cast = 0, level = 0; foreach (int n in tally) { cast += n; if (n > best) best = n; } if (best == 0) return new Verdict(-1, 0, 0, false);
            foreach (int n in tally) if (n == best) level++; int pick = luck.Range(level); for (int i = 0; i < tally.Length; i++) if (tally[i] == best && pick-- == 0) return new Verdict(i, best, cast, level > 1);
            throw new InvalidOperationException();
        }
        /// <summary>A vote starts by itself when more than half of the troop is ready.</summary>
        public static bool Enough(int ready, int here) => here > 0 && ready * 2 > here;
        /// <summary>One line that says how the map or the game was chosen.</summary>
        public static string Why(int votes, int cast, bool tie, string what = "map") => cast == 0 ? $"Nobody picked a {what}, so luck did." : tie ? $"A tie, {votes} {(votes == 1 ? "vote" : "votes")} each. Luck settled it." : cast == 1 ? "" : $"{votes} of {cast} votes.";
    }

    /// <summary>
    /// Who the monster is in a hunt. Nobody asks for it and nobody can say no: it is drawn. Whoever had it last time is left out while there are enough others, so it goes around.
    /// On your own there is nobody to draw from, so it is heads or tails: you hunt the strays, or one of them hunts you.
    /// </summary>
    public static class Lots
    {
        /// <param name="here">Everybody who is here, in any order.</param><param name="last">Who was the monster last time.</param><param name="need">How many monsters this hunt has.</param>
        public static List<ulong> Draw(IReadOnlyList<ulong> here, ICollection<ulong> last, int need, Rng luck)
        {
            var won = new List<ulong>(); if (here.Count == 0 || need <= 0) return won; if (here.Count == 1) { if (luck.Range(2) == 0) won.Add(here[0]); return won; }
            need = Math.Min(need, here.Count - 1); var fresh = new List<ulong>(); var again = new List<ulong>(); foreach (ulong c in here) (last != null && last.Contains(c) ? again : fresh).Add(c); luck.Shuffle(fresh); luck.Shuffle(again);
            if (here.Count < 3) { fresh.AddRange(again); luck.Shuffle(fresh); again.Clear(); } /* with two people, taking turns would be no draw at all */ foreach (ulong c in fresh) if (won.Count < need) won.Add(c); foreach (ulong c in again) if (won.Count < need) won.Add(c); return won;
        }
        /// <summary>How many monsters a hunt has with this many people in it.</summary>
        public static int Need(GameMode mode, int people) => Catalog.Modes[(int)mode].beasts + (mode == GameMode.Infection && people > 8 ? 1 : 0);
    }
}
