using System;
using BeyondApe.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BeyondApe
{
    [Serializable] public sealed class TapeCell { public Image icon; public TMP_Text title, text, unknown; }

    /// <summary>The menu that floats over your hand: you or your mission, the players, tapes, settings.</summary>
    public sealed class WristMenu : Panel
    {
        public UiChoice tabs = new UiChoice(); public UiButton close; public GameObject[] pages = new GameObject[6];
        [Header("You")] public TMP_Text playerName; public TMP_Text level, toNext, nextBeast; public RectTransform xp; public TMP_Text ids, amber, coins, pick, pack, wears; public Image pickPicture, packPicture; public TMP_Text[] beasts = new TMP_Text[3]; public Image[] beastMarks = new Image[3]; [Tooltip("The six pickaxes, then the five backpacks.")] public Sprite[] gear = new Sprite[11]; public Sprite open, locked; public TMP_Text[] facts = new TMP_Text[4]; public UiButton mic, ready, recentre, leave, invite;
        [Header("Mission")] public TMP_Text goal; public TMP_Text hint, clock; public Image[] steps = new Image[8]; public GameObject code; public TMP_Text[] digits = new TMP_Text[4]; public UiButton missionMic, exit;
        [Header("Lists")] public TroopList people; public TMP_Text tapeCount; public TapeCell[] tapes = new TapeCell[12]; public Sprite micOn, micOff;
        private int tab; private bool sure; private float sureAt; private Vector3 opened; private Canvas canvas; private Vector3 full;
        public bool IsOpen { get; private set; }

        private void Awake()
        {
            canvas = GetComponent<Canvas>(); full = transform.localScale; tabs.Bind(i => { tab = i; sure = false; people.Reset(); Dirty(); }); close.Clicked += Close; mic.Clicked += () => MicCapture.Instance.Toggle(); missionMic.Clicked += () => MicCapture.Instance.Toggle(); ready.Clicked += Go; recentre.Clicked += () => PlayerRig.Instance.Recentre(); invite.Clicked += () => Room?.Answer(true); leave.Clicked += Leave; exit.Clicked += Leave;
            for (int i = 0; i < tapes.Length; i++) { Catalog.Tape t = Catalog.Tapes[i]; tapes[i].title.text = t.title; tapes[i].text.text = t.text; tapes[i].unknown.text = Catalog.Maps[(int)t.map].title.Replace("The ", ""); } gameObject.SetActive(false);
        }
        /// <summary>One button for the way out of the lobby: say you are ready, start the vote, open it again, or call the trip off.</summary>
        private void Go()
        {
            RoomState r = Room; if (!r || !r.Me(out PlayerRow me)) return;
            switch (r.Info.phase) { case Phase.Vote: if (r.Info.Votes) return; Close(); App.Instance.vote.Open(); return; case Phase.Countdown: r.CancelRpc(); return; case Phase.Gather: if (r.Leader) { r.StartRpc(); Close(); } return; case Phase.Lobby: if (r.Leader) r.StartRpc(); else r.ReadyRpc(!me.ready); return; }
        }
        /// <summary>The rest of my profile. The number is only for telling players apart; it opens nothing.</summary>
        private void You(Account d)
        {
            Put(ids, "Player " + Tag(d.id)); Put(amber, d.amber.ToString("N0")); Put(coins, d.coins.ToString("N0")); Put(pick, Wares.Picks[d.pick].name); Put(pack, $"{Wares.Packs[Bank.Bag].name}  \u00b7  {d.Load} of {Bank.Holds}"); pickPicture.sprite = gear[d.pick]; packPicture.sprite = gear[6 + Bank.Bag];
            Look l = Profile.Look; string on = ""; for (int i = 0; i < 4; i++) { Cosmetic c = Wares.Find(l[(Slot)i]); if (c != null) on += (on.Length > 0 ? ", " : "") + c.name; } Finish p = Wares.FindFinish(d.finish); if (p != null) on += (on.Length > 0 ? ", " : "") + p.name + " paint"; Put(wears, on.Length > 0 ? "Wearing " + on : "Wearing nothing but fur");
            for (int i = 0; i < beasts.Length && i < Catalog.Beasts.Length; i++) { bool has = Profile.Level >= Catalog.Beasts[i].level; Put(beasts[i], has ? Catalog.Beasts[i].The : $"{Catalog.Beasts[i].The}, level {Catalog.Beasts[i].level}"); beasts[i].color = has ? Palette.Text : Palette.Dim; beastMarks[i].sprite = has ? open : locked; beastMarks[i].color = has ? Palette.Good : Palette.Faint; }
        }
        private static string Tag(string id) { uint h = 2166136261; foreach (char c in id) h = (h ^ c) * 16777619; return (h % 100000000).ToString("0000 0000"); }
        private void ShowGo(RoomState r)
        {
            r.Me(out PlayerRow me); Phase p = r.Info.phase; int n = 0; for (int i = 0; i < r.Count; i++) if (r.Row(i).ready) n++; ready.Usable = p != Phase.Countdown || r.Leader; ready.Chosen = p == Phase.Lobby && me.ready;
            if (p == Phase.Gather) { ready.Usable = r.Leader && r.Info.count > 3; ready.Text = r.Leader ? r.Info.Party ? "Start the game" : "Start the hunt" : "Waiting"; ready.Sub = $"begins in {r.Info.count}"; return; } if (p == Phase.Vote && r.Info.Votes) { ready.Usable = false; ready.Text = r.Info.Lair ? "Vote at the board" : "Vote at a machine"; ready.Sub = $"{r.Info.count} seconds left"; return; } ready.Text = p == Phase.Vote ? "Vote now" : p == Phase.Countdown ? r.Leader ? "Call it off" : "Leaving" : r.Leader ? "Start a vote" : me.ready ? "Ready" : "I\u2019m ready"; ready.Sub = p == Phase.Vote ? $"{r.Info.count} seconds left" : p == Phase.Countdown ? $"in {r.Info.count}" : $"{n} of {r.Count} ready";
        }
        public void Toggle() { if (IsOpen) Close(); else Open(); }
        public void Open() { PlayerRig p = PlayerRig.Instance; if (p.held) return; IsOpen = true; tab = 0; sure = false; opened = p.Head; people.Reset(); gameObject.SetActive(true); Place(true); Sound.Ui("ui_open", 0.8f); Dirty(); }
        public void Close() { if (!IsOpen) return; IsOpen = false; gameObject.SetActive(false); Sound.Ui("ui_close", 0.8f); }
        /// <summary>Leaving takes two presses, so nobody abandons their friends by accident.</summary>
        private void Leave() { if (!sure || Time.time - sureAt > 5) { sure = true; sureAt = Time.time; Dirty(); return; } sure = false; Close(); if (Proving.On) Proving.Home(); else Session.Instance.Alone(); }

        private void Place(bool now)
        {
            PlayerRig p = PlayerRig.Instance; if (p.InHeadset) { Vector3 at = p.hands[Settings.Data.leftMenu ? 0 : 1] + Vector3.up * (0.2f * p.Size); transform.position = now || (transform.position - at).sqrMagnitude > 2.25f ? at : Vector3.Lerp(transform.position, at, Turn.Ease(Time.deltaTime, 14)); transform.rotation = Quaternion.LookRotation(transform.position - p.Head); transform.localScale = full * p.Size; return; }
            if ((p.Head - opened).magnitude > 0.9f || p.held) { Close(); return; } Fit(transform, canvas, 0.42f);
        }
        /// <summary>Hold a canvas in front of a flat-screen view so that it fills most of the height.</summary>
        public static void Fit(Transform t, Canvas c, float distance) { Transform e = PlayerRig.Instance.eyes.transform; float h = 2 * distance * Mathf.Tan(PlayerRig.Instance.eyes.fieldOfView * Mathf.Deg2Rad / 2); Rect r = ((RectTransform)t).rect; float k = Mathf.Min(h * 0.86f / r.height, h * PlayerRig.Instance.eyes.aspect * 0.94f / r.width); t.SetPositionAndRotation(e.position + e.forward * distance, e.rotation); t.localScale = Vector3.one * k; }
        protected override float Every => 0.5f;
        protected override void LateUpdate() { if (!IsOpen) return; Place(false); if (IsOpen) base.LateUpdate(); }

        protected override void Draw()
        {
            RoomState r = Room; if (!r) return; GameDirector g = GameDirector.Instance; bool mission = g && g.IsSpawned; if (sure && Time.time - sureAt > 5) sure = false; tabs.options[0].Text = mission ? "Mission" : "You"; tabs.Show(tab); pages[0].SetActive(tab == 0 && !mission); pages[1].SetActive(tab == 0 && mission); for (int i = 1; i < 5; i++) pages[i + 1].SetActive(tab == i);
            bool on = MicCapture.Instance.State == MicState.On; foreach (UiButton b in new[] { mic, missionMic }) { b.Text = on ? "Mic on" : "Mic off"; b.Icon = on ? micOn : micOff; } Account d = Profile.Data;
            if (tab == 1) { people.Draw(); return; } if (tab == 2) { Put(tapeCount, $"{d.tapes.Count} of {Catalog.Tapes.Length} found"); for (int i = 0; i < tapes.Length; i++) { bool has = d.tapes.Contains(Catalog.Tapes[i].id); tapes[i].title.gameObject.SetActive(has); tapes[i].text.gameObject.SetActive(has); tapes[i].unknown.gameObject.SetActive(!has); tapes[i].icon.color = has ? Palette.Map[(int)Catalog.Tapes[i].map] : Palette.Hex(0x3f4034); } return; } if (tab >= 3) return;
            if (mission)
            {
                GoalNet o = g.Goal; Expedition.Goal(out string big, out string small); Put(goal, big); Put(hint, small); Put(clock, Palette.Clock(g.Sandbox ? g.Elapsed : g.Limit - g.Elapsed)); for (int i = 0; i < steps.Length; i++) { steps[i].gameObject.SetActive(i < o.total); steps[i].color = i < o.done ? Palette.Accent : Palette.Off; } bool pad = g.Mode == GameMode.Expedition && g.Map == MapId.Yellow && o.stage == 1; code.SetActive(pad); if (pad) for (int i = 0; i < 4; i++) { int v = Expedition.Digits[i]; Put(digits[i], v < 0 ? "?" : v.ToString()); digits[i].color = v < 0 ? Palette.Faint : Palette.Text; } exit.Text = sure ? "Tap again to leave" : g.Sandbox ? "Leave the sandbox" : g.Mode == GameMode.Expedition ? "Leave expedition" : g.Party ? "Leave the game" : "Leave the hunt"; return;
            }
            int L = Profile.Level, a = Catalog.XpFor(L), z = Catalog.XpFor(L + 1); Put(playerName, d.name); Put(level, "Level " + L); xp.anchorMax = new Vector2(Mathf.Clamp(Mathf.InverseLerp(a, z, d.xp), 0.03f, 1), 1); Put(toNext, $"{z - d.xp} XP to level {L + 1}  \u00b7  {(Bank.Trusted ? "saved online" : Bank.Where == Bank.Place.Device ? "saved here" : "connecting")}"); Put(nextBeast, Profile.NextBeast()); int[] f = { d.games, d.escapes, d.rescues, d.mined }; for (int i = 0; i < 4; i++) Put(facts[i], f[i].ToString("N0")); You(d);
            ShowGo(r); invite.gameObject.SetActive(r.Invite.HasValue); leave.gameObject.SetActive(!r.Invite.HasValue); if (r.Invite.HasValue) invite.Text = $"Join {r.Invite.Value.from}\u2019s party"; leave.Text = sure ? "Tap again to leave this lobby" : "Leave lobby " + r.Info.code;
        }
    }
}
