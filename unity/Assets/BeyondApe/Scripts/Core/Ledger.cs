using System;
using System.Collections.Generic;
using System.Linq;

// Nothing in this file may use UnityEngine: the account server is built from the same file.
namespace BeyondApe.Core
{
    /// <summary>Everything one player owns and has done. It belongs to the Player ID, not to a name, a headset or a lobby.</summary>
    [Serializable]
    public sealed class Account
    {
        public int format = Ledger.Format, rev; public string id = "", name = "", look = "0||||", finish = "", mate = ""; /// <summary>Only the player and the account server know it.</summary>
        public string pass = "";
        public int xp, amber = Wares.StartAmber, coins;
        /// <summary>The monster this player likes to be, the ones they have been told about, and what they use in the mine.</summary>
        public int monster, met, pick, pack, gallery;
        public int games, escapes, rescues, caught, mined;
        /// <summary>The lumps in the backpack, one number for each size of each ore (see <see cref="Wares.Lump"/>).</summary>
        public int[] ore = new int[Wares.Lumps];
        public List<string> owned = new List<string>(), tapes = new List<string>(), eggs = new List<string>();
        /// <summary>The last things that were asked for. Asking twice, because an answer got lost, does nothing twice.</summary>
        public List<string> done = new List<string>();
        /// <summary>Purchases with real money that have been handed over, for good.</summary>
        public List<string> bills = new List<string>();
        /// <summary>Unix seconds: the last sale, the last round that paid, and the hour the running totals belong to.</summary>
        public long soldAt, paidAt, hour; public int hourAmber, hourXp;

        public int Level => Wares.LevelOf(xp);
        public int Load { get { int n = 0; foreach (int o in ore) n += o; return n; } }
        public int Room => Math.Max(0, Wares.Packs[pack].holds - Load);
        public bool Owns(string what) => owned.Contains(what);
        /// <summary>Which of the three mod menus this player has, 0 for none. A higher one includes the ones below it.</summary>
        public int ModTier { get { for (int i = Wares.Mods.Length; i > 0; i--) if (Owns(Wares.Mods[i - 1].id)) return i; return 0; } }
        public Account Copy()
        {
            var a = (Account)MemberwiseClone(); a.ore = (int[])ore.Clone(); a.owned = new List<string>(owned); a.tapes = new List<string>(tapes); a.eggs = new List<string>(eggs); a.done = new List<string>(done); a.bills = new List<string>(bills); return a;
        }
    }

    public enum Ask : byte { Wear, Fur, Name, Monster, Met, Buy, Paint, Pick, Pack, Gallery, Sell, Egg, Tape, Round, Mate }

    /// <summary>One thing a player wants. The game only ever asks; the rules in <see cref="Ledger"/> decide, on the account server when there is one.</summary>
    [Serializable]
    public sealed class Wish
    {
        public Ask ask; public string what = ""; public int n;
        /// <summary>A sale: how many lumps of each size of each ore. A round: amber, experience, rescues, escaped, minutes, caught.</summary>
        public int[] list = new int[0];
        /// <summary>Different for every wish, and the same when the same wish is sent again.</summary>
        public string key = "";
    }

    /// <summary>The rules for everything a player can own. The same code runs on the account server and, without one, on the device.</summary>
    public static class Ledger
    {
        public const int Format = 2, Remembered = 60;
        /// <summary>The most that rounds can pay in an hour, and the shortest round that pays at all, in seconds.</summary>
        public const int HourAmber = 2600, HourXp = 5200, ShortRound = 45;

        /// <summary>Do what was asked, or say why not. The account is only changed when the answer is yes.</summary>
        /// <param name="now">Unix seconds on the clock of whoever decides.</param>
        public static bool Do(Account a, Wish w, long now, out string why)
        {
            why = ""; if (a == null || w == null) { why = "Nothing was asked."; return false; } if (!string.IsNullOrEmpty(w.key) && a.done.Contains(w.key)) return true;
            Mend(a); if (!Allowed(a, w, now, out why)) return false;
            a.rev++; if (!string.IsNullOrEmpty(w.key)) { a.done.Add(w.key); if (a.done.Count > Remembered) a.done.RemoveRange(0, a.done.Count - Remembered); } return true;
        }

