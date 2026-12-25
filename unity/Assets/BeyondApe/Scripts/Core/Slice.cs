using System.Collections.Generic;
using UnityEngine;

namespace BeyondApe.Core
{
    /// <summary>
    /// One flat cut through an ape, at any place and any angle, and which side of it is meant. It is written in the space of the model, standing straight
    /// with its arms out and its eyes at zero, so it means the same whatever pose the body was in, and for everybody.
    /// </summary>
    public readonly struct Slice
    {
        /// <summary>What was cut: the body with the head, one of the arms, or nothing at all, but a note about how the body was before.</summary>
        public const int Trunk = 0, ArmL = 1, ArmR = 2, Note = 3;
        /// <summary>Where an arm begins, along it from the shoulder, how thick it is there, and where it ends. The first is also in tools/unity/cut.py.</summary>
        public const float Join = 0.0905f, Thick = 0.080f, Elbow = 0.30f, Wrist = 0.60f, Knuckles = 0.658f, Tips = 0.80f;
        /// <summary>The smallest bit that can come off, as a part of the whole: about a fingertip.</summary>
        public const float Least = 0.003f;
        private const float Steep = 1.25f, Across = 511, Far = 0.9f, Fine = 2047;

        public readonly int part; /// <summary>The side the normal points to, or the other one.</summary>
        public readonly bool over; public readonly Vector3 n; public readonly float d;
        public Slice(int part, Vector3 n, float d, bool over = true) { this.part = part; this.n = n; this.d = d; this.over = over; }
        public Slice Other => new Slice(part, n, d, !over);

        public static Vector3 Shoulder(int arm) => new Vector3(arm == ArmL ? -0.19f : 0.19f, -0.19f, -0.07f);
        public static Vector3 Along(int arm) => new Vector3(arm == ArmL ? -0.70710678f : 0.70710678f, -0.70710678f, 0);
        /// <summary>A place on an arm, this far down it.</summary>
        public static Vector3 On(int arm, float t) => Shoulder(arm) + Along(arm) * t;

        // ---- in a few bytes ----------------------------------------------------------------------------------------------
        public ulong Pack()
        {
            if (part == Note) return 3 | (ulong)(over ? 4 : 0); ulong Q(float v, float of, int bits) => (ulong)(uint)(Mathf.RoundToInt(Mathf.Clamp(v, -1, 1) * of) + (1 << (bits - 1)));
            return (ulong)(uint)part | (over ? 4ul : 0) | Q(n.x, Across, 10) << 3 | Q(n.y, Across, 10) << 13 | Q(n.z, Across, 10) << 23 | Q(d / Far, Fine, 12) << 33;
        }
        public static Slice Unpack(ulong c)
        {
            int part = (int)(c & 3); if (part == Note) return new Slice(Note, Vector3.up, 0, (c & 4) != 0); float Q(int from, int bits, float of) => ((int)(c >> from & ((1ul << bits) - 1)) - (1 << (bits - 1))) / of;
            Vector3 n = new Vector3(Q(3, 10, Across), Q(13, 10, Across), Q(23, 10, Across)); float l = n.magnitude; return new Slice(part, l > 0.3f ? n / l : Vector3.up, Q(33, 12, Fine) * Far, (c & 4) != 0);
        }
        /// <summary>The chest had been torn open before, or something had gone through it.</summary>
        public static readonly ulong Opened = new Slice(Note, Vector3.up, 0, true).Pack(), Pierced = new Slice(Note, Vector3.up, 0, false).Pack();

        /// <summary>
        /// Make whatever somebody sent into a cut that makes sense: one that really goes through the part it says, leaves something on both sides, and on
        /// an arm stays on that arm, because the shoulder belongs to the body.
        /// </summary>
        public static Slice Clean(Slice s)
        {
            Vector3 n = s.n; if (float.IsNaN(n.x + n.y + n.z + s.d) || float.IsInfinity(n.x + n.y + n.z + s.d) || n.sqrMagnitude < 1e-4f) { n = s.part == Trunk ? Vector3.up : Along(s.part); s = new Slice(s.part, n, float.NaN); } n = n.normalized; float d = s.d;
            if (s.part == ArmL || s.part == ArmR)
            {
                Vector3 a = Along(s.part), o = Shoulder(s.part); float c = Vector3.Dot(n, a); if (c < 0) { n = -n; d = -d; c = -c; } float t = float.IsNaN(d) ? 0.3f : c > 0.05f ? (d - Vector3.Dot(n, o)) / c : 0.4f; const float lean = 0.36f; if (c < lean) { Vector3 side = (n - a * c).normalized; n = side * Mathf.Sqrt(1 - lean * lean) + a * lean; c = lean; } // as good as lengthwise is steep enough
                float least = Join + (Thick * Mathf.Sqrt(Mathf.Max(0, 1 - c * c)) + 0.004f) / c; t = Mathf.Clamp(t, least, Mathf.Max(least, 0.72f)); Slice r = default; for (int k = 0; k < 12; k++) { r = Unpack(new Slice(s.part, n, Vector3.Dot(n, o) + c * t, s.over).Pack()); if (t <= least || Flesh.Share(r, true, out _) >= Least) break; t = Mathf.Max(least, t - 0.02f); } return r;
            }
            if (s.part != Trunk) return s; if (float.IsNaN(d)) d = Vector3.Dot(n, new Vector3(0, -0.2f, -0.06f)); s = Unpack(new Slice(Trunk, n, d, s.over).Pack());
            // Never a sliver: it moves in until there is something on both sides, and until neither side is two bits with air between them.
            Slice best = s; float worst = -1; for (int k = 0; k < 33; k++)
            {
                Slice c = Unpack(new Slice(Trunk, s.n, s.d + (k % 2 == 0 ? 1 : -1) * ((k + 1) / 2) * 0.02f, s.over).Pack()); float a = Flesh.Share(c, true, out float la), b = Flesh.Share(c, false, out float lb), least = Mathf.Min(a, b); if (least < 0.012f) continue; float good = Mathf.Min(la, lb) - k * 0.004f; if (good > worst) { worst = good; best = c; } if (good > 0.97f - k * 0.004f) break;
            }
            return worst < 0 ? Unpack(new Slice(Trunk, s.n, Vector3.Dot(s.n, new Vector3(0, -0.2f, -0.06f)), s.over).Pack()) : best;
        }

        // ---- which side ----------------------------------------------------------------------------------------------------
        /// <summary>
        /// How this cut goes through one part of the body: 0 when it does, along the plane that comes back, or +1 or -1 when all of that part is on one
        /// side of it. A cut through the body that meets a shoulder bends there and comes out through the top of the arm, so that the arm stays whole.
        /// </summary>
        public int Through(int region, out Vector3 N, out float D)
        {
            N = n; D = d; if (region == part) return 0; if (part == Note) return 1; int arm = region == Trunk ? part : region; Vector3 a = Along(arm), c = On(arm, Join); float e = Vector3.Dot(n, c) - d, k = Vector3.Dot(n, a); if (part != Trunk) { if (region != Trunk) { e = Vector3.Dot(n, On(part, Join)) - d; } return e > 0 ? 1 : -1; }
            if (Mathf.Abs(e) >= Thick * Mathf.Sqrt(Mathf.Max(0, 1 - k * k)) + 0.002f) return e > 0 ? 1 : -1;
            float s = e >= 0 ? Steep : -Steep, o = Vector3.Dot(a, c); N = n + a * (s - k); D = d + (s - k) * o; float l = N.magnitude; N /= l; D /= l; return 0;
        }
        /// <summary>Is this place on the side that is meant?</summary>
        public bool Has(Vector3 p, int region) { int s = Through(region, out Vector3 N, out float D); return (s == 0 ? Vector3.Dot(N, p) > D : s > 0) == over; }
        /// <summary>Which part a place on the model belongs to.</summary>
        public static int Region(Vector3 p) { for (int k = ArmL; k <= ArmR; k++) { Vector3 q = p - Shoulder(k), a = Along(k); float t = Vector3.Dot(q, a); if (t > Join && (q - a * t).sqrMagnitude < 0.105f * 0.105f) return k; } return Trunk; }
    }

