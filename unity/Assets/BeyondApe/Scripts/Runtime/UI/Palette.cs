using UnityEngine;

namespace BeyondApe
{
    /// <summary>The colours every screen uses.</summary>
    public static class Palette
    {
        public static readonly Color Ground = Hex(0x12130f), Card = Hex(0x1d1e18), Line = Hex(0x3a3a2d), Text = Hex(0xf3efdf), Dim = Hex(0xa9a58f), Accent = Hex(0xf0c430), Ink = Hex(0x17160d), Good = Hex(0x7fd08a), Bad = Hex(0xf0674a), Info = Hex(0x7fc4d8), Chosen = Hex(0x2a2817), Empty = Hex(0x15160f), Faint = Hex(0x45443a), Off = Hex(0x2b2c23), Amber = Hex(0xff9d1e);
        /// <summary>One colour per map: yellow, orange, pale blue.</summary>
        public static readonly Color[] Map = { Hex(0xf0c430), Hex(0xff7a33), Hex(0x63d8ea), Hex(0xa9c46c) };
        public static Color Hex(uint c, float a = 1) => new Color(((c >> 16) & 255) / 255f, ((c >> 8) & 255) / 255f, (c & 255) / 255f, a);
        /// <summary>A material colour (linear light) as a screen colour.</summary>
        public static Color Fur(int fur) { Color c = Core.Catalog.FurColor(fur) * 1.25f; c.r = Mathf.Min(1, c.r); c.g = Mathf.Min(1, c.g); c.b = Mathf.Min(1, c.b); c.a = 1; return c.gamma; }
        public static string Clock(float s) { int t = Mathf.Max(0, Mathf.CeilToInt(s)); return $"{t / 60}:{t % 60:00}"; }
    }
}