        private static bool No(out string why, string s) { why = s; return false; }
        private static bool Allowed(Account a, Wish w, long now, out string why)
        {
            why = ""; int level = a.Level; switch (w.ask)
            {
                case Ask.Wear:
                {
                    string[] p = Outfit(a.look); if (w.n < 0 || w.n > 3) return No(out why, "There is no such place to wear it."); if (string.IsNullOrEmpty(w.what)) { p[w.n + 1] = ""; a.look = string.Join("|", p); return true; }
                    Cosmetic c = Wares.Find(w.what); if (c == null || (int)c.slot != w.n || !a.Owns(c.id)) return No(out why, "That is not yours yet."); p[w.n + 1] = c.id; a.look = string.Join("|", p); return true;
                }
                case Ask.Fur: { if (!Wares.ValidFur(w.n)) return No(out why, "No ape has that colour."); string[] p = Outfit(a.look); p[0] = w.n.ToString(); a.look = string.Join("|", p); return true; }
                case Ask.Name: { string s = Words.Name(w.what); if (s == null) return No(out why, "Pick another name."); a.name = s; return true; }
                case Ask.Monster: if (w.n < 0 || w.n >= Wares.BeastLevels.Length) return No(out why, "There is no such monster."); if (level < Wares.BeastLevels[w.n]) return No(out why, $"Reach level {Wares.BeastLevels[w.n]} first."); a.monster = w.n; return true;
                case Ask.Met: for (int i = 0; i < Wares.BeastLevels.Length; i++) if ((w.n & 1 << i) != 0 && level >= Wares.BeastLevels[i]) a.met |= 1 << i; return true;
                case Ask.Buy: return Buy(a, w.what, level, out why);
                case Ask.Paint: if (string.IsNullOrEmpty(w.what)) { a.finish = ""; return true; } if (Wares.FindFinish(w.what) == null || !a.Owns(w.what)) return No(out why, "That is not yours yet."); a.finish = w.what; return true;
                case Ask.Mate: if (!string.IsNullOrEmpty(w.what) && Wares.FindMate(w.what) == null) return No(out why, "There is no such thing."); if (Wares.MateOf(w.what) == 0) { a.mate = ""; return true; } if (!a.Owns(w.what)) return No(out why, "That is not yours yet."); a.mate = w.what; return true;
                case Ask.Pick: return Next(ref a.pick, w.n, Wares.Picks.Length, w.n < 0 || w.n >= Wares.Picks.Length ? 0 : Wares.Picks[w.n].price, w.n < 0 || w.n >= Wares.Picks.Length ? 0 : Wares.Picks[w.n].level, a, out why);
                case Ask.Pack: return Next(ref a.pack, w.n, Wares.Packs.Length, w.n < 0 || w.n >= Wares.Packs.Length ? 0 : Wares.Packs[w.n].price, w.n < 0 || w.n >= Wares.Packs.Length ? 0 : Wares.Packs[w.n].level, a, out why);
                case Ask.Gallery: return Next(ref a.gallery, w.n, Wares.Galleries.Length, w.n < 0 || w.n >= Wares.Galleries.Length ? 0 : Wares.Galleries[w.n].price, w.n < 0 || w.n >= Wares.Galleries.Length ? 0 : Wares.Galleries[w.n].level, a, out why);
                case Ask.Sell: return Sell(a, w.list, now, out why);
                case Ask.Egg: if (Array.IndexOf(Wares.Eggs, w.what) < 0) return No(out why, "That is not a secret."); if (a.eggs.Contains(w.what)) return No(out why, "You found that one before."); a.eggs.Add(w.what); a.amber += Wares.EggAmber; if (a.eggs.Count == Wares.Eggs.Length) a.amber += Wares.AllEggsAmber; return true;
                case Ask.Tape: if (Array.IndexOf(Wares.Tapes, w.what) < 0 || a.tapes.Contains(w.what)) return No(out why, "You have that tape."); a.tapes.Add(w.what); return true;
                case Ask.Round: return Round(a, w.list, now, out why);
            }
            return No(out why, "Nobody knows what that is.");
        }

