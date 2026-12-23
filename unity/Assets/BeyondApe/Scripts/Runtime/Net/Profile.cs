using System;
using System.Collections.Generic;
using System.IO;
using BeyondApe.Core;
using UnityEngine;

namespace BeyondApe
{
    [Serializable]
    public sealed class ProfileData
    {
        public string id, name; public int xp, coins = Catalog.StartCoins, games, escapes, rescues, caught; public string look = "";
        public List<string> owned = new List<string>(), tapes = new List<string>(), eggs = new List<string>();
        public List<string> muted = new List<string>(); public List<string> learnt = new List<string>();
    }

    /// <summary>Everything a player owns and has done: name, amber, clothes, tapes, secrets. Saved on the device.</summary>
    public static class Profile
    {
        private static ProfileData data;
        public static ProfileData Data => data ??= Load();
        public static event Action Changed;
        public static Look Look { get => Core.Look.Unpack(Data.look); private set => Data.look = value.Pack(); }
        public static int Level => Catalog.LevelOf(Data.xp);

        private static string FilePath
        {
            get
            {
                // Unity's Multiplayer Play Mode runs extra copies of the project; each needs its own ape.
                string p = Application.dataPath.Replace('\\', '/'); int i = p.IndexOf("/Library/VP/", StringComparison.Ordinal);
                return Path.Combine(Application.persistentDataPath, i < 0 ? "profile.json" : "profile-" + (uint)p.GetHashCode() + ".json");
            }
        }
        private static ProfileData Load()
        {
            ProfileData d = null; try { if (File.Exists(FilePath)) d = JsonUtility.FromJson<ProfileData>(File.ReadAllText(FilePath)); } catch (Exception e) { Debug.LogWarning("The saved profile could not be read, starting a new one. " + e.Message); }
            var r = new Rng(Environment.TickCount); d ??= new ProfileData(); if (string.IsNullOrEmpty(d.id)) { d.id = Guid.NewGuid().ToString("N"); d.name = Words.NewName(r); d.look = new Look { fur = r.Range(4) }.Pack(); }
            d.name = Words.Name(d.name); d.look = Catalog.Sanitize(Core.Look.Unpack(d.look), d.owned).Pack(); return d;
        }
        /// <summary>Save, and tell the rest of the game (and everybody in the lobby) what changed.</summary>
        public static void Commit()
        {
            try { string tmp = FilePath + ".new"; File.WriteAllText(tmp, JsonUtility.ToJson(Data, true)); if (File.Exists(FilePath)) File.Delete(FilePath); File.Move(tmp, FilePath); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { Debug.LogWarning("The profile could not be saved. " + e.Message); }
            Changed?.Invoke();
        }

        public static void Rename(string name) { Data.name = Words.Name(name); Commit(); }
        public static bool Owns(string id) => Data.owned.Contains(id);
        public static void Fur(int fur) { if (!Catalog.ValidFur(fur)) return; Look l = Look; l.fur = fur; Look = l; Commit(); }
        /// <summary>Put on something you own; the same thing again, or null, takes it off.</summary>
        public static void Equip(Slot slot, string id) { if (id != null && !Owns(id)) return; Look l = Look; l[slot] = id; Look = Catalog.Sanitize(l, Data.owned); Commit(); }
        public static bool Buy(string id, out string why)
        {
            Cosmetic c = Catalog.Find(id); why = null; if (c == null || Owns(id)) { why = "You already have that."; return false; }
            if (Level < c.level) { why = $"Needs level {c.level}."; return false; } if (Data.coins < c.price) { why = "Not enough amber."; return false; }
            Data.coins -= c.price; Data.owned.Add(id); Look l = Look; l[c.slot] = id; Look = l; Commit(); return true;
        }
        /// <returns>What to tell the player, or null if this secret was found before.</returns>
        public static string Egg(string id)
        {
            if (Array.IndexOf(Catalog.Eggs, id) < 0 || Data.eggs.Contains(id)) return null; Data.eggs.Add(id); Data.coins += Catalog.EggReward; bool all = Data.eggs.Count == Catalog.Eggs.Length; if (all) Data.coins += Catalog.AllEggsReward; Commit();
            return all ? $"Every secret found. +{Catalog.EggReward + Catalog.AllEggsReward} amber" : $"Secret {Data.eggs.Count} of {Catalog.Eggs.Length}. +{Catalog.EggReward} amber";
        }
        /// <returns>True when this was a new level.</returns>
        public static bool Reward(int coins, int xp, int rescues, bool escaped)
        {
            int was = Level; Data.coins += coins; Data.xp += xp; Data.rescues += rescues; if (escaped) Data.escapes++; Commit(); return Level > was;
        }
        public static bool Tape(string id) { if (Data.tapes.Contains(id)) return false; Data.tapes.Add(id); Commit(); return true; }
        public static bool Muted(string id) => Data.muted.Contains(id);
        public static void Mute(string id, bool on) { if (on == Muted(id)) return; if (on) Data.muted.Add(id); else Data.muted.Remove(id); Commit(); }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Clear() { data = null; Changed = null; }
    }
}
