using System;
using System.Collections.Generic;
using BeyondApe.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BeyondApe
{
    /// <summary>One line of the player list.</summary>
    [Serializable] public sealed class TroopRow
    {
        public Image back, edge; public TMP_Text rank, name, level, escapes, status, you; public Image leader, mate, voice, dot; public UiButton mute, more, report; public GameObject filled, buttons;
    }

    /// <summary>
    /// Everyone in the lobby, up to twelve, ranked, with what they are doing and what you can do about it:
    /// mute, invite, report, and for the leader promote or remove. Used on the wall and in the wrist menu.
    /// </summary>
    public sealed class TroopList : MonoBehaviour
    {
        private enum Page { List, Reason, Confirm, Sent, Manage }
        public GameObject list, reasons, confirm, sent, manage; public TroopRow[] rows = new TroopRow[12];
        [Header("Report")] public TMP_Text reasonTitle; public UiButton[] reasonButtons = new UiButton[5]; public UiButton reasonBack; public TMP_Text confirmName, confirmReason; public UiButton confirmSend, confirmBack; public TMP_Text sentText; public UiButton sentBack;
        [Header("Manage")] public TMP_Text who; public TMP_Text facts; public UiButton invite, muteMe, reportMe, promote, remove, manageBack;
        [Header("Icons")] public Sprite mic; public Sprite muted, flag, check;

        private static readonly string[] Names = { "In the lobby", "Ready", "Exploring", "Dead", "Escaped", "A ghost now" };
        private static readonly Color[] Colors = { Palette.Dim, Palette.Good, Palette.Accent, Palette.Bad, Palette.Good, Palette.Dim };
        private Page page; private ulong target; private int reason; private readonly ulong[] shown = new ulong[12]; private float blink; private List<PlayerRow> order = new List<PlayerRow>();
        /// <summary>Something other than the list itself is open.</summary>
        public bool Dialog => page != Page.List;
        public event Action Turned;

        private void Awake()
        {
            for (int i = 0; i < rows.Length; i++) { int k = i; rows[i].mute.Clicked += () => { if (Get(shown[k], out PlayerRow p)) Toggle(p); }; rows[i].more.Clicked += () => Go(Page.Manage, shown[k]); rows[i].report.Clicked += () => Go(Page.Reason, shown[k]); }
            for (int i = 0; i < reasonButtons.Length; i++) { int k = i; reasonButtons[i].Text = Catalog.ReportReasons[i]; reasonButtons[i].Clicked += () => { reason = k; Go(Page.Confirm, target); }; }
            reasonBack.Clicked += Reset; confirmBack.Clicked += () => Go(Page.Reason, target); sentBack.Clicked += Reset; manageBack.Clicked += Reset;
            confirmSend.Clicked += () => { if (!Get(target, out PlayerRow p)) { Reset(); return; } string no = Reports.File_(p, reason); if (no != null) { App.Say(no, Tone.Bad); Reset(); return; } Sound.Ui("ui_good"); sentText.text = $"Thank you. {p.name} is muted for you."; Go(Page.Sent, target); };
            invite.Clicked += () => { if (Get(target, out PlayerRow p)) Party.Invite(p); Reset(); }; muteMe.Clicked += () => { if (Get(target, out PlayerRow p)) Toggle(p); }; reportMe.Clicked += () => Go(Page.Reason, target); promote.Clicked += () => { RoomState.Instance.PromoteRpc(target); Reset(); }; remove.Clicked += () => { RoomState.Instance.KickRpc(target); Reset(); };
        }
        private static void Toggle(PlayerRow p) { string id = p.id.ToString(); Profile.Mute(id, !Profile.Muted(id)); }
        private static bool Get(ulong c, out PlayerRow p) { p = default; return RoomState.Instance && RoomState.Instance.IsSpawned && RoomState.Instance.Find(c, out p); }
        public void Reset() => Go(Page.List, 0);
        private void Go(Page p, ulong who) { page = p; target = who; Draw(); Turned?.Invoke(); }

        public void Draw()
        {
            RoomState r = RoomState.Instance; if (!r || !r.IsSpawned) return; if (page != Page.List && page != Page.Sent && !r.Find(target, out _)) page = Page.List;
            list.SetActive(page == Page.List); reasons.SetActive(page == Page.Reason); confirm.SetActive(page == Page.Confirm); sent.SetActive(page == Page.Sent); manage.SetActive(page == Page.Manage); r.Find(target, out PlayerRow t);
            switch (page)
            {
                case Page.Reason: reasonTitle.text = "Report " + t.name; return; case Page.Confirm: confirmName.text = t.name.ToString(); confirmReason.text = Catalog.ReportReasons[reason]; return; case Page.Sent: return;
                case Page.Manage:
                    string id = t.id.ToString(); bool same = Party.In && t.party == Party.Code, mute = Profile.Muted(id), done = Reports.Already(id); who.text = t.name.ToString(); facts.text = $"Level {t.level}  \u00b7  {t.escapes} escapes  \u00b7  {t.ping} ms"; invite.Usable = !same; invite.Text = same ? "Already in your party" : "Invite to party"; muteMe.Text = mute ? "Unmute" : "Mute for me"; muteMe.Icon = mute ? mic : muted; reportMe.Usable = !done; reportMe.Text = done ? "Report sent" : "Report";
                    promote.gameObject.SetActive(r.Leader); remove.gameObject.SetActive(r.Leader && target != Unity.Netcode.NetworkManager.ServerClientId); return;
            }
            order = r.Ranked(); ulong me = r.NetworkManager.LocalClientId, lead = r.Info.leader;
            for (int i = 0; i < rows.Length; i++)
            {
                TroopRow w = rows[i]; bool on = i < order.Count; w.filled.SetActive(on); w.rank.text = (i + 1).ToString(); w.rank.color = !on ? Palette.Faint : i < 3 ? Palette.Accent : Palette.Dim; if (!on) { shown[i] = ulong.MaxValue; w.back.color = Palette.Empty; w.edge.enabled = w.voice.enabled = false; w.leader.gameObject.SetActive(false); w.mate.gameObject.SetActive(false); w.name.text = "Open spot"; w.name.color = Palette.Faint; continue; }
                PlayerRow p = order[i]; shown[i] = p.client; bool mine = p.client == me, done = Reports.Already(p.id.ToString()); w.back.color = mine ? Palette.Hex(0x2c2a19) : i % 2 == 1 ? Palette.Hex(0x1b1c16) : Palette.Hex(0x1f2019); w.name.text = p.name.ToString(); w.name.color = Palette.Text; w.leader.gameObject.SetActive(p.client == lead); w.mate.gameObject.SetActive(Party.In && p.party == Party.Code);
                w.level.text = p.level.ToString(); if (w.escapes) w.escapes.text = p.escapes.ToString(); bool voting = r.Info.phase == Phase.Vote, voted = p.mapVote > 0 && p.levelVote > 0; w.status.text = voting ? voted ? "Voted" : "Voting" : Names[(int)p.status]; w.status.color = w.dot.color = voting ? voted ? Palette.Good : Palette.Accent : Colors[(int)p.status]; if (p.beast && p.Shows && p.status == Status.Alive) { w.status.text = "A monster"; w.status.color = w.dot.color = Palette.Bad; } else if (r.Info.Hunt && p.status == Status.Alive) w.status.text = "Alive"; else if (ContestStage.Running) w.status.text = ContestStage.State(p.seat); w.you.gameObject.SetActive(mine); w.buttons.SetActive(!mine && !p.stray); if (p.stray) w.level.text = "-"; if (mine || p.stray) continue; w.mute.Icon = Profile.Muted(p.id.ToString()) ? muted : mic; w.report.Usable = !done; w.report.Text = done ? "Sent" : "Report"; w.report.Icon = done ? check : flag;
            }
            Voices();
        }
        private void Update() { if (page != Page.List || (blink -= Time.deltaTime) > 0) return; blink = 0.15f; Voices(); }
        /// <summary>Who is speaking right now.</summary>
        private void Voices()
        {
            if (!RoomState.Instance) return; ulong me = RoomState.Instance.NetworkManager.LocalClientId; for (int i = 0; i < rows.Length && i < order.Count; i++)
            {
                TroopRow w = rows[i]; PlayerRow p = order[i]; bool quiet = p.silenced || Profile.Muted(p.id.ToString()), talk = false; if (!quiet) foreach (NetPlayer n in NetPlayer.All) if (n.Seat == p.seat) talk = n.Talking; w.voice.enabled = quiet || talk; w.voice.sprite = quiet ? muted : mic; w.voice.color = quiet ? Palette.Dim : Palette.Good; w.edge.enabled = talk || p.client == me; w.edge.color = talk ? Palette.Good : Palette.Hex(0x5a5025);
            }
        }
    }
}