        /// <summary>Tools are bought one after the other, so there is no skipping ahead by asking for the last one.</summary>
        private static bool Next(ref int have, int want, int count, int price, int needs, Account a, out string why)
        {
            why = ""; if (want < 0 || want >= count) return No(out why, "There is no such thing."); if (want <= have) return No(out why, "You already have that."); if (want > have + 1) return No(out why, "Get the one before it first.");
            if (a.Level < needs) return No(out why, $"Reach level {needs} first."); if (a.amber < price) return No(out why, $"{price - a.amber} more amber needed."); a.amber -= price; have = want; return true;
        }

        private static bool Buy(Account a, string what, int level, out string why)
        {
            why = ""; int amber = 0, coins = 0, needs = 1; Cosmetic c = Wares.Find(what); Finish f = Wares.FindFinish(what); Mate e = Wares.MateOf(what) > 0 ? Wares.FindMate(what) : null; int mod = Array.FindIndex(Wares.Mods, m => m.id == what);
            if (c != null) { amber = c.price; coins = c.coins; needs = c.level; } else if (f != null) { amber = f.price; coins = f.coins; } else if (e != null) { amber = e.price; coins = e.coins; } else if (mod >= 0) { coins = ModPrice(a, mod); } else return No(out why, "That is not for sale.");
            if (a.Owns(what) || mod >= 0 && a.ModTier > mod) return No(out why, "You already have that."); if (level < needs) return No(out why, $"Reach level {needs} first.");
            if (coins > 0 ? a.coins < coins : a.amber < amber) return No(out why, coins > 0 ? $"{coins - a.coins} more Coins needed." : $"{amber - a.amber} more amber needed.");
            if (coins > 0) a.coins -= coins; else a.amber -= amber; a.owned.Add(what); if (c != null) { string[] p = Outfit(a.look); p[(int)c.slot + 1] = c.id; a.look = string.Join("|", p); } if (f != null) a.finish = f.id; if (e != null) a.mate = e.id; return true;
        }
        /// <summary>What a mod menu costs this player: what they paid for a smaller one counts.</summary>
        public static int ModPrice(Account a, int mod) { int have = a.ModTier; return Math.Max(0, Wares.Mods[mod].coins - (have > 0 && have <= mod ? Wares.Mods[have - 1].coins : 0)); }

