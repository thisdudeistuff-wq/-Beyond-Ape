using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;

namespace BeyondApe.Core
{
    public enum Slot : byte { Hat, Face, Neck, Back }

    public sealed class Cosmetic
    {
        public readonly string id, name, blurb; public readonly Slot slot; public readonly int price, level;
        public Cosmetic(string id, Slot slot, string name, int price, int level, string blurb) { this.id = id; this.slot = slot; this.name = name; this.price = price; this.level = level; this.blurb = blurb; }
    }

    /// <summary>What an ape looks like: a fur colour and one item per slot.</summary>
    [Serializable]
    public struct Look : IEquatable<Look>
    {
        public int fur;
        public string hat, face, neck, back;
        public string this[Slot s]
        {
            get => (s == Slot.Hat ? hat : s == Slot.Face ? face : s == Slot.Neck ? neck : back) ?? "";
            set { if (s == Slot.Hat) hat = value; else if (s == Slot.Face) face = value; else if (s == Slot.Neck) neck = value; else back = value; }
        }
        public bool Equals(Look o) => fur == o.fur && this[Slot.Hat] == o[Slot.Hat] && this[Slot.Face] == o[Slot.Face] && this[Slot.Neck] == o[Slot.Neck] && this[Slot.Back] == o[Slot.Back];
        public override bool Equals(object o) => o is Look l && Equals(l);
        public override int GetHashCode() => fur;
        /// <summary>Somebody who got dressed in the dark: any fur, and now and then something from the shop.</summary>
        public static Look Random(Rng r) { var l = new Look { fur = r.Range(Catalog.Furs.Length) }; foreach (Cosmetic c in Catalog.Cosmetics) if (r.Next() < 0.09f && l[c.slot].Length == 0) l[c.slot] = c.id; return l; }
        /// <summary>Compact text form for the network.</summary>
        public string Pack() => $"{fur}|{hat}|{face}|{neck}|{back}";
        public static Look Unpack(string s)
        {
            string[] p = (s ?? "").Split('|'); var l = new Look { fur = p.Length > 0 && int.TryParse(p[0], out int f) ? f : 0 };
            for (int i = 0; i < 4; i++) l[(Slot)i] = p.Length > i + 1 ? p[i + 1] : "";
            return l;
        }
    }

    public sealed class MapInfo
    {
        public readonly string title, blurb, monster, scene; public readonly int minutes;
        public MapInfo(string title, string blurb, string monster, string scene, int minutes) { this.title = title; this.blurb = blurb; this.monster = monster; this.scene = scene; this.minutes = minutes; }
    }

    /// <summary>What kind of round is being played. Everything but an expedition is a hunt, in which players are the monsters.</summary>
    public enum GameMode : byte { Expedition, OnePlayer, TwoPlayers, Infection, Shapeshifter, Sandbox }
    /// <summary>What a beast can do besides grabbing people.</summary>
    public enum Power : byte { Leap, Howl, Dread, Mask }

    /// <summary>The three monsters a player can be. The ape is still in there somewhere.</summary>
    public enum BeastKind : byte { Howler, Skulk, Goliath }

    /// <summary>One of the monsters a player can be: when it is unlocked, how it moves, and what its three powers are called.</summary>
    public sealed class BeastInfo
    {
        public string name, line, strong, weak; public int level;
        public string The => "The " + name;
        /// <summary>How much bigger than an ape, how hard its arms throw it, how fast it runs when nobody is playing it, and how long a hit leaves it helpless.</summary>
        public float size, push, pace, stun;
        /// <summary>How far it throws what it has in its hands, compared to the others.</summary>
        public float throws;
        /// <summary>For Leap, Howl and Dread, in that order: what this one calls them, what they do, and seconds to wait afterwards.</summary>
        public string[] powers, does; public float[] waits;
        public string step, breath, roar, leap; public float voice;
        /// <summary>How loud it is when it moves, and from how many metres away it can be heard.</summary>
        public float loud, carry;
    }

    public sealed class ModeInfo
    {
        public readonly string title, line; public readonly string[] rules; public readonly int minutes, beasts, crowd;
        /// <param name="crowd">How many survivors there should be at least. Strays fill the empty places.</param>
        public ModeInfo(string title, string line, int minutes, int beasts, int crowd, params string[] rules) { this.title = title; this.line = line; this.minutes = minutes; this.beasts = beasts; this.crowd = crowd; this.rules = rules; }
    }

