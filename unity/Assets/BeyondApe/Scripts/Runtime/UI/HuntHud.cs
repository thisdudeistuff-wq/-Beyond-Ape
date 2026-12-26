using System;
using BeyondApe.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BeyondApe
{
    /// <summary>One thing a monster can do: its picture, how it is done, and how long until it can be done again.</summary>
    [Serializable] public sealed class MoveCard { public CanvasGroup group; public Image back, edge, icon; public RectTransform charge; public TMP_Text title, key, wait; }

    /// <summary>What matters in a hunt, low in the view and out of the way: how long is left, who is left, and what a monster can do.</summary>
    [DefaultExecutionOrder(61)]
    public sealed class HuntHud : MonoBehaviour
    {
        public Canvas canvas; public CanvasGroup all; public GameObject cards; public Image strip; public TMP_Text line, clock; public MoveCard[] moves = new MoveCard[4]; [Tooltip("Party games: the chances you have left, right under the line.")] public GameObject chances; public Image[] pips = new Image[3]; [Tooltip("Three pictures for each monster, in the order of what they can do.")] public Sprite[] pictures = new Sprite[6];
        [Tooltip("How much is left of somebody who has been hurt.")] public CanvasGroup hurt; public RectTransform health; public Image blood; private Vector3 at; private bool first = true; private float next, seen; private Vector3 full; private int before = -1;
        private void Awake() { full = transform.localScale; all.alpha = 0; canvas.enabled = false; }

        private void LateUpdate()
        {
            PlayerRig p = PlayerRig.Instance; RoomState r = RoomState.Instance; if (!p || !r || !r.IsSpawned) { canvas.enabled = false; return; } Phase phase = r.Info.phase; bool wait = phase == Phase.Gather && r.Info.mode != GameMode.Sandbox, party = ContestStage.Running && phase == Phase.Game, hunt = Hunter.Hunting && phase == Phase.Game, beast = hunt && Hunter.Is, there = App.Instance.There && p.fade < 0.6f && !App.Instance.wrist.IsOpen;
            int seat = r.MySeat; float left0 = hunt && !beast ? Blows.Health(seat) : 1; bool sore = left0 < 0.995f && r.Me(out PlayerRow mine) && mine.status == Status.Alive; hurt.alpha = Mathf.MoveTowards(hurt.alpha, sore ? 1 : 0, Time.deltaTime * 3); if (hurt.alpha > 0) { health.anchorMax = new Vector2(Mathf.Clamp01(left0), 1); blood.color = left0 < 0.36f ? Color.Lerp(Palette.Bad, Palette.Text, 0.5f + 0.5f * Mathf.Sin(Time.time * 7)) : Palette.Bad; }
            bool show = there && (wait || sore || party || hunt && (beast || !Proving.On && (!p.InHeadset || Time.time < seen))); all.alpha = Mathf.MoveTowards(all.alpha, show ? 1 : 0, Time.deltaTime * 4); canvas.enabled = all.alpha > 0.01f; if (!wait && !hunt) before = -1; if (hunt && Expedition.Left != before) { before = Expedition.Left; seen = Time.time + 6; next = 0; } if (!canvas.enabled) { first = true; return; }
            Transform e = p.eyes.transform; float d = (p.InHeadset ? 1.05f : 0.8f) * p.Size; Quaternion level = p.InHeadset ? Quaternion.Slerp(Quaternion.LookRotation(Flat(e.forward, p.Forward)), e.rotation, 0.55f) : e.rotation; Vector3 want = e.position + level * new Vector3(0, p.InHeadset ? -0.36f * p.Size : -0.42f * d, d); at = first || !p.InHeadset || (at - want).sqrMagnitude > 2.5f * p.Size ? want : Vector3.Lerp(at, want, Turn.Ease(Time.deltaTime, 9)); first = false;
            transform.position = at; transform.rotation = p.InHeadset ? Quaternion.LookRotation(at - e.position) : e.rotation; transform.localScale = full * p.Size; cards.SetActive(beast); if (beast) Cards(p); if (chances.activeSelf != party) chances.SetActive(party); if ((next -= Time.deltaTime) > 0) return; next = party ? 0.08f : 0.25f;
            if (wait) { int real = 0; for (int i = 0; i < r.Count; i++) if (!r.Row(i).stray) real++; Put(line, $"{Catalog.Modes[(int)r.Info.mode].title}. {(real == 1 ? "Only you so far" : real + " of you here")}. Code {r.Info.code}{(r.Leader && r.Info.count > 4 ? ". Start now from your menu" : "")}"); Put(clock, r.Info.count.ToString()); clock.color = Palette.Accent; strip.color = Palette.Ground; return; }
            GameDirector g = GameDirector.Instance; if (!g) return; if (party) { Contest(seat); return; } if (g.Sandbox) { Put(line, Proving.Crowd()); Put(clock, ""); strip.color = Palette.Ground; return; } float left = g.Limit - g.Elapsed, until = Hunter.Until; if (until > 0) { Put(line, beast ? "Changing. Let them run" : "Run. It is not awake yet"); Put(clock, Mathf.CeilToInt(until).ToString()); clock.color = Palette.Bad; return; }
            int n = Expedition.Left; string who = n == 1 ? "1 ape left" : n + " apes left"; GoalNet o = g.Goal; Put(line, o.stage == 2 ? who + ". The lift is open" : o.stage == 1 ? who + ". The lift is coming" : o.total > 0 ? $"{who}. Amber {o.done} of {o.total}" : who); Put(clock, Palette.Clock(left)); clock.color = left < 60 ? Palette.Bad : Palette.Accent;
        }
        private void Contest(int seat)
        {
            Put(line, ContestStage.Line(out string c, out bool hot)); Put(clock, c); clock.color = hot ? Palette.Bad : Palette.Accent; strip.color = hot ? Palette.Hex(0x2a1210) : Palette.Ground; int have = ContestStage.News.Chances(seat); for (int i = 0; i < pips.Length; i++) pips[i].color = i < have ? Palette.Accent : new Color(1, 1, 1, 0.16f);
        }
        private static Vector3 Flat(Vector3 f, Vector3 other) { f.y = 0; if (f.sqrMagnitude < 0.01f) { f = other; f.y = 0; } return f.sqrMagnitude < 1e-4f ? Vector3.forward : f.normalized; }
        private void Cards(PlayerRig p)
        {
            Hunter h = Hunter.Instance; bool shape = Hunter.Shape; Hunter.Me(out PlayerRow me); BeastInfo f = Catalog.Of(me.kind); int seat = me.seat; bool busy = Killing.By(seat, out _, out _);
            for (int i = 0; i < 4; i++)
            {
                MoveCard c = moves[i]; bool mask = i == 3, on = mask ? shape : !me.masked; if (c.group.gameObject.activeSelf != on) c.group.gameObject.SetActive(on); if (!on) continue; float left = Mathf.Max(mask ? h.MaskLeft : 0, Hunter.Until), charge = Hunter.Until > 0 ? 0 : mask ? h.MaskCharge : 1;
                // Bright when it is the thing to do now.
                bool can = mask || (f.arms == Arms.Blade ? i != 2 || !busy : i != 1 || busy), ready = can && left <= 0; c.group.alpha = can ? 1 : 0.45f; c.charge.anchorMax = new Vector2(charge, 1); c.edge.color = ready ? Palette.Bad : Palette.Line; c.icon.color = ready ? Palette.Text : Palette.Dim; c.title.color = ready ? Palette.Text : Palette.Dim;
                if (!mask) { Sprite pic = pictures[(int)me.kind * 3 + i]; if (c.icon.sprite != pic) c.icon.sprite = pic; } Put(c.title, mask ? me.masked ? "Show yourself" : "Hide again" : f.moves[i]); Put(c.key, ControlNames.Of(me.kind, i, p.controls[0].style)); Put(c.wait, left > 0.4f && can ? Mathf.CeilToInt(left).ToString() : "");
            }
        }
        private static void Put(TMP_Text t, string s) { if (t.text != s) t.text = s; }
    }
}
