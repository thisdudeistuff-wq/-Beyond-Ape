using System;
using System.Collections.Generic;
using UnityEngine;

namespace BeyondApe.Core
{
    /// <summary>The ape as plain numbers, in three levels of detail, and the scan of what is inside it. Made by tools/unity/cut.py.</summary>
    public sealed class Anatomy
    {
        public const int Levels = 3, Body = 0, Head = 1, ArmL = 2, ArmR = 3, OpenBody = 4, Innards = 5, Parts = 6, Bones = 35;
        public sealed class Level
        {
            public Vector3[] at, facing; public Vector2[] uv; public Color32[] colour; public byte[] bone; public float[] weight; public ushort[] same;
            /// <summary>The corners of every part, and how many of those belong to its closed skin. Only that says what is inside.</summary>
            public ushort[][] corners = new ushort[Parts][]; public int[] shell = new int[Parts];
        }
        public readonly Level[] levels = new Level[Levels];
        /// <summary>The scan: how many cells, and their colours. The second one has half as many each way.</summary>
        public readonly Vector3Int size; public readonly byte[] near, tone; public readonly Vector3 low; public readonly float cell, first, armFrom, armTo, armHalf;
        /// <summary>The size of the box, in metres.</summary>
        public Vector3 Box => new Vector3(size.x, size.y, size.z) * cell;

        public Anatomy(byte[] b)
        {
            int p = 0; int I() { int v = BitConverter.ToInt32(b, p); p += 4; return v; } float F() { float v = BitConverter.ToSingle(b, p); p += 4; return v; } if (I() != 0x54554342 || I() != 2) throw new FormatException("Cut.bytes is not what this version of the game reads"); float[] Fs(int n) { var o = new float[n]; Buffer.BlockCopy(b, p, o, 0, n * 4); p += n * 4; return o; } ushort[] Us(int n) { var o = new ushort[n]; Buffer.BlockCopy(b, p, o, 0, n * 2); p += n * 2; return o; } byte[] Bs(int n) { var o = new byte[n]; Buffer.BlockCopy(b, p, o, 0, n); p += n; return o; }
            for (int l = 0; l < Levels; l++)
            {
                int n = I(); float[] a = Fs(n * 3), f = Fs(n * 3), u = Fs(n * 2); byte[] c = Bs(n * 4); var v = levels[l] = new Level { at = new Vector3[n], facing = new Vector3[n], uv = new Vector2[n], colour = new Color32[n] }; for (int i = 0; i < n; i++) { v.at[i] = new Vector3(a[i * 3], a[i * 3 + 1], a[i * 3 + 2]); v.facing[i] = new Vector3(f[i * 3], f[i * 3 + 1], f[i * 3 + 2]); v.uv[i] = new Vector2(u[i * 2], u[i * 2 + 1]); v.colour[i] = new Color32(c[i * 4], c[i * 4 + 1], c[i * 4 + 2], c[i * 4 + 3]); }
                v.bone = Bs(n * 4); v.weight = Fs(n * 4); v.same = Us(n); for (int k = 0; k < Parts; k++) { int t = I(); v.shell[k] = I() * 3; v.corners[k] = Us(t * 3); }
            }
            size = new Vector3Int(I(), I(), I()); low = new Vector3(F(), F(), F()); cell = F(); first = F(); armFrom = F(); armTo = F(); armHalf = F(); p += 24; near = Bs(size.x * size.y * size.z * 4); tone = Bs(size.x / 2 * (size.y / 2) * (size.z / 2) * 4);
        }
        /// <summary>Where in the box of the scan a place on the model is, in metres. Both arms are the same one in there.</summary>
        public Vector3 Spot(Vector3 p, int region)
        {
            if (region == Slice.Trunk) return new Vector3(p.x - low.x + cell / 2, p.y - low.y + cell / 2, -p.z - low.z + cell / 2); if (region == Slice.ArmL) p.x = -p.x; Vector3 q = p - Slice.Shoulder(Slice.ArmR); const float u = 0.70710678f; return new Vector3((q.x + q.y) * u + armHalf + (first + 0.5f) * cell, (q.x - q.y) * u - armFrom + cell / 2, -q.z + armHalf + cell / 2);
        }
    }

