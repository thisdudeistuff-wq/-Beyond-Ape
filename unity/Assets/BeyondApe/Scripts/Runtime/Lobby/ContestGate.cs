using BeyondApe.Core;
using TMPro;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>
    /// A way from the Canopy to one of the two other lobbies: the Party Games machine leads to the Party Room, and the screen in the Den to the Night House, where Be the Monster starts. It asks first whether you want to go there.
    /// Say yes and you are on your way, with everybody in your lobby. A guest in a lobby that is open to everybody goes alone: into one of those other people are in already if there is one, or else into a new one.
    /// </summary>
    public sealed class ContestGate : Panel
    {
        [Tooltip("Where it leads: PartyRoom or NightHouse.")] public GameMode place = GameMode.PartyRoom; [Tooltip("What it shows first, and what it asks.")] public GameObject front, question; public UiButton play, yes, no; public TMP_Text note; [Tooltip("Bulbs around the sign. They take turns.")] public Renderer[] bulbs = new Renderer[2];
        private readonly Bulbs lights = new Bulbs(); private bool asking; private string code = "", whose = ""; private float look, away; private bool Lair => place == GameMode.NightHouse;
        /// <summary>It has asked, and is waiting for an answer.</summary>
        public bool Asking => asking;
        private void Awake() { play.Clicked += () => Ask(true); no.Clicked += () => Ask(false); yes.Clicked += Go; }
        private void Ask(bool on) { asking = on; away = 0; Sound.Play(on ? Lair ? "den_pick" : "ui_open" : "ui_close", transform.position, 0.6f); Dirty(); }
        private void Go()
        {
            Session s = Session.Instance; RoomState r = Room; if (!s || s.Busy) return; if (!r || r.Info.phase == Phase.Countdown) { App.Say("Everyone is about to leave already.", Tone.Bad); return; }
            asking = false; if (whose.Length > 0 && !s.Together) s.Hunt(code, place); else s.ToHall(place); Dirty();
        }
        private void Update()
        {
            lights.Turn(bulbs, asking ? 5.2f : 2.6f); PlayerRig p = PlayerRig.Instance; if (!asking || !p) return; away = (p.Head - transform.position).sqrMagnitude > 25 ? away + Time.deltaTime : 0; if (away > 4) { asking = false; Dirty(); } // whoever it asked has left without an answer
        }
        protected override float Every => 1;
        protected override void Draw()
        {
            Session s = Session.Instance; RoomState r = Room; if (!s || !r) return; if (!s.Busy && Time.time > look) { look = Time.time + 15; s.Look(); } front.SetActive(!asking); question.SetActive(asking);
            code = whose = ""; int n = 0; if (r.Hunt.HasValue && r.Hunt.Value.mode == place && Time.realtimeSinceStartup < r.Hunt.Value.until) { code = r.Hunt.Value.code; whose = r.Hunt.Value.who; } else foreach (OpenLobby l in s.Lobbies) if (Catalog.Home(l.mode) == place && !l.busy && l.count < Catalog.MaxPlayers) { code = l.code; n = l.count; break; }
            play.Usable = yes.Usable = !s.Busy; bool all = s.Together; yes.Text = s.Busy ? "On the way" : "Yes, let’s go"; yes.Sub = all ? r.Count > 1 ? "All of you go together" : "Your code stays the same" : whose.Length > 0 ? $"You follow {whose}" : n > 0 ? $"{n} {(n == 1 ? "player is" : "players are")} there already" : Lair ? "You open a new Night House" : "You open a new Party Room"; play.Text = s.Busy ? "On the way" : Lair ? "Go to the Night House" : "Go to the Party Games"; Put(note, !all ? "You go first. The others here can follow you." : r.Count > 1 ? "Everyone in this lobby comes along, and the code stays the same." : "Friends can join you there with the same code.");
        }
    }
}
