using UnityEngine;

namespace BeyondApe
{
    /// <summary>
    /// How bloody the game is on this device. Everything that bleeds asks here, so one choice in the settings reaches all of it.
    /// It only changes what is drawn and heard: who is caught, how, and where the pieces lie stays the same for everybody.
    /// </summary>
    public static class Gore
    {
        /// <summary>The far end of the blood slider: two and a half times the usual.</summary>
        public const float Most = 2.5f;
        private static SettingsData D => Settings.Data;
        /// <summary>Gentler scares: bodies never come apart, whatever else is chosen.</summary>
        public static bool Whole => D.softScares;
        public static GoreLevel Level => D.softScares ? GoreLevel.Tame : D.gore;
        /// <summary>How much blood there is. 1 is the usual amount.</summary>
        public static float Blood => Mathf.Clamp(D.blood, 0, Most) * (Whole ? 0.15f : 1);
        /// <summary>Can you see what is inside? Otherwise every cut is covered over.</summary>
        public static bool Insides => !Whole && D.insides;
        /// <summary>Do open cuts keep running, or only drip for a moment?</summary>
        public static bool Runs => !Whole && D.gore != GoreLevel.Tame && D.blood > 0.05f;
        /// <summary>May it land on the player's own view?</summary>
        public static bool OnView => !Whole && D.bloodyView && D.blood > 0.05f;
        /// <summary>How hard it sprays, how big the drops are, and how long a cut takes to run dry.</summary>
        public static float Force => Level switch { GoreLevel.Tame => 0.6f, GoreLevel.Savage => 1.45f, _ => 1 };
        public static float Drops => Level switch { GoreLevel.Tame => 0.8f, GoreLevel.Savage => 1.18f, _ => 1 };
        public static float Lasts => Level == GoreLevel.Savage ? 2.2f : 1;
        /// <summary>How much of it stays on fur and skin.</summary>
        public static float Coat => Whole ? 0.25f : Mathf.Min(1.5f, Mathf.Sqrt(Mathf.Clamp(D.blood, 0, Most)));
        /// <summary>How wide the pools get.</summary>
        public static float Pools => Whole ? 0.4f : Mathf.Min(1.4f, Mathf.Sqrt(Mathf.Clamp(D.blood, 0, Most)));

        public static float Usual(GoreLevel l) => l switch { GoreLevel.Tame => 0.3f, GoreLevel.Savage => 2, _ => 1 };
        /// <summary>Choose a level. That also puts the finer choices where they belong for it, and they can be changed afterwards.</summary>
        public static void Pick(GoreLevel l) => Settings.Set(s => { s.gore = l; s.blood = Usual(l); s.insides = s.bloodyView = l != GoreLevel.Tame; });
        /// <summary>A whole number of drops that comes out right on average.</summary>
        public static int Some(float n) { int k = (int)n; return Random.value < n - k ? k + 1 : k; }
    }
}