    /// <summary>
    /// Takes the model apart along any number of flat cuts, and closes every one of them: the skin ends exactly at the cut, and the open face is filled
    /// from rim to rim with a fine mesh that bends with the body. One of these can be used by one thread at a time.
    /// </summary>
    public sealed class Slicer
    {
        public readonly List<Vector3> at = new List<Vector3>(), facing = new List<Vector3>(); /// <summary>For the skin, where on its picture; for a cut, where in the scan.</summary>
        public readonly List<Vector4> uv = new List<Vector4>(); public readonly List<Color32> colour = new List<Color32>(); public readonly List<BoneWeight> weight = new List<BoneWeight>(); /// <summary>The corners of the skin, of the open faces, and of what a chest that was opened before shows.</summary>
        public readonly List<int> skin = new List<int>(), open = new List<int>(), inner = new List<int>();
        private struct Point { public Vector3 at, facing; public Vector4 uv; public Color32 colour; public BoneWeight weight; }
        private struct Seg { public Point a, b; public long ka, kb; public Vector2 pa, pb; }
        private readonly Anatomy body; private int[] map = Array.Empty<int>(); private float[] side = Array.Empty<float>(); private readonly List<Seg> segs = new List<Seg>(); private readonly List<Point> poly = new List<Point>(), next = new List<Point>(), rim = new List<Point>(); private readonly float[] sum = new float[Anatomy.Bones];
        private static readonly int[] RegionOf = { Slice.Trunk, Slice.Trunk, Slice.ArmL, Slice.ArmR, Slice.Trunk, Slice.Trunk }; private static readonly float[] Grid = { 0.018f, 0.030f, 0.055f };
        public Slicer(Anatomy a) { body = a; }

        /// <summary>Make one piece in one level of detail.</summary>
        public void Build(Fragment f, int level)
        {
            at.Clear(); facing.Clear(); uv.Clear(); colour.Clear(); weight.Clear(); skin.Clear(); open.Clear(); inner.Clear(); Anatomy.Level v = body.levels[level]; int n = v.at.Length; if (map.Length < n) { map = new int[n]; side = new float[n]; } for (int i = 0; i < n; i++) map[i] = -1;
            for (int k = 0; k < Anatomy.Parts; k++) { if (k == (f.opened ? Anatomy.Body : Anatomy.OpenBody) || k == Anatomy.Innards && !f.opened) continue; Skin(v, k, f, k == Anatomy.Innards ? inner : skin); }
            for (int c = 0; c < f.cuts.Length; c++) for (int r = 0; r < 3; r++) if (f.cuts[c].Through(r, out Vector3 N, out float D) == 0) Face(v, f, c, r, N, D, Grid[level]);
        }
        private Point Of(Anatomy.Level v, int i) { int j = i * 4; return new Point { at = v.at[i], facing = v.facing[i], uv = v.uv[i], colour = v.colour[i], weight = new BoneWeight { boneIndex0 = v.bone[j], boneIndex1 = v.bone[j + 1], boneIndex2 = v.bone[j + 2], boneIndex3 = v.bone[j + 3], weight0 = v.weight[j], weight1 = v.weight[j + 1], weight2 = v.weight[j + 2], weight3 = v.weight[j + 3] } }; }
        private int Put(Point p) { at.Add(p.at); facing.Add(p.facing); uv.Add(p.uv); colour.Add(p.colour); weight.Add(p.weight); return at.Count - 1; }
        private readonly Vector3[] planeN = new Vector3[Fragment.Most]; private readonly float[] planeD = new float[Fragment.Most];
        /// <summary>The planes that go through this part, turned so that what stays is above them. -1 when nothing of it stays.</summary>
        private int Planes(Fragment f, int region, int but = -1) { int m = 0; for (int c = 0; c < f.cuts.Length; c++) { if (c == but) continue; Slice s = f.cuts[c]; int t = s.Through(region, out Vector3 N, out float D); if (t != 0) { if (t > 0 != s.over) return -1; continue; } if (m >= planeN.Length) break; planeN[m] = s.over ? N : -N; planeD[m++] = s.over ? D : -D; } return m; }

