using System;
using BeyondApe.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BeyondApe
{
    [Serializable] public sealed class MapCard { public UiButton card; public Image picture; public TMP_Text title, monster, blurb; }

    /// <summary>Where the troop decides where to go: map, difficulty, ready, start.</summary>
    public sealed class MissionConsole : Panel
    {
        public TMP_Text lead, readyCount, countdown; public MapCard[] maps = new MapCard[3]; public UiChoice difficulty = new UiChoice(); public Image[] dots = new Image[12]; public GameObject waiting, leaving; public UiButton ready, start, cancel; public UiSwitch open = new UiSwitch(); public Sprite check;
        private void Awake()
        {
            for (int i = 0; i < 3; i++) { int k = i; MapInfo m = Catalog.Maps[i]; maps[i].title.text = m.title.Replace("The ", ""); maps[i].monster.text = m.monster; maps[i].monster.color = Palette.Map[i]; maps[i].blurb.text = m.blurb; maps[i].card.Clicked += () => Room?.PickRpc((MapId)k, Room.Info.difficulty); }
            difficulty.Bind(i => Room?.PickRpc(Room.Info.map, (byte)i)); ready.Clicked += () => { if (Room && Room.Me(out PlayerRow me)) Room.ReadyRpc(!me.ready); }; start.Clicked += () => Room?.StartRpc(); cancel.Clicked += () => Room?.CancelRpc(); open.Bind(v => { if (Room) Room.OpenRpc(v); Dirty(); });
        }
        protected override void OnEnable() { base.OnEnable(); if (RoomState.Instance) Hook(RoomState.Instance, true); }
        protected override void OnDisable() { base.OnDisable(); if (RoomState.Instance) Hook(RoomState.Instance, false); }
        private void Hook(RoomState r, bool on) { r.Counted -= Tick; if (on) r.Counted += Tick; }
        private static void Tick(int n) { if (n > 0) Sound.Ui(n <= 3 ? "count_last" : "count", 0.8f); }
        protected override void Draw()
        {
            RoomState r = Room; if (!r) return; Hook(r, true); RoomInfo q = r.Info; bool host = r.Leader, still = q.phase == Phase.Lobby; r.Me(out PlayerRow me); Put(lead, host ? "You choose where the troop goes." : $"{(r.Find(q.leader, out PlayerRow l) ? l.name.ToString() : "The leader")} chooses where the troop goes.");
            for (int i = 0; i < 3; i++) { bool on = (int)q.map == i; maps[i].card.Chosen = on; maps[i].card.Usable = host && still; maps[i].picture.color = on ? Color.white : new Color(0.62f, 0.62f, 0.62f); } difficulty.Show(q.difficulty); foreach (UiButton b in difficulty.options) b.Usable = host && still || b.Chosen;
            int n = 0; for (int i = 0; i < 12; i++) { bool here = i < r.Count; if (here && r.Row(i).ready) n++; dots[i].color = !here ? Palette.Off : r.Row(i).ready ? Palette.Good : Palette.Hex(0x7a7763); } Put(readyCount, $"{n} of {r.Count} ready"); readyCount.color = n == r.Count ? Palette.Good : Palette.Text;
            waiting.SetActive(still); leaving.SetActive(!still); Put(countdown, q.phase == Phase.Countdown ? q.count.ToString() : "Go"); cancel.Usable = host && q.phase == Phase.Countdown; cancel.Text = host ? "Cancel" : "Leaving soon"; ready.Chosen = me.ready; ready.Text = me.ready ? "Ready" : "I\u2019m ready"; ready.Icon = me.ready ? check : null; start.Usable = host; start.Sub = !host ? "Only the leader can start" : n < r.Count - (me.ready ? 0 : 1) ? "Not everyone is ready yet" : "Everyone goes together"; open.Show(q.open); open.toggle.interactable = host;
        }
    }
}
