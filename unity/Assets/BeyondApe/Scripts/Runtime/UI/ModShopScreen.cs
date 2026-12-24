using System;
using BeyondApe.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BeyondApe
{
    [Serializable] public sealed class ModCard { public TMP_Text price, state; public Image coin; public UiButton buy; }

    /// <summary>Where the three official mod menus are sold. Whoever moves up pays only the difference.</summary>
    public sealed class ModShopScreen : Panel
    {
        public TMP_Text balance; public ModCard[] cards = new ModCard[3]; private int asked = -1; private float askedAt;
        private void Awake() { for (int i = 0; i < 3; i++) { int k = i; cards[i].buy.Clicked += () => Buy(k); } }
        protected override float Every => 1;
        private void Buy(int i)
        {
            Account a = Bank.Account; if (a.ModTier > i) { App.Say("It is on the Mods page of your wrist menu"); return; } if (a.coins < Ledger.ModPrice(a, i)) { Sound.Ui("ui_bad", 0.7f); return; } if (asked != i || Time.time - askedAt > 5) { asked = i; askedAt = Time.time; Dirty(); return; }
            asked = -1; ModPack m = Wares.Mods[i]; if (!Bank.Ask(Ask.Buy, out string why, m.id)) { App.Say(why, Tone.Bad); return; } Sound.Ui("buy"); App.Title(m.name, "Open your wrist menu and choose Mods"); Dirty();
        }
        protected override void Draw()
        {
            Account a = Bank.Account; if (Time.time - askedAt > 5) asked = -1; Put(balance, a.coins.ToString("N0"));
            for (int i = 0; i < 3; i++) { ModCard c = cards[i]; int p = Ledger.ModPrice(a, i); bool own = a.ModTier > i, able = a.coins >= p; c.coin.enabled = !own; Put(c.price, own ? "" : p.ToString("N0")); c.price.color = able ? Palette.Accent : Palette.Bad; Put(c.state, own ? a.ModTier == i + 1 ? "This is your menu" : "Part of your menu" : able ? p < Wares.Mods[i].coins ? "Only the difference" : "" : $"{p - a.coins:N0} more Coins"); c.state.color = own ? Palette.Good : Palette.Dim; c.buy.Text = own ? "Yours" : asked == i ? "Tap again" : "Buy"; c.buy.Usable = own || able; }
        }
    }
}
