using BeyondApe.Core;
using TMPro;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>The way out of the Party Room or the Night House, back to the Canopy: a door with a screen beside it. It asks before it takes a whole lobby with it.</summary>
    public sealed class WayHome : Panel
    {
        public UiButton leave, yes, no; public TMP_Text title, note; [Tooltip("The door, for hands.")] public HandSpot door; private bool asking; private float askedAt;
        private void Awake() { leave.Clicked += () => Ask(true); no.Clicked += () => Ask(false); yes.Clicked += Go; if (door) door.Gripped = h => { PlayerRig.Instance.Buzz(h, 0.6f, 0.06f); Sound.Play("lever", door.At, 0.6f, 0.8f, 2, 16); Ask(true); }; }
        private void Ask(bool on) { asking = on; askedAt = Time.time; Dirty(); }
        private void Go() { Session s = Session.Instance; if (!s || s.Busy) return; asking = false; Dirty(); if (Room && Room.Info.phase == Phase.Countdown) { App.Say(Room.Info.Lair ? "Too late. It has started." : "The game is about to start.", Tone.Bad); return; } s.ToCanopy(); }
        protected override float Every => 1;
        protected override void Draw()
        {
            Session s = Session.Instance; if (!s || !Room) return; if (asking && Time.time - askedAt > 15) asking = false; leave.gameObject.SetActive(!asking); yes.gameObject.SetActive(asking); no.gameObject.SetActive(asking); leave.Usable = yes.Usable = !s.Busy;
            Put(title, asking ? Room.Info.Lair ? "Leave the Night House?" : "Leave the Party Room?" : "Back to the Canopy"); Put(note, s.Busy ? "On the way" : Room.Count > 1 && Room.IsServer ? "Everyone in this lobby comes along." : Room.Count > 1 ? "Only you leave. The others stay here." : "The horror maps, the shop and the mine are there.");
        }
    }
}
