using System;
using System.Collections.Generic;
using BeyondApe.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BeyondApe
{
    [Serializable] public sealed class ModeCard { public UiButton card; public TMP_Text title, line, crowd; public TMP_Text[] rules = new TMP_Text[3]; }

    /// <summary>
    /// Be the Monster, in the Den: choose how to hunt, choose where, and go. A hunt gets a lobby of its own, so nobody here is dragged along,
    /// and anybody here can follow.
    /// </summary>
    public sealed class HuntScreen : Panel
    {
        public GameObject modePage, mapPage, busyPage; public TMP_Text step, busyText; public ModeCard[] modes = new ModeCard[4];
        [Header("Where")] public UiButton[] maps = new UiButton[3]; public TMP_Text chosen, chosenLine, note; public UiButton[] levels = new UiButton[3]; public UiButton back, hunt, survive;
        [Header("Somebody else's hunt")] public GameObject other; public TMP_Text otherText; public UiButton join;
        private int mode, map = -1, level = 1; private string code = ""; private float look;
        /// <summary>Somebody has chosen a mode and is looking at maps.</summary>
        public bool Choosing => mode > 0;

        private void Awake()
        {
            for (int i = 0; i < modes.Length; i++)
            {
                int k = i + 1; ModeInfo m = Catalog.Modes[k]; ModeCard c = modes[i]; c.title.text = m.title; c.line.text = m.line; c.crowd.text = $"{(m.beasts == 1 ? "1 monster" : m.beasts + " monsters")}, {m.minutes} minutes"; for (int j = 0; j < c.rules.Length; j++) c.rules[j].text = m.rules[j]; c.card.Clicked += () => { mode = k; map = -1; Sound.Play("den_pick", transform.position, 0.7f); Dirty(); };
            }
            for (int i = 0; i < maps.Length; i++) { int k = i; maps[i].Clicked += () => { map = k; Dirty(); }; } for (int i = 0; i < levels.Length; i++) { int k = i; levels[i].Text = Catalog.Difficulty[i]; levels[i].Clicked += () => { level = k; Dirty(); }; }
            back.Clicked += () => { mode = 0; Dirty(); }; hunt.Clicked += () => Go(true); survive.Clicked += () => Go(false); join.Clicked += () => { if (code.Length > 0) Session.Instance.Hunt(code, false); };
        }
        private void Go(bool beast)
        {
            Session s = Session.Instance; if (!s || s.Busy || mode == 0 || beast && map < 0) return; Sound.Ui(beast ? "role_beast" : "depart", 0.8f); s.Hunt(new HuntPlan { mode = (GameMode)mode, map = map < 0 ? (MapId)UnityEngine.Random.Range(0, 3) : (MapId)map, difficulty = (byte)level }, beast);
        }
        protected override float Every => 1;
        protected override void Draw()
        {
            Session s = Session.Instance; RoomState r = Room; if (!s || !r) return; bool busy = s.Busy; if (!busy && Time.time > look) { look = Time.time + 14; s.Look(); }
            busyPage.SetActive(busy); modePage.SetActive(!busy && mode == 0); mapPage.SetActive(!busy && mode > 0); Put(step, busy ? "Opening the way" : mode == 0 ? "1. How do you hunt?" : "2. Where do you hunt?"); if (busy) Put(busyText, mode > 0 && map >= 0 ? $"{Catalog.Modes[mode].title}, {Catalog.Maps[map].title}" : "Finding a hunt");
            if (mode > 0) { Put(chosen, Catalog.Modes[mode].title); Put(chosenLine, Catalog.Modes[mode].line); for (int i = 0; i < maps.Length; i++) maps[i].Chosen = i == map; for (int i = 0; i < levels.Length; i++) levels[i].Chosen = i == level; hunt.Usable = map >= 0; hunt.Text = map >= 0 ? "Become the monster" : "Choose a map"; Put(note, "You get a lobby of your own. Friends here can follow, and strays fill the empty places."); }
            code = ""; string what = ""; if (r.Hunt.HasValue && Time.realtimeSinceStartup < r.Hunt.Value.until) { var h = r.Hunt.Value; code = h.code; what = $"{h.who} is hunting: {Catalog.Modes[(int)h.mode].title}, {Catalog.Maps[(int)h.map].title}"; } else foreach (OpenLobby l in s.Lobbies) if (l.mode != GameMode.Expedition && !l.busy && l.count < Catalog.MaxPlayers) { code = l.code; what = $"A hunt is waiting: {Catalog.Modes[(int)l.mode].title}, {Catalog.Maps[(int)l.map].title}"; break; }
            other.SetActive(code.Length > 0 && !busy); Put(otherText, what);
        }
    }
}