        /// <summary>The machine turns ore into amber. Nobody can have dug faster than their pickaxe swings, or carried more than fits into the biggest backpack: borrowed ones count too.</summary>
        private static bool Sell(Account a, int[] lumps, long now, out string why)
        {
            why = ""; if (lumps == null || lumps.Length > Wares.Lumps) return No(out why, "The machine cannot tell what that is."); int n = 0, xp = 0; double work = 0; Pick pick = Wares.Picks[a.pick];
            for (int i = 0; i < lumps.Length; i++)
            {
                if (lumps[i] < 0 || lumps[i] > Wares.MostLoad) return No(out why, "That does not fit into your backpack."); if (lumps[i] == 0) continue; Ore o = Wares.Ores[Wares.OreOf(i)]; if (o.power > pick.power + 0.001f || o.area > a.gallery) return No(out why, $"Your pickaxe cannot dig {o.name.ToLowerInvariant()}.");
                n += lumps[i]; xp += o.xp * lumps[i]; work += Work(o, pick) * lumps[i];
            }
            if (n == 0) return No(out why, "Your backpack is empty."); if (n > Wares.MostLoad) return No(out why, "That does not fit into your backpack."); if (a.soldAt > 0 && now - a.soldAt < work * 0.18) return No(out why, "The machine is still busy. Try again in a moment.");
            Worth(Likely(lumps, n), out int amber, out _); a.amber += amber; a.xp += xp; a.mined += n; a.soldAt = now; a.ore = new int[Wares.Lumps]; return true;
        }
        /// <summary>The size of a lump is luck, and the host of a lobby draws it. Somebody who claims more big ones than luck ever gives is paid for small ones instead.</summary>
        private static int[] Likely(int[] lumps, int n)
        {
            int big = 0, large = 0; for (int i = 0; i < lumps.Length; i++) { if (Wares.SizeOf(i) > 0) big += lumps[i]; if (Wares.SizeOf(i) > 1) large += lumps[i]; } int over = Math.Max(0, large - 6 - n / 5), more = Math.Max(0, big - 8 - n * 11 / 20); if (over == 0 && more == 0) return lumps;
            var r = new int[Wares.Lumps]; Array.Copy(lumps, r, lumps.Length); for (int s = Wares.Sizes - 1; s > 0; s--) for (int o = Wares.Ores.Length - 1; o >= 0; o--) { int k = Wares.Lump(o, s), take = Math.Min(r[k], Math.Max(more, s == Wares.Sizes - 1 ? over : 0)); r[k] -= take; r[k - s] += take; more = Math.Max(0, more - take); over = Math.Max(0, over - take); } return r;
        }
        /// <summary>Blows this pickaxe needs for one lump without hitting a weak spot, and the time that takes. Clean hits are up to two and a half times as hard, and in an ore rush everything counts double.</summary>
        public static int Blows(Ore o, Pick p) => o.power > p.power + 0.001f ? 0 : Math.Max(1, (int)Math.Ceiling(o.tough / p.power - 0.001f));
        public static double Work(Ore o, Pick p) => Blows(o, p) * (double)p.gap;
        /// <summary>What a sale would bring.</summary>
        public static void Worth(int[] lumps, out int amber, out int xp) { amber = xp = 0; for (int i = 0; lumps != null && i < lumps.Length && i < Wares.Lumps; i++) { amber += lumps[i] * Wares.WorthOf(i); xp += lumps[i] * Wares.Ores[Wares.OreOf(i)].xp; } }

        /// <summary>The pay for a round. It is cut off at what the longest and best rounds can bring in an hour.</summary>
        private static bool Round(Account a, int[] r, long now, out string why)
        {
            why = ""; if (r == null || r.Length < 6) return No(out why, "That round has no results."); foreach (int v in r) if (v < 0) return No(out why, "That round has no results.");
            long hour = now / 3600; if (a.hour != hour) { a.hour = hour; a.hourAmber = a.hourXp = 0; } a.games++; a.rescues += Math.Min(r[2], 20); if (r[3] > 0) a.escapes++; a.caught += Math.Min(r[5], 20);
            if (a.paidAt > 0 && now - a.paidAt < ShortRound) return true; int amber = Math.Min(Math.Min(r[0], 900), HourAmber - a.hourAmber), xp = Math.Min(Math.Min(r[1], 1400), HourXp - a.hourXp); amber = Math.Max(0, amber); xp = Math.Max(0, xp);
            a.amber += amber; a.xp += xp; a.hourAmber += amber; a.hourXp += xp; a.paidAt = now; return true;
        }

        /// <summary>What can be shown around in a lobby instead of the pass itself.</summary>
        public static string Proof(string pass, string code) { using var h = System.Security.Cryptography.SHA256.Create(); return BitConverter.ToString(h.ComputeHash(System.Text.Encoding.UTF8.GetBytes(pass + "|" + code)), 0, 16).Replace("-", ""); }

        /// <summary>The account server's answer when the store knows nothing of a purchase.</summary>
        public const string NoBill = "Meta has no such purchase for you.";
        /// <summary>Packs whose payment has begun and whose Coins are not there yet, as the account itself knows it. Until they are, the same pack must not be sold again.</summary>
        public static List<string> Open(Account a) => a == null ? new List<string>() : a.bills.Where(b => b.StartsWith("?", StringComparison.Ordinal)).Select(b => b.Substring(1).Split('|')[0]).Distinct().ToList();
        /// <summary>Hand over Coins that a store has confirmed were paid for. Only the account server may call this. The same bill never counts twice.</summary>
        public static bool Paid(Account a, string pack, string bill, out string why)
        {
            why = ""; CoinPack c = Array.Find(Wares.CoinPacks, p => p.id == pack); if (c == null || string.IsNullOrEmpty(bill)) return No(out why, "That is not one of ours."); if (a.bills.Contains(bill)) return true; a.bills.Add(bill); a.coins += c.coins; a.rev++; return true;
        }

