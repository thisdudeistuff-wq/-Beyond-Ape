using System;
using System.Linq;
using BeyondApe.Core;
using NUnit.Framework;

namespace BeyondApe.Tests
{
    /// <summary>What a player owns can only change by the rules, whoever asks and however often.</summary>
    public sealed class LedgerTests
    {
        private const long Now = 1_800_000_000; private static int keys;
        private static Wish Want(Ask a, string what = "", int n = 0, int[] list = null) => new Wish { ask = a, what = what, n = n, list = list ?? new int[0], key = "k" + ++keys };
        private static bool Do(Account a, Wish w, long now = Now) => Ledger.Do(a, w, now, out _);
        private static string Refused(Account a, Wish w, long now = Now) { string was = Print(a); Assert.IsFalse(Ledger.Do(a, w, now, out string why), "this should have been refused"); Assert.IsNotEmpty(why, "nobody was told why"); Assert.AreEqual(was, Print(a), "a refusal changed something"); return why; }
        private static string Print(Account a) => string.Join(";", a.xp, a.amber, a.coins, a.pick, a.pack, a.gallery, a.monster, a.look, a.finish, a.name, string.Join(",", a.owned), string.Join(",", a.eggs), string.Join(",", a.tapes), string.Join(",", a.bills), a.mined, a.soldAt);