        private void Skin(Anatomy.Level v, int part, Fragment f, List<int> to)
        {
            int region = RegionOf[part], m = Planes(f, region); if (m < 0) return; ushort[] t = v.corners[part]; int Whole(int i) { int j = map[i]; return j >= 0 ? j : map[i] = Put(Of(v, i)); } if (m == 0) { for (int i = 0; i < t.Length; i++) to.Add(Whole(t[i])); return; }
            for (int i = 0; i < t.Length; i += 3)
            {
                int a = t[i], b = t[i + 1], c = t[i + 2]; bool all = true, none = false; for (int k = 0; k < m && !none; k++) { float x = Above(k, v.at[a]), y = Above(k, v.at[b]), z = Above(k, v.at[c]); if (x < 0 && y < 0 && z < 0) none = true; else if (x < 0 || y < 0 || z < 0) all = false; }
                if (none) continue; if (all) { to.Add(Whole(a)); to.Add(Whole(b)); to.Add(Whole(c)); continue; } poly.Clear(); poly.Add(Of(v, a)); poly.Add(Of(v, b)); poly.Add(Of(v, c)); Trim(m, to);
            }
        }
        /// <summary>Never quite zero, so that a corner is always on one side.</summary>
        private float Above(int k, Vector3 p) { float x = Vector3.Dot(planeN[k], p) - planeD[k]; return x >= 0 && x < 1e-6f ? 1e-6f : x < 0 && x > -1e-6f ? 1e-6f : x; }
        /// <summary>What is left of one flat shape above all planes.</summary>
        private void Trim(int m, List<int> to)
        {
            for (int k = 0; k < m && poly.Count > 2; k++)
            {
                next.Clear(); for (int i = 0; i < poly.Count; i++) { Point p = poly[i], q = poly[(i + 1) % poly.Count]; float x = Above(k, p.at), y = Above(k, q.at); if (x >= 0) next.Add(p); if (x >= 0 != y >= 0) next.Add(x >= 0 ? Between(p, q, x / (x - y)) : Between(q, p, y / (y - x))); }
                poly.Clear(); poly.AddRange(next);
            }
            if (poly.Count < 3) return; int o = Put(poly[0]), l = Put(poly[1]); for (int i = 2; i < poly.Count; i++) { int j = Put(poly[i]); to.Add(o); to.Add(l); to.Add(j); l = j; }
        }
        private Point Between(Point a, Point b, float t)
        {
            Point p; p.at = a.at + (b.at - a.at) * t; p.facing = (a.facing + (b.facing - a.facing) * t).normalized; p.uv = a.uv + (b.uv - a.uv) * t; byte M(byte x, byte y) => (byte)Mathf.Clamp(Mathf.RoundToInt(x + (y - x) * t), 0, 255); p.colour = new Color32(M(a.colour.r, b.colour.r), M(a.colour.g, b.colour.g), M(a.colour.b, b.colour.b), M(a.colour.a, b.colour.a)); Clear(); Add(a.weight, 1 - t); Add(b.weight, t); p.weight = Four(); return p;
        }
        private void Clear() => Array.Clear(sum, 0, sum.Length);
        private void Add(in BoneWeight w, float k) { sum[w.boneIndex0] += w.weight0 * k; sum[w.boneIndex1] += w.weight1 * k; sum[w.boneIndex2] += w.weight2 * k; sum[w.boneIndex3] += w.weight3 * k; }
        /// <summary>The four that matter most, heaviest first.</summary>
        private BoneWeight Four()
        {
            int a = 0, b = 0, c = 0, d = 0; float x = 0, y = 0, z = 0, w = 0; for (int i = 0; i < sum.Length; i++) { float s = sum[i]; if (s <= w) continue; if (s > x) { d = c; w = z; c = b; z = y; b = a; y = x; a = i; x = s; } else if (s > y) { d = c; w = z; c = b; z = y; b = i; y = s; } else if (s > z) { d = c; w = z; c = i; z = s; } else { d = i; w = s; } } float t = x + y + z + w; if (t <= 0) { x = 1; t = 1; } return new BoneWeight { boneIndex0 = a, boneIndex1 = b, boneIndex2 = c, boneIndex3 = d, weight0 = x / t, weight1 = y / t, weight2 = z / t, weight3 = w / t };
        }

