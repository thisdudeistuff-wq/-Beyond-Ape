using System;
using BeyondApe.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BeyondApe
{
    [Serializable] public sealed class OutfitCell { public UiButton cell; public Image picture; public TMP_Text name, state; public Image tick, amber; }

    /// <summary>The Outfitter: pickaxes, backpacks, deeper parts of the mine, paint for the pickaxe, and how a checkmate looks.</summary>
    public sealed class OutfitScreen : Panel
    {
        public static OutfitScreen Instance { get; private set; }
        public UiChoice tabs = new UiChoice(); public TMP_Text amber, coins; public OutfitCell[] cells = new OutfitCell[6]; public Image picture; public TMP_Text title, rarity, blurb, price, missing; public TMP_Text[] facts = new TMP_Text[3], values = new TMP_Text[3]; public RectTransform[] bars = new RectTransform[3]; public GameObject cost; public Image priceAmber, priceCoin; public UiButton buy;
        [Tooltip("Pickaxes, backpacks, galleries, paints, checkmates.")] public Sprite[] pictures = new Sprite[25]; private int tab, at; private bool sure; private float sureAt;

        private static int Count(int t) => t switch { 0 => Wares.Picks.Length, 1 => Wares.Packs.Length, 2 => Wares.Galleries.Length, 3 => Wares.Finishes.Length, _ => Wares.Mates.Length - 1 };
        /// <summary>Paints and checkmates: bought in any order, and worn or not.</summary>
        private static bool Loose(int t) => t >= 3;
        private static string Id(int t, int i) => t == 3 ? Wares.Finishes[i].id : Wares.Mates[i + 1].id;
        private static string Worn(int t) => t == 3 ? Bank.Account.finish : Bank.Account.mate;
        private static int Have(int t) { Account a = Bank.Account; return t switch { 0 => a.pick, 1 => a.pack, 2 => a.gallery, _ => -1 }; }
        private static readonly int[] First = { 0, 6, 11, 14, 19 };
        private void Awake()
        {
            Instance = this; tabs.Bind(i => Turn(i, Mathf.Min(Count(i) - 1, i == 3 ? Mathf.Max(0, Wares.PaintOf(Bank.Account.finish) - 1) : i == 4 ? Mathf.Max(0, Wares.MateOf(Bank.Account.mate) - 1) : Have(i) + 1))); for (int i = 0; i < cells.Length; i++) { int k = i; cells[i].cell.Clicked += () => Turn(tab, k); } buy.Clicked += Buy; at = 1;
        }
        private void OnDestroy() { if (Instance == this) Instance = null; }
        /// <summary>Show one thing, from here or from the rack beside the screen.</summary>
        public void Turn(int t, int i) { tab = t; at = Mathf.Clamp(i, 0, Count(t) - 1); sure = false; Dirty(); }

        private void Buy()
        {
            string why; if (Loose(tab)) { string id = Id(tab, at); What(tab, at, out string n, out _, out int coin, out _); if (Profile.Owns(id)) { if (Bank.Ask(tab == 3 ? Ask.Paint : Ask.Mate, out why, Worn(tab) == id ? "" : id)) Sound.Ui("ui_good", 0.7f); return; } if (coin > 0 && !Sure()) return; if (!Bank.Ask(Ask.Buy, out why, id)) { App.Say(why, Tone.Bad); return; } Sound.Ui("buy"); App.Say(tab == 3 ? $"{n}: your pickaxe wears it now" : $"{n}: your next checkmate looks like this", Tone.Good); return; }
            string name = tab == 0 ? Wares.Picks[at].name : tab == 1 ? Wares.Packs[at].name : Wares.Galleries[at].name; if (!Bank.Ask(tab == 0 ? Ask.Pick : tab == 1 ? Ask.Pack : Ask.Gallery, out why, null, at)) { App.Say(why, Tone.Bad); return; } Sound.Ui("buy"); App.Say(tab == 2 ? $"{name} is open" : $"{name} is yours", Tone.Good); if (at + 1 < Count(tab)) at++; Dirty();
        }
        private bool Sure() { if (sure && Time.time - sureAt < 5) { sure = false; return true; } sure = true; sureAt = Time.time; Dirty(); return false; }
        protected override float Every => 1;

        protected override void Draw()
        {
            Account a = Bank.Account; int level = a.Level, have = Have(tab); if (sure && Time.time - sureAt > 5) sure = false; tabs.Show(tab); Put(amber, a.amber.ToString()); Put(coins, a.coins.ToString());
            for (int i = 0; i < cells.Length; i++)
            {
                OutfitCell c = cells[i]; bool on = i < Count(tab); if (c.cell.gameObject.activeSelf != on) c.cell.gameObject.SetActive(on); if (!on) continue; What(tab, i, out string n, out int p, out int k, out int l); bool own = Loose(tab) ? Profile.Owns(Id(tab, i)) : i <= have, used = Loose(tab) ? Worn(tab) == Id(tab, i) : tab == 2 ? i <= have : i == have; c.cell.Chosen = i == at; c.picture.sprite = pictures[First[tab] + i]; Put(c.name, n); c.tick.enabled = own; c.amber.enabled = !own && k == 0;
                Put(c.state, own ? tab == 2 ? "Open" : used ? "In use" : Loose(tab) ? "Yours" : "Replaced" : level < l ? "Level " + l : k > 0 ? k + " Coins" : p.ToString()); c.state.color = own ? used ? Palette.Good : Palette.Dim : level < l ? Palette.Bad : (k > 0 ? a.coins >= k : a.amber >= p) ? Palette.Text : Palette.Dim;
            }
            What(tab, at, out string name, out int cash, out int coin, out int needs); bool mine = Loose(tab) ? Profile.Owns(Id(tab, at)) : at <= have; picture.sprite = pictures[First[tab] + at]; Put(title, name); for (int i = 0; i < 3; i++) Fact(i, "", "", 0);
            if (tab == 0) { Pick p = Wares.Picks[at]; Put(rarity, p.rarity); Put(blurb, p.line); Fact(0, "Mining power", p.power.ToString("0.0"), p.power / 7.5f); Fact(1, "Blows a second", (1 / p.gap).ToString("0.0"), 0.32f / p.gap); Fact(2, "Breaks", Best(p.power), 0); }
            else if (tab == 1) { Pack p = Wares.Packs[at]; Put(rarity, at == a.pack ? $"{a.Load} of {p.holds} lumps in it" : ""); Put(blurb, "What it holds is what one trip can earn you."); Fact(0, "Holds", p.holds + " lumps", p.holds / (float)Wares.MostLoad); }
            else if (tab == 2) { Gallery g = Wares.Galleries[at]; Put(rarity, at == 0 ? "Always open" : "A deeper part of the mine"); Put(blurb, g.line); int n = 0; foreach (Ore o in Wares.Ores) if (o.area == at && n < 3) Fact(n++, o.name, $"{o.worth[0]} to {o.worth[2]} amber", o.worth[2] / 1455f); }
            else if (tab == 3) { Put(rarity, "Paint for any pickaxe. It only looks good"); Put(blurb, Wares.Finishes[at].line); }
            else { Put(rarity, "How your checkmates look"); Put(blurb, Wares.Mates[at + 1].line); Fact(0, "Watch it first", "at a chess table", 0); }
            bool next = Loose(tab) || at == have + 1, able = level >= needs && next && (coin > 0 ? a.coins >= coin : a.amber >= cash); cost.SetActive(!mine); priceAmber.enabled = coin == 0; priceCoin.enabled = coin > 0; Put(price, (coin > 0 ? coin : cash).ToString()); price.color = able ? Palette.Accent : Palette.Bad;
            Put(missing, mine ? "" : level < needs ? $"Needs level {needs}" : !next ? "Get the one before it first" : able ? "" : coin > 0 ? $"{coin - a.coins} more Coins" : $"{cash - a.amber} more amber"); buy.Text = Loose(tab) && mine ? Worn(tab) == Id(tab, at) ? "Take it off" : "Use it" : mine ? tab == 2 ? "Open" : "Yours" : sure ? "Tap again to pay" : tab == 2 ? "Unlock" : "Buy"; buy.Usable = mine ? Loose(tab) : able;
        }
        private static void What(int t, int i, out string name, out int amber, out int coins, out int level)
        {
            coins = 0; level = 1; switch (t) { case 0: name = Wares.Picks[i].name; amber = Wares.Picks[i].price; level = Wares.Picks[i].level; return; case 1: name = Wares.Packs[i].name; amber = Wares.Packs[i].price; level = Wares.Packs[i].level; return; case 2: name = Wares.Galleries[i].name; amber = Wares.Galleries[i].price; level = Wares.Galleries[i].level; return; case 4: name = Wares.Mates[i + 1].name; amber = Wares.Mates[i + 1].price; coins = Wares.Mates[i + 1].coins; return; default: name = Wares.Finishes[i].name; amber = Wares.Finishes[i].price; coins = Wares.Finishes[i].coins; return; }
        }
        private static string Best(float power) { string s = ""; foreach (Ore o in Wares.Ores) if (o.power <= power + 0.001f) s = o.name.ToLowerInvariant(); return s == Wares.Ores[0].name.ToLowerInvariant() ? "only " + s : "up to " + s; }
        private void Fact(int i, string l, string v, float k) { bool on = l.Length > 0; if (facts[i].gameObject.activeSelf != on) { facts[i].gameObject.SetActive(on); values[i].gameObject.SetActive(on); } bool bar = k > 0; GameObject rail = bars[i].parent.gameObject; if (rail.activeSelf != bar) rail.SetActive(bar); if (!on) return; Put(facts[i], l); Put(values[i], v); bars[i].anchorMax = new Vector2(Mathf.Clamp(k, 0.02f, 1), 1); }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Clear() => Instance = null;
    }
}