        // ---- looking after an account ------------------------------------------------------------------------------------------
        private static string[] Outfit(string look) { string[] p = (look ?? "").Split('|'), o = { "0", "", "", "", "" }; for (int i = 0; i < 5 && i < p.Length; i++) o[i] = p[i]; if (!int.TryParse(o[0], out int f) || !Wares.ValidFur(f)) o[0] = "0"; return o; }

        /// <summary>Put right whatever cannot be: numbers out of range, things that do not exist, clothes that are not owned, the same thing twice.</summary>
        public static void Mend(Account a)
        {
            a.id ??= ""; a.pass ??= ""; a.name ??= ""; a.finish ??= ""; a.mate ??= ""; a.ore ??= new int[0]; a.owned ??= new List<string>(); a.tapes ??= new List<string>(); a.eggs ??= new List<string>(); a.done ??= new List<string>(); a.bills ??= new List<string>();
            a.xp = Math.Max(0, a.xp); a.amber = Math.Max(0, a.amber); a.coins = Math.Max(0, a.coins); a.pick = Range(a.pick, Wares.Picks.Length); a.pack = Range(a.pack, Wares.Packs.Length); a.gallery = Range(a.gallery, Wares.Galleries.Length);
            Once(a.owned, id => Wares.Find(id) != null || Wares.FindFinish(id) != null || Wares.MateOf(id) > 0 || Array.Exists(Wares.Mods, m => m.id == id)); Once(a.eggs, id => Array.IndexOf(Wares.Eggs, id) >= 0); Once(a.tapes, id => Array.IndexOf(Wares.Tapes, id) >= 0);
            a.monster = Range(a.monster, Wares.BeastLevels.Length); if (a.Level < Wares.BeastLevels[a.monster]) a.monster = 0; if (a.finish.Length > 0 && (!a.Owns(a.finish) || Wares.FindFinish(a.finish) == null)) a.finish = ""; if (a.mate.Length > 0 && (!a.Owns(a.mate) || Wares.MateOf(a.mate) == 0)) a.mate = "";
            string[] p = Outfit(a.look); for (int i = 0; i < 4; i++) { Cosmetic c = Wares.Find(p[i + 1]); if (c == null || (int)c.slot != i || !a.Owns(c.id)) p[i + 1] = ""; } a.look = string.Join("|", p);
            if (a.format < 2) a.ore = Renamed(a); a.format = Format; var ore = new int[Wares.Lumps]; int left = Wares.MostLoad; for (int i = 0; i < ore.Length && i < a.ore.Length; i++) { ore[i] = Math.Max(0, Math.Min(left, a.ore[i])); left -= ore[i]; } a.ore = ore;
        }
        /// <summary>Before 5.1 there were seven ores of one size: coal, copper, iron, silver, gold, nightglass and heartstone. What is still in a backpack becomes a small lump of the nearest ore that this pickaxe digs, so that it can always be sold.</summary>
        private static int[] Renamed(Account a) { int[] now = { 0, 1, 1, 2, 3, 4, 5 }, r = new int[Wares.Lumps]; for (int i = 0; i < a.ore.Length && i < now.Length; i++) { int o = now[i]; while (o > 0 && (Wares.Ores[o].power > Wares.Picks[a.pick].power + 0.001f || Wares.Ores[o].area > a.gallery)) o--; r[Wares.Lump(o, 0)] += Math.Max(0, Math.Min(Wares.MostLoad, a.ore[i])); } return r; }
        private static int Range(int v, int count) => v < 0 ? 0 : v >= count ? count - 1 : v;
        private static void Once(List<string> l, Predicate<string> real) { var seen = new HashSet<string>(); l.RemoveAll(x => x == null || !real(x) || !seen.Add(x)); }
    }
}