    /// <summary>The body as a few hundred little lumps, for questions about weight, size and balance.</summary>
    public static class Flesh
    {
        public struct Lump { public Vector3 at; public int region; public float size; /// <summary>Its neighbours, or -1.</summary>
            public int x, y, z; }
        public const float Step = 0.03f; private const float Bottom = -0.555f;
        // Half the width, the middle from front to back, and half the depth, for every 3 cm from the bottom up.
        private static readonly float[] Body = { 0.030f, -0.046f, 0.030f, 0.085f, -0.061f, 0.072f, 0.109f, -0.059f, 0.095f, 0.128f, -0.058f, 0.111f, 0.137f, -0.056f, 0.120f, 0.149f, -0.055f, 0.124f, 0.163f, -0.055f, 0.123f, 0.173f, -0.061f, 0.118f, 0.184f, -0.064f, 0.119f, 0.222f, -0.067f, 0.126f, 0.253f, -0.067f, 0.133f, 0.285f, -0.068f, 0.139f, 0.298f, -0.074f, 0.133f, 0.287f, -0.077f, 0.122f, 0.265f, -0.078f, 0.104f, 0.157f, -0.078f, 0.110f, 0.114f, -0.048f, 0.134f, 0.114f, -0.038f, 0.141f, 0.126f, -0.045f, 0.132f, 0.123f, -0.053f, 0.123f, 0.109f, -0.050f, 0.138f, 0.104f, -0.066f, 0.124f, 0.091f, -0.075f, 0.117f, 0.068f, -0.080f, 0.098f, 0.031f, -0.064f, 0.046f };
        private static readonly float[] Arm = { 0.060f, 0.066f, 0.060f, 0.055f, 0.053f, 0.057f, 0.055f, 0.062f, 0.062f, 0.052f, 0.048f, 0.043f, 0.044f, 0.047f, 0.041f, 0.027f, 0.028f, 0.014f };
        public static readonly Lump[] All = Make(); public static readonly float Total = Sum();
        private static float Sum() { float s = 0; foreach (Lump l in All) s += l.size; return s; }
        private static Lump[] Make()
        {
            var l = new List<Lump>(); var ids = new Dictionary<long, int>(); long Key(int i, int j, int k, int r) => (long)r << 48 | (long)(i + 512) << 32 | (long)(j + 512) << 16 | (long)(k + 512); const float g = Step;
            for (int j = 0; j < Body.Length / 3; j++) for (int i = -11; i <= 11; i++) for (int k = -9; k <= 5; k++)
            {
                Vector3 p = new Vector3(i * g, Bottom + j * g, k * g); float x = p.x / Body[j * 3], z = (p.z - Body[j * 3 + 1]) / Body[j * 3 + 2]; if (x * x + z * z > 1 || Slice.Region(p) != Slice.Trunk) continue; ids[Key(i, j, k, 0)] = l.Count; l.Add(new Lump { at = p, region = 0, size = 1, x = -1, y = -1, z = -1 });
            }
            for (int r = Slice.ArmL; r <= Slice.ArmR; r++)
            {
                Vector3 a = Slice.Along(r), u = new Vector3(-a.y, a.x, 0); for (int j = 0; ; j++)
                {
                    float t = Slice.Join + g * (j + 0.5f); if (t > Slice.Tips) break; float w = Arm[Mathf.Clamp(Mathf.RoundToInt((t - 0.10f) / 0.04f), 0, Arm.Length - 1)], f = Mathf.Max(1, w / 0.05f); for (int i = -2; i <= 2; i++) for (int k = -2; k <= 2; k++) { float x = i * g * 0.8f, z = k * g * 0.8f; if (x * x + z * z > w * w * 1.02f && (i != 0 || k != 0)) continue; ids[Key(i, j, k, r)] = l.Count; l.Add(new Lump { at = Slice.On(r, t) + u * x + Vector3.forward * z, region = r, size = 0.64f, x = -1, y = -1, z = -1 }); }
                }
            }
            Lump[] o = l.ToArray(); foreach (KeyValuePair<long, int> e in ids) { if (ids.TryGetValue(e.Key + (1L << 32), out int q)) o[e.Value].x = q; if (ids.TryGetValue(e.Key + (1L << 16), out q)) o[e.Value].y = q; if (ids.TryGetValue(e.Key + 1, out q)) o[e.Value].z = q; } return o;
        }
        /// <summary>Which lumps are left after all these cuts, and how much of the whole that is.</summary>
        public static bool[] Left(IReadOnlyList<Slice> cuts, out float share)
        {
            var keep = new bool[All.Length]; float s = 0; int n = cuts.Count; var how = new int[n * 3]; var N = new Vector3[n * 3]; var D = new float[n * 3]; for (int c = 0; c < n; c++) for (int r = 0; r < 3; r++) how[c * 3 + r] = cuts[c].Through(r, out N[c * 3 + r], out D[c * 3 + r]);
            for (int i = 0; i < keep.Length; i++) { Lump l = All[i]; bool k = true; for (int c = 0; c < n && k; c++) { int j = c * 3 + l.region; k = (how[j] == 0 ? Vector3.Dot(N[j], l.at) > D[j] : how[j] > 0) == cuts[c].over; } keep[i] = k; if (k) s += l.size; } share = s / Total; return keep;
        }
        private static readonly Slice[] one = new Slice[1];
        /// <summary>How much is on one side of a cut, and how much of that hangs together.</summary>
        public static float Share(Slice c, bool over, out float together) { lock (one) { one[0] = new Slice(c.part, c.n, c.d, over); bool[] k = Left(one, out float s); together = Biggest(k); return s; } }
        /// <summary>How much of what is left is in one lump, from 0 to 1. An arm belongs to the shoulder it hangs from.</summary>
        public static float Biggest(bool[] keep)
        {
            var up = new int[All.Length + 2]; for (int i = 0; i < up.Length; i++) up[i] = i; int Root(int i) { while (up[i] != i) i = up[i] = up[up[i]]; return i; } void Join(int a, int b) { if (b >= 0 && keep[b]) up[Root(a)] = Root(b); }
            for (int i = 0; i < keep.Length; i++) if (keep[i]) { Lump l = All[i]; Join(i, l.x); Join(i, l.y); Join(i, l.z); }
            for (int r = 1; r <= 2; r++) { Vector3 c = Slice.On(r, Slice.Join); int first = -1, body = -1; float bd = 0.06f * 0.06f; for (int i = 0; i < keep.Length; i++) { if (!keep[i]) continue; float d = (All[i].at - c).sqrMagnitude; if (All[i].region == r && d < 0.05f * 0.05f && first < 0) first = i; if (All[i].region == 0 && d < bd) { bd = d; body = i; } } if (first >= 0 && body >= 0) up[Root(first)] = Root(body); }
            var sum = new Dictionary<int, float>(); float all = 0, most = 0; for (int i = 0; i < keep.Length; i++) if (keep[i]) { int r = Root(i); sum.TryGetValue(r, out float s); sum[r] = s += All[i].size; all += All[i].size; most = Mathf.Max(most, s); } return all > 0 ? most / all : 0;
        }
    }

