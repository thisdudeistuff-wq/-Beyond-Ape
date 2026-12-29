using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using BeyondApe.Core;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>Puts a store's till on the counter of the Vault. How a sale goes is in Sale.cs.</summary>
    public sealed class TillShop : ICoinShop
    {
        private const string Kept = "BeyondApe.CoinsOwed"; private readonly Sale sale;
        private TillShop(Till till)
        {
            CancellationToken over = Application.exitCancellationToken;
            sale = new Sale(till) { claim = Bank.Paid, trusted = () => Bank.Trusted, open = () => Ledger.Open(Bank.Account), wait = ms => Task.Delay(ms, over), say = s => App.Say(s, Tone.Good, "coins"), log = s => Debug.LogWarning(s), changed = CoinStore.Tell, read = () => PlayerPrefs.GetString(Kept, ""), write = s => { PlayerPrefs.SetString(Kept, s); PlayerPrefs.Save(); } };
        }
        public static void Open(Till till) { var s = new TillShop(till); CoinStore.Connect(s); _ = s.sale.Run(); }
        public string Trouble => sale.Trouble; public string Price(string pack) => sale.Price(pack); public Task<string> Buy(string pack) => sale.Buy(pack);
    }

    /// <summary>The game's number in Meta's store, put there by Beyond Ape > Real Money Shop. It is not a secret.</summary>
    public static class ShopKey
    {
        public const string File = "MetaApp";
        public static bool Fits(string id) => id != null && id.Length >= 10 && id.Length <= 20 && id.All(char.IsDigit);
        public static string Load() { var t = Resources.Load<TextAsset>(File); string id = t ? t.text.Trim() : null; return Fits(id) ? id : null; }
    }
}
