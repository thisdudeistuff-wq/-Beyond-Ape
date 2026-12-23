using System;
using BeyondApe.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BeyondApe
{
    /// <summary>One map on the vote screen. `voters` are the dots of everyone who picked it, in the colours of their fur.</summary>
    [Serializable] public sealed class MapCard { public UiButton card; public Image picture; public TMP_Text title, monster, blurb, votes; public Image[] voters = new Image[12]; }

    /// <summary>
    /// Where to next, and how scary: opens in front of everyone at the same time when a vote starts and shows the votes as they come in.
    /// It stays where it appeared, so you can walk past it, and comes along only when you have left it behind.
    /// </summary>
    public sealed class VoteScreen : Panel
    {
        public TMP_Text seconds, voted, say; public RectTransform left; public MapCard[] maps = new MapCard[3]; public UiButton[] levels = new UiButton[3]; public UiButton close, cancel;
        private static readonly string[] Levels = { "A gentler start", "Faster monsters, more amber", "Fastest monsters, most amber" };
        private const float Away = 1.2f, Near = 0.7f, Behind = 2.3f; private Canvas canvas; private Vector3 full, goal; private Quaternion face; private float size = 1;
        /// <summary>Hands can press this screen even when a wall or a door is closer than it is.</summary>
        public const float Reach = 2.2f;
        public bool IsOpen { get; private set; }

        private void Awake()
        {
            canvas = GetComponent<Canvas>(); full = transform.localScale; close.Clicked += Close; cancel.Clicked += () => Room?.CancelRpc();
            for (int i = 0; i < maps.Length; i++) { byte k = (byte)(i + 1); MapInfo m = Catalog.Maps[i]; maps[i].title.text = m.title.Replace("The ", ""); maps[i].monster.text = m.monster; maps[i].monster.color = Palette.Map[i]; maps[i].blurb.text = m.blurb; maps[i].card.Clicked += () => Room?.VoteRpc(k, 0); }
            for (int i = 0; i < levels.Length; i++) { byte k = (byte)(i + 1); levels[i].Text = Catalog.Difficulty[i]; levels[i].Clicked += () => Room?.VoteRpc(0, k); }
            gameObject.SetActive(false);
        }
        public void Open()
        {
            if (IsOpen || !Room || Room.Info.phase != Phase.Vote) return; IsOpen = true; gameObject.SetActive(true); Aim(); transform.SetPositionAndRotation(goal, face); transform.localScale = full * size; Sound.Ui("ui_open", 0.8f); Dirty();
        }
        public void Close() { if (!IsOpen) return; IsOpen = false; gameObject.SetActive(false); Sound.Ui("ui_close", 0.8f); }

        /// <summary>Straight ahead at a comfortable distance, or closer and just as much smaller when something solid is in the way.</summary>
        private void Aim()
        {
            PlayerRig p = PlayerRig.Instance; Vector3 f = p.Forward; f.y = 0; f = f.sqrMagnitude < 1e-4f ? Vector3.forward : f.normalized; float far = Physics.SphereCast(p.Head, 0.1f, f, out RaycastHit h, Away, Layers.Solid, QueryTriggerInteraction.Ignore) ? Mathf.Clamp(h.distance, Near, Away) : Away;
            size = far / Away; goal = p.Head + f * far + Vector3.up * (0.04f * size); face = Quaternion.LookRotation(f);
        }
        protected override void LateUpdate()
        {
            if (!IsOpen) return; PlayerRig p = PlayerRig.Instance; if (!p.InHeadset) { WristMenu.Fit(transform, canvas, 0.45f); base.LateUpdate(); return; }
            if ((goal - p.Head).sqrMagnitude > Behind * Behind) Aim(); float k = Turn.Ease(Time.deltaTime, 7); transform.SetPositionAndRotation(Vector3.Lerp(transform.position, goal, k), Quaternion.Slerp(transform.rotation, face, k)); transform.localScale = Vector3.Lerp(transform.localScale, full * size, k); base.LateUpdate();
        }

        /// <summary>"1 vote", "3 votes".</summary>
        public static string Votes(int n) => n == 1 ? "1 vote" : n + " votes";
        protected override void Draw()
        {
            RoomState r = Room; if (!r || r.Info.phase != Phase.Vote) return; r.Me(out PlayerRow me); int time = r.Info.count; Put(seconds, time.ToString()); seconds.color = time <= 5 ? Palette.Bad : Palette.Accent; left.anchorMax = new Vector2(Mathf.Clamp(time / (float)Ballot.Seconds, 0.02f, 1), 1);
            Put(voted, $"{r.Voted} of {r.Count} voted"); voted.color = r.Voted == r.Count ? Palette.Good : Palette.Dim; Put(say, me.mapVote == 0 ? me.levelVote == 0 ? "Pick a map and how scary it gets. Most votes win." : "Now pick a map." : me.levelVote == 0 ? "Now pick how scary it gets." : "You voted. You can change your mind until time is up.");
            for (int i = 0; i < maps.Length; i++)
            {
                MapCard c = maps[i]; bool mine = me.mapVote == i + 1; c.card.Chosen = mine; c.picture.color = mine || me.mapVote == 0 ? Color.white : new Color(0.6f, 0.6f, 0.6f); Put(c.votes, r.mapVotes[i] == 0 ? "" : Votes(r.mapVotes[i]));
                int k = 0; for (int j = 0; j < r.Count && k < c.voters.Length; j++) { PlayerRow w = r.Row(j); if (w.mapVote != i + 1) continue; c.voters[k].transform.parent.gameObject.SetActive(true); c.voters[k++].color = Palette.Fur(Look.Unpack(w.look.ToString()).fur); } for (; k < c.voters.Length; k++) c.voters[k].transform.parent.gameObject.SetActive(false);
            }
            for (int i = 0; i < levels.Length; i++) { levels[i].Chosen = me.levelVote == i + 1; levels[i].Sub = r.levelVotes[i] == 0 ? Levels[i] : Votes(r.levelVotes[i]); } cancel.gameObject.SetActive(r.Leader);
        }
    }
}
