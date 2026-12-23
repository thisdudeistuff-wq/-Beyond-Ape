using UnityEngine;

namespace BeyondApe
{
    /// <summary>One remote player's recent poses, replayed slightly in the past on the sender's own clock so network jitter never shows.</summary>
    public sealed class PoseTrack
    {
        private const int N = 12;
        private readonly long[] times = new long[N]; private readonly BodyPose[] poses = new BodyPose[N];
        private int head, count; private long wrap, lastT = -1; private double offset = double.NaN, jitter = 12, delay = 100;
        public bool Any => count > 0;
        /// <summary>How far behind real time this player is shown, in milliseconds.</summary>
        public double Delay => delay;

        public void Reset() { count = 0; offset = double.NaN; lastT = -1; wrap = 0; }

        public bool Push(ushort stamp, in BodyPose p, double nowMs)
        {
            if (lastT >= 0 && stamp == (ushort)(lastT & 0xffff)) return false;
            long t = stamp + wrap;
            if (lastT >= 0) { if (t < lastT - 32768) { wrap += 65536; t += 65536; } if (t <= lastT) return false; if (t - lastT > 2000) { count = 0; offset = double.NaN; } }
            lastT = t; double o = nowMs - t;
            if (double.IsNaN(offset)) offset = o; else { double d = o - offset; jitter += (System.Math.Abs(d) - jitter) * 0.05; offset += d * (d < 0 ? 0.25 : 0.02); }
            delay = System.Math.Min(220, System.Math.Max(75, 66 + jitter * 2.2));
            if (count > 0 && (p.head - poses[(head + N - 1) % N].head).sqrMagnitude > 3.5f * 3.5f) count = 0; // teleported: don't glide across the map
            times[head] = t; poses[head] = p; head = (head + 1) % N; count = Mathf.Min(N, count + 1); return true;
        }

        private int At(int i) => (head + N - count + i) % N;

        public bool Sample(double nowMs, out BodyPose o)
        {
            o = default; if (count == 0) return false;
            double t = nowMs - offset - delay; int i = count - 1; while (i > 0 && times[At(i)] > t) i--;
            int ib = At(i); BodyPose b = poses[ib];
            if (i + 1 >= count) { o = b; float ex = Mathf.Min(120, Mathf.Max(0, (float)(t - times[ib]))) / 1000f; Vector3 d = b.velocity * (ex * (1 - ex * 3)); o.head += d; o.left += d; o.right += d; return true; }
            int ic = At(i + 1), ia = i > 0 ? At(i - 1) : ib, id = i + 2 < count ? At(i + 2) : ic; BodyPose a = poses[ia], c = poses[ic], e = poses[id];
            float span = Mathf.Max(1, times[ic] - times[ib]), u = Mathf.Clamp01((float)(t - times[ib]) / span), k1 = span / Mathf.Max(1, times[ic] - times[ia]), k2 = span / Mathf.Max(1, times[id] - times[ib]);
            o.head = Curve(a.head, b.head, c.head, e.head, u, k1, k2); o.left = Curve(a.left, b.left, c.left, e.left, u, k1, k2); o.right = Curve(a.right, b.right, c.right, e.right, u, k1, k2);
            o.headRot = Quaternion.Slerp(b.headRot, c.headRot, u); o.leftRot = Quaternion.Slerp(b.leftRot, c.leftRot, u); o.rightRot = Quaternion.Slerp(b.rightRot, c.rightRot, u); o.velocity = Vector3.Lerp(b.velocity, c.velocity, u);
            o.c0 = Mathf.Lerp(b.c0, c.c0, u); o.c1 = Mathf.Lerp(b.c1, c.c1, u); o.c2 = Mathf.Lerp(b.c2, c.c2, u); o.c3 = Mathf.Lerp(b.c3, c.c3, u); o.voice = Mathf.Lerp(b.voice, c.voice, u); o.flags = u < 0.5f ? b.flags : c.flags; return true;
        }

        /// <summary>Catmull-Rom with real time steps: a swinging hand moves in arcs, not in straight lines between packets.</summary>
        private static Vector3 Curve(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float u, float k1, float k2)
        {
            Vector3 m1 = (c - a) * k1, m2 = (d - b) * k2; float u2 = u * u, u3 = u2 * u; return (2 * u3 - 3 * u2 + 1) * b + (u3 - 2 * u2 + u) * m1 + (-2 * u3 + 3 * u2) * c + (u3 - u2) * m2;
        }
    }
}
