using BeyondApe.Core;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>
    /// Things that may or may not be there. Every so often a map makes a sound of its own from somewhere out of sight; each has its own set,
    /// and the emptier and larger the place, the farther away it seems.
    /// </summary>
    public static class Haunting
    {
        private static readonly string[][] Sets =
        {
            new[] { "yellow_hum", "yellow_step", "yellow_door", "knock", "yellow_scratch", "groan" },
            new[] { "pipes_bang", "pipes_scrape", "pipes_rumble", "groan", "pipes_valve", "pipes_moan" },
            new[] { "pool_drop", "pool_moan", "pool_far", "pool_tile", "pool_song", "pool_gurgle" },
            new[] { "pipes_bang", "groan", "pipes_rumble", "yellow_door", "pipes_moan" },
            new[] { "park_howl", "park_branch", "park_owl", "yellow_door", "park_fence", "park_leaves", "groan" },
            new[] { "whisper", "clunk", "fuse_buzz", "knock" }, new[] { "park_owl", "park_leaves", "park_branch", "yellow_door", "park_fence" }, new[] { "pipes_rumble", "groan", "pipes_moan" }, new[] { "clunk", "knock", "pipes_valve", "yellow_door" }, // the four party games
            new[] { "park_howl", "pipes_scrape", "groan", "park_fence", "park_owl", "yellow_door", "pipes_moan" }, // the Night House
            new[] { "corn_rustle", "corn_run", "mill_creak", "park_owl", "crow", "yellow_door", "corn_rustle" }, // the farm
        };
        private static float wait = 9; private static int last = -1; private static float dripAt;

        public static void Tick(Level l, Vector3 head, RoomShape room, float dt)
        {
            if (l.lobby && l.map != MapId.Night) { wait = 9; return; } int m = Mathf.Clamp(l.map > MapId.Party ? (int)l.map - 1 : (int)l.map, 0, Sets.Length - 1); if (l.map == MapId.Sandbox || l.map > MapId.Party && l.map != MapId.Harvest) dt *= 0.4f;
            if (m == (int)MapId.Baths && (dripAt -= dt) < 0) { dripAt = 1.2f + Random.value * 4.5f; Vector3 at = head + Quaternion.Euler(0, Random.value * 360, 0) * Vector3.forward * Mathf.Min(room.far * 0.8f, 3 + Random.value * 14) + Vector3.down * 0.7f; Sound.Play("pool_drip", at, 0.25f + Random.value * 0.4f, 0.8f + Random.value * 0.5f, 2, 34, 1); }
            if ((wait -= dt) > 0) return; bool soft = Settings.Data.softScares; wait = (soft ? 26 : 13) + Random.value * (soft ? 30 : 22); string[] set = Sets[m]; int k = Random.Range(0, set.Length); if (k == last) k = (k + 1) % set.Length; last = k;
            float far = Mathf.Clamp(room.far * 0.9f, 9, 30); Vector3 way = Quaternion.Euler(0, Random.value * 360, 0) * Vector3.forward, from = Random.value < 0.5f && room.echo > 0.2f ? room.farEnd : head + way * far; Sound.Play(set[k], from + Vector3.up * 0.4f, soft ? 0.4f : 0.7f, 0.92f + Random.value * 0.16f, 7, 70, 1);
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Clear() { wait = 9; last = -1; dripAt = 0; }
    }
}
