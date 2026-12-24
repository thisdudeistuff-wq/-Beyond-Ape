using UnityEngine;

namespace BeyondApe.Core
{
    /// <summary>
    /// What a mouth does while somebody speaks, worked out from the sound itself. Loud vowels open it, "oo" makes it small and round, "ee" makes it wide, and "s" closes the teeth.
    /// Everybody hears the same sound, so everybody sees the same mouth, and nothing extra has to be sent.
    /// </summary>
    public sealed class MouthShape
    {
        /// <summary>Sound as voices are sent: samples a second.</summary>
        public const int Rate = 16000;
        /// <summary>How far open: 0 is shut, 1 is a shout.</summary>
        public float Open { get; private set; }
        /// <summary>-1 is round, 1 is wide.</summary>
        public float Wide { get; private set; }
        /// <summary>Jumps up at the start of a word and dies away: what makes a head nod along.</summary>
        public float Beat { get; private set; }

        /// <summary>One part of the voice: what lies around a certain pitch.</summary>
        private struct Band
        {
            private float k, p, q, x1, x2, y1, y2; public Band(float hertz, float sharp) { float w = 2 * Mathf.PI * hertz / Rate, a = Mathf.Sin(w) / (2 * sharp); k = a / (1 + a); p = 2 * Mathf.Cos(w) / (1 + a); q = (a - 1) / (1 + a); x1 = x2 = y1 = y2 = 0; }
            public float Run(float x) { float y = k * (x - x2) + p * y1 + q * y2; x2 = x1; x1 = x; y2 = y1; y1 = Mathf.Abs(y) < 1e-12f ? 0 : y; return y; }
        }
        private readonly Band[] low = { new Band(300, 1), new Band(300, 1) }, mid = { new Band(850, 1.2f), new Band(850, 1.2f) }, top = { new Band(2200, 1.2f), new Band(2200, 1.2f) }; private Band air = new Band(5200, 0.8f);
        private struct Moment { public float due, open, wide; }
        private readonly Moment[] line = new Moment[24]; private int head, count; private float clock, usual = 0.2f, open, wide, was;

        /// <summary>One short piece of speech has arrived, and will be heard after a delay.</summary>
        public void Hear(float[] pcm, int n, float delay) { int half = n / 2; Take(pcm, 0, half, delay); Take(pcm, half, n, delay + (float)half / Rate); }
        private void Take(float[] pcm, int from, int to, float delay)
        {
            int n = to - from; if (n <= 0) return; float deep = 0, body = 0, ring = 0, high = 0; for (int i = from; i < to; i++) { float x = pcm[i], d = low[1].Run(low[0].Run(x)), m = mid[1].Run(mid[0].Run(x)), r = top[1].Run(top[0].Run(x)), h = air.Run(x); deep += d * d; body += m * m; ring += r * r; high += h * h; }
            float all = deep + body + ring + high + 1e-9f, loud = Mathf.Min(1, Mathf.Sqrt(all / n) * 7); usual = Mathf.Max(0.12f, loud > usual ? Mathf.Lerp(usual, loud, 0.25f) : usual * 0.996f); float hiss = Mathf.InverseLerp(0.35f, 0.70f, high / all), front = Mathf.InverseLerp(0.08f, 0.42f, ring / (body + ring + 1e-9f)), big = Mathf.InverseLerp(0.15f, 0.65f, body / (deep + body + 1e-9f));
            float o = Mathf.Pow(Mathf.Clamp01(loud / usual), 0.8f) * Mathf.Clamp01(loud * 14) * (0.62f + 0.38f * Mathf.Clamp01(loud * 1.6f)) * (0.66f + 0.34f * big) * (1 - 0.70f * hiss); var q = new Moment { due = clock + delay, open = o, wide = Mathf.Clamp(Mathf.Lerp(-0.95f * (1 - 0.7f * big), 0.9f, front) + hiss * 0.5f, -1, 1) };
            if (count == line.Length) { head = (head + 1) % line.Length; count--; } line[(head + count++) % line.Length] = q;
        }
        /// <summary>Every frame. live is false once they have stopped.</summary>
        public void Step(float dt, bool live)
        {
            clock += dt; while (count > 0 && line[head].due <= clock) { open = line[head].open; wide = line[head].wide; head = (head + 1) % line.Length; count--; } if (!live && count == 0) open = 0;
            if (open - was > 0.30f) Beat = Mathf.Min(1, Beat + (open - was)); was = Mathf.Lerp(was, open, 1 - Mathf.Exp(-dt * 9)); Beat *= Mathf.Exp(-dt * 6);
            Open += (open - Open) * (1 - Mathf.Exp(-dt * (open > Open ? 34 : 19))); Wide += ((open > 0.04f ? wide : 0) - Wide) * (1 - Mathf.Exp(-dt * 15)); if (Open < 0.004f && open == 0) Open = 0;
        }
        public void Shut() { count = 0; open = 0; }
    }
}
