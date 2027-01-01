using System;

// Nothing in this file may use UnityEngine: the account server is built from the same file, so that a price is the same on both sides.
namespace BeyondApe.Core
{
    public enum Slot : byte { Hat, Face, Neck, Back }

    /// <summary>Something to wear. It costs amber, or Coins when <see cref="coins"/> is set, and never makes anybody stronger.</summary>
    public sealed class Cosmetic
    {
        public readonly string id, name, blurb; public readonly Slot slot; public readonly int price, level, coins;
        public Cosmetic(string id, Slot slot, string name, int price, int level, string blurb, int coins = 0) { this.id = id; this.slot = slot; this.name = name; this.price = price; this.level = level; this.blurb = blurb; this.coins = coins; }
    }

    /// <summary>What a clump can be made of. Power is the least a pickaxe needs to get it out, tough how many blows of power 1 one lump stands, worth the amber for a small, a medium and a large one.</summary>
    public sealed class Ore { public string name, line; public float power, tough; public int[] worth; public int xp, seconds, area; public uint tint; public float glow; }
    /// <summary>A pickaxe. Gap is the shortest time between two blows that count.</summary>
    public sealed class Pick { public string name, rarity, line; public float power, gap; public int price, level; public uint head, trim; }
    /// <summary>A backpack for ore, and how many lumps fit into it.</summary>
    public sealed class Pack { public string name, line; public int holds, price, level; }
    /// <summary>One part of the mine. The first is open to everybody.</summary>
    public sealed class Gallery { public string name, line; public int price, level; }
    /// <summary>A coat of paint for a pickaxe. It looks different and does nothing else.</summary>
    public sealed class Finish { public string id, name, line; public int price, coins; public uint head, trim; public float glow; }
    /// <summary>What happens on the board when this player checkmates somebody. Only a show: it changes nothing about the game.</summary>
    public sealed class Mate { public string id, name, line; public int price, coins; }
    /// <summary>One of the three official mod menus.</summary>
    public sealed class ModPack { public string id, name, line; public int coins; public string[] does; }
    /// <summary>Coins, as the stores of Meta and Steam sell them.</summary>
    public sealed class CoinPack { public string id, name; public int coins, steam; }

    /// <summary>Everything that can be bought, dug up or unlocked.</summary>
    public static class Wares
    {
        public const int StartAmber = 120, EggAmber = 25, AllEggsAmber = 200, TopLevel = 99, CodeMax = 8, NameMax = 16;

        public static readonly Cosmetic[] Cosmetics =
        {
            new Cosmetic("hardhat", Slot.Hat, "Site Helmet", 120, 1, "Someone else was sent down here first."),
            new Cosmetic("fisher", Slot.Hat, "Fisherman\u2019s Hat", 90, 1, "Smells of a lake that is not on any map."),
            new Cosmetic("beanie", Slot.Hat, "Lost & Found Beanie", 60, 1, "Hand-knitted. The label is just your name."),
            new Cosmetic("tophat", Slot.Hat, "The Undertaker", 260, 3, "Formal wear for informal endings."),
            new Cosmetic("crown", Slot.Hat, "Paper-Thin Crown", 600, 6, "King of a very long corridor."),
            new Cosmetic("cap", Slot.Hat, "Night Shift Cap", 80, 1, "Employee of the month, forty months running."),
            new Cosmetic("gasmask", Slot.Face, "Filter Mask", 340, 4, "The filter is still warm."),
            new Cosmetic("specs", Slot.Face, "Reading Glasses", 110, 1, "You can almost read the wallpaper."),
            new Cosmetic("phones", Slot.Face, "Big Headphones", 180, 2, "Not recommended in the Pipeworks."),
            new Cosmetic("bowtie", Slot.Neck, "Velvet Bow Tie", 70, 1, "Always dress for the exit you want."),
            new Cosmetic("scarf", Slot.Neck, "Long Red Scarf", 140, 2, "Easy to follow. Easy to be followed."),
            new Cosmetic("medal", Slot.Neck, "Survivor\u2019s Medal", 400, 5, "Awarded to whoever was left."),
            new Cosmetic("backpack", Slot.Back, "Expedition Pack", 220, 2, "Contains rope, crackers and somebody\u2019s diary."),
            new Cosmetic("lifebuoy", Slot.Back, "Municipal Lifebuoy", 240, 3, "Property of the Drowned Baths. Please return."),
        };
        public static Cosmetic Find(string id) { foreach (Cosmetic c in Cosmetics) if (c.id == id) return c; return null; }

