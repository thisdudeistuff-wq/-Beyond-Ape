using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;

namespace BeyondApe.Core
{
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

    /// <summary>What kind of round is being played. In a hunt some of the players are the monsters; in a party game nobody is.</summary>
    public enum GameMode : byte { Expedition, OnePlayer, TwoPlayers, Infection, Shapeshifter, Sandbox, /* the party games */ SimonSays, RedLight, Lava, HotPotato, /* a lobby of its own, where those are voted on */ PartyRoom, /* and the lobby where a hunt is voted on */ NightHouse }

    /// <summary>The three monsters a player can be. The ape is still in there somewhere.</summary>
    public enum BeastKind : byte { Howler, Skulk }

    /// <summary>One of the monsters a player can be: when it is unlocked, how it moves, and what it does to people.</summary>
    public sealed class BeastInfo
    {
        public string name, line, strong, weak; public int level;
        public string The => "The " + name;
        /// <summary>How much bigger than an ape, how hard its arms throw it, and how fast it runs when nobody is playing it.</summary>
        public float size, push, pace;
        /// <summary>How far it throws what it has in its hands, compared to the others.</summary>
        public float throws;
        /// <summary>What a punch on the chest takes out of a hundred, how fast it sends them flying, and seconds until the next one.</summary>
        public float punch, knock, recover;
        /// <summary>How quickly a door gives way to it, compared to the others.</summary>
        public float smash = 1;
        /// <summary>What it carries, and what a cut on the chest takes.</summary>
        public Arms arms; public float edge;
        /// <summary>The three things worth knowing about playing it, and how each is done.</summary>
        public string[] moves, how;
        public string step, breath, roar; public float voice;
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
        public const int MaxPlayers = 12, CodeMax = Wares.CodeMax, NameMax = Wares.NameMax, EggReward = Wares.EggAmber, AllEggsReward = Wares.AllEggsAmber;
        public const string LobbyScene = "Lobby";

