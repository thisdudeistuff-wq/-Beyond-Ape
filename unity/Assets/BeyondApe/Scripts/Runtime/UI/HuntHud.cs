using System;
using BeyondApe.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BeyondApe
{
    /// <summary>One power of a monster: its picture, the button that does it, and how long until it can be used again.</summary>
    [Serializable] public sealed class PowerCard { public CanvasGroup group; public Image back, edge, icon; public RectTransform charge; public TMP_Text title, key, wait; }

    /// <summary>What matters in a hunt, low in the view and out of the way: how long is left, who is left, and what a monster can do.</summary>
    [DefaultExecutionOrder(61)]
    public sealed class HuntHud : MonoBehaviour
    {
        public Canvas canvas; public CanvasGroup all; public GameObject cards; public Image strip; public TMP_Text line, clock; public PowerCard[] powers = new PowerCard[4]; [Tooltip("Three pictures for each monster, in the order of their powers.")] public Sprite[] pictures = new Sprite[9]; private Vector3 at; private bool first = true; private float next, seen; private Vector3 full; private int before = -1;
        private void Awake() { full = transform.localScale; all.alpha = 0; canvas.enabled = false; }

        private void LateUpdate()
        {
            PlayerRig p = PlayerRig.Instance; RoomState r = RoomState.Instance; if (!p || !r || !r.IsSpawned) { canvas.enabled = false; return; } Phase phase = r.Info.phase; bool wait = phase == Phase.Gather && r.Info.mode != GameMode.Sandbox, hunt = Hunter.Hunting && phase == Phase.Game, beast = hunt && Hunter.Is, there = App.Instance.There && p.fade < 0.6f && !App.Instance.wrist.IsOpen;
            bool show = there && (wait || hunt && (beast || !Proving.On && (!p.InHeadset || Time.time < seen))); all.alpha = Mathf.MoveTowards(all.alpha, show ? 1 : 0, Time.deltaTime * 4); canvas.enabled = all.alpha > 0.01f; if (!wait && !hunt) before = -1; if (hunt && Expedition.Left != before) { before = Expedition.Left; seen = Time.time + 6; next = 0; } if (!canvas.enabled) { first = true; return; }
            Transform e = p.eyes.transform; float d = (p.InHeadset ? 1.05f : 0.8f) * p.Size; Quaternion level = p.InHeadset ? Quaternion.Slerp(Quaternion.LookRotation(Flat(e.forward, p.Forward)), e.rotation, 0.55f) : e.rotation; Vector3 want = e.position + level * new Vector3(0, p.InHeadset ? -0.36f * p.Size : -0.42f * d, d); at = first || !p.InHeadset || (at - want).sqrMagnitude > 2.5f * p.Size ? want : Vector3.Lerp(at, want, Turn.Ease(Time.deltaTime, 9)); first = false;
            transform.position = at; transform.rotation = p.InHeadset ? Quaternion.LookRotation(at - e.position) : e.rotation; transform.localScale = full * p.Size; cards.SetActive(beast); if (beast) Cards(p); if ((next -= Time.deltaTime) > 0) return; next = 0.25f;
            if (wait) { int real = 0; for (int i = 0; i < r.Count; i++) if (!r.Row(i).stray) real++; Put(line, $"{Catalog.Modes[(int)r.Info.mode].title}. {(real == 1 ? "Only you so far" : real + " of you here")}. Code {r.Info.code}{(r.Leader && r.Info.count > 4 ? ". Start now from your menu" : "")}"); Put(clock, r.Info.count.ToString()); clock.color = Palette.Accent; strip.color = Palette.Ground; return; }
            GameDirector g = GameDirector.Instance; if (!g) return; if (g.Sandbox) { Put(line, Proving.Crowd()); Put(clock, ""); strip.color = Palette.Ground; return; } float left = g.Limit - g.Elapsed, until = Hunter.Until; if (until > 0) { Put(line, beast ? "Changing. Let them run" : "Run. It is not awake yet"); Put(clock, Mathf.CeilToInt(until).ToString()); clock.color = Palette.Bad; return; }
            int n = Expedition.Left; string who = n == 1 ? "1 ape left" : n + " apes left"; GoalNet o = g.Goal; Put(line, o.stage == 2 ? who + ". The lift is open" : o.stage == 1 ? who + ". The lift is coming" : o.total > 0 ? $"{who}. Amber {o.done} of {o.total}" : who); Put(clock, Palette.Clock(left)); clock.color = left < 60 ? Palette.Bad : Palette.Accent;
        }
        private static Vector3 Flat(Vector3 f, Vector3 other) { f.y = 0; if (f.sqrMagnitude < 0.01f) { f = other; f.y = 0; } return f.sqrMagnitude < 1e-4f ? Vector3.forward : f.normalized; }
        private void Cards(PlayerRig p)
        {
            Hunter h = Hunter.Instance; bool shape = GameDirector.Instance.Mode == GameMode.Shapeshifter; Hunter.Me(out PlayerRow me);
            for (int i = 0; i < 4; i++)
            {
                Power k = (Power)i; PowerCard c = powers[i]; bool on = (k != Power.Mask || shape) && (k != Power.Dread || RoomState.Instance.Info.mode != GameMode.Infection || me.wants); if (c.group.gameObject.activeSelf != on) c.group.gameObject.SetActive(on); if (!on) continue; float left = Mathf.Max(h.Left(k), Hunter.Until), charge = Hunter.Until > 0 ? 0 : h.Charge(k); bool can = h.Has(k), ready = can && left <= 0;
                c.group.alpha = can ? 1 : 0.35f; c.charge.anchorMax = new Vector2(charge, 1); c.edge.color = ready ? Palette.Bad : Palette.Line; c.icon.color = ready ? Palette.Text : Palette.Dim; c.title.color = ready ? Palette.Text : Palette.Dim; if (k != Power.Mask) { Sprite pic = pictures[(int)me.kind * 3 + i]; if (c.icon.sprite != pic) c.icon.sprite = pic; } Put(c.title, k == Power.Mask ? me.masked ? "Show yourself" : "Hide again" : Catalog.Of(me.kind).powers[i]); Put(c.key, ControlNames.Of(k, p.controls[0].style)); Put(c.wait, left > 0.4f && can ? Mathf.CeilToInt(left).ToString() : "");
            }
        }
        private static void Put(TMP_Text t, string s) { if (t.text != s) t.text = s; }
    }
}
