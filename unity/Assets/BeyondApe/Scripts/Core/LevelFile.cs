using System;
using System.IO;
using UnityEngine;

namespace BeyondApe.Core
{
    /// <summary>
    /// The grids that belong to a map: where monsters can walk, which room each spot is in, what can be seen from where, and baked light for moving things.
    /// Stored next to the map as a .bytes file, because they are far too big to be useful in the inspector.
    /// </summary>
    public sealed class LevelFile
    {
        private const uint Magic = 0x31564c42; // BLV1
        public readonly float sizeX, sizeZ, bottom;
        public readonly int navNx, navNz; public readonly float navStep; public readonly byte[] nav;
        public readonly int zoneNx, zoneNz; public readonly float zoneCell; public readonly byte[] zones;
        public readonly int pvsNx, pvsNz; public readonly float pvsCell; public readonly int chunksX, chunksZ, pvsStride; public readonly byte[] pvs;
        public readonly int probeNx, probeNz; public readonly float probeStep; public readonly float[] probeY; public readonly byte[] probes;

        public LevelFile(byte[] data)
        {
            using var r = new BinaryReader(new MemoryStream(data, false));
            if (r.ReadUInt32() != Magic) throw new InvalidDataException("not a Beyond Ape map file");
            sizeX = r.ReadSingle(); sizeZ = r.ReadSingle(); bottom = r.ReadSingle();
            navNx = r.ReadInt32(); navNz = r.ReadInt32(); navStep = r.ReadSingle(); nav = Take(r, navNx * navNz);
            zoneNx = r.ReadInt32(); zoneNz = r.ReadInt32(); zoneCell = r.ReadSingle(); zones = Take(r, zoneNx * zoneNz);
            pvsNx = r.ReadInt32(); pvsNz = r.ReadInt32(); pvsCell = r.ReadSingle(); chunksX = r.ReadInt32(); chunksZ = r.ReadInt32(); pvsStride = r.ReadInt32(); pvs = Take(r, pvsNx * pvsNz * pvsStride);
            probeNx = r.ReadInt32(); probeNz = r.ReadInt32(); probeStep = r.ReadSingle(); probeY = new float[r.ReadInt32()]; for (int i = 0; i < probeY.Length; i++) probeY[i] = r.ReadSingle();
            probes = Take(r, probeNx * probeNz * probeY.Length * 18);
        }
        private static byte[] Take(BinaryReader r, int n) { byte[] b = r.ReadBytes(n); if (b.Length != n) throw new EndOfStreamException("map file is cut short"); return b; }

        public LevelNav Nav(IWorldQuery world) => new LevelNav(world, navNx, navNz, navStep, nav, zoneNx, zoneNz, zoneCell, zones, bottom);

        /// <summary>Row of the visibility table for a point, or -1 outside the map.</summary>
        public int Cell(Vector3 p)
        {
            int i = Mathf.FloorToInt(p.x / pvsCell), j = Mathf.FloorToInt(p.z / pvsCell);
            return i < 0 || j < 0 || i >= pvsNx || j >= pvsNz ? -1 : j * pvsNx + i;
        }
        /// <summary>Whether anything in a square of the map can be seen from a cell. Above bit 16 a square may carry a size: then it is the lowest corner of a block that many squares wide.</summary>
        public bool Visible(int cell, int chunk)
        {
            if (cell < 0) return true;
            int size = chunk >> 16, low = chunk & 0xffff, row = cell * pvsStride; if (size == 0) return (pvs[row + (low >> 3)] & (1 << (low & 7))) != 0;
            int x0 = low % chunksX, z0 = low / chunksX % chunksZ;
            for (int z = 0; z < size && z0 + z < chunksZ; z++) for (int x = 0; x < size && x0 + x < chunksX; x++) { int k = low + z * chunksX + x; if ((pvs[row + (k >> 3)] & (1 << (k & 7))) != 0) return true; }
            return false;
        }

        /// <summary>
        /// Baked light at a point as six linear colours, one per axis direction: +x, -x, +y, -y, +z, -z.
        /// Blended between the eight surrounding probes, skipping probes buried in walls.
        /// </summary>
        public void Light(Vector3 p, Color[] cube)
        {
            float gx = Mathf.Clamp(p.x / probeStep - 0.5f, 0, probeNx - 1), gz = Mathf.Clamp(p.z / probeStep - 0.5f, 0, probeNz - 1);
            int x0 = (int)gx, z0 = (int)gz, x1 = Math.Min(x0 + 1, probeNx - 1), z1 = Math.Min(z0 + 1, probeNz - 1); float fx = gx - x0, fz = gz - z0;
            int y0 = 0; while (y0 < probeY.Length - 2 && p.y > probeY[y0 + 1]) y0++;
            int y1 = Math.Min(y0 + 1, probeY.Length - 1); float fy = y1 == y0 ? 0 : Mathf.Clamp01((p.y - probeY[y0]) / (probeY[y1] - probeY[y0]));
            for (int k = 0; k < 6; k++) cube[k] = Color.clear;
            float sum = 0;
            for (int c = 0; c < 8; c++)
            {
                float w = ((c & 1) != 0 ? fx : 1 - fx) * ((c & 2) != 0 ? fz : 1 - fz) * ((c & 4) != 0 ? fy : 1 - fy);
                if (w <= 0) continue;
                int o = (((c & 4) != 0 ? y1 : y0) * probeNz * probeNx + ((c & 2) != 0 ? z1 : z0) * probeNx + ((c & 1) != 0 ? x1 : x0)) * 18, any = 0;
                for (int k = 0; k < 18; k++) any |= probes[o + k];
                if (any == 0) continue;
                sum += w;
                for (int k = 0; k < 6; k++) { float r = probes[o + k * 3] / 255f, g = probes[o + k * 3 + 1] / 255f, b = probes[o + k * 3 + 2] / 255f; cube[k] += new Color(r * r, g * g, b * b, 1) * w; }
            }
            if (sum > 0) for (int k = 0; k < 6; k++) cube[k] /= sum;
        }
    }
}
