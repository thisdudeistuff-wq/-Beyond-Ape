using System;
using System.Collections.Generic;
using BeyondApe.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BeyondApe
{
    [Serializable] public sealed class ModeCard { public UiButton card; public TMP_Text title, line, crowd; public TMP_Text[] rules = new TMP_Text[3]; }
    [Serializable] public sealed class BeastCard { public UiButton card; public Image picture; public TMP_Text title, line, strong, weak, needs; public TMP_Text[] moves = new TMP_Text[3], does = new TMP_Text[3]; public GameObject locked; [Tooltip("Hidden while it is locked.")] public CanvasGroup facts; }

    /// <summary>
    /// Be the Monster, in the Den: choose how to hunt, which of the two monsters to be, and where, and go. The whole lobby comes along and keeps its code.
    /// A guest in a lobby that is open to everybody goes alone, and anybody there can follow.
    /// </summary>
    public sealed class HuntScreen : Panel
    {
        public GameObject modePage, beastPage, mapPage, busyPage; public TMP_Text step, busyText; public ModeCard[] modes = new ModeCard[4];
        [Header("Who")] public BeastCard[] beasts = new BeastCard[2]; public UiButton beastBack; public TMP_Text level, next; public RectTransform xp; public Image chosenPicture; public Sprite[] faces = new Sprite[2];
        [Header("Where")] [Tooltip("In the order of Catalog.Hunts.")] public UiButton[] maps = new UiButton[4]; public TMP_Text chosen, chosenLine, note; public UiButton[] levels = new UiButton[3]; public UiButton back, hunt, survive;
        [Header("Somebody else's hunt")] public GameObject other; public TMP_Text otherText; public UiButton join;
        private int mode, map = -1, scary = 1; private bool picked; private string code = ""; private float look;
        /// <summary>Somebody has chosen a mode and is looking at maps.</summary>
        public bool Choosing => mode > 0;

        private void Awake()
        {
            for (int i = 0; i < modes.Length; i++)
            {
                int k = i + 1; ModeInfo m = Catalog.Modes[k]; ModeCard c = modes[i]; c.title.text = m.title; c.line.text = m.line; c.crowd.text = $"{(m.beasts == 1 ? "1 monster" : m.beasts + " monsters")}, {m.minutes} minutes"; for (int j = 0; j < c.rules.Length; j++) c.rules[j].text = m.rules[j]; c.card.Clicked += () => { mode = k; map = 0; picked = false; Sound.Play("den_pick", transform.position, 0.7f); Dirty(); };
            }
            for (int i = 0; i < maps.Length; i++) { int k = i; maps[i].Clicked += () => { map = k; Dirty(); }; } for (int i = 0; i < levels.Length; i++) { int k = i; levels[i].Text = Catalog.Difficulty[i]; levels[i].Clicked += () => { scary = k; Dirty(); }; }
            for (int i = 0; i < beasts.Length; i++)
            {
                BeastKind k = (BeastKind)i; BeastInfo b = Catalog.Of(k); BeastCard c = beasts[i]; c.title.text = b.The; c.line.text = b.line; c.strong.text = b.strong; c.weak.text = b.weak; c.needs.text = $"Reach level {b.level}"; for (int j = 0; j < 3; j++) { c.moves[j].text = b.moves[j]; c.does[j].text = b.how[j]; }
                c.card.Clicked += () => Pick(k);
            }
            beastBack.Clicked += () => { mode = 0; Dirty(); }; back.Clicked += () => { picked = false; Dirty(); }; hunt.Clicked += () => Go(true); survive.Clicked += () => Go(false); join.Clicked += () => { if (code.Length > 0) Session.Instance.Hunt(code, false); };
        }
        private void Pick(BeastKind k)
        {
            BeastInfo b = Catalog.Of(k); if (!Catalog.Unlocked(k, Profile.Level)) { Sound.Ui("ui_bad", 0.7f); App.Say($"{b.The} unlocks at level {b.level}. You are level {Profile.Level}.", Tone.Bad); return; }
            Profile.Choose(k); picked = true; Sound.Play(b.roar, transform.position, 0.6f, 1, 2, 20); Dirty();
        }
        private void Go(bool beast)
        {
            Session s = Session.Instance; if (!s || s.Busy || mode == 0 || beast && map < 0) return; Sound.Ui(beast ? "role_beast" : "depart", 0.8f); s.Hunt(new HuntPlan { mode = (GameMode)mode, map = Catalog.Hunts[Mathf.Max(0, map)], difficulty = (byte)scary }, beast);
        }
        protected override float Every => 1;
        protected override void Draw()
        {
            Session s = Session.Instance; RoomState r = Room; if (!s || !r) return; bool busy = s.Busy; if (!busy && Time.time > look) { look = Time.time + 14; s.Look(); }
            busyPage.SetActive(busy); modePage.SetActive(!busy && mode == 0); beastPage.SetActive(!busy && mode > 0 && !picked); mapPage.SetActive(!busy && mode > 0 && picked); Put(step, busy ? "Opening the way" : mode == 0 ? "1. How do you hunt?" : !picked ? "2. Which one are you?" : "3. Where do you hunt?"); if (busy) Put(busyText, mode > 0 && map >= 0 ? $"{Catalog.Modes[mode].title}, {Catalog.Place(Catalog.Hunts[map]).title}" : "Finding a hunt");
            BeastInfo me = Catalog.Of(Profile.Monster); if (mode > 0 && !picked)
            {
                for (int i = 0; i < beasts.Length; i++) { bool ok = Catalog.Unlocked((BeastKind)i, Profile.Level); BeastCard c = beasts[i]; c.locked.SetActive(!ok); c.facts.alpha = ok ? 1 : 0.55f; c.picture.color = ok ? Color.white : new Color(0.27f, 0.24f, 0.24f, 1); c.card.Chosen = ok && Profile.Monster == (BeastKind)i; }
                float far = Profile.Progress(out int left); Put(level, "Level " + Profile.Level); xp.anchorMax = new Vector2(Mathf.Max(0.02f, far), 1); Put(next, $"{left} XP to level {Profile.Level + 1}. {Profile.NextBeast()}.");
            }
            if (mode > 0 && picked) { Put(chosen, $"{Catalog.Modes[mode].title}, {me.The}"); chosenPicture.sprite = faces[(int)Profile.Monster]; Put(chosenLine, Catalog.Modes[mode].line); for (int i = 0; i < maps.Length; i++) maps[i].Chosen = i == map; for (int i = 0; i < levels.Length; i++) levels[i].Chosen = i == scary; hunt.Usable = map >= 0; hunt.Text = map >= 0 ? "Become the " + me.name : "Choose a map"; Put(note, s.Together ? "Everyone in this lobby comes along, and your code stays the same. Strays fill the empty places." : "You get a lobby of your own. The others here can follow, and strays fill the empty places."); }
            code = ""; string what = ""; if (r.Hunt.HasValue && Catalog.Hunting(r.Hunt.Value.mode) && Time.realtimeSinceStartup < r.Hunt.Value.until) { var h = r.Hunt.Value; code = h.code; what = $"{h.who} is hunting: {Catalog.Modes[(int)h.mode].title}, {Catalog.Place(h.map).title}"; } else foreach (OpenLobby l in s.Lobbies) if (Catalog.Hunting(l.mode) && !l.busy && l.count < Catalog.MaxPlayers) { code = l.code; what = $"A hunt is waiting: {Catalog.Modes[(int)l.mode].title}, {Catalog.Place(l.map).title}"; break; }
            other.SetActive(code.Length > 0 && !busy && (mode == 0 || picked)); Put(otherText, what);
        }
    }
}
