using System;
using BeyondApe.Core;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>What the rest of the game sees of the player's account: name, level, amber, clothes, tools. It only ever asks; <see cref="Bank"/> and the rules decide.</summary>
    public static class Profile
    {
        public static Account Data => Bank.Account;
        public static event Action Changed { add => Bank.Changed += value; remove => Bank.Changed -= value; }
        public static Look Look => Core.Look.Unpack(Data.look);
        public static int Level => Data.Level;
        /// <summary>The monster this player will be. Never one that is still locked, whatever the file says.</summary>
        public static BeastKind Monster => Catalog.Allowed((BeastKind)Mathf.Clamp(Data.monster, 0, Catalog.Beasts.Length - 1), Level);
        public static void Choose(BeastKind k) { if (Data.monster != (int)k) Bank.Ask(Ask.Monster, out _, null, (int)k); }
        /// <summary>How far along the way to the next level, from 0 to 1, and how much is still missing.</summary>
        public static float Progress(out int left) { int l = Level, from = Catalog.XpFor(l), to = Catalog.XpFor(l + 1); left = Mathf.Max(0, to - Data.xp); return Mathf.Clamp01((Data.xp - from) / (float)Mathf.Max(1, to - from)); }
        /// <summary>Has this monster been unlocked without anybody being told?</summary>
        public static bool News(int i) => i > 0 && i < Catalog.Beasts.Length && Level >= Catalog.Beasts[i].level && (Data.met & 1 << i) == 0;
        /// <summary>The monsters nobody has been told about yet, by name, or nothing. After this they have been.</summary>
        public static string Unlocked() { string s = null; int met = 0; for (int i = 1; i < Catalog.Beasts.Length; i++) if (News(i)) { s = s == null ? Catalog.Beasts[i].The : s + " and " + Catalog.Beasts[i].The; met |= 1 << i; } if (met != 0) Bank.Ask(Ask.Met, out _, null, met); return s; }
        /// <summary>What comes next, in a few words, for the screens that show a level.</summary>
        public static string NextBeast() { BeastInfo b = Catalog.NextBeast(Level); return b == null ? "All three monsters unlocked" : $"{b.The} unlocks at level {b.level}"; }

        public static void Rename(string name) => Bank.Ask(Ask.Name, out _, name);
        public static bool Owns(string id) => Data.Owns(id);
        public static void Fur(int fur) => Bank.Ask(Ask.Fur, out _, null, fur);
        /// <summary>Put on something you own; the same thing again, or null, takes it off.</summary>
        public static void Equip(Slot slot, string id) => Bank.Ask(Ask.Wear, out _, id, (int)slot);
        public static bool Buy(string id, out string why) => Bank.Ask(Ask.Buy, out why, id);
        /// <returns>What to tell the player, or null if this secret was found before.</returns>
        public static string Egg(string id)
        {
            if (!Bank.Ask(Ask.Egg, out _, id)) return null; bool all = Data.eggs.Count == Catalog.Eggs.Length;
            return all ? $"Every secret found. +{Catalog.EggReward + Catalog.AllEggsReward} amber" : $"Secret {Data.eggs.Count} of {Catalog.Eggs.Length}. +{Catalog.EggReward} amber";
        }
        private static int caught;
        /// <summary>A monster got this player. It is written down with the round.</summary>
        public static void Caught() => caught++;
        /// <returns>True when this was a new level.</returns>
        public static bool Reward(int amber, int xp, int rescues, bool escaped, float seconds)
        {
            int was = Level; Bank.Ask(Ask.Round, out _, null, 0, new[] { Mathf.Max(0, amber), Mathf.Max(0, xp), Mathf.Max(0, rescues), escaped ? 1 : 0, Mathf.Max(0, (int)(seconds / 60)), caught }); caught = 0; return Level > was;
        }
        public static bool Tape(string id) => Bank.Ask(Ask.Tape, out _, id);

        // ---- things that only matter on this device ----------------------------------------------------------------------------
        public static bool Muted(string id) => Bank.Muted.Contains(id);
        public static void Mute(string id, bool on) { if (on == Muted(id)) return; if (on) Bank.Muted.Add(id); else Bank.Muted.Remove(id); Bank.Keep(); }
        /// <summary>Tell everybody again who this is.</summary>
        public static void Tell() => Bank.Keep();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Clear() => caught = 0;
    }
}