        /// <summary>In the order of how deep they lie, and each needs the pickaxe of the same place in the list. Area is the gallery they first turn up in, seconds how long a clump takes to grow back.</summary>
        public static readonly Ore[] Ores =
        {
            new Ore { name = "Coal", line = "It leaves marks on your hands.", power = 1, tough = 1.5f, worth = new[] { 30, 41, 51 }, xp = 3, seconds = 20, area = 0, tint = 0x3a3f4a },
            new Ore { name = "Copper", line = "Green where the water got to it.", power = 1.7f, tough = 2.5f, worth = new[] { 60, 80, 101 }, xp = 5, seconds = 20, area = 0, tint = 0xe0641f },
            new Ore { name = "Silver", line = "You can see your face in it. Mostly yours.", power = 2.5f, tough = 4, worth = new[] { 98, 117, 137 }, xp = 14, seconds = 20, area = 1, tint = 0xdfe4ea },
            new Ore { name = "Gold", line = "Heavier than it has any right to be.", power = 3.6f, tough = 6, worth = new[] { 158, 195, 233 }, xp = 22, seconds = 20, area = 1, tint = 0xffae0a },
            new Ore { name = "Sapphire", line = "Cold, however long you hold it.", power = 5, tough = 9, worth = new[] { 360, 668, 975 }, xp = 36, seconds = 20, area = 2, tint = 0x1f4fe0, glow = 0.24f },
            new Ore { name = "Ruby", line = "It is warm, and it takes its time to grow back.", power = 7.5f, tough = 14, worth = new[] { 675, 1065, 1455 }, xp = 75, seconds = 180, area = 2, tint = 0xe0142e, glow = 0.26f },
        };
        /// <summary>Every ore comes in three sizes. A lump is known by one number that says both: its ore and its size.</summary>
        public const int Sizes = 3; public static readonly string[] SizeNames = { "Small", "Medium", "Large" };
        public static int Lumps => Ores.Length * Sizes;
        public static int Lump(int ore, int size) => ore * Sizes + size;
        public static int OreOf(int lump) => lump / Sizes;
        public static int SizeOf(int lump) => lump % Sizes;
        public static int WorthOf(int lump) => Ores[lump / Sizes].worth[lump % Sizes];
        public static string LumpName(int lump) => SizeNames[lump % Sizes] + " " + Ores[lump / Sizes].name.ToLowerInvariant();
        /// <summary>How many lumps are in a small and in a large clump, and how likely each size is, out of a hundred. Every lump is drawn for itself.</summary>
        public static readonly int[] ClumpHolds = { 2, 5 }; public static readonly int[][] ClumpOdds = { new[] { 85, 10, 5 }, new[] { 60, 30, 10 } };
        /// <summary>In the order they are bought. Everybody starts with the first.</summary>
        public static readonly Pick[] Picks =
        {
            new Pick { name = "Rusty Pick", rarity = "Common", line = "It was leaning against the wall, waiting.", power = 1, gap = 0.55f, price = 0, level = 1, head = 0x7a4a30, trim = 0x4a3a2c },
            new Pick { name = "Silver Pick", rarity = "Common", line = "A bright edge that goes through copper.", power = 1.7f, gap = 0.5f, price = 2000, level = 1, head = 0xdfe4ea, trim = 0x6b4428 },
            new Pick { name = "Steel Pick", rarity = "Uncommon", line = "Sharp enough for silver.", power = 2.5f, gap = 0.45f, price = 7500, level = 4, head = 0x9aa6b4, trim = 0x2f4f86 },
            new Pick { name = "Tungsten Pick", rarity = "Rare", line = "It does not ring. It thumps, and gold gives way.", power = 3.6f, gap = 0.4f, price = 25000, level = 8, head = 0x59646e, trim = 0xd9882b },
            new Pick { name = "Diamond Pick", rarity = "Epic", line = "Cuts the sapphire the others bounce off.", power = 5, gap = 0.36f, price = 70000, level = 14, head = 0x7fe6ee, trim = 0x354a63 },
            new Pick { name = "Heartbreaker", rarity = "Legendary", line = "The only thing that opens a ruby.", power = 7.5f, gap = 0.3f, price = 135000, level = 20, head = 0xff7a2c, trim = 0x2a1410 },
        };
        public static readonly Pack[] Packs =
        {
            new Pack { name = "Small Backpack", line = "Holds 20 lumps.", holds = 20, price = 0, level = 1 },
            new Pack { name = "Medium Backpack", line = "Holds 40 lumps.", holds = 40, price = 200, level = 1 },
            new Pack { name = "Large Backpack", line = "Holds 70 lumps.", holds = 70, price = 750, level = 5 },
            new Pack { name = "Advanced Backpack", line = "Holds 110 lumps.", holds = 110, price = 2200, level = 11 },
            new Pack { name = "Deep Miner\u2019s Frame", line = "Holds 160 lumps.", holds = 160, price = 5600, level = 18 },
        };
        /// <summary>What fits into the biggest backpack. Anybody can borrow that one, so nobody can bring more than this to the Crusher.</summary>
        public static int MostLoad => Packs[Packs.Length - 1].holds;
        public static readonly Gallery[] Galleries =
        {
            new Gallery { name = "The Upper Gallery", line = "Coal and copper.", price = 0, level = 1 },
            new Gallery { name = "The Silver Drift", line = "Silver and gold.", price = 600, level = 5 },
            new Gallery { name = "The Heart", line = "Sapphire, and the ruby that grows around the Heart.", price = 3000, level = 14 },
        };
        public static readonly Finish[] Finishes =
        {
            new Finish { id = "fin_bone", name = "Old Bone", line = "Best not to ask whose.", price = 400, head = 0xe6dcc0, trim = 0x8a7a5c },
            new Finish { id = "fin_moss", name = "Overgrown", line = "It has been down there a while.", price = 700, head = 0x4f8a3a, trim = 0x39492a },
            new Finish { id = "fin_candy", name = "Candy Cane", line = "Tastes of iron.", coins = 80, head = 0xff4f7a, trim = 0xfff1f4 },
            new Finish { id = "fin_neon", name = "Exit Sign", line = "Finally, one that works.", coins = 160, head = 0x35ff9a, trim = 0x0b2a1a, glow = 0.8f },
            new Finish { id = "fin_void", name = "Behind The Glass", line = "Do not look at it for long.", coins = 240, head = 0x7a3cff, trim = 0x120a26, glow = 1 },
        };
        /// <summary>A paint as a number that fits into a byte: 0 is none.</summary>
        public static int PaintOf(string id) => string.IsNullOrEmpty(id) ? 0 : Array.FindIndex(Finishes, f => f.id == id) + 1;
        public static Finish FindFinish(string id) { foreach (Finish f in Finishes) if (f.id == id) return f; return null; }

