using System;
using BeyondApe.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BeyondApe
{
    /// <summary>One game on the board: its name, how many want it, and a bar as long as its share.</summary>
    [Serializable] public sealed class HallLine { public Image back; public TMP_Text name, votes; public RectTransform bar; }

    /// <summary>The board over the stage of the Party Room: how the vote stands, how long it still takes, how hard the game will be, and the code of this lobby.</summary>
    public sealed class HallBoard : Panel
    {
        public TMP_Text title, now, clock, code; public HallLine[] lines = new HallLine[4]; public UiButton[] levels = new UiButton[3];
        private void Awake() { for (int i = 0; i < lines.Length; i++) lines[i].name.text = Catalog.Modes[(int)Catalog.PartyGames[i]].title; for (int i = 0; i < levels.Length; i++) { byte k = (byte)(i + 1); levels[i].Clicked += () => { if (Room) Room.VoteRpc(0, k); }; } }
        protected override float Every => 0.5f;
        protected override void Draw()
        {
            RoomState r = Room; if (!r) return; RoomInfo q = r.Info; bool voting = q.Hall && q.phase == Phase.Vote, set = q.phase is Phase.Countdown or Phase.Gather && q.Party; r.Me(out PlayerRow me); int most = 1; for (int i = 0; i < lines.Length; i++) most = Mathf.Max(most, r.mapVotes[i]);
            Put(title, set ? Catalog.Modes[(int)q.mode].title : voting ? "Vote for a game" : "What do we play?"); Put(clock, voting || set ? Mathf.Max(0, q.count).ToString() : ""); clock.color = q.count <= 5 ? Palette.Bad : Palette.Accent;
            Put(now, set ? $"{Catalog.Difficulty[Mathf.Min(q.difficulty, 2)]}. Here we go." : voting ? me.mapVote == 0 ? $"{r.Voted} of {r.Count} voted. Go to a machine and press its button." : $"{r.Voted} of {r.Count} voted. You can still change your mind." : "Press the button on one of the four machines. The first vote starts the clock.");
            for (int i = 0; i < lines.Length; i++) { bool on = set && Catalog.PartyGames[i] == q.mode; int n = r.mapVotes[i]; lines[i].back.color = on ? Palette.Hex(0x4a3a12) : me.mapVote == i + 1 ? Palette.Hex(0x2c2a19) : Palette.Card; Put(lines[i].votes, n == 0 ? "" : n.ToString()); lines[i].bar.anchorMax = new Vector2(Mathf.Max(0.004f, on && n == 0 ? 1 : n / (float)most), 1); lines[i].name.color = on || n > 0 ? Palette.Text : Palette.Dim; }
            for (int i = 0; i < levels.Length; i++) { int n = r.levelVotes[i]; levels[i].Usable = voting; levels[i].Chosen = set ? q.difficulty == i : me.levelVote == i + 1; levels[i].Sub = n > 0 ? n == 1 ? "1 vote" : n + " votes" : i == 0 ? "Gentle" : i == 1 ? "As it should be" : "You asked for it"; }
            Put(code, $"This Party Room\u2019s code is {q.code}. {(q.open ? "Anyone can join." : "Private: friends need the code.")}");
        }
    }
}
