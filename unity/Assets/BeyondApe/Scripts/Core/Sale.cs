using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace BeyondApe.Core
{
    public enum PayResult { Paid, Cancelled, Failed }

    /// <summary>One store's own part of a sale: opening, prices, checkout, and what it says is paid for. Nothing here hands out Coins.</summary>
    public abstract class Till
    {
        /// <returns>Null once it is open, or what is wrong, in words for players.</returns>
        public abstract Task<string> Open();
        /// <returns>The price of every pack on sale, in the buyer's own money, or null when the store did not answer.</returns>
        public abstract Task<Dictionary<string, string>> Prices(string[] packs);
        /// <returns>The packs that are paid for and not yet turned into Coins, or null when the store did not answer.</returns>
        public abstract Task<List<string>> Owed();
        public abstract Task<PayResult> Pay(string pack);
        /// <returns>Who is buying, with something only the store can have given them and that works once. No proof when the store did not answer.</returns>
        public abstract Task<(string user, string proof)> Buyer();
    }

    /// <summary>
    /// Selling Coins for real money. The store takes the money, the account server asks the store whether it was paid and hands out the Coins, and this keeps at it until both have happened:
    /// after a crash, without internet, or the next day. A pack that is already paid for is never charged again.
    /// </summary>
    public sealed class Sale
    {
        private static readonly string[] Packs = Wares.CoinPacks.Select(p => p.id).ToArray();
        /// <summary>Asks the account server for the Coins of a pack: buyer, proof, pack. Returns "" or what went wrong.</summary>
        public Func<string, string, string, Task<string>> claim;
        /// <summary>Whether the account is on the server.</summary>
        public Func<bool> trusted;
        /// <summary>Packs that the account knows are not finished. This device may know nothing of them, after the game was installed anew.</summary>
        public Func<List<string>> open;
        public Func<int, Task> wait;
        /// <summary>Something to tell the player, something for the log, and a price or a trouble that has changed.</summary>
        public Action<string> say = s => { }, log = s => { }; public Action changed = () => { };
        /// <summary>A line of text that is still there after the game was closed.</summary>
        public Func<string> read; public Action<string> write;

        private readonly Till till; public Sale(Till till) { this.till = till; }
        private readonly SemaphoreSlim turn = new SemaphoreSlim(1, 1); private Dictionary<string, string> prices = new Dictionary<string, string>(); private bool ready, due = true;

        public string Trouble { get; private set; }
        public string Price(string pack) => ready && prices.TryGetValue(pack, out string p) ? p : null;

        /// <summary>Opens the store, and brings in whatever was paid for and never arrived. Runs for as long as the game does.</summary>
        public async Task Run()
        {
            try { for (int miss = 0; ;) { bool idle = await Step(); miss = idle ? 0 : miss + 1; await wait(idle ? 5000 : Math.Min(120000, 3000 * miss)); } }
            catch (OperationCanceledException) { } // the game is closing
        }
        /// <returns>True when there is nothing left to do.</returns>
        public async Task<bool> Step() { if (!ready) await Start(); if (ready && due && trusted()) due = !await Collect(); return ready && !due; }

        private async Task Start()
        {
            string no = await Safe(till.Open, "The store did not answer."); if (no == null) { Dictionary<string, string> p = await Safe<Dictionary<string, string>>(() => till.Prices(Packs), null); if (p == null) no = "The store did not answer."; else if (p.Count == 0) no = "The store has no Coins on sale yet."; else prices = p; }
            bool news = no != Trouble || no == null; Trouble = no; ready = no == null; if (news) { if (no != null) log("Coins can't be sold: " + no); changed(); }
        }

        /// <returns>True when nothing is owed any more.</returns>
        private async Task<bool> Collect()
        {
            await turn.WaitAsync(); try
            {
                List<string> store = await Owed(); if (store == null) return false; bool all = true;
                foreach (string p in store.Union(Mine()).ToList()) { bool sure = store.Contains(p); string no = await Settle(p, sure); if (no.Length == 0) say($"The {Wares.CoinPacks.First(c => c.id == p).coins:N0} Coins you bought are in your account"); else if (sure || no != Ledger.NoBill) all = false; }
                return all;
            }
            finally { turn.Release(); }
        }

        public async Task<string> Buy(string pack)
        {
            if (!ready) return Trouble ?? "The store is still opening."; if (!trusted()) return "Coins can be bought once you are connected to the account server."; if (!Packs.Contains(pack)) return "That is not one of ours.";
            await turn.WaitAsync(); try
            {
                List<string> store = await Owed(); if (store == null) return "The store did not answer. Nothing was bought.";
                if (store.Contains(pack) || Mine().Contains(pack)) { string old = await Settle(pack, store.Contains(pack)); if (old.Length == 0) return ""; if (store.Contains(pack) || old != Ledger.NoBill) { due = true; return "You already paid for this pack, so you were not charged again. The Coins are on their way."; } }
                PayResult r = await Safe(() => till.Pay(pack), PayResult.Failed); if (r == PayResult.Cancelled) return "Nothing was bought.";
                if (r == PayResult.Failed) { store = await Owed(); if (store == null) { due = true; return "The store did not answer. If you were charged, the Coins arrive by themselves."; } if (!store.Contains(pack)) return "The store did not finish this. Nothing was bought."; }
                if ((await Settle(pack, true)).Length == 0) return ""; due = true; return "You paid, and the Coins are on their way. They arrive as soon as the account server answers.";
            }
            finally { turn.Release(); }
        }

        /// <summary>Ask the account server for the Coins. What is asked for is written down on this device first, because the store forgets a pack as soon as it is used up.</summary>
        private async Task<string> Settle(string pack, bool sure)
        {
            Note(pack, true); string no = "The store did not say who you are.";
            for (int i = 0; i < 3; i++)
            {
                if (i > 0) await wait(1500 * i); (string user, string proof) b = await Safe(till.Buyer, (null, null)); if (string.IsNullOrEmpty(b.user) || string.IsNullOrEmpty(b.proof)) continue;
                no = await Safe(() => claim(b.user, b.proof, pack), "The account server did not answer."); if (no.Length == 0) { Note(pack, false); return ""; } if (no == Ledger.NoBill && !sure) { Note(pack, false); return no; }
            }
            log($"The Coins of {pack} have not arrived yet: {no}"); return no;
        }

        private async Task<List<string>> Owed() { List<string> l = await Safe<List<string>>(till.Owed, null); return l?.Where(Packs.Contains).Distinct().ToList(); }
        private List<string> Noted() => (read() ?? "").Split(',').Where(Packs.Contains).Distinct().ToList();
        private List<string> Mine() => Noted().Union(open()).Where(Packs.Contains).ToList();
        private void Note(string pack, bool owed) { List<string> l = Noted(); if (l.Contains(pack) == owed) return; if (owed) l.Add(pack); else l.Remove(pack); write(string.Join(",", l)); }
        /// <summary>A store that breaks must not take the game with it.</summary>
        private async Task<T> Safe<T>(Func<Task<T>> what, T otherwise) { try { return await what(); } catch (Exception e) when (!(e is OperationCanceledException)) { log(e.ToString()); return otherwise; } }
    }
}