    /// <summary>What is left of an ape after some cuts: how heavy it is, which joints it still has, where it is open.</summary>
    public sealed class Fragment
    {
        /// <summary>The most cuts one piece remembers, and the smallest piece that can be cut again, as a part of the whole.</summary>
        public const int Most = 6; public const float Small = 0.035f;
        /// <summary>One open face. The middle of it, which way out is, how far it is to its rim, which cut made it, and the bone it moves with.</summary>
        public struct Face { public Vector3 at, facing; public float rim; public int cut; public string bone; }
        public readonly ulong[] code; public readonly Slice[] cuts; public readonly bool[] keep; public readonly float share; public readonly Vector3 middle; public readonly bool opened, pierced;
        /// <summary>How much of the body, the head and each arm is still there, and how far down each arm goes. An arm that has come off begins further down.</summary>
        public readonly float body, head; public readonly float[] arm = new float[2], from = new float[2], to = new float[2]; public readonly Face[] faces;
        /// <summary>The bone the whole is moved by.</summary>
        public readonly string main; public readonly Vector3 half; public readonly Vector3 longest, second;
        /// <summary>Only an arm, or a bit of one.</summary>
        public bool Loose => body + head <= 0; public int Which => arm[1] > arm[0] ? 1 : 0;

        private Fragment(ulong[] c)
        {
            code = c; var l = new List<Slice>(); foreach (ulong u in c) { if (u == Slice.Opened) opened = true; else if (u == Slice.Pierced) pierced = true; else l.Add(Slice.Unpack(u)); } cuts = l.ToArray(); keep = Flesh.Left(cuts, out share); Vector3 m = Vector3.zero, mb = Vector3.zero; float w = 0, wb = 0, b0 = 0, h0 = 0, b1 = 0, h1 = 0; var a0 = new float[2]; for (int s = 0; s < 2; s++) { from[s] = 9; to[s] = -9; }
            for (int i = 0; i < keep.Length; i++)
            {
                Flesh.Lump p = Flesh.All[i]; bool k = keep[i]; if (p.region == 0) { if (p.at.y < Neck) { b0 += p.size; if (k) b1 += p.size; } else { h0 += p.size; if (k) h1 += p.size; } if (k) { mb += p.at * p.size; wb += p.size; } } else { int s = p.region - 1; a0[s] += p.size; if (k) { arm[s] += p.size; float t = Vector3.Dot(p.at - Slice.Shoulder(p.region), Slice.Along(p.region)); from[s] = Mathf.Min(from[s], t - Flesh.Step / 2); to[s] = Mathf.Max(to[s], t + Flesh.Step / 2); } } if (k) { m += p.at * p.size; w += p.size; }
            }
            body = b1 / b0; head = h1 / h0; for (int s = 0; s < 2; s++) arm[s] /= a0[s]; if (wb > 0 && wb < 3 && arm[0] + arm[1] > 0.05f) { body = head = 0; } bool loose = Loose; middle = loose || wb <= 0 ? w > 0 ? m / w : Slice.On(Which + 1, 0.4f) : mb / wb;
            // How long, wide and thick it is, whichever way it lies: an arm by itself, or the body without its arms.
            float xx = 1e-6f, yy = 1e-6f, zz = 1e-6f, xy = 0, xz = 0, yz = 0, n = 0; for (int i = 0; i < keep.Length; i++) { Flesh.Lump p = Flesh.All[i]; if (!keep[i] || !loose && p.region != 0) continue; Vector3 d = p.at - middle; xx += d.x * d.x; yy += d.y * d.y; zz += d.z * d.z; xy += d.x * d.y; xz += d.x * d.z; yz += d.y * d.z; n++; } n = Mathf.Max(1, n);
            Vector3 Spin(Vector3 v, Vector3 off) { for (int i = 0; i < 24; i++) { v -= off * Vector3.Dot(v, off); v = new Vector3(xx * v.x + xy * v.y + xz * v.z, xy * v.x + yy * v.y + yz * v.z, xz * v.x + yz * v.y + zz * v.z); v -= off * Vector3.Dot(v, off); float q = v.magnitude; if (q < 1e-9f) return Mathf.Abs(off.z) < 0.9f ? Vector3.Cross(off, Vector3.forward).normalized : Vector3.right; v /= q; } return v; }
            longest = loose ? Slice.Along(Which + 1) : Spin(new Vector3(0.1f, 1, 0.05f), Vector3.zero); second = loose ? Vector3.forward : Spin(new Vector3(1, 0.1f, 0.05f), longest); Vector3 third = Vector3.Cross(longest, second); float Half(Vector3 v) { float q = 0; for (int i = 0; i < keep.Length; i++) { Flesh.Lump p = Flesh.All[i]; if (!keep[i] || !loose && p.region != 0) continue; q = Mathf.Max(q, Mathf.Abs(Vector3.Dot(p.at - middle, v))); } return q + Flesh.Step / 2; } half = new Vector3(Half(longest), Half(second), Half(third));
            if (loose) { float a = from[Which], b = to[Which], t = (a + b) / 2; string s = Which == 0 ? "L" : "R"; main = (a > Slice.Wrist - 0.06f ? "hand" : t > Slice.Elbow ? "fore" : "up") + s; } else main = body < 0.03f && head > 0 || head > 0.25f && middle.y > -0.10f ? "head" : middle.y < -0.40f ? "belly" : "chest"; faces = Faces();
        }
        /// <summary>Below this is body, above it is head.</summary>
        public const float Neck = -0.09f;
        private Face[] Faces()
        {
            // Around each cut, on both sides of it, lies a thin layer of whatever none of the other cuts took away. That is the open face.
            var l = new List<Face>(); const float near = Flesh.Step * 0.55f; for (int c = 0; c < cuts.Length; c++)
            {
                Slice s = cuts[c]; Vector3 at = Vector3.zero, facing = Vector3.zero; float n = 0; for (int r = 0; r < 3; r++)
                {
                    if (s.Through(r, out Vector3 N, out float D) != 0) continue; foreach (Flesh.Lump p in Flesh.All)
                    {
                        if (p.region != r) continue; float f = Vector3.Dot(N, p.at) - D; if (Mathf.Abs(f) > near) continue; bool there = true; for (int o = 0; o < cuts.Length && there; o++) there = o == c || cuts[o].Has(p.at, r); if (!there) continue; at += (p.at - N * f) * p.size; n += p.size; facing += N * (s.over ? -p.size : p.size);
                    }
                }
                if (n <= 0) continue; at /= n; float area = n * Flesh.Step * Flesh.Step * Flesh.Step / (near * 2); int g = Slice.Region(at); string bone = "chest"; if (g != 0) { float t = Vector3.Dot(at - Slice.Shoulder(g), Slice.Along(g)); bone = (t > Slice.Wrist ? "hand" : t > Slice.Elbow ? "fore" : "up") + (g == 1 ? "L" : "R"); } else if (at.y > -0.06f) bone = "head"; else if (at.y < -0.38f) bone = "belly"; l.Add(new Face { at = at, facing = facing.normalized, rim = Mathf.Clamp(Mathf.Sqrt(area / Mathf.PI) * 0.85f, 0.018f, 0.17f), cut = c, bone = bone });
            }
            return l.ToArray();
        }

