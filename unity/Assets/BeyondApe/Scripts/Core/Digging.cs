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
        public const int Lumps = 5; private const int Easy = 5;
        /// <summary>How far a head may be from a rock that its pickaxe hits, and how much faster than its pace a pickaxe may seem because of a bad connection.</summary>
        public const float Reach = 3.4f, Slack = 0.45f;
        /// <summary>Every rock has one weak spot at a time. How near to it a swing must pass, how long a row of clean hits waits for the next one, and how many of them count.</summary>
        public const float Sweet = 0.15f, Patience = 7; public const int Row = 5;
        /// <summary>An ore rush: how long it lasts, and how much digging there is between two of them, in seconds. Everything counts double, and rocks grow back at once.</summary>
        public const float RushFor = 40, RushMin = 150, RushMax = 260;
        public sealed class Vein { public Vector3 at; public int area, ore, left; public float back; public readonly Dictionary<ulong, float> work = new Dictionary<ulong, float>(); }
        private sealed class Flow { public int vein = -1, spot = -1, row; public float at; }
        public readonly List<Vein> veins = new List<Vein>(); private readonly Dictionary<ulong, float> ready = new Dictionary<ulong, float>(); private readonly Dictionary<ulong, Flow> flows = new Dictionary<ulong, Flow>(); private readonly Rng luck; private float dug, due, rushEnds = -1, last = -1;

        /// <summary>How likely each ore is in each part of the mine.</summary>
        private static readonly int[][] Odds = { new[] { 42, 36, 22, 0, 0, 0, 0 }, new[] { 6, 8, 22, 42, 22, 0, 0 }, new[] { 0, 0, 0, 16, 34, 38, 12 } };

        public Digging(IEnumerable<KeyValuePair<Vector3, int>> places, Rng luck)
        {
            this.luck = luck; foreach (KeyValuePair<Vector3, int> p in places) veins.Add(new Vein { at = p.Key, area = Mathf.Clamp(p.Value, 0, Odds.Length - 1) }); foreach (Vein v in veins) Fill(v); due = Mathf.Lerp(RushMin, RushMax, luck.Next());
        }
        /// <summary>Where the weak spot of a rock is, in metres across and up from its middle. It jumps somewhere else every time it is hit.</summary>
        public static Vector2 Spot(int vein, int n) { float a = vein * 1.7f + n * 2.39996f, r = 0.10f + 0.045f * ((vein * 5 + n * 3) % 4); return new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r * 0.9f); }
        /// <summary>How much harder a clean hit is than any other, with so many of them in a row.</summary>
        public static float Force(int row) => row <= 0 ? 1 : 1.5f + 0.25f * (Mathf.Min(row, Row) - 1);
        private void Fill(Vein v)
        {
            // A new player with the first pickaxe must always find something to do.
            int easy = 0; if (v.area == 0) foreach (Vein o in veins) if (o != v && o.area == 0 && o.left > 0 && Wares.Ores[o.ore].power <= Wares.Picks[0].power) easy++; int[] odds = Odds[v.area]; bool only = v.area == 0 && easy < Easy; int sum = 0, r;
            for (int i = 0; i < odds.Length; i++) if (!only || Wares.Ores[i].power <= Wares.Picks[0].power) sum += odds[i]; r = luck.Range(sum); v.ore = 0; for (int i = 0; i < odds.Length; i++) { if (only && Wares.Ores[i].power > Wares.Picks[0].power) continue; r -= odds[i]; if (r < 0) { v.ore = i; break; } } v.left = Lumps; v.work.Clear();
        }

        /// <summary>Somebody says they hit a rock.</summary>
        /// <param name="pick">The pickaxe and the part of the mine the host knows they have.</param>
        /// <param name="head">Where the host last saw them.</param>
        /// <param name="spot">Which weak spot they hit, or -1. The same one counts once.</param>
        public Knock Strike(ulong who, int vein, int pick, int gallery, Vector3 head, float now, int spot = -1)
        {
            if (vein < 0 || vein >= veins.Count) return Knock.Nothing; Vein v = veins[vein]; Pick p = Wares.Picks[Mathf.Clamp(pick, 0, Wares.Picks.Length - 1)]; if (v.left <= 0 || v.area > gallery || (head - v.at).sqrMagnitude > Reach * Reach) return Knock.Nothing;
            ready.TryGetValue(who, out float free); if (now < free) return Knock.Nothing; ready[who] = Mathf.Max(free, now - Slack) + p.gap * 0.92f; Ore o = Wares.Ores[v.ore]; if (o.power > p.power + 0.001f) return Knock.Bounced;
            if (!flows.TryGetValue(who, out Flow f)) flows[who] = f = new Flow(); bool clean = spot >= 0 && (f.vein != vein || f.spot != spot); f.row = !clean ? 0 : now - f.at < Patience ? f.row + 1 : 1; f.at = now; f.vein = vein; if (clean) f.spot = spot; last = now;
            v.work.TryGetValue(who, out float done); done += p.power * Force(f.row); if (done < o.tough - 0.001f) { v.work[who] = done; return Knock.Chipped; } v.work[who] = 0; if (--v.left > 0) return Knock.Lump; v.back = now + (Rushing(now) ? 1.5f : o.seconds); v.work.Clear(); return Knock.Broke;
        }
        /// <summary>How far somebody is with their next lump, from 0 to 1.</summary>
        public float Done(ulong who, int vein) => veins[vein].work.TryGetValue(who, out float d) ? Mathf.Clamp01(d / Wares.Ores[veins[vein].ore].tough) : 0;
        /// <summary>How many clean hits somebody has made in a row.</summary>
        public int InARow(ulong who) => flows.TryGetValue(who, out Flow f) ? f.row : 0;
        public bool Rushing(float now) => now < rushEnds;
        /// <summary>A rush begins after enough digging, never while nobody digs. Everything that was used up is back at once.</summary>
        public bool Rush(float now, float dt) { if (Rushing(now) || last < 0 || now - last > 12) return false; if ((dug += dt) < due) return false; dug = 0; due = Mathf.Lerp(RushMin, RushMax, luck.Next()); rushEnds = now + RushFor; foreach (Vein v in veins) if (v.left <= 0) v.back = now; return true; }
        /// <summary>Rocks that have grown back since the last time.</summary>
        public bool Tick(float now, List<int> grown) { grown.Clear(); for (int i = 0; i < veins.Count; i++) if (veins[i].left <= 0 && now >= veins[i].back) { Fill(veins[i]); grown.Add(i); } return grown.Count > 0; }
        public void Forget(ulong who) { ready.Remove(who); flows.Remove(who); foreach (Vein v in veins) v.work.Remove(who); }
    }
}