        public static readonly MapInfo[] Maps =
        {
            new MapInfo("The Yellow Halls", "Restore the power. Read the walls. Do not let it learn the way you run.", "The Lank", "YellowHalls", 15),
            new MapInfo("The Pipeworks", "It has no eyes. Every slap of your hands tells it where you are.", "The Hark", "Pipeworks", 15),
            new MapInfo("The Drowned Baths", "She only moves when nobody is looking. Count who is looking.", "The Bather", "DrownedBaths", 15),
            new MapInfo("The Hollow Harvest", "Out in the corn, in the fog. It comes to the light. You will want to leave yours on.", "The Husk", "HollowHarvest", 15),
        };
        /// <summary>The same places as <see cref="Maps"/>, in the same order, by their number.</summary>
        public static readonly MapId[] Trips = { MapId.Yellow, MapId.Pipes, MapId.Baths, MapId.Harvest };
        /// <summary>Which of the horror maps this is, or -1.</summary>
        public static int TripOf(MapId m) => Array.IndexOf(Trips, m);
        /// <summary>The place to try everything out in. It is not one of the maps, so nobody can vote for it.</summary>
        public static readonly MapInfo Ground = new MapInfo("The Proving Ground", "Bring in anything. Break it. Do it again.", "Whatever you like", "Sandbox", 0);
        /// <summary>The big one, indoors and out. It was made for Be the Monster and is only ever played there.</summary>
        public static readonly MapInfo Park = new MapInfo("The Sanctuary", "They were safe here once. Slam the doors, cut the lights, and listen to the trees.", "You", "Sanctuary", 0);
        /// <summary>The other lobby: people meet there to vote for a party game, and come back to it afterwards.</summary>
        public static readonly MapInfo Hall = new MapInfo("The Party Room", "Somebody booked it for a birthday. Nobody ever came to clear it away.", "Simon", "PartyRoom", 0);
        /// <summary>The lobby of Be the Monster: people vote there for a map and a kind of hunt, and then it is drawn who the monster is.</summary>
        public static readonly MapInfo Lair = new MapInfo("The Night House", "Where the zoo kept what nobody was meant to see. One of the cages is open.", "One of you", "NightHouse", 0);
        /// <summary>Every party game has a place of its own, made for it and used for nothing else. In the order of <see cref="PartyGames"/>.</summary>
        public static readonly MapInfo[] Arenas =
        {
            new MapInfo("Studio Nine", "A quiz show that never went off the air. The audience is very quiet.", "Simon", "SimonSays", 0),
            new MapInfo("Mother's Field", "The sky is painted on. The sand is real. She hears nothing, but she sees everything that moves.", "The Bather", "RedLight", 0),
            new MapInfo("The Crater", "Stairs of stone around a floor that will not stay down.", "The floor", "FloorIsLava", 0),
            new MapInfo("The Hot Potato Diner", "Open all night. Mind what is on the menu.", "Whoever has it", "HotPotato", 0),
        };
        /// <summary>The place a party game is played in.</summary>
        public static MapId ArenaOf(GameMode g) => (MapId)((int)MapId.Simon + Mathf.Clamp(g - GameMode.SimonSays, 0, Arenas.Length - 1));
        /// <summary>Which party game a scene belongs to, or -1.</summary>
        public static int ArenaAt(string scene) => Array.FindIndex(Arenas, a => a.scene == scene);
        /// <summary>Where a hunt can be, the one that was made for it first.</summary>
        public static readonly MapId[] Hunts = { MapId.Sanctuary, MapId.Yellow, MapId.Pipes, MapId.Baths };
        /// <summary>The four kinds of hunt, in the order they are voted on.</summary>
        public static readonly GameMode[] HuntModes = { GameMode.OnePlayer, GameMode.TwoPlayers, GameMode.Infection, GameMode.Shapeshifter };
        /// <summary>Any place a round can be in.</summary>
        public static MapInfo Place(MapId m) => TripOf(m) >= 0 ? Maps[TripOf(m)] : m == MapId.Sanctuary ? Park : m == MapId.Party ? Hall : m == MapId.Night ? Lair : m >= MapId.Simon && (int)m - (int)MapId.Simon < Arenas.Length ? Arenas[(int)m - (int)MapId.Simon] : Ground;
        /// <summary>Does this kind of round go with this place? Nobody explores the Sanctuary, the sandbox is only a sandbox, and every party game has its own.</summary>
        public static bool Fits(GameMode g, MapId m) => g == GameMode.PartyRoom ? m == MapId.Party : g == GameMode.NightHouse ? m == MapId.Night : g == GameMode.Sandbox ? m == MapId.Sandbox : Party(g) ? m == ArenaOf(g) : g == GameMode.Expedition ? TripOf(m) >= 0 : Array.IndexOf(Hunts, m) >= 0;
        /// <summary>One of the party games: played for fun, each in its own place, with a winner at the end.</summary>
        public static bool Party(GameMode g) => g >= GameMode.SimonSays && g <= GameMode.HotPotato;
        /// <summary>The three kinds of lobby, where nothing is being played yet: the Canopy, the Party Room, and the Night House.</summary>
        public static bool Resting(GameMode g) => g == GameMode.Expedition || g == GameMode.PartyRoom || g == GameMode.NightHouse;
        /// <summary>The kind of lobby people go back to when a round of this kind is over.</summary>
        public static GameMode Home(GameMode g) => Party(g) || g == GameMode.PartyRoom ? GameMode.PartyRoom : Hunting(g) || g == GameMode.NightHouse ? GameMode.NightHouse : GameMode.Expedition;
        public static string HomeScene(GameMode g) => Home(g) == GameMode.PartyRoom ? Hall.scene : Home(g) == GameMode.NightHouse ? Lair.scene : LobbyScene;
        public static bool IsHome(string scene) => scene == LobbyScene || scene == Hall.scene || scene == Lair.scene;
        /// <summary>Be the Monster, in one of its four kinds.</summary>
        public static bool Hunting(GameMode g) => g >= GameMode.OnePlayer && g <= GameMode.Shapeshifter;
        public static readonly GameMode[] PartyGames = { GameMode.SimonSays, GameMode.RedLight, GameMode.Lava, GameMode.HotPotato };
        /// <summary>One for each GameMode, in the same order.</summary>
        public static readonly ModeInfo[] Modes =
        {
            new ModeInfo("Expedition", "Everyone explores together.", 15, 0, 0),
            new ModeInfo("One Player", "You against everybody.", 7, 1, 5, "One monster, at full strength", "Nobody you kill comes back", "They need amber to call the lift"),
            new ModeInfo("Two Players", "Hunt as a pair.", 7, 2, 6, "Two monsters see each other through walls", "Nobody gets a second chance", "Nobody gets out of their hands"),
            new ModeInfo("Infection", "Everyone you catch joins you.", 3, 1, 7, "The dead rise as monsters", "There is no lift", "They win if one lasts three minutes"),
            new ModeInfo("Shapeshifter", "Wear a friend\u2019s face.", 7, 1, 5, "You look like one of them", "Drop the disguise to kill", "A lamp held on your eyes burns it off"),
            new ModeInfo("Sandbox", "Nobody keeps score.", 0, 0, 0),
            new ModeInfo("Simon Says", "Do what Simon says. Only when Simon says it.", 6, 0, 6, "He tells you what to do", "Never move unless he says \u201cSimon says\u201d", "Three mistakes and he comes over"),
            new ModeInfo("Red Light, Green Light", "Go when her back is turned. Stop before she looks.", 4, 0, 8, "On green, swing for the far line", "On red, do not move at all", "Get caught three times and she takes you"),
            new ModeInfo("The Floor Is Lava", "Climb. It gets higher every time.", 6, 0, 6, "Get off the floor before it rises", "Come down to the ring in between", "In the end only the tallest pillars are left"),
            new ModeInfo("Hot Potato", "It is ticking. Give it to somebody else.", 6, 0, 6, "Touch somebody to pass it on", "It cannot come straight back", "Do not be holding it when it goes off"),
            new ModeInfo("Party Room", "Everybody votes. Then everybody plays.", 0, 0, 0),
            new ModeInfo("The Night House", "Everybody votes. Then it picks one of you.", 0, 0, 0),
        };
        /// <summary>One for each BeastKind, in the same order.</summary>
        public static readonly BeastInfo[] Beasts =
        {
            new BeastInfo
            {
                name = "Howler", line = "It was an ape once. It remembers how to climb.", level = 1, size = 1.62f, push = 1, throws = 1.2f, pace = 1, punch = 32, knock = 4.4f, recover = 0.42f, strong = "Strong hands and a hard punch", weak = "Has to get close to hurt anyone",
                moves = new[] { "Grab", "Throw", "Punch" }, how = new[] { "Touch them and squeeze the grip", "Swing and let go of the grip", "Hold the trigger and hit" }, step = "beast_step", breath = "beast_breath", roar = "beast_roar", voice = 1, loud = 1, carry = 46,
            },
            new BeastInfo
            {
                name = "Skulk", line = "Thin, quick, and one arm ends in steel.", level = 10, size = 1.42f, push = 1.12f, throws = 0.85f, pace = 1.1f, punch = 14, knock = 2.8f, recover = 0.34f, smash = 0.8f, arms = Arms.Blade, edge = 46, strong = "Its right arm is a sword, and nobody hears it walk", weak = "Only one hand to grab with",
                moves = new[] { "Cut", "Stab", "Grab" }, how = new[] { "Swing your right arm at them", "Push it straight in, point first", "With your left hand. Then cut" }, step = "skulk_step", breath = "skulk_breath", roar = "skulk_roar", voice = 1.24f, loud = 0.36f, carry = 15,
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
        public static string[] Eggs => Wares.Eggs;

        public static Cosmetic[] Cosmetics => Wares.Cosmetics;
        public static Cosmetic Find(string id) => Wares.Find(id);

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
        public static int XpFor(int level) => Wares.XpFor(level);
        public static int LevelOf(int xp) => Wares.LevelOf(xp);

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
            T("h0", MapId.Harvest, "Tape 13: Counting Them", "There were eleven scarecrows when we got here. I counted again after supper. Eleven scarecrows. Twelve posts."),
            T("h1", MapId.Harvest, "Tape 14: Moths", "It is not you that it wants, it is the lamp. Put it out and stand still. Then put it out of your mind that you heard the corn move."),
            T("h2", MapId.Harvest, "Tape 15: The Bells", "Two bells, and both at once. My brother took the mill. I heard his. I hope he heard mine."),
            T("h3", MapId.Harvest, "Tape 16: Straw", "I hit it and it came apart in my hands. Straw, all of it. So what was screaming?"),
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
}
