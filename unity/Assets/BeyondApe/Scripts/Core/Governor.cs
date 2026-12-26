using UnityEngine;

namespace BeyondApe.Core
{
    /// <summary>What the game is running on. The two newer headsets have the same graphics chip, but the Quest 3 has a sharper screen to fill and better cooling.</summary>
    public enum Machine { Quest2, Quest3S, Quest3, Pc }

    /// <summary>Everything about the picture that may change while the game runs, for one step of the governor.</summary>
    public struct Load
    {
        /// <summary>The size of the picture, as a share of its full size. The edges of the view, from 0 (as sharp as the middle) to 1.</summary>
        public float view, fovea;
        /// <summary>How far away detailed models stay detailed.</summary>
        public float lod;
        /// <summary>How many friends' torches shine at once, and whose torches throw shadows: 0 nobody's, 1 your own, 2 everybody's.</summary>
        public int beams, shadows;
    }

    /// <summary>
    /// Keeps the frames on time. Each headset starts at what it can do on an ordinary day. When frames come late, or the headset gets hot, this gives up
    /// the things that are hardest to notice first, one small step at a time, and takes them back when there is room again.
    /// Drawing and thinking are kept apart: a smaller picture is no help when it is the processor that is late.
    /// </summary>
    public sealed class Governor
    {
        public const int Lowest = 4, Busiest = 2; private const float Window = 1.5f, Settle = 1.2f, Regret = 14, Longest = 320;
        public readonly Machine Device; public Governor(Machine d) { Device = d; Rung = d == Machine.Quest2 ? 1 : 0; }

        /// <summary>How far the picture has been turned down: 0 is everything, <see cref="Lowest"/> is the least.</summary>
        public int Rung { get; private set; }
        /// <summary>How much of the small stuff the processor has been let off: 0 is nothing, <see cref="Busiest"/> the most.</summary>
        public int Strain { get; private set; }
        /// <summary>How long it has to go well before a step back up. It gets longer each time that turns out to be too soon.</summary>
        public float Patience { get; private set; } = 12;
        private int heat; private float span, late, frames, calm, quiet, sinceUp = 999, heavy;

        /// <summary>How large the picture is at its fullest, next to what the headset asks for.</summary>
        public static float Size(Machine d) => d == Machine.Quest2 ? 1 : d == Machine.Quest3S ? 1.05f : d == Machine.Quest3 ? 1.2f : 1.15f;
        /// <summary>How much detail there is in what only changes with the headset: mirrors, water, far-off specks. 0 to 2.</summary>
        public static int Detail(Machine d) => d == Machine.Quest2 ? 0 : d == Machine.Pc ? 2 : 1;

        public static Load At(Machine d, int rung)
        {
            float k = Mathf.Clamp(rung, 0, Lowest) / (float)Lowest; int r = Mathf.Clamp(rung, 0, Lowest); switch (d)
            {
                case Machine.Quest2: return new Load { view = 1 - 0.24f * k, fovea = r == 0 ? 0.75f : 1, lod = 1 - 0.35f * k, beams = 1, shadows = r < 3 ? 1 : 0 };
                case Machine.Quest3S: return new Load { view = 1 - 0.22f * k, fovea = Mathf.Min(1, 0.5f + 0.25f * r), lod = 1.4f - 0.6f * k, beams = r < 3 ? 2 : 1, shadows = r < 1 ? 2 : r < 4 ? 1 : 0 };
                case Machine.Quest3: return new Load { view = 1 - 0.26f * k, fovea = Mathf.Min(1, 0.4f + 0.2f * r), lod = 1.5f - 0.6f * k, beams = r < 3 ? 2 : 1, shadows = r < 2 ? 2 : r < 4 ? 1 : 0 };
                default: return new Load { view = 1 - 0.30f * k, fovea = 0, lod = 2 - 0.8f * k, beams = r < 2 ? 3 : 2, shadows = r < 3 ? 2 : 1 };
            }
        }
        /// <summary>How much of a spray of drops, sparks or dust there is.</summary>
        public static float Bits(Machine d, int strain) => (d == Machine.Quest2 ? 0.8f : 1) * (1 - 0.25f * Mathf.Clamp(strain, 0, Busiest));

