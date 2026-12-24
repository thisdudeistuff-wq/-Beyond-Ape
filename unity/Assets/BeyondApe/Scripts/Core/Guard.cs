using System.Collections.Generic;
using UnityEngine;

namespace BeyondApe.Core
{
    /// <summary>
    /// What the host keeps an eye on. Everybody's hands move their own ape, so the host sees where they went only afterwards: it looks for journeys no
    /// arm can make, and for games that talk more than anybody could. It is slow to judge. A bad connection or a good jump must never look like cheating.
    /// </summary>
    public sealed class Guard
    {
        /// <summary>A journey is judged over this many seconds, nobody is judged for this long after being thrown, dragged or put somewhere, and this many impossible journeys end it.</summary>
        public const float Span = 3, Pardon = 5; public const int Strikes = 3; private const float Forget = 90;
        /// <summary>How much faster than the fastest push a whole journey may be.</summary>
        private const float Slack = 1.7f;
        public enum Kind { Room, Voice } private static readonly float[] rate = { 30, 90 };

        private sealed class One { public Vector3 at; public float since, free, struck = -999; public int strikes; public bool any; public readonly float[] left = { 60, 180 }, seen = new float[2]; }
        private readonly Dictionary<ulong, One> all = new Dictionary<ulong, One>();
        private One Of(ulong who) { if (!all.TryGetValue(who, out One o)) all[who] = o = new One(); return o; }

        public void Forgive(ulong who, float now, float seconds = Pardon) { One o = Of(who); o.free = Mathf.Max(o.free, now + seconds); o.any = false; }
        public void Forgo(ulong who) => all.Remove(who);
        /// <summary>Somebody is here now. Says true when they have made one impossible journey too many.</summary>
        /// <param name="fastest">The fastest push their body can give, in metres per second.</param>
        public bool Moved(ulong who, Vector3 at, float fastest, float now)
        {
            One o = Of(who); if (now < o.free) { o.any = false; return false; } if (!o.any) { o.any = true; o.at = at; o.since = now; return false; }
            float t = now - o.since; if (t < Span) return false; Vector3 way = at - o.at; way.y = 0; o.at = at; o.since = now; if (t > Span * 2 || way.magnitude <= fastest * Slack * t) return false; // nothing was heard of them for a while: that proves nothing
            if (now - o.struck > Forget) o.strikes = 0; o.struck = now; return ++o.strikes >= Strikes;
        }
        /// <summary>May this be answered? Honest games stay far below what is allowed.</summary>
        public bool Fair(ulong who, Kind what, float now)
        {
            One o = Of(who); int k = (int)what; o.left[k] = Mathf.Min(rate[k] * 2, o.left[k] + Mathf.Max(0, now - o.seen[k]) * rate[k]); o.seen[k] = now; if (o.left[k] < 1) return false; o.left[k]--; return true;
        }
    }
}
