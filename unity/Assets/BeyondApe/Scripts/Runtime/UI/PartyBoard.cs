using System;
using System.Collections.Generic;
using BeyondApe.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BeyondApe
{
    [Serializable] public sealed class LobbyRow { public GameObject row; public TMP_Text code, what, count; public UiButton join; }
    [Serializable] public sealed class MateRow { public GameObject row; public TMP_Text name; public Image dot; public UiButton remove; }

    /// <summary>Finding other people: open lobbies, joining by code, and parties that stay together.</summary>
    public sealed class PartyBoard : Panel
    {
        public UiChoice tabs = new UiChoice(); public GameObject[] pages = new GameObject[3];
        [Header("Lobbies")] public UiButton quick; public UiButton newOpen, newPrivate, refresh, leaveHere; public TMP_Text none, reach, hereCode, hereCount, hereNext; public GameObject here; public Image herePicture; public LobbyRow[] lobbies = new LobbyRow[7];
        [Header("Code")] public TMP_Text[] letters = new TMP_Text[8]; public Image[] boxes = new Image[8]; public UiButton[] keys = new UiButton[36]; public UiButton join, erase, clear, leave; public TMP_Text codeHelp; public UiSwitch open = new UiSwitch();
        [Header("Party")] public GameObject invited; public TMP_Text inviter; public UiButton yes, no; public GameObject alone, together; public UiButton begin, quit; public MateRow[] mates = new MateRow[12]; public TMP_Text partyHelp;
        private const string Keys = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789"; private int tab; private string typed = ""; private float ask;

        private void Awake()
        {
            tabs.Bind(i => { tab = i; Dirty(); }); quick.Clicked += () => Session.Instance.Quick(); newOpen.Clicked += () => Session.Instance.Fresh(true); newPrivate.Clicked += () => Session.Instance.Fresh(false); refresh.Clicked += () => Session.Instance.Look(); leaveHere.Clicked += Go; leave.Clicked += Go; void Go() => Session.Instance.Alone();
            for (int i = 0; i < lobbies.Length; i++) { int k = i; lobbies[i].join.Clicked += () => { IReadOnlyList<OpenLobby> l = Session.Instance.Lobbies; if (k < l.Count) Session.Instance.Join(l[k].code); }; }
            for (int i = 0; i < keys.Length; i++) { char c = Keys[i]; keys[i].Text = c.ToString(); keys[i].Clicked += () => { if (typed.Length < Catalog.CodeMax) typed += c; Dirty(); }; } erase.Clicked += () => { if (typed.Length > 0) typed = typed.Substring(0, typed.Length - 1); Dirty(); }; clear.Clicked += () => { typed = ""; Dirty(); }; join.Clicked += () => { string c = typed; typed = ""; Session.Instance.Join(c); Dirty(); };
            open.Bind(v => { if (Room) Room.OpenRpc(v); Dirty(); }); yes.Clicked += () => Room?.Answer(true); no.Clicked += () => Room?.Answer(false); begin.Clicked += Party.Create; quit.Clicked += Party.Leave; for (int i = 0; i < mates.Length; i++) { int k = i; mates[i].remove.Clicked += () => { List<PlayerRow> m = Mates(); if (k < m.Count) Room.PartyKickRpc(m[k].client, new Unity.Collections.FixedString32Bytes(Party.Code)); }; }
        }
        private static List<PlayerRow> Mates() { var l = new List<PlayerRow>(); if (Room) for (int i = 0; i < Room.Count; i++) if (Party.In && Room.Row(i).party == Party.Code) l.Add(Room.Row(i)); return l; }
        protected override float Every => 1;
        protected override void Draw()
        {
            RoomState r = Room; Session s = Session.Instance; if (!r || !s) return; tabs.Show(tab); for (int i = 0; i < 3; i++) pages[i].SetActive(i == tab); RoomInfo q = r.Info; bool busy = s.Busy;
            if (tab == 0)
            {
                if (Time.time > ask) { ask = Time.time + 12; s.Look(); } quick.Usable = newOpen.Usable = newPrivate.Usable = !busy; Put(reach, s.Online ? "Open lobbies" : s.OfflineReason); IReadOnlyList<OpenLobby> l = s.Lobbies; none.gameObject.SetActive(l.Count == 0); here.SetActive(l.Count < 4); for (int i = 0; i < lobbies.Length; i++) { bool on = i < l.Count; lobbies[i].row.SetActive(on); if (!on) continue; Put(lobbies[i].code, l[i].code); Put(lobbies[i].what, l[i].mode == GameMode.Sandbox ? "In the sandbox" : l[i].mode == GameMode.PartyRoom ? "In the Party Room" : l[i].mode == GameMode.NightHouse ? "In the Night House" : Catalog.Party(l[i].mode) ? Catalog.Modes[(int)l[i].mode].title : l[i].mode != GameMode.Expedition ? $"{Catalog.Modes[(int)l[i].mode].title} hunt" : l[i].busy ? "Exploring" : "Waiting in the lobby"); Put(lobbies[i].count, $"{l[i].count}/{Catalog.MaxPlayers}"); lobbies[i].join.Usable = !busy && l[i].count < Catalog.MaxPlayers; lobbies[i].join.Text = l[i].count < Catalog.MaxPlayers ? "Join" : "Full"; }
                Put(hereCode, q.code.ToString()); Put(hereCount, $"{r.Count} of {Catalog.MaxPlayers} players, {(q.open ? "public" : "private")}"); bool set = q.phase == Phase.Countdown; bool party = q.Party || q.Hall, lair = q.Lair || q.Hunt, near = set && !party && (int)q.map < Palette.Map.Length; Put(hereNext, set ? party ? "Next: " + Catalog.Modes[(int)q.mode].title : "Next stop: " + Catalog.Place(q.map).title.Replace("The ", "") : q.phase == Phase.Vote ? "Voting now" : party ? "You vote on the next game" : lair ? "You vote on the next hunt" : "You vote on the next stop"); hereNext.color = near ? Palette.Map[(int)q.map] : Palette.Dim; herePicture.sprite = Library.Active.Image(near ? "map_" + (int)q.map : "map_lobby");
            }
            else if (tab == 1) { for (int i = 0; i < 8; i++) { Put(letters[i], i < typed.Length ? typed[i].ToString() : ""); boxes[i].color = i == typed.Length ? Palette.Accent : Palette.Line; } join.Usable = !busy && typed.Length >= 3; Put(codeHelp, $"This lobby\u2019s code is {q.code}. Friends can type it here, or on the computer.{(s.Everywhere ? "" : " " + s.OfflineReason)}"); open.Show(q.open); open.toggle.interactable = r.Leader; Put(open.sub, r.Leader ? "Anyone can find it in the list" : "Only the leader can change this"); }
            else
            {
                invited.SetActive(r.Invite.HasValue); if (r.Invite.HasValue) Put(inviter, $"{r.Invite.Value.from} invited you to a party"); alone.SetActive(!Party.In); together.SetActive(Party.In); List<PlayerRow> m = Mates(); ulong me = r.NetworkManager.LocalClientId; for (int i = 0; i < mates.Length; i++) { bool on = i < m.Count; mates[i].row.SetActive(on); if (!on) continue; Put(mates[i].name, m[i].name.ToString()); mates[i].remove.gameObject.SetActive(Party.Leading && m[i].client != me); }
                Put(partyHelp, Party.Leading ? "Invite people with the + button on the player board. When you change lobby, they come along." : "When the party\u2019s leader changes lobby, you go along.");
            }
        }
    }
}
