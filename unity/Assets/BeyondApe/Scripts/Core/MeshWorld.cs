using System;
using System.Collections.Generic;
using UnityEngine;

namespace BeyondApe.Core
{
    /// <summary>One solid mesh for a <see cref="MeshWorld"/>.</summary>
    public struct SolidMesh
    {
        public Vector3[] points;
        /// <summary>Three per triangle. Null when the points already come in threes.</summary>
        public int[] triangles;
        public Matrix4x4 place;
        public Surface surface;
        /// <summary>Monsters cannot see through it.</summary>
        public bool opaque;
    }

    /// <summary>
    /// A place's solid surfaces as a tree of triangles, with every question the game asks about them answered here, without a physics engine.
    /// The game keeps one for each place, to check Unity's physics against, and to stand in for it if it is switched off or gives wrong answers.
    /// </summary>
    public sealed class MeshWorld : IWorldQuery
    {
        private struct Tri { public Vector3 a, b, c, n; public Surface s; public bool q; }
        private struct Node { public Vector3 lo, hi; public int first, count; }

        private readonly Tri[] tris;
        private readonly List<Node> nodes = new List<Node>();
        private readonly int[] stack = new int[128];
        private float hitAt, hitGap; private Vector3 hitN;

        public int Triangles => tris.Length;

        public MeshWorld(IReadOnlyList<SolidMesh> meshes)
        {
            var all = new List<Tri>();
            foreach (SolidMesh m in meshes)
            {
                var p = new Vector3[m.points.Length]; for (int i = 0; i < p.Length; i++) p[i] = m.place.MultiplyPoint3x4(m.points[i]);
                int n = m.triangles != null ? m.triangles.Length : p.Length;
                for (int i = 0; i + 2 < n; i += 3)
                {
                    var t = new Tri { a = p[m.triangles != null ? m.triangles[i] : i], b = p[m.triangles != null ? m.triangles[i + 1] : i + 1], c = p[m.triangles != null ? m.triangles[i + 2] : i + 2], s = m.surface, q = m.opaque };
                    Vector3 x = Vector3.Cross(t.b - t.a, t.c - t.a); float l = x.magnitude; if (l < 1e-9f) continue; t.n = x / l; all.Add(t); // slivers have no direction and stop nobody
                }
            }
            tris = all.ToArray(); if (tris.Length > 0) Build(0, tris.Length, new float[tris.Length]);
        }

        private void Build(int first, int count, float[] key)
        {
            int id = nodes.Count; Vector3 lo = Vector3.positiveInfinity, hi = Vector3.negativeInfinity;
            for (int i = first; i < first + count; i++) { Tri t = tris[i]; lo = Vector3.Min(lo, Vector3.Min(t.a, Vector3.Min(t.b, t.c))); hi = Vector3.Max(hi, Vector3.Max(t.a, Vector3.Max(t.b, t.c))); }
            nodes.Add(new Node { lo = lo, hi = hi, first = first, count = count }); if (count <= 4) return;
            Vector3 e = hi - lo; int ax = e.x > e.y && e.x > e.z ? 0 : e.y > e.z ? 1 : 2;
            for (int i = first; i < first + count; i++) key[i] = tris[i].a[ax] + tris[i].b[ax] + tris[i].c[ax];
            Array.Sort(key, tris, first, count); int m = count / 2; Build(first, m, key); int right = nodes.Count; Build(first + m, count - m, key); nodes[id] = new Node { lo = lo, hi = hi, first = right, count = -1 };
        }

        // ================================================================================================ casting
        public bool Sweep(Vector3 from, float radius, Vector3 motion, float extra, out SweepHit hit)
        {
            float l = motion.magnitude; if (l < 1e-6f || l + extra <= 0) { hit = default; return false; }
            return Cast(from, motion / l, l + extra, radius, false, out hit);
        }
        public bool Sees(Vector3 a, Vector3 b) { Vector3 m = b - a; float l = m.magnitude; return l < 1e-4f || !Cast(a, m / l, l, 0, true, out _); }

