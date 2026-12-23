using UnityEngine;

namespace BeyondApe.Core
{
    /// <summary>
    /// Release speed for thrown things. Fingers open a few frames after the arm peaks, and a single frame of tracking is noisy,
    /// so this looks for the fastest 40 ms stretch in the last 150 ms, trusting recent movement more.
    /// </summary>
    public sealed class Swing
    {
        private const int N = 24;
        private const double Window = 0.15, Span = 0.04;
        private readonly Vector3[] p = new Vector3[N];
        private readonly double[] t = new double[N];
        private int n;

        public void Add(Vector3 at, double time) { int i = n++ % N; p[i] = at; t[i] = time; }
        public void Clear() => n = 0;

        public Vector3 Release(double now)
        {
            Vector3 result = Vector3.zero; double best = 0; int first = Mathf.Max(0, n - N);
            for (int e = n - 1; e > first; e--)
            {
                int b = e % N; double age = now - t[b];
                if (age > Window) break;
                int s = e - 1;
                while (s > first && t[b] - t[s % N] < Span) s--;
                int a = s % N; double dt = t[b] - t[a];
                if (dt < 0.004 || dt > 0.25) continue;
                Vector3 v = (p[b] - p[a]) / (float)dt; double k = v.magnitude * (1 - age * 1.6);
                if (k > best && k < 30) { best = k; result = v; }
            }
            return result;
        }
    }
}
