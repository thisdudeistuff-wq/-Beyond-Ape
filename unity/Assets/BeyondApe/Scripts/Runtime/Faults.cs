using System.Collections.Generic;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>Remembers the last few different errors Unity reported, so that a report from a player can include them.</summary>
    public static class Faults
    {
        private const int Most = 6;
        private static readonly List<string> list = new List<string>();
        public static string Text => list.Count == 0 ? "none" : string.Join(" | ", list);

        public static void Watch(bool on) { Application.logMessageReceived -= Seen; if (on) { list.Clear(); Application.logMessageReceived += Seen; } }
        private static void Seen(string text, string stack, LogType type)
        {
            if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert || string.IsNullOrEmpty(text)) return;
            string where = string.IsNullOrEmpty(stack) ? "" : stack.Split('\n')[0].Trim(), s = text.Split('\n')[0].Trim(); if (s.Length > 220) s = s.Substring(0, 220); if (where.Length > 0 && where.Length < 160) s += " at " + where;
            if (list.Contains(s)) return; list.Add(s); if (list.Count > Most) list.RemoveAt(1); // the first one is usually the cause of the rest
        }
    }
}
