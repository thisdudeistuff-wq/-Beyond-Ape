using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BeyondApe.Core;
using Oculus.Platform;
using Oculus.Platform.Models;
using UnityEngine;
using UnityEngine.Scripting;
using Horizon = Oculus.Platform.Core;

[assembly: AlwaysLinkAssembly]

namespace BeyondApe.MetaStore
{
    /// <summary>
    /// Meta's store on a Quest: prices, checkout and purchases, through Meta's own Platform SDK. It is only part of the game once Beyond Ape > Real Money Shop has added that SDK.
    /// Meta's window takes the payment, so the game never sees a card or a password.
    /// </summary>
    [Preserve]
    public sealed class MetaTill : Till
    {
        [Preserve, RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Begin()
        {
            if (UnityEngine.Application.platform != RuntimePlatform.Android) return; string app = ShopKey.Load(); if (app == null) return; TillShop.Open(new MetaTill(app));
        }

        private readonly string app; private string user; private MetaTill(string app) { this.app = app; }

        public override async Task<string> Open()
        {
            if (!Horizon.IsInitialized()) { Message<PlatformInitialize> m = await Soon(Horizon.AsyncInitialize(app)); if (Bad(m, "start") || !Horizon.IsInitialized()) return "The Meta store did not answer."; }
            Message may = await Soon(Entitlements.IsUserEntitledToApplication()); if (may == null) return "The Meta store did not answer."; if (Bad(may, "check this copy")) return "Coins can only be bought in the copy of the game that comes from Meta.";
            Message<User> me = await Soon(Users.GetLoggedInUser()); if (Bad(me, "say who is playing") || me.Data == null || me.Data.ID == 0) return "Meta did not say who you are."; user = me.Data.ID.ToString(); return null;
        }
        public override async Task<Dictionary<string, string>> Prices(string[] packs)
        {
            Message<ProductList> m = await Soon(IAP.GetProductsBySKU(packs)); if (Bad(m, "list its prices")) return null; var d = new Dictionary<string, string>();
            for (ProductList l = m.Data; l != null;) { foreach (Product p in l) if (packs.Contains(p.Sku) && !string.IsNullOrEmpty(p.FormattedPrice)) d[p.Sku] = p.FormattedPrice; if (!l.HasNextPage) break; m = await Soon(IAP.GetNextProductListPage(l)); if (Bad(m, "list more prices")) break; l = m.Data; }
            return d;
        }
        public override async Task<List<string>> Owed()
        {
            Message<PurchaseList> m = await Soon(IAP.GetViewerPurchases()); if (Bad(m, "list what was bought")) return null; var r = new List<string>();
            for (PurchaseList l = m.Data; l != null;) { foreach (Purchase p in l) r.Add(p.Sku); if (!l.HasNextPage) break; m = await Soon(IAP.GetNextPurchaseListPage(l)); if (Bad(m, "list more of what was bought")) return null; l = m.Data; }
            return r;
        }
        public override async Task<PayResult> Pay(string pack)
        {
            Message<Purchase> m = await Soon(IAP.LaunchCheckoutFlow(pack), 15 * 60000); if (m == null) return PayResult.Failed; if (!m.IsError) return m.Data != null && m.Data.Sku == pack ? PayResult.Paid : PayResult.Failed;
            if ((m.GetError()?.Message ?? "").IndexOf("cancel", StringComparison.OrdinalIgnoreCase) >= 0) return PayResult.Cancelled; Bad(m, "finish the checkout"); return PayResult.Failed;
        }
        public override async Task<(string user, string proof)> Buyer() { Message<UserProof> m = await Soon(Users.GetUserProof()); return Bad(m, "prove who is playing") ? (null, null) : (user, m.Data?.Value); }

        // ---- waiting for Meta ----------------------------------------------------------------------------------------------------
        private static async Task<Message<T>> Soon<T>(Request<T> r, int ms = 25000) { if (r == null) return null; Task<Message<T>> t = Answer(r); return await Task.WhenAny(t, Task.Delay(ms)) == t ? await t : null; }
        private static async Task<Message> Soon(Request r, int ms = 25000) { if (r == null) return null; Task<Message> t = Answer(r); return await Task.WhenAny(t, Task.Delay(ms)) == t ? await t : null; }
        private static async Task<Message<T>> Answer<T>(Request<T> r) => await r;
        private static async Task<Message> Answer(Request r) => await r;
        private static bool Bad(Message m, string what) { if (m != null && !m.IsError) return false; Error e = m?.GetError(); Debug.LogWarning($"The Meta store could not {what}: {(e == null ? "no answer" : $"{e.Code} {e.Message}")}"); return true; }
    }
}
