using System.Collections.Generic;
using UnityEngine;

namespace BeyondApe.Core
{
    /// <summary>What became of a blow with a pickaxe.</summary>
    public enum Knock : byte { Nothing, Bounced, Chipped, Lump, Broke }

    /// <summary>
    /// The host's side of the mine: what is in every rock, who has worked how much of it loose, and when it grows back. Players only say where they hit.
    /// Everybody works for their own lumps, so nobody can take the last blow away from somebody else, but a rock is used up by all of them together.
    /// </summary>
    public sealed class Digging
    {
        public const int Lumps = 3; private const int Easy = 5;
        /// <summary>How far a head may be from a rock that its pickaxe hits, and how much faster than its pace a pickaxe may seem because of a bad connection.</summary>
        public const float Reach = 3.4f, Slack = 0.45f;
        public sealed class Vein { public Vector3 at; public int area, ore, left; public float back; public readonly Dictionary<ulong, float> work = new Dictionary<ulong, float>(); }
        public readonly List<Vein> veins = new List<Vein>(); private readonly Dictionary<ulong, float> ready = new Dictionary<ulong, float>(); private readonly Rng luck;

        /// <summary>How likely each ore is in each part of the mine.</summary>
        private static readonly int[][] Odds = { new[] { 42, 36, 22, 0, 0, 0, 0 }, new[] { 6, 8, 22, 42, 22, 0, 0 }, new[] { 0, 0, 0, 16, 34, 38, 12 } };

        public Digging(IEnumerable<KeyValuePair<Vector3, int>> places, Rng luck)
        {
            this.luck = luck; foreach (KeyValuePair<Vector3, int> p in places) veins.Add(new Vein { at = p.Key, area = Mathf.Clamp(p.Value, 0, Odds.Length - 1) }); foreach (Vein v in veins) Fill(v);
        }
        private void Fill(Vein v)
        {
            // A new player with the first pickaxe must always find something to do.
            int easy = 0; if (v.area == 0) foreach (Vein o in veins) if (o != v && o.area == 0 && o.left > 0 && Wares.Ores[o.ore].power <= Wares.Picks[0].power) easy++; int[] odds = Odds[v.area]; bool only = v.area == 0 && easy < Easy; int sum = 0, r;
            for (int i = 0; i < odds.Length; i++) if (!only || Wares.Ores[i].power <= Wares.Picks[0].power) sum += odds[i]; r = luck.Range(sum); v.ore = 0; for (int i = 0; i < odds.Length; i++) { if (only && Wares.Ores[i].power > Wares.Picks[0].power) continue; r -= odds[i]; if (r < 0) { v.ore = i; break; } } v.left = Lumps; v.work.Clear();
        }

        /// <summary>Somebody says they hit a rock.</summary>
        /// <param name="pick">The pickaxe and the part of the mine the host knows they have.</param>
        /// <param name="head">Where the host last saw them.</param>
        public Knock Strike(ulong who, int vein, int pick, int gallery, Vector3 head, float now)
        {
            if (vein < 0 || vein >= veins.Count) return Knock.Nothing; Vein v = veins[vein]; Pick p = Wares.Picks[Mathf.Clamp(pick, 0, Wares.Picks.Length - 1)]; if (v.left <= 0 || v.area > gallery || (head - v.at).sqrMagnitude > Reach * Reach) return Knock.Nothing;
            ready.TryGetValue(who, out float free); if (now < free) return Knock.Nothing; ready[who] = Mathf.Max(free, now - Slack) + p.gap * 0.92f; Ore o = Wares.Ores[v.ore]; if (o.power > p.power + 0.001f) return Knock.Bounced;
            v.work.TryGetValue(who, out float done); done += p.power; if (done < o.tough - 0.001f) { v.work[who] = done; return Knock.Chipped; } v.work[who] = 0; if (--v.left > 0) return Knock.Lump; v.back = now + o.seconds; v.work.Clear(); return Knock.Broke;
        }
        /// <summary>How far somebody is with their next lump, from 0 to 1.</summary>
        public float Done(ulong who, int vein) => veins[vein].work.TryGetValue(who, out float d) ? Mathf.Clamp01(d / Wares.Ores[veins[vein].ore].tough) : 0;
        /// <summary>Rocks that have grown back since the last time.</summary>
        public bool Tick(float now, List<int> grown) { grown.Clear(); for (int i = 0; i < veins.Count; i++) if (veins[i].left <= 0 && now >= veins[i].back) { Fill(veins[i]); grown.Add(i); } return grown.Count > 0; }
        public void Forget(ulong who) { ready.Remove(who); foreach (Vein v in veins) v.work.Remove(who); }
    }
}
