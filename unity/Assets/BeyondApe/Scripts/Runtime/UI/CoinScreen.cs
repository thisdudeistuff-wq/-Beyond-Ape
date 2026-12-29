using System;
using BeyondApe.Core;
using TMPro;
using UnityEngine;

namespace BeyondApe
{
    [Serializable] public sealed class CoinCell { public UiButton cell; public TMP_Text name, coins, price; }

    /// <summary>The Vault: Coins for money, when the game is connected to a shop. Without one it says so, and hands out Coins for trying things that stay on this device.</summary>
    public sealed class CoinScreen : Panel
    {
        public TMP_Text balance, notice; public CoinCell[] packs = new CoinCell[4]; public UiButton test; private bool waiting; private int asked = -1; private float askedAt;
        private void Awake() { for (int i = 0; i < packs.Length; i++) { int k = i; packs[i].cell.Clicked += () => Buy(k); CoinPack p = Wares.CoinPacks[i]; packs[i].name.text = p.name; packs[i].coins.text = p.coins.ToString("N0"); } test.Clicked += () => { if (Bank.Test(1000)) { Sound.Ui("coins", 0.9f); App.Say("1,000 test Coins. They only work on this device", Tone.Good); } else Sound.Ui("ui_bad", 0.6f); }; }
        protected override void OnEnable() { base.OnEnable(); CoinStore.Changed += Dirty; }
        protected override void OnDisable() { base.OnDisable(); CoinStore.Changed -= Dirty; }
        protected override float Every => 1;

        /// <summary>Real money takes two presses here, and the shop asks again itself.</summary>
        private async void Buy(int i)
        {
            ICoinShop s = CoinStore.Current; if (s == null || waiting || !Bank.Trusted) return; if (asked != i || Time.time - askedAt > 6) { asked = i; askedAt = Time.time; Dirty(); return; } asked = -1; waiting = true; Dirty();
            string why; try { why = await s.Buy(Wares.CoinPacks[i].id); } catch (Exception e) { Debug.LogException(e); why = "The shop did not answer. If you were charged, the Coins arrive next time you play."; } if (!this) return; waiting = false; if (why.Length == 0) { Sound.Ui("coins"); App.Say($"{Wares.CoinPacks[i].coins:N0} Coins are yours", Tone.Good); } else App.Say(why, Tone.Bad); Dirty();
        }
        protected override void Draw()
        {
            ICoinShop s = CoinStore.Current; bool open = s != null && Bank.Trusted; if (Time.time - askedAt > 6) asked = -1; Put(balance, Bank.Account.coins.ToString("N0"));
            for (int i = 0; i < packs.Length; i++) { string p = s?.Price(Wares.CoinPacks[i].id); packs[i].cell.Usable = open && !waiting && p != null; packs[i].cell.Chosen = asked == i; Put(packs[i].price, s == null ? "Not for sale yet" : asked == i ? "Tap again to pay" : p ?? (s.Trouble != null ? "Not for sale now" : "Asking the shop")); }
            bool free = s == null && Bank.Where == Bank.Place.Device; test.gameObject.SetActive(free); test.Usable = Bank.Account.coins < Bank.TestCoins; Put(notice, waiting ? "Waiting for the shop..." : free ? "No shop is connected to this copy of the game, so Coins cannot be bought. Test Coins are free, and stay on this device." : s == null ? "No shop is connected to this copy of the game, so Coins cannot be bought." : s.Trouble ?? (!Bank.Trusted ? "Coins can be bought once you are connected to the account server." : "Coins buy paint, special clothes and mod menus. They never make you stronger in a match."));
        }
    }
}