        // ================================================================================================ the open faces
        private Vector3 U, V, W, O; private Vector2 Flat(Vector3 p) => new Vector2(Vector3.Dot(p - O, U), Vector3.Dot(p - O, V));
        private void Face(Anatomy.Level v, Fragment f, int cut, int region, Vector3 N, float D, float grid)
        {
            // Where the plane goes through the closed skin of this part, as a loop of little lines with the flesh always on the same side.
            segs.Clear(); O = N * D; W = N; U = Mathf.Abs(N.y) < 0.9f ? Vector3.Cross(Vector3.up, N).normalized : Vector3.right - N * N.x; U = U.normalized; V = Vector3.Cross(W, U);
            for (int part = 0; part <= Anatomy.ArmR; part++)
            {
                if (RegionOf[part] != region) continue; ushort[] t = v.corners[part]; int n = v.shell[part]; for (int i = 0; i < n; i++) side[t[i]] = float.NaN; for (int i = 0; i < n; i++) { int j = t[i]; if (!float.IsNaN(side[j])) continue; float x = Vector3.Dot(N, v.at[j]) - D; side[j] = x > -1e-6f && x < 1e-6f ? 1e-6f : x; }
                for (int i = 0; i < n; i += 3)
                {
                    int a = t[i], b = t[i + 1], c = t[i + 2]; bool x = side[a] > 0, y = side[b] > 0, z = side[c] > 0; if (x == y && y == z) continue; while (x == y || x == z) { int q = a; a = b; b = c; c = q; x = side[a] > 0; y = side[b] > 0; z = side[c] > 0; } // a is alone on its side
                    Seg s = default; s.a = Mid(v, a, b, out s.ka); s.b = Mid(v, a, c, out s.kb); if (!x) { (s.a, s.b) = (s.b, s.a); (s.ka, s.kb) = (s.kb, s.ka); } s.pa = Flat(s.a.at); s.pb = Flat(s.b.at); segs.Add(s);
                }
            }
            if (segs.Count < 3) return; Close(); Fill(f, cut, region, grid);
        }
        private Point Mid(Anatomy.Level v, int a, int b, out long key) { long x = v.same[a], y = v.same[b]; if (x > y) { (a, b) = (b, a); (x, y) = (y, x); } key = x << 20 | y; return Between(Of(v, a), Of(v, b), side[a] / (side[a] - side[b])); }
        private readonly Dictionary<long, int> ends = new Dictionary<long, int>();
        /// <summary>Where the cut leaves this part through its join with another one there is no skin. The line is closed straight across.</summary>
        private void Close()
        {
            ends.Clear(); foreach (Seg s in segs) { ends.TryGetValue(s.ka, out int i); ends[s.ka] = i + 1; ends.TryGetValue(s.kb, out i); ends[s.kb] = i - 1; } int n = segs.Count; for (int guard = 0; guard < 64; guard++)
            {
                int from = -1; for (int i = 0; i < n && from < 0; i++) if (ends[segs[i].kb] < 0) from = i; if (from < 0) return; int to = -1; float best = float.MaxValue; for (int i = 0; i < n; i++) if (ends[segs[i].ka] > 0) { float d = (segs[i].pa - segs[from].pb).sqrMagnitude; if (d < best) { best = d; to = i; } }
                if (to < 0) return; Seg s = new Seg { a = segs[from].b, b = segs[to].a, ka = segs[from].kb, kb = segs[to].ka, pa = segs[from].pb, pb = segs[to].pa }; ends[s.ka]++; ends[s.kb]--; segs.Add(s);
            }
        }
        private struct Hit { public int seg; public float lo, hi; } private readonly List<Hit> hits = new List<Hit>(); private readonly List<float> breaks = new List<float>(); private readonly List<int> inside = new List<int>(); private readonly Dictionary<long, Point> made = new Dictionary<long, Point>();
        private readonly Dictionary<int, int> rows = new Dictionary<int, int>(); private struct Bar { public float x0, x1; public int from, to; } private readonly List<Bar> bars = new List<Bar>();
        /// <summary>Fill everything the lines go around. Column by column, so that it does not matter how many holes there are or what lies inside what.</summary>
        private void Fill(Fragment f, int cut, int region, float g)
        {
            made.Clear(); rim.Clear(); int step = Mathf.Max(1, segs.Count / 56); for (int i = 0; i < segs.Count; i += step) rim.Add(segs[i].a); float x0 = float.MaxValue, x1 = float.MinValue; foreach (Seg s in segs) { x0 = Mathf.Min(x0, Mathf.Min(s.pa.x, s.pb.x)); x1 = Mathf.Max(x1, Mathf.Max(s.pa.x, s.pb.x)); }
            bool over = f.cuts[cut].over; int m = Planes(f, region, cut); if (m < 0) return; bool swap = over; Vector3 face = over ? -W : W; int c0 = Mathf.FloorToInt(x0 / g), c1 = Mathf.CeilToInt(x1 / g);
            void Quad(Point a, Point b, Point c, Point d) { Tri(a, b, c); Tri(a, c, d); } void Tri(Point a, Point b, Point c) { if (Vector3.Cross(b.at - a.at, c.at - a.at).sqrMagnitude < 1e-16f) return; poly.Clear(); poly.Add(a); if (swap) { poly.Add(c); poly.Add(b); } else { poly.Add(b); poly.Add(c); } if (m == 0) { open.Add(Put(poly[0])); open.Add(Put(poly[1])); open.Add(Put(poly[2])); } else Trim(m, open); }
            Point Skin(int seg, float x) { Seg s = segs[seg]; float w = s.pb.x - s.pa.x, t = Mathf.Abs(w) < 1e-9f ? 0 : Mathf.Clamp01((x - s.pa.x) / w); Point p = t <= 0 ? s.a : t >= 1 ? s.b : Between(s.a, s.b, t); p.facing = face; p.uv = body.Spot(p.at, region); p.uv.w = region == Slice.Trunk ? 0 : 1; p.colour = new Color32(0, 0, 0, 0); return p; }
            Point Mesh_(float x, float y) { long k = (long)Mathf.RoundToInt(x * 1e5f) << 32 ^ (uint)Mathf.RoundToInt(y * 1e5f); if (made.TryGetValue(k, out Point p)) return p; p = default; p.at = O + U * x + V * y; p.facing = face; p.uv = body.Spot(p.at, region); p.uv.w = region == Slice.Trunk ? 0 : 1; Clear(); foreach (Point q in rim) { float d = (q.at - p.at).sqrMagnitude + 1e-7f; Add(q.weight, 1 / (d * d)); } float all = 0; foreach (float s in sum) all += s; for (int i = 0; i < sum.Length; i++) sum[i] /= all; p.weight = Four(); return made[k] = p; }
            for (int c = c0; c < c1; c++)
            {
                float l = c * g, r = l + g; inside.Clear(); breaks.Clear(); breaks.Add(l); breaks.Add(r); for (int i = 0; i < segs.Count; i++) { Seg s = segs[i]; float lo = Mathf.Min(s.pa.x, s.pb.x), hi = Mathf.Max(s.pa.x, s.pb.x); if (hi <= l || lo >= r) continue; inside.Add(i); if (lo > l) breaks.Add(lo); if (hi < r) breaks.Add(hi); } if (inside.Count == 0) continue; breaks.Sort(); rows.Clear(); if (breaks.Count > 2) { int w = 1; for (int i = 1; i < breaks.Count - 1; i++) if (breaks[i] - breaks[w - 1] > g * 0.02f && r - breaks[i] > g * 0.02f) breaks[w++] = breaks[i]; breaks[w++] = r; breaks.RemoveRange(w, breaks.Count - w); } bars.Clear(); int strips = 0;
                for (int k = 0; k + 1 < breaks.Count; k++)
                {
                    float a = breaks[k], b = breaks[k + 1]; if (b - a < 1e-6f) continue; strips++; float mid = (a + b) / 2; hits.Clear(); foreach (int i in inside) { Seg s = segs[i]; float w = s.pb.x - s.pa.x; if (Mathf.Abs(w) < 1e-9f || Mathf.Min(s.pa.x, s.pb.x) > mid || Mathf.Max(s.pa.x, s.pb.x) < mid) continue; float Y(float x) => s.pa.y + (s.pb.y - s.pa.y) * Mathf.Clamp01((x - s.pa.x) / w); hits.Add(new Hit { seg = i, lo = Y(a), hi = Y(b) }); } hits.Sort((p, q) => (p.lo + p.hi).CompareTo(q.lo + q.hi));
                    int turn = 0, start = -1; for (int h = 0; h < hits.Count; h++)
                    {
                        Seg s = segs[hits[h].seg]; int was = turn; turn += s.pb.x > s.pa.x ? 1 : -1; if (was == 0) { start = h; continue; } if (turn != 0) continue; Hit lo = hits[start], hi = hits[h]; int k0 = Mathf.CeilToInt(Mathf.Max(lo.lo, lo.hi) / g), k1 = Mathf.FloorToInt(Mathf.Min(hi.lo, hi.hi) / g); Point p0 = Skin(lo.seg, a), p1 = Skin(lo.seg, b), q0 = Skin(hi.seg, a), q1 = Skin(hi.seg, b);
                        if (k1 <= k0) { Quad(p0, p1, q1, q0); continue; } Quad(p0, p1, Mesh_(b, k0 * g), Mesh_(a, k0 * g)); Quad(Mesh_(a, k1 * g), Mesh_(b, k1 * g), q1, q0); bars.Add(new Bar { x0 = a, x1 = b, from = k0, to = k1 }); for (int y = k0; y < k1; y++) { rows.TryGetValue(y, out int q); rows[y] = q + 1; }
                    }
                }
                foreach (KeyValuePair<int, int> y in rows) if (y.Value == strips) Quad(Mesh_(l, y.Key * g), Mesh_(r, y.Key * g), Mesh_(r, (y.Key + 1) * g), Mesh_(l, (y.Key + 1) * g)); if (strips > 1) foreach (Bar b in bars) for (int y = b.from; y < b.to; y++) { if (rows[y] == strips) continue; int e = y + 1; while (e < b.to && rows[e] != strips && e - y < 6) e++; Quad(Mesh_(b.x0, y * g), Mesh_(b.x1, y * g), Mesh_(b.x1, e * g), Mesh_(b.x0, e * g)); y = e - 1; }
            }
        }
    }
}
