using BeyondApe.Core;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>
    /// From a real swing to a cut on the model. The blade sweeps out a flat sheet through the air; wherever that meets a body, whatever pose it is in, the
    /// sheet is carried over to the part that was hit. So it comes apart exactly where the steel went, and at that angle.
    /// </summary>
    public static class Slash
    {
        /// <summary>The way the sheet faces. Nothing when the blade went in along itself, like a needle.</summary>
        private static bool Sheet(Vector3 way, Vector3 along, out Vector3 n) { n = Vector3.Cross(way, along); float l = n.magnitude; if (l < 0.12f * way.magnitude * along.magnitude || l < 1e-5f) return false; n /= l; return true; }
        private static Slice On(Transform bone, Vector3 bind, Vector3 at, Vector3 n) => Slicing.At(bind + bone.InverseTransformPoint(at), Quaternion.Inverse(bone.rotation) * n);

        /// <summary>Through somebody alive. Zero when there is no telling, and then the host picks something that fits.</summary>
        public static ulong Through(ApeBody b, Grip g, Vector3 at, Vector3 way, Vector3 along)
        {
            if (!b || !Sheet(way, along, out Vector3 n)) return 0; if (g == Grip.Head) { Quaternion q = Quaternion.Inverse(b.headRot); return Slicing.At(q * (at - b.headPos), q * n).Pack(); } if (g != Grip.ArmL && g != Grip.ArmR) { Quaternion q = Quaternion.Inverse(b.chest.rotation); return Slicing.At(b.Model(at), q * n).Pack(); }
            int a = g == Grip.ArmL ? 0 : 1, r = a + 1; Vector3 u = b.arms[a * 3].position, e = b.arms[a * 3 + 1].position, h = b.arms[a * 3 + 2].position; float d0 = Off(at, u, e), d1 = Off(at, e, h), d2 = (at - h).magnitude; int k = d2 < Mathf.Min(d0, d1) - 0.004f ? 2 : d1 < d0 ? 1 : 0; return On(b.arms[a * 3 + k], Slice.On(r, k * 0.30f), at, n).Pack();
        }
        /// <summary>Through what is left of somebody. False when it does not come apart there.</summary>
        public static bool Through(TornPiece t, Vector3 at, Vector3 way, Vector3 along, out ulong cut)
        {
            cut = 0; if (!Sheet(way, along, out Vector3 n)) return false; t.Model(at, out Vector3 p, out Quaternion q); Slice s = Slicing.At(p, Quaternion.Inverse(q) * n); cut = s.Pack(); return t.Form.Split(s, out _, out _);
        }
        /// <summary>For a mouse, which has no angle: right through the middle of it, any way at all.</summary>
        public static bool Any(TornPiece t, out ulong cut) { Slice s = Slicing.At(t.Form.middle + Random.insideUnitSphere * 0.03f, Random.onUnitSphere); cut = s.Pack(); return t.Form.Split(s, out _, out _); }
        private static float Off(Vector3 p, Vector3 a, Vector3 b) { Vector3 d = b - a; return (p - a - d * Mathf.Clamp01(Vector3.Dot(p - a, d) / Mathf.Max(1e-6f, d.sqrMagnitude))).magnitude; }
    }
}
