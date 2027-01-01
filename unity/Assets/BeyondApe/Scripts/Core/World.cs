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

    /// <summary>The three maps of the vote, the one that is only there to try things out in, the one that was made for Be the Monster, the room where the party games are voted on, and one for each of those games.</summary>
    public enum MapId : byte { Yellow = 0, Pipes = 1, Baths = 2, Sandbox = 3, Sanctuary = 4, Party = 5, Simon = 6, Street = 7, Crater = 8, Diner = 9, /* the lobby Be the Monster starts from */ Night = 10, /* the farm, out of doors */ Harvest = 11 }

    /// <summary>How hard everything is pulled down. The same everywhere, except in the sandbox, where there is a switch for it.</summary>
    public static class Weight
    {
        public const float Normal = 9.81f, Little = 2.9f;
        /// <summary>Metres per second squared.</summary>
        public static float Pull = Normal;
        /// <summary>1 is normal.</summary>
        public static float Share => Pull / Normal;
        /// <summary>Height of the water over a spot, or minus infinity on dry land. Nothing where there is no water at all.</summary>
        public static System.Func<Vector3, float> Water;
        /// <summary>A shaft of rising air, where the map has one.</summary>
        public static Wind Column;
        /// <summary>What the air does to something at this point that moves this fast, in metres per second squared. span is how wide a body makes itself: 1 is wide open, 0 is tucked in.</summary>
        public static Vector3 Lift(Vector3 p, Vector3 v, float span = 1)
        {
            Wind w = Column; if (w == null) return Vector3.zero; Vector3 d = p - w.foot; float r = Mathf.Sqrt(d.x * d.x + d.z * d.z); if (r > w.wide || d.y < -0.6f || d.y > w.high) return Vector3.zero; float edge = Mathf.Clamp01((w.wide - r) / 0.5f), top = Mathf.Clamp01((w.high - d.y) / 3), up = Mathf.Lerp(-3.2f, 6.5f, span) * (span > 0.5f ? Mathf.Lerp(0.02f, 1, top) : 1); Vector3 a = new Vector3(0, Pull + Mathf.Clamp((up - v.y) * 3.4f, -Pull, 24), 0) * edge;
            if (top < 0.6f && r > 0.05f) { a.x += d.x / r * 0.9f; a.z += d.z / r * 0.9f; } return a; // whatever has reached the top slides off to one side
        }
    }

    /// <summary>Air that rises in a round shaft: where it starts, half as wide as it is, and how high it goes.</summary>
    public sealed class Wind { public Vector3 foot; public float wide, high; public bool Holds(Vector3 p) => Angle.Flat(p, foot) < wide && p.y > foot.y - 0.6f && p.y < foot.y + high; }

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

}
