using System;
using System.Collections.Generic;
using UnityEngine;

namespace BeyondApe.Core
{
    /// <summary>
    /// What the simulation knows about a map: a walk grid with A*, the zone under any point, line of sight and solid collision.
    /// Grid heights are stored as 100 + 20 * metres; 0 means nobody can walk there.
    /// </summary>
    public sealed class LevelNav
    {
        private static readonly int[] DX = { 1, -1, 0, 0, 1, 1, -1, -1 }, DZ = { 0, 0, 1, -1, 1, -1, 1, -1 };

        public readonly IWorldQuery world;
        public readonly int nx, nz;
        public readonly float step;
        public readonly float bottom;
        private readonly byte[] nav;
        /// <summary>Whether monsters can walk on a grid square.</summary>
        public bool Walkable(int cell) => nav[cell] != 0;
        private readonly byte[] zones;
        private readonly int zoneNx, zoneNz;
        private readonly float zoneCell;
        /// <summary>Extra step cost close to walls, so monsters take corridors down the middle.</summary>
        private readonly byte[] wall;
        /// <summary>What it costs on top of that to go through here just now: a shut door, or something heavy that somebody has put down.</summary>
        private readonly byte[] bars;
        private readonly List<int> cells = new List<int>();
        private readonly float[] g, f;
        private readonly int[] from;
        private readonly uint[] mark, shut;
        private readonly List<int> heap = new List<int>(512), raw = new List<int>(256);
        private uint run;

        public LevelNav(IWorldQuery world, int nx, int nz, float step, byte[] nav, int zoneNx, int zoneNz, float zoneCell, byte[] zones, float bottom)
        {
            if (nav.Length != nx * nz) throw new ArgumentException($"walk grid is {nav.Length} cells, expected {nx * nz}");
            if (zones.Length != zoneNx * zoneNz) throw new ArgumentException($"zone grid is {zones.Length} cells, expected {zoneNx * zoneNz}");
            this.world = world; this.nx = nx; this.nz = nz; this.step = step; this.nav = nav;
            this.zoneNx = zoneNx; this.zoneNz = zoneNz; this.zoneCell = zoneCell; this.zones = zones; this.bottom = bottom;
            int n = nx * nz;
            g = new float[n]; f = new float[n]; from = new int[n]; mark = new uint[n]; shut = new uint[n]; wall = new byte[n]; bars = new byte[n];
            for (int c = 0; c < n; c++)
            {
                if (nav[c] == 0) continue;
                cells.Add(c);
                int x = c % nx, z = c / nx, w = 0;
                for (int k = 0; k < 8; k++) if (!Open(x + DX[k], z + DZ[k])) w++;
                wall[c] = (byte)Math.Min(w, 3);
            }
        }

        public int WalkableCells => cells.Count;

        private bool Open(int x, int z) => x >= 0 && z >= 0 && x < nx && z < nz && nav[z * nx + x] != 0;

        public int ZoneAt(Vector3 p) => ZoneAt(p.x, p.z);
        public int ZoneAt(float x, float z)
        {
            int i = Mathf.FloorToInt(x / zoneCell), j = Mathf.FloorToInt(z / zoneCell);
            return i < 0 || j < 0 || i >= zoneNx || j >= zoneNz ? 0 : zones[j * zoneNx + i];
        }

        /// <summary>Floor height of a walkable cell, or NaN.</summary>
        public float Height(float x, float z)
        {
            int i = Mathf.FloorToInt(x / step), j = Mathf.FloorToInt(z / step);
            if (i < 0 || j < 0 || i >= nx || j >= nz) return float.NaN;
            int v = nav[j * nx + i];
            return v != 0 ? (v - 100) / 20f : float.NaN;
        }

        public Vector3 CellPos(int c) => new Vector3((c % nx + 0.5f) * step, (nav[c] - 100) / 20f, (c / nx + 0.5f) * step);

        /// <summary>Closest walkable cell, or -1 when none lies within r metres.</summary>
        public int Nearest(float x, float z, float r = 3)
        {
            int cx = Mathf.FloorToInt(x / step), cz = Mathf.FloorToInt(z / step);
            if (Open(cx, cz)) return cz * nx + cx;
            int best = -1, bd = int.MaxValue, R = Mathf.CeilToInt(r / step);
            for (int j = -R; j <= R; j++)
                for (int i = -R; i <= R; i++)
                {
                    int d = i * i + j * j;
                    if (d < bd && d <= R * R && Open(cx + i, cz + j)) { bd = d; best = (cz + j) * nx + cx + i; }
                }
            return best;
        }

        public bool Sees(Vector3 a, Vector3 b) => world.Sees(a, b);

        /// <summary>Forget everything that stood in the way in the last round.</summary>
        public void Clear() => Array.Clear(bars, 0, bars.Length);
        /// <summary>Make a patch of floor dearer to walk on, or with 0 like any other again. It is as wide and as deep as a doorway that is turned by yaw.</summary>
        public void Bar(Vector3 at, float yaw, float wide, float deep, int cost)
        {
            float r = Mathf.Max(wide, deep) * 0.71f + step, s = Mathf.Sin(yaw), c = Mathf.Cos(yaw); int x0 = Mathf.Max(0, Mathf.FloorToInt((at.x - r) / step)), x1 = Mathf.Min(nx - 1, Mathf.FloorToInt((at.x + r) / step)), z0 = Mathf.Max(0, Mathf.FloorToInt((at.z - r) / step)), z1 = Mathf.Min(nz - 1, Mathf.FloorToInt((at.z + r) / step));
            for (int z = z0; z <= z1; z++) for (int x = x0; x <= x1; x++) { float dx = (x + 0.5f) * step - at.x, dz = (z + 0.5f) * step - at.z; if (Mathf.Abs(dx * c - dz * s) <= wide / 2 && Mathf.Abs(dx * s + dz * c) <= deep / 2) bars[z * nx + x] = (byte)Mathf.Clamp(cost, 0, 255); }
        }

