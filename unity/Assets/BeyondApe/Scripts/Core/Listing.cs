using System;
using System.Collections.Generic;

namespace BeyondApe.Core
{
    /// <summary>A lobby that can be reached over the internet, as its host describes it to the online service.</summary>
    public sealed class Listing
    {
        /// <summary>The service's own name for this entry, whose lobby it is, and the name of the door they listen at.</summary>
        public string id = "", owner = "", door = "";
        /// <summary>The lobby's code. Private lobbies don't tell it: they are found by their key.</summary>
        public string code = "";
        public string key = "";
        /// <summary>Anybody may join: it is on the public list, and connections to it hide where players are.</summary>
        public bool open;
        /// <summary>On the public list right now. One that is in the middle of a map is not.</summary>
        public bool shown;
        public int count = 1;
        public GameMode mode;
        public MapId map;

        /// <summary>
        /// The one to go to: the fullest that still has room, and of two that are alike the one with the lower owner, so that everybody picks the same one.
        /// A full one is better than nothing, because its host can say that it is full.
        /// </summary>
        public static Listing Best(List<Listing> l, Func<Listing, bool> fits = null)
        {
            Listing best = null; foreach (Listing x in l) if ((fits == null || fits(x)) && (best == null || Before(x, best))) best = x; return best;
        }
        private static bool Before(Listing a, Listing b)
        {
            bool fa = a.count >= Catalog.MaxPlayers, fb = b.count >= Catalog.MaxPlayers; if (fa != fb) return fb; return a.count != b.count ? a.count > b.count : string.CompareOrdinal(a.owner, b.owner) < 0;
        }
        /// <summary>
        /// Two friends who type the same code at the same moment each open a lobby. Should the one who is alone in theirs go over to the other one?
        /// The fuller lobby stays. Of two empty ones the lower owner's stays, so that they never swap places.
        /// </summary>
        public bool Draws(string me) => owner != me && count < Catalog.MaxPlayers && (count > 1 || mode != GameMode.Expedition || string.CompareOrdinal(owner, me) < 0);
    }
}
