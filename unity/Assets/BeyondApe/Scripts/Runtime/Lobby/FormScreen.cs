using System;
using BeyondApe.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BeyondApe
{
    [Serializable] public sealed class BeastCard { public UiButton card; public Image picture; public TMP_Text title, line, strong, weak, needs; public TMP_Text[] moves = new TMP_Text[3], does = new TMP_Text[3]; public GameObject locked; [Tooltip("Hidden while it is locked.")] public CanvasGroup facts; }

    /// <summary>In the keeper's room of the Night House: which of the monsters you turn into when you are the one it picks. Whether it picks you is not up to you.</summary>
    public sealed class FormScreen : Panel
    {
        public BeastCard[] beasts = new BeastCard[2]; public TMP_Text level, next; public RectTransform xp;
        private void Awake()
        {
            for (int i = 0; i < beasts.Length; i++)
            {
                BeastKind k = (BeastKind)i; BeastInfo b = Catalog.Of(k); BeastCard c = beasts[i]; c.title.text = b.The; c.line.text = b.line; c.strong.text = b.strong; c.weak.text = b.weak; c.needs.text = $"Reach level {b.level}"; for (int j = 0; j < 3; j++) { c.moves[j].text = b.moves[j]; c.does[j].text = b.how[j]; }
                c.card.Clicked += () => Pick(k);
            }
        }
        private void Pick(BeastKind k)
        {
            BeastInfo b = Catalog.Of(k); if (!Catalog.Unlocked(k, Profile.Level)) { Sound.Ui("ui_bad", 0.7f); App.Say($"{b.The} unlocks at level {b.level}. You are level {Profile.Level}.", Tone.Bad); return; }
            Profile.Choose(k); Sound.Play(b.roar, transform.position, 0.6f, 1, 2, 20); App.Say($"If it picks you, you are {b.The}.", Tone.Good); Dirty();
        }
        protected override float Every => 1;
        protected override void Draw()
        {
            for (int i = 0; i < beasts.Length; i++) { bool ok = Catalog.Unlocked((BeastKind)i, Profile.Level); BeastCard c = beasts[i]; c.locked.SetActive(!ok); c.facts.alpha = ok ? 1 : 0.55f; c.picture.color = ok ? Color.white : new Color(0.27f, 0.24f, 0.24f, 1); c.card.Chosen = ok && Profile.Monster == (BeastKind)i; }
            float far = Profile.Progress(out int left); Put(level, "Level " + Profile.Level); xp.anchorMax = new Vector2(Mathf.Max(0.02f, far), 1); Put(next, $"{left} XP to level {Profile.Level + 1}. {Profile.NextBeast()}.");
        }
    }
}