    /// <summary>Everything that is data rather than code: shop stock, fur colours, maps, tapes, levels.</summary>
    public static class Catalog
    {
        public const int MaxPlayers = 12, CodeMax = 8, NameMax = 16, EggReward = 25, AllEggsReward = 200, StartCoins = 120;
        public const string LobbyScene = "Lobby";

        public static readonly MapInfo[] Maps =
        {
            new MapInfo("The Yellow Halls", "Restore the power. Read the walls. Do not let it learn the way you run.", "The Lank", "YellowHalls", 15),
            new MapInfo("The Pipeworks", "It has no eyes. Every slap of your hands tells it where you are.", "The Hark", "Pipeworks", 15),
            new MapInfo("The Drowned Baths", "She only moves when nobody is looking. Count who is looking.", "The Bather", "DrownedBaths", 15),
        };
        /// <summary>The place to try everything out in. It is not one of the maps, so nobody can vote for it.</summary>
        public static readonly MapInfo Ground = new MapInfo("The Proving Ground", "Bring in anything. Break it. Do it again.", "Whatever you like", "Sandbox", 0);
        /// <summary>Any place a round can be in.</summary>
        public static MapInfo Place(MapId m) => (int)m < Maps.Length ? Maps[(int)m] : Ground;
        /// <summary>One for each GameMode, in the same order.</summary>
        public static readonly ModeInfo[] Modes =
        {
            new ModeInfo("Expedition", "Everyone explores together.", 15, 0, 0),
            new ModeInfo("One Player", "You against everybody.", 7, 1, 5, "One monster, at full strength", "Nobody you kill comes back", "They need amber to call the lift"),
            new ModeInfo("Two Players", "Hunt as a pair.", 7, 2, 6, "Two monsters see each other through walls", "Everyone gets one second chance", "Friends can call back the dead"),
            new ModeInfo("Infection", "Everyone you catch joins you.", 3, 1, 7, "The dead rise as monsters", "There is no lift", "They win if one lasts three minutes"),
            new ModeInfo("Shapeshifter", "Wear a friend\u2019s face.", 7, 1, 5, "You look like one of them", "Drop the disguise to kill", "Lamplight in your eyes gives you away"),
            new ModeInfo("Sandbox", "Nobody keeps score.", 0, 0, 0),
        };
        /// <summary>One for each BeastKind, in the same order. Two hunters share what one has alone, so their waits are longer.</summary>
        public static readonly BeastInfo[] Beasts =
        {
            new BeastInfo
            {
                name = "Howler", line = "It was an ape once. It remembers how to climb.", level = 1, size = 1.62f, push = 1, throws = 1.1f, pace = 1, stun = 3.6f, strong = "Good at everything", weak = "One slap makes it let go",
                powers = new[] { "Pounce", "Howl", "Lights out" }, does = new[] { "Leap at whoever you look at", "See everyone through the walls", "Kill the lamps and the lights" }, waits = new[] { 5f, 20, 34 }, step = "beast_step", breath = "beast_breath", roar = "beast_roar", leap = "leap", voice = 1, loud = 1, carry = 46,
            },
            new BeastInfo
            {
                name = "Skulk", line = "Thin, quick, and very quiet.", level = 4, size = 1.42f, push = 1.12f, throws = 1, pace = 1.1f, stun = 5.5f, strong = "Fast, and nobody hears it walk", weak = "A hit leaves it helpless for longer",
                powers = new[] { "Spring", "Vanish", "Whisper" }, does = new[] { "The longest leap of the three", "Almost invisible for six seconds", "Find the nearest ape, and let it know" }, waits = new[] { 4f, 22, 18 }, step = "skulk_step", breath = "skulk_breath", roar = "skulk_roar", leap = "skulk_leap", voice = 1.24f, loud = 0.36f, carry = 15,
            },
            new BeastInfo
            {
                name = "Goliath", line = "There is a fire where its heart was.", level = 8, size = 1.86f, push = 0.82f, throws = 1.35f, pace = 0.88f, stun = 2.6f, strong = "Takes two hits to make it let go", weak = "Slow, and heard from far away",
                powers = new[] { "Charge", "Ground slam", "Rage" }, does = new[] { "Straight ahead, very hard", "Knock down everyone close by", "Nothing can stop you for eight seconds" }, waits = new[] { 7f, 16, 36 }, step = "goliath_step", breath = "goliath_breath", roar = "goliath_roar", leap = "goliath_charge", voice = 0.78f, loud = 1.35f, carry = 68,
            },
        };
        public static BeastInfo Of(BeastKind k) => Beasts[Mathf.Min((int)k, Beasts.Length - 1)];
        public static bool Unlocked(BeastKind k, int level) => (int)k < Beasts.Length && level >= Beasts[(int)k].level;
        /// <summary>What somebody of this level may be, when this is what they asked for.</summary>
        public static BeastKind Allowed(BeastKind k, int level) => Unlocked(k, level) ? k : BeastKind.Howler;
        /// <summary>The monster that comes next, or null when there are none left to unlock.</summary>
        public static BeastInfo NextBeast(int level) { foreach (BeastInfo b in Beasts) if (b.level > level) return b; return null; }
        public const string MaskName = "Disguise";
        public static readonly string[] Difficulty = { "Uneasy", "Dreadful", "Nightmare" };
        public static readonly string[] ReportReasons = { "Harassment", "Cheating or exploiting", "Inappropriate behaviour", "Voice chat abuse", "Something else" };
        public static readonly string[] Eggs = { "gnome", "cat", "bananas", "tv", "orb0", "orb1", "orb2", "orb3" };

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

