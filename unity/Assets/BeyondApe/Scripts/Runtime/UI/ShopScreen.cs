using System;
using BeyondApe.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BeyondApe
{
    [Serializable] public sealed class WareCell { public UiButton cell; public Image picture; public TMP_Text name, state, level; public Image amber, tick; }

    /// <summary>The shop counter. Pick something and you are wearing it in the mirror at once; pay and it is yours.</summary>
    public sealed class ShopScreen : Panel
    {
        /// <summary>The item being looked at, on any screen or plinth.</summary>
        public static int Picked { get; private set; }
        public static event Action Turned;
        public TMP_Text amber; public WareCell[] cells = new WareCell[15]; public Image picture; public TMP_Text title, where, blurb, price, missing; public GameObject cost; public UiButton buy;
        private static readonly string[] Where = { "Worn on the head", "Worn on the face", "Worn around the neck", "Worn on the back" };

        /// <summary>Try something on. Only you see it until you buy it.</summary>
        public static void Try(string id, bool say)
        {
            int i = Array.FindIndex(Catalog.Cosmetics, c => c.id == id); if (i < 0) return; Picked = i; Cosmetic c = Catalog.Cosmetics[i]; Look l = Profile.Look; l[c.slot] = id; if (NetPlayer.Mine) NetPlayer.Mine.Preview = l.Pack(); if (say) App.Say($"{c.name}: look in the mirror", Tone.Dim, "ui_info"); Turned?.Invoke();
        }
        /// <summary>Back to what you really own.</summary>
        public static void Undress() { if (NetPlayer.Mine) NetPlayer.Mine.Preview = null; }

        private void Awake()
        {
            for (int i = 0; i < cells.Length; i++) { Cosmetic c = Catalog.Cosmetics[i]; cells[i].picture.sprite = Library.Active.Image("wear_" + c.id); cells[i].name.text = c.name; cells[i].cell.Clicked += () => Try(c.id, false); }
            buy.Clicked += () => { Cosmetic c = Catalog.Cosmetics[Picked]; Undress(); if (Profile.Owns(c.id)) Profile.Equip(c.slot, Profile.Look[c.slot] == c.id ? null : c.id); else if (Profile.Buy(c.id, out string why)) { Sound.Ui("buy"); App.Say($"{c.name} is yours."); } else App.Say(why, Tone.Bad); };
        }
        protected override void OnEnable() { base.OnEnable(); Turned += Dirty; }
        protected override void OnDisable() { base.OnDisable(); Turned -= Dirty; Undress(); }
        protected override void Draw()
        {
            int coins = Profile.Data.amber, level = Profile.Level; Look look = Profile.Look; Put(amber, coins.ToString());
            for (int i = 0; i < cells.Length; i++) { Cosmetic q = Catalog.Cosmetics[i]; WareCell w = cells[i]; bool have = Profile.Owns(q.id); w.cell.Chosen = i == Picked; w.tick.enabled = have; w.amber.enabled = !have; Put(w.state, have ? look[q.slot] == q.id ? "Wearing" : "Owned" : q.price.ToString()); w.state.color = have ? Palette.Good : coins >= q.price ? Palette.Text : Palette.Bad; Put(w.level, !have && level < q.level ? "Lv " + q.level : ""); }
            Cosmetic c = Catalog.Cosmetics[Picked]; bool own = Profile.Owns(c.id), on = look[c.slot] == c.id; picture.sprite = Library.Active.Image("wear_" + c.id); Put(title, c.name); Put(where, Where[(int)c.slot]); Put(blurb, c.blurb); cost.SetActive(!own); Put(price, c.price.ToString()); price.color = coins >= c.price ? Palette.Accent : Palette.Bad; Put(missing, own ? "" : level < c.level ? $"Unlocks at level {c.level}" : coins < c.price ? $"{c.price - coins} more amber needed" : ""); buy.Text = own ? on ? "Take off" : "Wear it" : "Buy"; buy.Usable = own || coins >= c.price && level >= c.level;
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Clear() { Picked = 0; Turned = null; }
    }
}