        private float Guess(int c, int ex, int ez)
        {
            int a = Math.Abs(c % nx - ex), b = Math.Abs(c / nx - ez);
            return Math.Max(a, b) + 0.414f * Math.Min(a, b);
        }

        private void Push(int c)
        {
            int i = heap.Count; heap.Add(c);
            while (i > 0) { int p = (i - 1) >> 1; if (f[heap[p]] <= f[c]) break; heap[i] = heap[p]; i = p; }
            heap[i] = c;
        }

        private int Pop()
        {
            int top = heap[0], last = heap[heap.Count - 1]; heap.RemoveAt(heap.Count - 1);
            int n = heap.Count;
            if (n > 0)
            {
                int i = 0;
                for (;;)
                {
                    int k = 2 * i + 1; if (k >= n) break;
                    if (k + 1 < n && f[heap[k + 1]] < f[heap[k]]) k++;
                    if (f[heap[k]] >= f[last]) break;
                    heap[i] = heap[k]; i = k;
                }
                heap[i] = last;
            }
            return top;
        }

        /// <summary>
        /// A* over the grid. <paramref name="cost"/> adds a per-cell penalty (used to sneak around players' sight lines).
        /// Fills <paramref name="path"/> with smoothed waypoints; false when there is no way at all.
        /// </summary>
        public bool Path(float sx, float sz, float tx, float tz, List<Vector3> path, Func<int, float> cost = null, int budget = 14000)
        {
            path.Clear();
            int s = Nearest(sx, sz, 2), t = Nearest(tx, tz, 4);
            if (s < 0 || t < 0) return false;
            run++; heap.Clear();
            int ex = t % nx, ez = t / nx;
            g[s] = 0; f[s] = Guess(s, ex, ez); mark[s] = run; from[s] = -1; Push(s);
            int best = s; float bh = f[s]; int left = budget;
            while (heap.Count > 0 && left-- > 0)
            {
                int c = Pop();
                if (shut[c] == run) continue;
                shut[c] = run;
                if (c == t) { best = c; break; }
                float hc = Guess(c, ex, ez);
                if (hc < bh) { bh = hc; best = c; }
                int x = c % nx, z = c / nx;
                for (int k = 0; k < 8; k++)
                {
                    int X = x + DX[k], Z = z + DZ[k];
                    if (!Open(X, Z) || (k > 3 && (!Open(X, z) || !Open(x, Z)))) continue;
                    int n = Z * nx + X;
                    if (shut[n] == run || Math.Abs(nav[n] - nav[c]) > 11) continue;
                    float w = g[c] + (k > 3 ? 1.414f : 1f) + wall[n] * 0.35f + bars[n] + (cost != null ? cost(n) : 0f);
                    if (mark[n] == run && w >= g[n]) continue;
                    g[n] = w; f[n] = w + Guess(n, ex, ez); mark[n] = run; from[n] = c; Push(n);
                }
            }
            if (best == s && s != t) return false;
            raw.Clear();
            for (int c = best; c >= 0; c = from[c]) raw.Add(c);
            raw.Reverse();
            int i0 = 0;
            while (i0 < raw.Count - 1)
            {
                int j = Math.Min(raw.Count - 1, i0 + 24);
                while (j > i0 + 1 && (cost != null ? j > i0 + 4 || !ClearLine(raw[i0], raw[j]) : !ClearLine(raw[i0], raw[j]))) j--;
                path.Add(CellPos(raw[j])); i0 = j;
            }
            if (path.Count == 0) path.Add(CellPos(t));
            return true;
        }

        private readonly List<Vector3> measure = new List<Vector3>();
        public float PathLength(Vector3 a, Vector3 b, int budget = 3000)
        {
            if (!Path(a.x, a.z, b.x, b.z, measure, null, budget)) return float.PositiveInfinity;
            float l = 0; Vector3 at = a;
            foreach (Vector3 q in measure) { l += Angle.Flat(q, at); at = q; }
            return l + Angle.Flat(b, at);
        }

        private bool ClearLine(int a, int b)
        {
            int x0 = a % nx, z0 = a / nx, x1 = b % nx, z1 = b / nx, n = Math.Max(Math.Abs(x1 - x0), Math.Abs(z1 - z0)) * 2;
            for (int i = 1; i < n; i++)
            {
                int X = Mathf.RoundToInt(x0 + (x1 - x0) * i / (float)n), Z = Mathf.RoundToInt(z0 + (z1 - z0) * i / (float)n), c = Z * nx + X;
                if (nav[c] == 0 || wall[c] > 2 || bars[c] > 20) return false;
            }
            return true;
        }

        /// <summary>Random walkable point whose flat distance from <paramref name="near"/> lies in a band.</summary>
        public Vector3? Spot(Rng r, Vector3? near, float lo, float hi, Func<Vector3, bool> ok = null, int tries = 40)
        {
            for (int i = 0; i < tries; i++)
            {
                int c = cells[r.Range(cells.Count)];
                if (wall[c] > 1) continue;
                Vector3 p = CellPos(c);
                if (near.HasValue) { float d = Angle.Flat(p, near.Value); if (d < lo || d > hi) continue; }
                if (ok == null || ok(p)) return p;
            }
            return null;
        }
    }
}