        private static float Inverse(float d) => 1 / (Mathf.Abs(d) < 1e-9f ? 1e-9f : d);
        private static void Slab(float lo, float hi, float o, float inv, ref float near, ref float far) { float a = (lo - o) * inv, b = (hi - o) * inv; if (a > b) { float t = a; a = b; b = t; } if (a > near) near = a; if (b < far) far = b; }

        /// <summary>The first thing a ball meets on its way. Something it already touches only counts when it is moving further into it.</summary>
        private bool Cast(Vector3 o, Vector3 d, float max, float r, bool opaque, out SweepHit hit)
        {
            hit = default; if (nodes.Count == 0) return false; float best = max; bool found = false; int sp = 0; stack[sp++] = 0; float ix = Inverse(d.x), iy = Inverse(d.y), iz = Inverse(d.z);
            while (sp > 0)
            {
                int id = stack[--sp]; Node n = nodes[id]; float near = float.NegativeInfinity, far = float.PositiveInfinity;
                Slab(n.lo.x - r, n.hi.x + r, o.x, ix, ref near, ref far); Slab(n.lo.y - r, n.hi.y + r, o.y, iy, ref near, ref far); Slab(n.lo.z - r, n.hi.z + r, o.z, iz, ref near, ref far); if (far < 0 || near > far || near > best) continue;
                if (n.count < 0) { stack[sp++] = n.first; stack[sp++] = id + 1; continue; }
                for (int i = n.first; i < n.first + n.count; i++)
                {
                    if (opaque && !tris[i].q || !One(ref tris[i], o, d, r, best)) continue;
                    best = hitAt; found = true; hit.distance = hitAt; hit.normal = hitN; hit.point = o + d * hitAt - hitN * hitGap; hit.surface = tris[i].s;
                }
            }
            return found;
        }

        private bool One(ref Tri t, Vector3 o, Vector3 d, float r, float best)
        {
            Vector3 n = t.n; float dist = Vector3.Dot(o - t.a, n); if (dist < 0) { n = -n; dist = -dist; }
            float vn = Vector3.Dot(d, n); if (vn >= 0 && dist >= r) return false;
            if (vn < -1e-7f)
            {
                float k = (dist - r) / -vn; if (k > best) return false; float c = r; if (k < 0) { k = 0; c = dist; }
                if (Inside(ref t, o + d * k - n * c)) { hitAt = k; hitN = n; hitGap = c; return true; }
                if (r <= 0) return false;
            }
            else if (r <= 0) return false;
            bool ok = Edge(o, d, r, t.a, t.b, best); if (ok) best = hitAt; if (Edge(o, d, r, t.b, t.c, best)) { best = hitAt; ok = true; } return Edge(o, d, r, t.c, t.a, best) || ok;
        }
        private static bool Inside(ref Tri t, Vector3 p) { const float e = -1e-7f; return Vector3.Dot(Vector3.Cross(t.b - t.a, p - t.a), t.n) >= e && Vector3.Dot(Vector3.Cross(t.c - t.b, p - t.b), t.n) >= e && Vector3.Dot(Vector3.Cross(t.a - t.c, p - t.c), t.n) >= e; }

        private static double Corner(Vector3 o, Vector3 d, float r, Vector3 z) { Vector3 g = o - z; double b = Vector3.Dot(g, d), c = Vector3.Dot(g, g) - r * r, h = b * b - c; if (h < 0) return double.PositiveInfinity; double k = -b - Math.Sqrt(h); return k >= 0 ? k : double.PositiveInfinity; }
        /// <summary>A ball against one edge of a triangle and its two corners.</summary>
        private bool Edge(Vector3 o, Vector3 d, float r, Vector3 p, Vector3 q, float best)
        {
            Vector3 e = q - p, m = o - p; double ee = Vector3.Dot(e, e), ed = Vector3.Dot(e, d), em = Vector3.Dot(e, m); if (ee < 1e-14) return false;
            Vector3 near = p + e * (float)Math.Max(0, Math.Min(1, em / ee)), w = o - near; double dd = w.magnitude;
            if (dd < r) { if (Vector3.Dot(d, w) >= -1e-4f * dd || best < 0) return false; hitAt = 0; hitN = dd > 1e-7 ? w / (float)dd : -d; hitGap = (float)dd; return true; }
            double md = Vector3.Dot(m, d), mm = Vector3.Dot(m, m), a = ee - ed * ed, b = ee * md - ed * em, c = ee * mm - em * em - r * r * ee, at = double.PositiveInfinity;
            if (a > 1e-12) { double h = b * b - a * c; if (h >= 0) { double k = (-b - Math.Sqrt(h)) / a, y = em + k * ed; if (y > 0 && y < ee && k >= 0) at = k; } }
            if (double.IsPositiveInfinity(at)) at = Math.Min(Corner(o, d, r, p), Corner(o, d, r, q)); if (at > best) return false;
            Vector3 there = o + d * (float)at; Vector3 nn = there - (p + e * (float)Math.Max(0, Math.Min(1, Vector3.Dot(there - p, e) / ee))); if (Vector3.Dot(nn, d) >= 0) return false; hitAt = (float)at; hitN = nn.normalized; hitGap = r; return true;
        }

