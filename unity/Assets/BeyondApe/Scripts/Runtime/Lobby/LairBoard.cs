using System;
using System.Collections.Generic;
using BeyondApe.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BeyondApe
{
    /// <summary>One map on the board of the Night House: press it to vote for it.</summary>
    [Serializable] public sealed class LairMap { public UiButton card; public TMP_Text votes; public RectTransform bar; }

    /// <summary>
    /// The big board of the Night House. First it is where everybody votes: for a map right here, for a kind of hunt at the cages.
    /// Then it draws who the monster is: the names of everybody here run past, slower and slower, with a lamp that goes from one to the next, until it stays on somebody.
    /// The host has drawn already when that begins. This only shows it, so every device lands on the same name.
    /// </summary>
    public sealed class LairBoard : Panel
    {
        public GameObject votePage, drawPage; public TMP_Text title, now, clock, code; [Tooltip("In the order of Catalog.Hunts.")] public LairMap[] maps = new LairMap[4]; [Tooltip("In the order of Catalog.HuntModes.")] public HallLine[] kinds = new HallLine[4]; public UiButton[] levels = new UiButton[3];
        [Header("The draw")] public TMP_Text plan; public TMP_Text who, under; public Image face, edge; public Sprite[] faces = new Sprite[2]; [Tooltip("Hangs over the middle of the hall and looks at whoever's name is up.")] public Light lamp;
        private const float Wait = 0.9f, Roll = 5.4f; private const int Steps = 30; private bool drawing, told; private float began, bright; private int step; private ulong shown; private Vector3 aim; private readonly List<PlayerRow> here = new List<PlayerRow>();

        private void Awake()
        {
            for (int i = 0; i < maps.Length; i++) { byte k = (byte)(i + 1); maps[i].card.Clicked += () => Vote(k); } for (int i = 0; i < kinds.Length; i++) kinds[i].name.text = Catalog.Modes[(int)Catalog.HuntModes[i]].title; for (int i = 0; i < levels.Length; i++) { byte k = (byte)(i + 1); levels[i].Clicked += () => { if (Room) Room.VoteRpc(0, 0, k); }; }
            if (lamp) { bright = lamp.intensity; lamp.enabled = false; } drawPage.SetActive(false); votePage.SetActive(true);
        }
        private void Vote(byte map)
        {
            RoomState r = Room; if (!r || !r.Info.Lair || !r.Me(out PlayerRow me) || me.mapVote == map || r.Info.phase is not (Phase.Lobby or Phase.Vote)) return; r.VoteRpc(map, 0); App.Say($"You voted for {Catalog.Place(Catalog.Hunts[map - 1]).title}.{(me.levelVote == 0 ? " Now pick a hunt at one of the cages." : "")}", Tone.Good, "den_pick");
        }

        protected override float Every => 0.5f;
        protected override void Draw()
        {
            RoomState r = Room; if (!r || drawing) return; RoomInfo q = r.Info; bool voting = q.Lair && q.phase == Phase.Vote; r.Me(out PlayerRow me); int most = 1, top = 1; for (int i = 0; i < maps.Length; i++) most = Mathf.Max(most, r.mapVotes[i]); for (int i = 0; i < kinds.Length; i++) top = Mathf.Max(top, r.levelVotes[i]);
            Put(title, voting ? "Where do you hunt?" : "Who will it be tonight?"); Put(clock, voting ? Mathf.Max(0, q.count).ToString() : ""); clock.color = q.count <= 5 ? Palette.Bad : Palette.Accent;
            Put(now, !voting ? "Press a map here, and a button at one of the four cages. The first vote starts the clock." : $"{r.Voted} of {r.Count} voted. {(me.mapVote == 0 && me.levelVote == 0 ? "Press a map, and a button at one of the cages." : me.mapVote == 0 ? "You still have to press a map." : me.levelVote == 0 ? "You still have to pick a hunt at one of the cages." : "You can still change your mind.")}");
            for (int i = 0; i < maps.Length; i++) { int n = r.mapVotes[i]; LairMap m = maps[i]; m.card.Usable = q.Lair && q.phase is Phase.Lobby or Phase.Vote; m.card.Chosen = me.mapVote == i + 1; Put(m.votes, n == 0 ? "" : n.ToString()); m.bar.anchorMax = new Vector2(Mathf.Max(0.004f, n / (float)most), 1); }
            for (int i = 0; i < kinds.Length; i++) { int n = r.levelVotes[i]; HallLine l = kinds[i]; l.back.color = me.levelVote == i + 1 ? Palette.Hex(0x3a1713) : Palette.Card; Put(l.votes, n == 0 ? "" : n.ToString()); l.bar.anchorMax = new Vector2(Mathf.Max(0.004f, n / (float)top), 1); l.name.color = n > 0 ? Palette.Text : Palette.Dim; }
            for (int i = 0; i < levels.Length; i++) { int n = r.scareVotes[i]; levels[i].Usable = voting; levels[i].Chosen = me.scareVote == i + 1; levels[i].Sub = n > 0 ? n == 1 ? "1 vote" : n + " votes" : i == 0 ? "Gentle" : i == 1 ? "As it should be" : "You asked for it"; }
            Put(code, $"This Night House\u2019s code is {q.code}. {(q.open ? "Anyone can join." : "Private: friends need the code.")}");
        }

        private void Update()
        {
            RoomState r = Room; bool draw = r && r.Info.phase == Phase.Countdown && Catalog.Hunting(r.Info.mode);
            if (draw != drawing)
            {
                drawing = draw; began = Time.time; step = -1; told = false; votePage.SetActive(!draw); drawPage.SetActive(draw); if (lamp) lamp.enabled = false; Dirty(); if (!draw) return;
                here.Clear(); for (int i = 0; i < r.Count; i++) if (!r.Row(i).stray) here.Add(r.Row(i)); Put(plan, $"{Catalog.Modes[(int)r.Info.mode].title}, {Catalog.Place(r.Info.map).title}"); Put(who, ""); Put(under, here.Count > 1 ? "It is choosing" : "Is it you?"); face.enabled = false; edge.color = Palette.Line; Sound.Play("den_enter", transform.position, 0.9f, 0.85f, 4, 40);
            }
            if (!drawing) return; float t = (Time.time - began - Wait) / Roll; if (t < 0) return; if (t >= 1) { if (!told) { told = true; Land(r); } Shine(r, 1); return; }
            int s = Mathf.FloorToInt(Steps * (1 - Mathf.Pow(1 - t, 2.3f))); if (s != step) { step = s; PlayerRow w = here[s % here.Count]; shown = w.client; Put(who, here.Count > 1 ? w.name.ToString() : s % 2 == 0 ? w.name.ToString() : "A stray"); who.color = Palette.Dim; Sound.Play("den_pick", transform.position, 0.35f + 0.35f * t, 1.5f - 0.6f * t, 3, 30); if (lamp) lamp.enabled = true; }
            Shine(r, 0.55f);
        }
        /// <summary>It stays on somebody. Who that is, is written in the list of players, where only the host can write.</summary>
        private void Land(RoomState r)
        {
            r.Me(out PlayerRow me); bool secret = r.Info.mode == GameMode.Shapeshifter && here.Count > 1; string names = ""; PlayerRow first = default; int n = 0; for (int i = 0; i < r.Count; i++) { PlayerRow w = r.Row(i); if (!w.chosen) continue; if (n++ == 0) first = w; names += (names.Length > 0 ? " and " : "") + w.name; } BeastInfo b = Catalog.Of(me.kind);
            shown = n > 0 && !secret ? first.client : ulong.MaxValue; who.color = Palette.Text; edge.color = Palette.Bad; face.enabled = n == 1 && !secret; if (face.enabled) face.sprite = faces[(int)first.kind];
            Put(who, secret ? "One of you" : n == 0 ? "None of you" : names); Put(under, secret ? "It looks like everybody else. Only they know." : n == 0 ? "Something else got in. Run as soon as you are there." : n > 1 ? "They hunt together." : $"is {Catalog.Of(first.kind).The} tonight");
            Sound.Play(secret ? "den_enter" : n > 0 ? Catalog.Of(first.kind).roar : "den_breath", transform.position, 0.9f, 1, 5, 45); if (me.chosen) { App.Title("It picked you", secret ? $"You are {b.The}. Tell nobody." : $"You are {b.The}. They get a few seconds to hide.", 3.4f); Sound.Ui("role_beast", 0.8f); foreach (int h in Both) PlayerRig.Instance.Buzz(h, 0.9f, 0.35f); } else if (!secret) App.Title("Run", n == 0 ? "A stray is the monster." : n > 1 ? $"{names} are the monsters." : $"{names} is the monster.", 3);
        }
        private static readonly int[] Both = { 0, 1 };
        /// <summary>The lamp over the hall turns to whoever's name is up. When nobody is named it goes out.</summary>
        private void Shine(RoomState r, float how)
        {
            if (!lamp) return; NetPlayer p = null; for (int i = 0; i < r.Count; i++) if (r.Row(i).client == shown) p = NetPlayer.BySeat(r.Row(i).seat); PlayerRig me = PlayerRig.Instance; Vector3 at = shown == r.NetworkManager.LocalClientId && me ? me.Head : p ? p.Shown.head : Vector3.zero; bool on = at != Vector3.zero; float want = on ? bright * how : 0; lamp.intensity = Mathf.MoveTowards(lamp.intensity, want, bright * Time.deltaTime * 4);
            if (!on) return; aim = aim == Vector3.zero ? at : Vector3.Lerp(aim, at, Turn.Ease(Time.deltaTime, 16)); lamp.transform.rotation = Quaternion.LookRotation(aim - lamp.transform.position);
        }
    }
}