        [Test] public void SomethingIsPaidForOnceAndKept()
        {
            var a = new Account { amber = 200 }; Wish w = Want(Ask.Buy, "hardhat"); Assert.IsTrue(Do(a, w)); Assert.AreEqual(80, a.amber); Assert.IsTrue(a.Owns("hardhat")); StringAssert.Contains("hardhat", a.look);
            Assert.IsTrue(Do(a, w), "the same wish again is answered the same"); Assert.AreEqual(80, a.amber, "paid twice"); Refused(a, Want(Ask.Buy, "hardhat")); Assert.AreEqual(1, a.owned.Count);
        }
        [Test] public void NobodyBuysWhatTheyCannotPayOrMayNotHave()
        {
            var a = new Account { amber = 10_000 }; StringAssert.Contains("level 6", Refused(a, Want(Ask.Buy, "crown"))); a.amber = 5; StringAssert.Contains("55 more amber", Refused(a, Want(Ask.Buy, "beanie"))); Refused(a, Want(Ask.Buy, "a_free_car")); Refused(a, Want(Ask.Buy, null));
            StringAssert.Contains("Coins", Refused(a, Want(Ask.Buy, "mod_1"))); StringAssert.Contains("Coins", Refused(a, Want(Ask.Buy, "fin_neon"))); Refused(a, Want(Ask.Wear, "crown", 0)); Refused(a, Want(Ask.Paint, "fin_bone")); Refused(a, Want(Ask.Fur, "", 77)); Refused(a, Want(Ask.Name, "  "));
        }
        [Test] public void MonstersFollowTheLevel()
        {
            var a = new Account(); StringAssert.Contains("10", Refused(a, Want(Ask.Monster, "", 1))); a.xp = Wares.XpFor(10); Assert.IsTrue(Do(a, Want(Ask.Monster, "", 1))); a.xp = Wares.XpFor(40); Refused(a, Want(Ask.Monster, "", 2)); Refused(a, Want(Ask.Monster, "", -1));
            a.monster = 2; Ledger.Mend(a); Assert.Less(a.monster, Catalog.Beasts.Length, "somebody who had picked the monster that is gone"); Assert.AreEqual(Catalog.Beasts.Length, Wares.BeastLevels.Length);
            for (int i = 0; i < Wares.BeastLevels.Length; i++) Assert.AreEqual(Catalog.Beasts[i].level, Wares.BeastLevels[i], "the two lists of levels do not agree");
        }
        [Test] public void ToolsComeOneAfterTheOther()
        {
            var a = new Account { amber = 300_000, xp = Wares.XpFor(40) }; Refused(a, Want(Ask.Pick, "", 5)); for (int i = 1; i < Wares.Picks.Length; i++) { int had = a.amber; Assert.IsTrue(Do(a, Want(Ask.Pick, "", i))); Assert.AreEqual(had - Wares.Picks[i].price, a.amber); } Refused(a, Want(Ask.Pick, "", 1)); Refused(a, Want(Ask.Pick, "", 6)); Refused(a, Want(Ask.Pack, "", -1)); Assert.IsTrue(Do(a, Want(Ask.Pack, "", 1))); Assert.AreEqual(Wares.Packs[1].holds, a.Room);
            var poor = new Account { amber = 100_000 }; Assert.IsTrue(Do(poor, Want(Ask.Pick, "", 1))); StringAssert.Contains("level 4", Refused(poor, Want(Ask.Pick, "", 2)));
        }
        [Test] public void TheBackpackWorksAgainAfterSelling() { var a = new Account(); a.ore[0] = 3; Assert.IsTrue(Do(a, Want(Ask.Sell, "", 0, (int[])a.ore.Clone()))); Assert.AreEqual(Wares.Lumps, a.ore.Length); Assert.AreEqual(0, a.Load); Assert.Greater(a.Room, 0); a.ore[Wares.Lumps - 1]++; Assert.AreEqual(1, a.Load); }
        /// <summary>The price list of the ore pack.</summary>
        [Test] public void EveryLumpIsWorthWhatThePackSays()
        {
            var want = new[] { 30, 41, 51, 60, 80, 101, 98, 117, 137, 158, 195, 233, 360, 668, 975, 675, 1065, 1455 }; Assert.AreEqual(want.Length, Wares.Lumps); string[] names = { "Coal", "Copper", "Silver", "Gold", "Sapphire", "Ruby" };
            for (int i = 0; i < want.Length; i++) { Assert.AreEqual(want[i], Wares.WorthOf(i)); Assert.AreEqual(names[i / 3], Wares.Ores[Wares.OreOf(i)].name); Assert.AreEqual(i, Wares.Lump(Wares.OreOf(i), Wares.SizeOf(i))); var one = new int[Wares.Lumps]; one[i] = 1; Ledger.Worth(one, out int amber, out _); Assert.AreEqual(want[i], amber); } Assert.AreEqual("Small coal", Wares.LumpName(0)); Assert.AreEqual("Large ruby", Wares.LumpName(Wares.Lumps - 1));
        }
        [Test] public void OnlyAsManyBigLumpsAsLuckGives()
        {
            int Sold(params int[] coal) { var a = new Account { pack = 4, amber = 0 }; var l = new int[Wares.Lumps]; coal.CopyTo(l, 0); Assert.IsTrue(Do(a, Want(Ask.Sell, "", 0, l))); return a.amber; }
            Assert.AreEqual(51, Sold(0, 0, 1), "one lucky lump"); Assert.AreEqual(5 * 51, Sold(0, 0, 5)); Assert.AreEqual(60 * 30 + 30 * 41 + 10 * 51, Sold(60, 30, 10), "what a large clump gives on average"); int cheat = Sold(0, 0, 100), honest = Sold(60, 30, 10); Assert.Less(cheat, honest * 1.15f); Assert.GreaterOrEqual(cheat, 100 * 30, "nothing is taken away");
            // Real luck, many times over, is always paid in full.
            var luck = new Rng(8); foreach (int load in new[] { 1, 3, 8, 20, 70, 160 }) for (int t = 0; t < 2000; t++) { var l = new int[Wares.Lumps]; for (int i = 0; i < load; i++) { int r = luck.Range(100); l[r < 60 ? 0 : r < 90 ? 1 : 2]++; } Assert.AreEqual(l[0] * 30 + l[1] * 41 + l[2] * 51, Sold(l[0], l[1], l[2]), $"{l[0]} {l[1]} {l[2]}"); }
        }
        [Test] public void OldOreIsNotLost()
        {
            var a = new Account { format = 1, pack = 4, ore = new[] { 5, 4, 3, 2, 1, 1, 1 } }; Ledger.Mend(a); Assert.AreEqual(Ledger.Format, a.format); Assert.AreEqual(Wares.Lumps, a.ore.Length); Assert.AreEqual(17, a.Load); Assert.AreEqual(17, a.ore[0], "the first pickaxe only digs coal"); Assert.IsTrue(Do(a, Want(Ask.Sell, "", 0, (int[])a.ore.Clone())));
            var b = new Account { format = 1, pick = 5, gallery = 2, pack = 4, xp = Wares.XpFor(40), ore = new[] { 5, 4, 3, 2, 1, 1, 1 } }; Ledger.Mend(b); int N(int o) => b.ore[Wares.Lump(o, 0)]; Assert.AreEqual("5,7,2,1,1,1", string.Join(",", Enumerable.Range(0, 6).Select(N))); var once = (int[])b.ore.Clone(); Ledger.Mend(b); CollectionAssert.AreEqual(once, b.ore, "converted twice");
        }
        [Test] public void EveryOreHasAPickaxeAndPaysBetterThanTheOneBefore()
        {
            for (int i = 0; i < Wares.Ores.Length; i++)
            {
                Ore o = Wares.Ores[i]; int p = Array.FindIndex(Wares.Picks, q => Ledger.Blows(o, q) > 0); Assert.GreaterOrEqual(p, 0, o.name + " cannot be dug by anything"); if (i == 0) continue; Ore b = Wares.Ores[i - 1]; Assert.Greater(o.worth[0], b.worth[0]); Assert.Greater(o.worth[2], b.worth[2]); Assert.Less(o.worth[0], o.worth[1]); Assert.Less(o.worth[1], o.worth[2]); Assert.GreaterOrEqual(o.power, b.power); Assert.GreaterOrEqual(o.area, b.area);
                Assert.LessOrEqual(Wares.Galleries[o.area].level, Wares.Picks[p].level + 6, o.name + " lies far behind the pickaxe that digs it");
            }
            // A better pickaxe is never slower at anything, and earns more in the same time.
            for (int i = 1; i < Wares.Picks.Length; i++) { double Best(Pick q) => Wares.Ores.Where(o => Ledger.Blows(o, q) > 0).Max(o => o.worth[0] / Ledger.Work(o, q)); foreach (Ore o in Wares.Ores) if (Ledger.Blows(o, Wares.Picks[i - 1]) > 0) Assert.Less(Ledger.Work(o, Wares.Picks[i]), Ledger.Work(o, Wares.Picks[i - 1])); Assert.Greater(Best(Wares.Picks[i]), Best(Wares.Picks[i - 1])); }
        }
        [Test] public void TheMachineTakesOnlyWhatCanHaveBeenDug()
        {
            var a = new Account { amber = 0 }; Assert.IsTrue(Do(a, Want(Ask.Sell, "", 0, new[] { 6, 6 }))); Assert.AreEqual(6 * 30 + 6 * 41, a.amber); Assert.AreEqual(12 * 3, a.xp); Assert.AreEqual(12, a.mined); Assert.AreEqual(0, a.Load);
            StringAssert.Contains("busy", Refused(a, Want(Ask.Sell, "", 0, new[] { 6, 6 }), Now + 1)); Refused(a, Want(Ask.Sell, "", 0, new[] { Wares.MostLoad + 1 }), Now + 9999); Refused(a, Want(Ask.Sell, "", 0, new[] { Wares.MostLoad, 1 }), Now + 9999); Refused(a, Want(Ask.Sell, "", 0, new[] { 0, 0, 0, 1 }), Now + 999); Refused(a, Want(Ask.Sell, "", 0, new[] { 5, -5 }), Now + 999); Refused(a, Want(Ask.Sell, "", 0, new int[0]), Now + 999); Refused(a, Want(Ask.Sell, "", 0, new int[40]), Now + 999); Refused(a, Want(Ask.Sell, "", 0, null), Now + 999);
            Assert.IsTrue(Do(a, Want(Ask.Sell, "", 0, new[] { 6, 6 }), Now + 60)); Wish w = Want(Ask.Sell, "", 0, new[] { 1 }); Assert.IsTrue(Do(a, w, Now + 120)); int had = a.amber; Assert.IsTrue(Do(a, w, Now + 240)); Assert.AreEqual(had, a.amber, "one sale paid twice");
        }
        [Test] public void ABorrowedBackpackMayBeFullWhenItIsSold()
        {
            var a = new Account { amber = 0 }; a.ore[0] = Wares.MostLoad; Ledger.Mend(a); Assert.AreEqual(Wares.MostLoad, a.Load, "ore was lost"); Assert.IsTrue(Do(a, Want(Ask.Sell, "", 0, (int[])a.ore.Clone()))); Assert.AreEqual(Wares.MostLoad * Wares.WorthOf(0), a.amber); Assert.AreEqual(0, a.pack, "borrowing gave a backpack away"); foreach (Pack p in Wares.Packs) Assert.LessOrEqual(p.holds, Wares.MostLoad);
        }
        [Test] public void RoundsPayUpToALimit()
        {
            var a = new Account { amber = 0 }; long t = Now / 3600 * 3600; Assert.IsTrue(Do(a, Want(Ask.Round, "", 0, new[] { 100, 200, 1, 1, 6, 0 }), t)); Assert.AreEqual(100, a.amber); Assert.AreEqual(200, a.xp); Assert.AreEqual(1, a.escapes);
            Assert.IsTrue(Do(a, Want(Ask.Round, "", 0, new[] { 100, 200, 0, 0, 6, 0 }), t + 5)); Assert.AreEqual(100, a.amber, "a round of five seconds paid"); Refused(a, Want(Ask.Round, "", 0, new[] { -5, 0, 0, 0, 0, 0 }), t + 100); Refused(a, Want(Ask.Round, "", 0, new[] { 5 }), t + 100); Refused(a, Want(Ask.Round, "", 0, null), t + 100);
            for (int i = 1; i < 50; i++) Do(a, Want(Ask.Round, "", 0, new[] { int.MaxValue, int.MaxValue, int.MaxValue, 1, 9, int.MaxValue }), t + i * 60); Assert.AreEqual(Ledger.HourAmber, a.amber); Assert.AreEqual(Ledger.HourXp, a.xp); Assert.LessOrEqual(a.rescues, 1000);
            Assert.IsTrue(Do(a, Want(Ask.Round, "", 0, new[] { 50, 50, 0, 0, 6, 0 }), t + 3600)); Assert.AreEqual(Ledger.HourAmber + 50, a.amber, "a new hour starts from nothing");
        }
        [Test] public void CoinsOnlyComeFromAStoreAndNeverTwice()
        {
            var a = new Account(); foreach (Ask k in Enum.GetValues(typeof(Ask))) { Do(a, Want(k, "coins_4000", 4000, new[] { 4000, 4000, 1, 1, 1, 1 })); Assert.AreEqual(0, a.coins, k + " made Coins"); }
            Assert.IsTrue(Ledger.Paid(a, "coins_700", "bill-1", out _)); Assert.IsTrue(Ledger.Paid(a, "coins_700", "bill-1", out _)); Assert.AreEqual(700, a.coins); Assert.IsFalse(Ledger.Paid(a, "coins_9", "bill-2", out _)); Assert.IsFalse(Ledger.Paid(a, "coins_700", "", out _)); Assert.IsTrue(Ledger.Paid(a, "coins_1500", "bill-3", out _)); Assert.AreEqual(2200, a.coins);
        }
        [Test] public void ABiggerModMenuCostsOnlyTheDifference()
        {
            var a = new Account { coins = 1800 }; Assert.AreEqual(0, a.ModTier); Assert.IsTrue(Do(a, Want(Ask.Buy, "mod_1"))); Assert.AreEqual(1400, a.coins); Assert.AreEqual(500, Ledger.ModPrice(a, 1)); Assert.IsTrue(Do(a, Want(Ask.Buy, "mod_3"))); Assert.AreEqual(0, a.coins); Assert.AreEqual(3, a.ModTier); Refused(a, Want(Ask.Buy, "mod_2"));
            for (int i = 1; i < Wares.Mods.Length; i++) Assert.Greater(Wares.Mods[i].coins, Wares.Mods[i - 1].coins);
        }
        [Test] public void ABrokenAccountIsPutRightWithoutLosingWhatIsReal()
        {
            var a = new Account { xp = -5, amber = -100, coins = -1, pick = 99, pack = -3, gallery = 12, monster = 2, look = "99999|crown|crown||x", finish = "fin_void", ore = new[] { 999, 999 }, owned = new System.Collections.Generic.List<string> { "hardhat", "hardhat", null, "nonsense", "mod_1" }, eggs = null, tapes = null, done = null, bills = null, name = null };
            Ledger.Mend(a); Assert.AreEqual("hardhat,mod_1", string.Join(",", a.owned)); Assert.AreEqual("0||||", a.look); Assert.AreEqual("", a.finish); Assert.AreEqual(0, a.xp + a.amber + a.coins + a.monster + a.pack); Assert.AreEqual(Wares.MostLoad, a.Load); Assert.AreEqual(Wares.Lumps, a.ore.Length); string once = Print(a); Ledger.Mend(a); Assert.AreEqual(once, Print(a));
        }
        [Test] public void SecretsPayOnce() { var a = new Account { amber = 0 }; foreach (string e in Wares.Eggs) Assert.IsTrue(Do(a, Want(Ask.Egg, e))); Assert.AreEqual(Wares.Eggs.Length * Wares.EggAmber + Wares.AllEggsAmber, a.amber); Refused(a, Want(Ask.Egg, "cat")); Refused(a, Want(Ask.Egg, "dog")); }
        [Test] public void CheckmatesAreBoughtAndChosen()
        {
            var a = new Account { amber = 1000, coins = 149 }; string storm = Wares.Mates[1].id, claw = Wares.Mates[4].id; StringAssert.Contains("not yours", Refused(a, Want(Ask.Mate, storm))); Assert.IsTrue(Do(a, Want(Ask.Buy, storm))); Assert.AreEqual(1000 - Wares.Mates[1].price, a.amber); Assert.AreEqual(1, Wares.MateOf(a.mate), "what was just bought is used"); Refused(a, Want(Ask.Buy, storm)); Refused(a, Want(Ask.Buy, claw));
            a.coins = 150; Assert.IsTrue(Do(a, Want(Ask.Buy, claw))); Assert.AreEqual(0, a.coins); Assert.AreEqual(4, Wares.MateOf(a.mate)); Assert.IsTrue(Do(a, Want(Ask.Mate, storm))); Assert.AreEqual(1, Wares.MateOf(a.mate)); Assert.IsTrue(Do(a, Want(Ask.Mate, ""))); Assert.AreEqual(0, Wares.MateOf(a.mate)); Assert.IsTrue(Do(a, Want(Ask.Mate, Wares.Mates[0].id))); Refused(a, Want(Ask.Mate, "a_free_car"));
            a.mate = Wares.Mates[6].id; Ledger.Mend(a); Assert.AreEqual(0, Wares.MateOf(a.mate), "one that was never paid for"); Assert.IsTrue(a.Owns(storm) && a.Owns(claw)); for (int i = 1; i < Wares.Mates.Length; i++) Assert.IsTrue(Wares.Mates[i].price > 0 ^ Wares.Mates[i].coins > 0);
        }
    }
}