        // ================================================================================================ touching
        public bool ClosestClimb(Vector3 at, float reach, out SweepHit hit) => Closest(at, reach, true, out hit);
        /// <summary>Nearest solid thing within reach of a point.</summary>
        public bool Closest(Vector3 at, float reach, bool climb, out SweepHit hit)
        {
            hit = default; if (nodes.Count == 0) return false; float best = reach; bool found = false; int sp = 0; stack[sp++] = 0;
            while (sp > 0)
            {
                int id = stack[--sp]; Node n = nodes[id]; if ((Vector3.Max(n.lo, Vector3.Min(n.hi, at)) - at).sqrMagnitude >= best * best) continue;
                if (n.count < 0) { stack[sp++] = n.first; stack[sp++] = id + 1; continue; }
                for (int i = n.first; i < n.first + n.count; i++)
                {
                    if (climb && tris[i].s != Surface.Climb) continue; Vector3 c = Near(ref tris[i], at), v = at - c; float l = v.magnitude; if (l >= best) continue;
                    best = l; found = true; hit.distance = l; hit.point = c; hit.normal = l > 1e-6f ? v / l : tris[i].n; hit.surface = tris[i].s;
                }
            }
            return found;
        }
        public bool Overlap(Vector3 at, float radius, out Vector3 away, out float depth) { bool on = Closest(at, radius, false, out SweepHit h); away = h.normal; depth = on ? radius - h.distance : 0; return on; }

        private static Vector3 Near(ref Tri t, Vector3 p)
        {
            Vector3 q = p - t.n * Vector3.Dot(p - t.a, t.n); if (Inside(ref t, q)) return q;
            Vector3 x = On(t.a, t.b, p), y = On(t.b, t.c, p), z = On(t.c, t.a, p); float dx = (x - p).sqrMagnitude, dy = (y - p).sqrMagnitude, dz = (z - p).sqrMagnitude; return dx <= dy && dx <= dz ? x : dy <= dz ? y : z;
        }
        private static Vector3 On(Vector3 a, Vector3 b, Vector3 p) { Vector3 e = b - a; float l = e.sqrMagnitude; return l < 1e-14f ? a : a + e * Mathf.Clamp01(Vector3.Dot(p - a, e) / l); }

        /// <summary>The twelve triangles of a box, for doors and cages.</summary>
        public static SolidMesh Box(Vector3 centre, Vector3 size, Surface surface, bool opaque)
        {
            var v = new List<Vector3>(); Vector3 e = size / 2;
            for (int a = 0; a < 3; a++) for (int g = -1; g < 2; g += 2)
            {
                Vector3 n = Vector3.zero, u = Vector3.zero, w = Vector3.zero; n[a] = g * e[a]; u[(a + 1) % 3] = e[(a + 1) % 3]; w[(a + 2) % 3] = e[(a + 2) % 3];
                Vector3 p = centre + n - u - w, q = centre + n + u - w, r = centre + n + u + w, s = centre + n - u + w; v.Add(p); v.Add(q); v.Add(r); v.Add(p); v.Add(r); v.Add(s);
            }
            return new SolidMesh { points = v.ToArray(), place = Matrix4x4.identity, surface = surface, opaque = opaque };
        }
    }
}
