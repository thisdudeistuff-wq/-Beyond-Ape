using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BeyondApe.Core;
using NUnit.Framework;

namespace BeyondApe.Tests
{
    /// <summary>Real money: nobody pays twice for one pack, nobody pays for nothing, and what was paid for always arrives.</summary>
    public sealed class SaleTests
    {
        private sealed class Shop : Till
        {
            public readonly List<string> owned = new List<string>(); public int charged; public bool shut, lost; public PayResult next = PayResult.Paid;
            public override Task<string> Open() => Task.FromResult(shut ? "Shut." : null);
            public override Task<Dictionary<string, string>> Prices(string[] packs) => Task.FromResult(packs.ToDictionary(p => p, p => "$1.99"));
            public override Task<List<string>> Owed() => Task.FromResult(lost ? null : owned.ToList());
            public override Task<PayResult> Pay(string pack) { if (next != PayResult.Cancelled) { charged++; owned.Add(pack); } return Task.FromResult(next); }
            public override Task<(string user, string proof)> Buyer() => Task.FromResult(("42", "proof"));
        }
        private Shop shop; private Sale sale; private string note; private bool server, answers; private readonly List<string> coins = new List<string>(), open = new List<string>(), said = new List<string>();
        [SetUp] public void Fresh() { shop = new Shop(); note = ""; server = answers = true; coins.Clear(); open.Clear(); said.Clear(); sale = Make(); }
        private Sale Make() => new Sale(shop) { trusted = () => server, wait = _ => Task.CompletedTask, open = () => open, read = () => note, write = s => note = s, say = said.Add, claim = (user, proof, pack) => { if (!answers) return Task.FromResult("No answer."); if (!shop.owned.Remove(pack) && !open.Remove(pack)) return Task.FromResult(Ledger.NoBill); coins.Add(pack); return Task.FromResult(""); } };

        [Test] public void APackIsPaidOnceAndArrivesOnce() { Assert.IsTrue(sale.Step().Result); Assert.AreEqual("$1.99", sale.Price("coins_700")); Assert.AreEqual("", sale.Buy("coins_700").Result); Assert.AreEqual(1, shop.charged); CollectionAssert.AreEqual(new[] { "coins_700" }, coins); Assert.IsTrue(sale.Step().Result); Assert.AreEqual(1, coins.Count); Assert.AreEqual("", note); }
        [Test] public void ChangingYourMindCostsNothing() { sale.Step().Wait(); shop.next = PayResult.Cancelled; Assert.AreEqual("Nothing was bought.", sale.Buy("coins_250").Result); Assert.AreEqual(0, shop.charged); Assert.IsEmpty(coins); }
        [Test] public void WhatWasPaidForArrivesLater()
        {
            sale.Step().Wait(); answers = false; StringAssert.StartsWith("You paid", sale.Buy("coins_1500").Result); StringAssert.StartsWith("You already paid", sale.Buy("coins_1500").Result); Assert.AreEqual(1, shop.charged, "charged twice"); Assert.IsEmpty(coins);
            answers = true; sale = Make(); Assert.IsTrue(sale.Step().Result, "the game was started again"); CollectionAssert.AreEqual(new[] { "coins_1500" }, coins); Assert.AreEqual(1, said.Count); Assert.AreEqual("", note);
        }
        [Test] public void AnOpenPaymentIsFinishedBeforeTheSamePackIsSoldAgain() { open.Add("coins_4000"); sale.Step().Wait(); CollectionAssert.AreEqual(new[] { "coins_4000" }, coins, "only the account knew about it"); answers = false; open.Add("coins_4000"); StringAssert.StartsWith("You already paid", sale.Buy("coins_4000").Result); Assert.AreEqual(0, shop.charged); }
        [Test] public void NothingIsSoldWhenSomethingIsMissing()
        {
            Assert.IsNotEmpty(sale.Buy("coins_250").Result); shop.shut = true; Assert.IsFalse(sale.Step().Result); Assert.AreEqual("Shut.", sale.Trouble); Assert.IsNull(sale.Price("coins_250")); Assert.AreEqual("Shut.", sale.Buy("coins_250").Result);
            shop.shut = false; server = false; sale.Step().Wait(); Assert.IsNull(sale.Trouble); Assert.IsNotEmpty(sale.Buy("coins_250").Result); server = true; Assert.IsNotEmpty(sale.Buy("coins_9").Result); shop.lost = true; Assert.IsNotEmpty(sale.Buy("coins_250").Result); Assert.AreEqual(0, shop.charged);
        }
    }
}
