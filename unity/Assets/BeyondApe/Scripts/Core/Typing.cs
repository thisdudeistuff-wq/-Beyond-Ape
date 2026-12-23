using System;

namespace BeyondApe.Core
{
    public enum TypingPage : byte { Name, Color, Code }
    public enum Tone : byte { Dim, Good, Bad }

    /// <summary>What the lobby computer can ask the game to do.</summary>
    public interface ITypingHost
    {
        bool Online { get; }
        string OfflineReason { get; }
        void SetName(string name);
        void SetFur(int fur);
        void JoinCode(string code);
        void JoinPublic();
    }

    /// <summary>
    /// The lobby computer without its body: what has been typed, what it says back, and what it asks for.
    /// Keys are single characters, or NAME, COLOR, CODE, PUBLIC, DELETE, CLEAR, ENTER, SPACE.
    /// </summary>
    public sealed class Typing
    {
        private static readonly string[] Ask = { "Type your name, then press ENTER.", "Press a number from 0 to 9 for each color.", "Type a code, then press ENTER." };

        public TypingPage page = TypingPage.Name;
        public string name = "", code = "";
        public readonly int[] rgb = new int[3];
        public int row;
        public string note = Ask[0];
        public Tone tone = Tone.Dim;
        public bool edited;
        public event Action Changed;

        private readonly ITypingHost host;
        private string wantName, wantCode;
        private bool wantAny;

        public Typing(ITypingHost host) { this.host = host; }

        private void Say(string t, Tone k = Tone.Dim) { note = t; tone = k; Changed?.Invoke(); }
        public void Open(TypingPage p) { page = p; row = 0; Say(Ask[(int)p]); }

        /// <summary>Set one colour channel straight from the screen.</summary>
        public void Channel(int i, int v) { rgb[i] = v; row = i; host.SetFur(Catalog.TypedFur(rgb[0], rgb[1], rgb[2])); Say("That\u2019s you now. Look at your hands.", Tone.Good); }

        public void Press(string k)
        {
            wantAny = false;
            switch (k)
            {
                case "NAME": Open(TypingPage.Name); return;
                case "COLOR": Open(TypingPage.Color); return;
                case "CODE": Open(TypingPage.Code); return;
                case "PUBLIC":
                    Open(TypingPage.Code);
                    if (!host.Online) { Say(host.OfflineReason, Tone.Bad); return; }
                    wantAny = true; Say("Looking for an open lobby."); host.JoinPublic(); return;
            }
            if (page == TypingPage.Color) { Color(k); return; }
            bool isName = page == TypingPage.Name; int max = isName ? Catalog.NameMax : Catalog.CodeMax; string v = isName ? name : code;
            if (k == "ENTER") { if (isName) SaveName(); else Join(); return; }
            if (k == "DELETE") v = v.Length > 0 ? v.Substring(0, v.Length - 1) : v;
            else if (k == "CLEAR") v = "";
            else
            {
                char c = k == "SPACE" ? ' ' : k[0];
                if (!isName && !((c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9'))) { Say("Codes use letters and numbers only."); return; }
                if (c == ' ' && (v.Length == 0 || v.EndsWith(" ", StringComparison.Ordinal))) return;
                if (v.Length >= max) { Say($"That\u2019s the most that fits: {max} characters."); return; }
                v += c;
            }
            if (isName) { name = v; edited = true; } else code = v;
            Say(Ask[(int)page]);
        }

        private void Color(string k)
        {
            if (k.Length == 1 && k[0] >= '0' && k[0] <= '9') { int i = row; Channel(i, k[0] - '0'); row = (i + 1) % 3; Changed?.Invoke(); }
            else if (k == "DELETE") { row = (row + 2) % 3; Changed?.Invoke(); }
            else if (k == "ENTER" || k == "SPACE") { row = (row + 1) % 3; Changed?.Invoke(); }
            else if (k == "CLEAR") { rgb[0] = rgb[1] = rgb[2] = 0; Channel(0, 0); }
            else { int i = "RGB".IndexOf(k, StringComparison.Ordinal); if (i >= 0) { row = i; Changed?.Invoke(); } else Say(Ask[1]); }
        }

        private void SaveName()
        {
            string v = name.Trim(); if (v.Length == 0) { Say("Type a name first.", Tone.Bad); return; }
            wantName = v; edited = false; Say("Saving."); host.SetName(v);
        }

        private void Join()
        {
            string c = Words.Code(code); if (c.Length < 3) { Say("Codes have at least 3 letters or numbers.", Tone.Bad); return; }
            if (!Words.CodeAllowed(c)) { Say("That code isn\u2019t allowed. Try another.", Tone.Bad); return; }
            if (!host.Online) { Say(host.OfflineReason, Tone.Bad); return; }
            wantCode = c; Say($"Going to {c}."); host.JoinCode(c);
        }

        /// <summary>The profile was saved, perhaps with a different name than asked for.</summary>
        public void Profile(string savedName, int fur)
        {
            Catalog.NearestDigits(fur, rgb);
            if (wantName != null)
            {
                bool ok = savedName == wantName; wantName = null; name = savedName;
                Say(ok ? $"Saved. You\u2019re {savedName} now." : "That name isn\u2019t allowed. Try another.", ok ? Tone.Good : Tone.Bad);
            }
            else { if (!edited) name = savedName; Changed?.Invoke(); }
        }

        /// <summary>The player is in this lobby now.</summary>
        public void Room(string roomCode, bool isPublic, int count)
        {
            if (wantAny) { if (isPublic && page == TypingPage.Code) { wantAny = false; Say($"You\u2019re in {roomCode}, a public lobby.", Tone.Good); } return; }
            if (wantCode == null || roomCode != wantCode) return;
            wantCode = null; code = ""; Say(count > 1 ? $"You\u2019re in {roomCode}." : $"You opened {roomCode}. Friends can type it too.", Tone.Good);
        }

        /// <summary>The lobby could not be joined.</summary>
        public void Refused(string msg) { if (wantCode == null && !wantAny) return; wantCode = null; wantAny = false; Say(msg, Tone.Bad); }
    }
}
