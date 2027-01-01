using BeyondApe.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BeyondApe
{
    /// <summary>
    /// One of the four machines in the Party Room, or one of the four cages in the Night House. Press its button to vote for its game, or for its kind of hunt. The first vote in the room starts the clock.
    /// </summary>
    public sealed class ContestStand : Panel
    {
        [Tooltip("It stands in the Night House and is about a kind of hunt.")] public bool lair; [Tooltip("Which of the four it is, counted from 0.")] public int slot; public Sprite[] pictures = new Sprite[4]; public Color[] colors = new Color[4]; public Image picture, stripe; public TMP_Text title, line, count, votes; public TMP_Text[] rules = new TMP_Text[3]; public UiButton vote; public Image[] voters = new Image[12]; public Renderer[] bulbs = new Renderer[2];
        private readonly Bulbs lights = new Bulbs(); private int had = -1; private float bright = 1;
        private GameMode Game => lair ? Catalog.HuntModes[slot] : Catalog.PartyGames[slot];
        private bool Here(RoomState r) => lair ? r.Info.Lair : r.Info.Hall; private int Mine(in PlayerRow p) => lair ? p.levelVote : p.mapVote;
        private void Awake()
        {
            ModeInfo m = Catalog.Modes[(int)Game]; picture.sprite = pictures[slot]; picture.color = stripe.color = colors[slot]; title.text = m.title; line.text = m.line; for (int i = 0; i < rules.Length; i++) rules[i].text = m.rules[i]; vote.Clicked += Vote;
        }
        private void Vote()
        {
            RoomState r = Room; if (!r || !Here(r) || !r.Me(out PlayerRow me)) return; if (r.Info.phase is not (Phase.Lobby or Phase.Vote) || Mine(me) == slot + 1) return; byte v = (byte)(slot + 1); r.VoteRpc(lair ? (byte)0 : v, lair ? v : (byte)0); App.Say($"You voted for {Catalog.Modes[(int)Game].title}.{(lair && me.mapVote == 0 ? " Now pick a map on the big board." : "")}", Tone.Good, lair ? "den_pick" : "ui_good");
        }
        private void Update() => lights.Turn(bulbs, bright > 1 ? 7 : 1.9f + slot * 0.23f, bright);
        protected override float Every => 0.5f;
        protected override void Draw()
        {
            RoomState r = Room; if (!r) return; RoomInfo q = r.Info; bool set = q.phase is Phase.Countdown or Phase.Gather, chosen = set && q.mode == Game; r.Me(out PlayerRow me); int n = (lair ? r.levelVotes : r.mapVotes)[slot], my = Mine(me); bool mine = my == slot + 1; bright = chosen ? 1.5f : set ? 0.25f : 1;
            vote.Usable = Here(r) && q.phase is Phase.Lobby or Phase.Vote; vote.Chosen = mine || chosen; vote.Text = chosen ? lair ? "Tonight" : $"Starting in {Mathf.Max(1, q.count)}" : set ? "Not this time" : mine ? "This is your vote" : my > 0 ? "Vote for this instead" : "Vote for this"; Put(count, n.ToString()); Put(votes, n == 1 ? "vote" : "votes"); count.color = n > 0 ? Palette.Accent : Palette.Dim;
            if (had >= 0 && n > had) Sound.Play("ui_good", transform.position + Vector3.up * 1.6f, 0.5f, 0.9f + n * 0.05f, 2, 22); had = n; int k = 0; for (int i = 0; i < r.Count && k < voters.Length; i++) { PlayerRow w = r.Row(i); if (Mine(w) != slot + 1) continue; voters[k].transform.parent.gameObject.SetActive(true); voters[k++].color = Palette.Fur(Look.Unpack(w.look.ToString()).fur); } for (; k < voters.Length; k++) voters[k].transform.parent.gameObject.SetActive(false);
        }
    }
}