        public static readonly (string name, Color color)[] Furs =
        {
            ("Umber", new Color(0.42f, 0.27f, 0.17f)), ("Charcoal", new Color(0.13f, 0.13f, 0.14f)), ("Rust", new Color(0.62f, 0.23f, 0.08f)), ("Ash", new Color(0.55f, 0.54f, 0.52f)),
            ("Honey", new Color(0.85f, 0.55f, 0.18f)), ("Moss", new Color(0.22f, 0.36f, 0.14f)), ("Lagoon", new Color(0.06f, 0.38f, 0.46f)), ("Midnight", new Color(0.08f, 0.10f, 0.34f)),
            ("Plum", new Color(0.33f, 0.08f, 0.30f)), ("Rose", new Color(0.86f, 0.33f, 0.42f)), ("Bone", new Color(0.92f, 0.87f, 0.76f)), ("Hazard", new Color(0.95f, 0.74f, 0.03f)),
        };

        /// <summary>A colour typed on the lobby computer: red, green and blue from 0 to 9, stored as one number above every ready-made fur.</summary>
        private const int Typed = 1000;
        public static int TypedFur(int r, int g, int b) => Typed + r * 100 + g * 10 + b;
        public static bool FurDigits(int fur, out int r, out int g, out int b)
        {
            bool ok = fur >= Typed && fur < Typed * 2; r = ok ? fur / 100 % 10 : 0; g = ok ? fur / 10 % 10 : 0; b = ok ? fur % 10 : 0; return ok;
        }
        /// <summary>Linear colour of any fur. Even 000 keeps a little light, so a black ape still has a shape.</summary>
        public static Color FurColor(int fur)
        {
            if (!FurDigits(fur, out int r, out int g, out int b)) return Furs[fur >= 0 && fur < Furs.Length ? fur : 0].color;
            float K(int v) => 0.02f + 0.9f * Mathf.Pow(v / 9f, 2.2f);
            return new Color(K(r), K(g), K(b));
        }
        /// <summary>The typed colour closest to any fur, so the computer can start from what the player is wearing.</summary>
        public static void NearestDigits(int fur, int[] rgb)
        {
            if (FurDigits(fur, out rgb[0], out rgb[1], out rgb[2])) return;
            Color c = FurColor(fur);
            for (int i = 0; i < 3; i++) rgb[i] = Mathf.Clamp(Mathf.RoundToInt(9 * Mathf.Pow(Mathf.Max(0, c[i] - 0.02f) / 0.9f, 1 / 2.2f)), 0, 9);
        }
        public static bool ValidFur(int f) => (f >= 0 && f < Furs.Length) || FurDigits(f, out _, out _, out _);

        /// <summary>Total experience needed to reach a level.</summary>
        public static int XpFor(int level) => Mathf.RoundToInt(120 * (level - 1) + 40 * (level - 1) * (level - 1));
        public static int LevelOf(int xp) { int l = 1; while (l < 99 && xp >= XpFor(l + 1)) l++; return l; }

