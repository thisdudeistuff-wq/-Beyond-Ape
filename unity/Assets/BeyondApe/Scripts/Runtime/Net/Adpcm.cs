using System;

namespace BeyondApe
{
    /// <summary>IMA ADPCM: four bits a sample. Each frame starts with the predictor, so a lost packet costs only itself.</summary>
    public static class Adpcm
    {
        private static readonly int[] Steps =
        {
            7, 8, 9, 10, 11, 12, 13, 14, 16, 17, 19, 21, 23, 25, 28, 31, 34, 37, 41, 45, 50, 55, 60, 66, 73, 80, 88, 97, 107, 118, 130, 143, 157, 173, 190, 209, 230, 253, 279, 307, 337, 371, 408, 449, 494, 544, 598, 658, 724, 796, 876, 963, 1060, 1166, 1282, 1411, 1552, 1707, 1878, 2066, 2272, 2499, 2749, 3024, 3327, 3660, 4026, 4428, 4871, 5358, 5894, 6484, 7132, 7845, 8630, 9493, 10442, 11487, 12635, 13899, 15289, 16818, 18500, 20350, 22385, 24623, 27086, 29794, 32767,
        };
        private static readonly int[] Move = { -1, -1, -1, -1, 2, 4, 6, 8 };
        public struct State { public int p, i; }

        public static byte[] Encode(float[] x, int n, ref State s)
        {
            var o = new byte[3 + (n + 1) / 2]; o[0] = (byte)(s.p & 255); o[1] = (byte)((s.p >> 8) & 255); o[2] = (byte)s.i;
            for (int k = 0; k < n; k++)
            {
                int step = Steps[s.i], d = (int)Math.Round(Math.Max(-1f, Math.Min(1f, x[k])) * 32767f) - s.p, c = 0; if (d < 0) { c = 8; d = -d; }
                int q = step >> 3; if (d >= step) { c |= 4; d -= step; q += step; } if (d >= step >> 1) { c |= 2; d -= step >> 1; q += step >> 1; } if (d >= step >> 2) { c |= 1; q += step >> 2; }
                Advance(ref s, c, q); o[3 + (k >> 1)] |= (byte)(c << ((k & 1) * 4));
            }
            return o;
        }
        /// <returns>How many samples were written.</returns>
        public static int Decode(byte[] b, float[] into)
        {
            if (b.Length < 4) return 0; var s = new State { p = (short)(b[0] | (b[1] << 8)), i = Math.Min(88, (int)b[2]) }; int n = Math.Min(into.Length, (b.Length - 3) * 2);
            for (int k = 0; k < n; k++)
            {
                int c = (b[3 + (k >> 1)] >> ((k & 1) * 4)) & 15, step = Steps[s.i], q = step >> 3; if ((c & 4) != 0) q += step; if ((c & 2) != 0) q += step >> 1; if ((c & 1) != 0) q += step >> 2;
                Advance(ref s, c, q); into[k] = s.p / 32768f;
            }
            return n;
        }
        private static void Advance(ref State s, int c, int q) { s.p = Math.Max(-32768, Math.Min(32767, (c & 8) != 0 ? s.p - q : s.p + q)); s.i = Math.Max(0, Math.Min(88, s.i + Move[c & 7])); }
    }
}