        /// <summary>The first belongs to everybody.</summary>
        public static readonly Mate[] Mates =
        {
            new Mate { id = "mate_fall", name = "The Long Fall", line = "The king goes down, and everybody hears it." },
            new Mate { id = "mate_storm", name = "Thunderstruck", line = "Three bolts. The third one means it.", price = 900 },
            new Mate { id = "mate_frost", name = "Cold Storage", line = "First it is quiet. Then it is in pieces.", price = 1600 },
            new Mate { id = "mate_crown", name = "Coronation", line = "A crown, and far too many fireworks.", price = 3200 },
            new Mate { id = "mate_claw", name = "Under The Board", line = "Something has been waiting down there.", coins = 150 },
            new Mate { id = "mate_star", name = "Fallen Star", line = "It was only a matter of time before one landed here.", coins = 220 },
            new Mate { id = "mate_void", name = "Black Hole", line = "It takes the whole army, one by one.", coins = 300 },
        };
        /// <summary>The one the Caretaker uses when it wins.</summary>
        public const int CaretakersMate = 4;
        public static Mate FindMate(string id) { foreach (Mate m in Mates) if (m.id == id) return m; return null; }
        /// <summary>A checkmate as a number that fits into a byte: 0 is the one everybody has.</summary>
        public static int MateOf(string id) => string.IsNullOrEmpty(id) ? 0 : Math.Max(0, Array.FindIndex(Mates, m => m.id == id));

        /// <summary>Each has everything the one before it has. They work in the lobby and in the sandbox, and nowhere else.</summary>
        public static readonly ModPack[] Mods =
        {
            new ModPack { id = "mod_1", name = "Tinkerer", line = "Small changes to yourself.", coins = 400, does = new[] { "Longer arms", "Higher jumps", "Glowing trail", "Night eyes" } },
            new ModPack { id = "mod_2", name = "Trickster", line = "Everything in Tinkerer, and the air is yours.", coins = 900, does = new[] { "Steps in the air", "Moon gravity", "Sticky hands", "Extra speed" } },
            new ModPack { id = "mod_3", name = "Architect", line = "Everything in Trickster, and no limits.", coins = 1800, does = new[] { "Fly", "Grapple", "Draw in the air", "Walk through walls" } },
        };
        public static readonly CoinPack[] CoinPacks =
        {
            new CoinPack { id = "coins_250", name = "A Handful", coins = 250, steam = 1 }, new CoinPack { id = "coins_700", name = "A Pocketful", coins = 700, steam = 2 },
            new CoinPack { id = "coins_1500", name = "A Sack", coins = 1500, steam = 3 }, new CoinPack { id = "coins_4000", name = "A Cartload", coins = 4000, steam = 4 },
        };

        /// <summary>Total experience needed to reach a level.</summary>
        public static int XpFor(int level) => 120 * (level - 1) + 40 * (level - 1) * (level - 1);
        public static int LevelOf(int xp) { int l = 1; while (l < TopLevel && xp >= XpFor(l + 1)) l++; return l; }
        /// <summary>The level at which each of the three monsters is unlocked.</summary>
        public static readonly int[] BeastLevels = { 1, 10 };
        public static readonly string[] Eggs = { "gnome", "cat", "bananas", "tv", "orb0", "orb1", "orb2", "orb3" };
        public static readonly string[] Tapes = { "y0", "y1", "y2", "y3", "p0", "p1", "p2", "p3", "b0", "b1", "b2", "b3", "h0", "h1", "h2", "h3" };
        /// <summary>A colour from the paint shelf, or one that was typed on the computer (see Catalog.FurDigits).</summary>
        public static bool ValidFur(int f) => f >= 0 && f < 12 || f >= 1000 && f < 2000;
    }
}
