using System;
using System.Collections.Generic;
using BeyondApe.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BeyondApe
{
    /// <summary>One player on the scoreboard: who, what they are up to, and the chances they have left.</summary>
    [Serializable] public sealed class ContestLine { public GameObject row; public Image back; public TMP_Text name, state; public Image[] pips = new Image[3]; }

    /// <summary>The scoreboard of a party game. Two of them hang in every place one is played in.</summary>
    public sealed class ContestBoard : Panel
    {
        public TMP_Text title, now, clock, rules; public ContestLine[] lines = new ContestLine[12]; private readonly List<PlayerRow> l = new List<PlayerRow>();
        protected override float Every => 0.25f;
        protected override void Draw()
        {
            RoomState r = Room; if (!r || !r.Info.Party) return; ModeInfo m = Catalog.Modes[(int)r.Info.mode]; bool on = ContestStage.Running; ContestNet n = ContestStage.News; string c = "", w = on ? ContestStage.Line(out c, out bool _) : "Waiting for players"; if (!on && r.Info.phase == Phase.Gather) c = Mathf.Max(0, r.Info.count).ToString();
            Put(title, m.title + (on && n.rounds > 0 && n.round > 0 ? $"  {n.round} of {n.rounds}" : on && n.round > 0 && r.Info.mode == GameMode.HotPotato ? $"  Round {n.round}" : "")); Put(now, w); Put(clock, c); Put(rules, string.Join(". ", m.rules) + ".");
            l.Clear(); for (int i = 0; i < r.Count; i++) l.Add(r.Row(i)); l.Sort((a, b) => a.seat - b.seat); int me = r.MySeat, most = r.Info.mode == GameMode.HotPotato ? 2 : 3;
            for (int i = 0; i < lines.Length; i++)
            {
                ContestLine q = lines[i]; bool there = i < l.Count; if (q.row.activeSelf != there) q.row.SetActive(there); if (!there) continue; PlayerRow p = l[i]; int have = on ? n.Chances(p.seat) : most; bool safe = on && n.Home(p.seat), out_ = on && !safe && have == 0; q.back.color = p.seat == me ? Palette.Hex(0x2c2a19) : Palette.Card; Put(q.name, p.name.ToString()); q.name.color = out_ ? Palette.Dim : Palette.Text; string s = ContestStage.State(p.seat); Put(q.state, s); q.state.color = out_ ? Palette.Bad : safe || s == "Did it" ? Palette.Good : s == "Has it" ? Palette.Bad : Palette.Dim;
                for (int k = 0; k < q.pips.Length; k++) q.pips[k].color = k < have ? Palette.Accent : new Color(1, 1, 1, k < most ? 0.10f : 0);
            }
        }
    }
}