        private static readonly Dictionary<string, Fragment> known = new Dictionary<string, Fragment>(); private static readonly System.Text.StringBuilder key = new System.Text.StringBuilder();
        public static Fragment Of(ulong[] c)
        {
            c ??= System.Array.Empty<ulong>(); if (c.Length > Most + 1) System.Array.Resize(ref c, Most + 1); lock (known) { key.Clear(); foreach (ulong u in c) key.Append(u).Append(','); string k = key.ToString(); if (known.TryGetValue(k, out Fragment f)) return f; if (known.Count > 160) known.Clear(); return known[k] = new Fragment((ulong[])c.Clone()); }
        }
        /// <summary>Cut it once more. False when the cut misses it, or when there would be next to nothing on one side.</summary>
        public bool Split(Slice s, out Fragment a, out Fragment b) => Split(s, out a, out b, Slice.Least) && a.share > 0;
        private bool Split(Slice s, out Fragment a, out Fragment b, float least)
        {
            a = b = null; if (cuts.Length >= Most) return false; ulong[] With(Slice q) { var l = new List<ulong>(code) { q.Pack() }; return l.ToArray(); } a = Of(With(new Slice(s.part, s.n, s.d, true))); b = Of(With(new Slice(s.part, s.n, s.d, false))); if (a.share < least || b.share < least) return false; if (b.share > a.share) (a, b) = (b, a); return true;
        }
        /// <summary>The same as a piece that was torn off by hand, as cuts.</summary>
        public static Fragment Of(Piece p)
        {
            Slice neck = new Slice(Slice.Trunk, new Vector3(0, 0.956f, 0.292f), -0.118f), waist = new Slice(Slice.Trunk, Vector3.up, -0.385f), middle = new Slice(Slice.Trunk, Vector3.right, 0); ulong Arm(int s, bool off) { Vector3 a = Slice.Along(s); return new Slice(s, a, Vector3.Dot(a, Slice.On(s, Slice.Join + 0.005f)), off).Pack(); } ulong[] C(params ulong[] c) => c;
            return Of(p switch { Piece.Head => C(neck.Pack()), Piece.NoHead => C(neck.Other.Pack()), Piece.Upper => C(waist.Pack()), Piece.Lower => C(waist.Other.Pack()), Piece.Left => C(middle.Other.Pack()), Piece.Right => C(middle.Pack()), Piece.ArmL => C(Arm(1, true)), Piece.ArmR => C(Arm(2, true)), Piece.NoArmL => C(Arm(1, false)), Piece.NoArmR => C(Arm(2, false)), Piece.NoArms => C(Arm(1, false), Arm(2, false)), Piece.Opened => C(Slice.Opened), Piece.Pierced => C(Slice.Pierced), _ => C() });
        }

        /// <summary>How thick it is when it flies and rolls, and how much floor it needs around its middle.</summary>
        public float Girth => Mathf.Clamp(Mathf.Min(half.y, half.z) * 0.95f, 0.045f, 0.15f); public float Width => share < 0.12f ? 0.1f : 0.26f;
        /// <summary>From 0 for a finger to 1 for all of somebody.</summary>
        public float Weight => Mathf.Clamp01(share * 1.3f); public bool Has(Vector3 p) { int r = Slice.Region(p); foreach (Slice s in cuts) if (!s.Has(p, r)) return false; return true; }
    }
}
