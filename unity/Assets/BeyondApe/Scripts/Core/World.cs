using System;
using System.Collections.Generic;
using UnityEngine;

namespace BeyondApe.Core
{
    /// <summary>Physical surface kinds. In Unity each one is a PhysicsMaterial; they drive slap sounds, haptics, slip and grip.</summary>
    public enum Surface : byte
    {
        Default = 0, Carpet = 1, Wallpaper = 2, Concrete = 3, Metal = 4, Tile = 5, Wood = 6, Water = 7, Wet = 8, Climb = 9, Bouncy = 10, Fabric = 11, Glass = 12, Foliage = 13,
    }

    /// <summary>The three maps of the vote, and the one that is only there to try things out in.</summary>
    public enum MapId : byte { Yellow = 0, Pipes = 1, Baths = 2, Sandbox = 3 }

    /// <summary>How hard everything is pulled down. The same everywhere, except in the sandbox, where there is a switch for it.</summary>
    public static class Weight
    {
        public const float Normal = 9.81f, Little = 2.9f;
        /// <summary>Metres per second squared.</summary>
        public static float Pull = Normal;
        /// <summary>1 is normal.</summary>
        public static float Share => Pull / Normal;
    }

    public struct SweepHit
    {
        public float distance;
        public Vector3 point;
        public Vector3 normal;
        public Surface surface;
        /// <summary>Set when the thing that was hit can move (doors, lifts), so a gripping hand can follow it.</summary>
        public Transform body;
    }

    /// <summary>
    /// The only things the rules, the monsters and the arm movement need to ask the physics engine.
    /// The game answers with <see cref="UnityEngine.Physics"/>, or with a <see cref="MeshWorld"/> where that is switched off.
    /// </summary>
    public interface IWorldQuery
    {
        /// <summary>Sweep a sphere (or a ray when radius is 0) along <paramref name="motion"/>, looking <paramref name="extra"/> further than its length.</summary>
        bool Sweep(Vector3 from, float radius, Vector3 motion, float extra, out SweepHit hit);
        /// <summary>Nearest climbable surface within reach.</summary>
        bool ClosestClimb(Vector3 at, float reach, out SweepHit hit);
        /// <summary>The solid thing a ball is furthest into: which way out, and how far.</summary>
        bool Overlap(Vector3 at, float radius, out Vector3 away, out float depth);
        /// <summary>True when nothing opaque stands between two points.</summary>
        bool Sees(Vector3 a, Vector3 b);
    }

    /// <summary>A named spot in a map: spawn points, item spots, valves, tapes and so on.</summary>
    [Serializable]
    public struct Marker
    {
        public string kind;
        public Vector3 pos;
        /// <summary>Heading in radians. Forward is (sin yaw, 0, cos yaw).</summary>
        public float yaw;
        public int index;
        public string id;
        public Vector3 size;
    }

    /// <summary>One room or area: its air, its sound and whether its lights start switched off.</summary>
    [Serializable]
    public struct Zone
    {
        public int id;
        public string name;
        public float fog;
        public Color fogColor;
        public string ambience;
        public string reverb;
        public bool dark;
        public string group;
    }

    public static class Angle
    {
        public static float Wrap(float a) => Mathf.Atan2(Mathf.Sin(a), Mathf.Cos(a));
        public static Vector3 Forward(float yaw) => new Vector3(Mathf.Sin(yaw), 0, Mathf.Cos(yaw));
        /// <summary>A direction seen from somebody facing this way, in the world's terms.</summary>
        public static Vector3 Turned(float yaw, Vector3 v) { Vector3 f = Forward(yaw); return new Vector3(f.z * v.x + f.x * v.z, v.y, -f.x * v.x + f.z * v.z); }
        public static float Towards(Vector3 from, Vector3 to) => Mathf.Atan2(to.x - from.x, to.z - from.z);
        public static float Flat(Vector3 a, Vector3 b) { float x = a.x - b.x, z = a.z - b.z; return Mathf.Sqrt(x * x + z * z); }
    }

    /// <summary>Small deterministic random source, so an expedition can be replayed from its seed.</summary>
    public sealed class Rng
    {
        private uint a;
        public Rng(int seed) { a = unchecked((uint)seed); }
        public float Next()
        {
            unchecked
            {
                a += 0x6d2b79f5u;
                uint t = (a ^ (a >> 15)) * (1u | a);
                t = (t + (t ^ (t >> 7)) * (61u | t)) ^ t;
                return (float)((t ^ (t >> 14)) / 4294967296.0) * 0.9999999f;
            }
        }
        public void Shuffle<T>(List<T> a) { for (int i = a.Count - 1; i > 0; i--) { int j = Range(i + 1); (a[i], a[j]) = (a[j], a[i]); } }
        public int Range(int n) => Math.Min(n - 1, (int)(Next() * n));
    }
}