        public struct Tape { public string id, title, text; public MapId map; }
        public static readonly Tape[] Tapes =
        {
            T("y0", MapId.Yellow, "Tape 1: The First Door", "I counted the lights on the way in. Two hundred and six. On the way back there were two hundred and seven."),
            T("y1", MapId.Yellow, "Tape 2: Wallpaper", "The pattern repeats every twenty centimetres except behind you. Do not check."),
            T("y2", MapId.Yellow, "Tape 3: It Peeks", "It stands very straight when it thinks you have not noticed. If you look, it leaves. The third time, it does not leave."),
            T("y3", MapId.Yellow, "Tape 4: Climbing", "It hates the shelves in the Well. It can reach most of them. Most."),
            T("p0", MapId.Pipes, "Tape 5: Quiet Hands", "Put your palms down slowly. The Hark hears a slap from three rooms away and a whisper from one."),
            T("p1", MapId.Pipes, "Tape 6: Order of Operations", "Red, or was it blue? The board knows. The board always knows. Read it before you touch the wheels."),
            T("p2", MapId.Pipes, "Tape 7: Bottles", "Glass is the only thing down here on our side. Throw it far, then go the other way."),
            T("p3", MapId.Pipes, "Tape 8: Steam", "It cannot hear in the steam. Neither can you."),
            T("b0", MapId.Baths, "Tape 9: Opening Hours", "The Baths have been closed since before they were built. The water is still warm."),
            T("b1", MapId.Baths, "Tape 10: Blinking", "We took turns. One watches, two walk. It worked until someone wanted to see what we were all looking at."),
            T("b2", MapId.Baths, "Tape 11: Four Notes", "The floor sings four notes. Sing them back. The drain listens better than we do."),
            T("b3", MapId.Baths, "Tape 12: The Canopy", "If you hear birds, follow them. There is a tree at the top of all this. I left you a banana."),
        };
        private static Tape T(string id, MapId map, string title, string text) => new Tape { id = id, map = map, title = title, text = text };

        /// <summary>Take off anything the player does not own.</summary>
        public static Look Sanitize(Look l, ICollection<string> owned)
        {
            var o = new Look { fur = ValidFur(l.fur) ? l.fur : 0 };
            for (int i = 0; i < 4; i++) { string id = l[(Slot)i]; Cosmetic c = Find(id); o[(Slot)i] = c != null && c.slot == (Slot)i && owned.Contains(id) ? id : ""; }
            return o;
        }
    }

    /// <summary>Cleans whatever players type before anybody else sees it.</summary>
    public static class Words
    {
        private static readonly Regex Bad = new Regex(@"(n[i1!]gg|f[a@]gg?[o0]t|k[i1]ke|sp[i1]c\b|ch[i1]nk|tr[a@]nny|r[e3]t[a@]rd|n[a@]z[i1]|h[i1]tl[e3]r|r[a@]p[e3]|c[u]nt|f[u]ck|sh[i1]t|b[i1]tch|wh[o0]re|p[e3]d[o0])", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        private const string CodeLetters = "ABCDEFGHJKMNPQRSTUVWXYZ23456789";

        public static bool Rude(string s) => Bad.IsMatch(Regex.Replace(s ?? "", @"[ _.\-]", ""));

        /// <summary>Lobby codes are 3 to 8 letters or digits.</summary>
        public static string Code(string s)
        {
            var b = new StringBuilder();
            foreach (char c in (s ?? "").ToUpperInvariant()) if (((c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9')) && b.Length < Catalog.CodeMax) b.Append(c);
            return b.ToString();
        }
        public static bool CodeAllowed(string code) => code.Length >= 3 && !Bad.IsMatch(code);

        /// <summary>A tidy name, or null when it is empty or rude.</summary>
        public static string Name(string s)
        {
            string n; try { n = (s ?? "").Normalize(NormalizationForm.FormKC); } catch (ArgumentException) { return null; }
            n = Regex.Replace(n, @"[^\p{L}\p{N} _.\-]", ""); n = Regex.Replace(n, @"\s+", " ").Trim();
            if (n.Length > Catalog.NameMax) n = n.Substring(0, Catalog.NameMax).Trim();
            return n.Length == 0 || Rude(n) ? null : n;
        }
        public static string NewCode(Rng r, int n = 4)
        {
            for (;;) { var b = new StringBuilder(); for (int i = 0; i < n; i++) b.Append(CodeLetters[r.Range(CodeLetters.Length)]); string c = b.ToString(); if (CodeAllowed(c)) return c; }
        }
        public static string NewName(Rng r) => "Ape" + (100 + r.Range(900));
    }
}