        /// <summary>The headset says how hot it is: 0 fine, 1 warm, 2 too hot.</summary>
        public bool Heat(int now) { if (now == heat) return false; bool worse = now > heat; heat = now; calm = quiet = 0; if (!worse) return false; int r = Rung, s = Strain; Rung = Mathf.Max(Rung, now == 1 ? 2 : Lowest); Strain = Mathf.Max(Strain, now); return r != Rung || s != Strain; }
        /// <summary>A door, a loading screen or a pause: what came before says nothing about what comes next.</summary>
        public void Forget() { span = -2.5f; late = frames = heavy = 0; }

        /// <summary>One frame went by. True when something has to change.</summary>
        /// <param name="dt">Seconds since the last frame.</param><param name="goal">Seconds a frame may take.</param><param name="gpu">Seconds the graphics chip worked on one, or 0 if it does not say.</param>
        public bool Frame(float dt, float goal, float gpu)
        {
            if (dt <= 0 || dt > 0.25f) return false; // a hitch that long is something loading, not something slow
            span += dt; if (span < 0) return false; sinceUp += dt; frames++; if (dt > goal * 1.35f) late += Mathf.Min(4, Mathf.Round(dt / goal) - 1); if (gpu > 0 && gpu < 0.2f) heavy = heavy <= 0 ? gpu : heavy + (gpu - heavy) * 0.05f; if (span < Window) return false;
            float missed = late / Mathf.Max(1, frames + late); bool told = heavy > 0; float use = told ? heavy / goal : 0; float took = span; span = late = frames = 0;
            if (missed > 0.06f)
            {
                calm = quiet = 0; if (sinceUp < Regret) { Patience = Mathf.Min(Longest, Patience * 2); sinceUp = 999; }
                bool drawing = !told || use > 0.80f, thinking = !told || use < 0.92f; int r = Rung, s = Strain;
                if (drawing && Rung < Lowest) Rung += missed > 0.3f && Rung < Lowest - 1 ? 2 : 1; else if (thinking && Strain < Busiest) Strain++; if (thinking && told && r == Rung && s == Strain && Rung < Lowest && Strain == Busiest) Rung++;
                if (r == Rung && s == Strain) return false; span = -Settle; return true;
            }
            if (missed > 0.012f || heat > 0) { calm = 0; return false; }
            calm += took; quiet += took; if (calm < Patience) return false;
            // One thing back at a time, and only if there seems to be room for it. A step more of picture costs about an eighth more to draw.
            if (Strain > 0 && (Rung == 0 || quiet < Patience * 1.5f)) { Strain--; Up(); return true; }
            if (Rung > 0 && (!told || use * 1.13f < 0.82f)) { Rung--; Up(); return true; }
            return false;
        }
        private void Up() { calm = 0; sinceUp = 0; span = -Settle; heavy = 0; }
    }

    /// <summary>Who does which part of their work this frame. Whoever is far away or out of sight does the fine work less often, and never all in the same frame.</summary>
    public static class Turns
    {
        /// <summary>Every how many frames somebody this far away moves their fingers and face, and looks for the floor.</summary>
        public static int Every(float metres, bool seen, int strain) => !seen ? 6 : metres < 5 ? 1 + strain / 2 : metres < 11 ? 2 + strain : 4 + strain;
        public static bool Mine(int frame, int who, int every) => every <= 1 || (frame + who) % every == 0;
        /// <summary>With a crowd close by, detailed models take over a little nearer to you.</summary>
        public static float Crowd(int near) => 1 - 0.07f * Mathf.Clamp(near - 3, 0, 6);
    }
}
