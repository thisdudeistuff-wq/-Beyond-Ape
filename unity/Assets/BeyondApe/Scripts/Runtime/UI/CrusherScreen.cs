using System;
using BeyondApe.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BeyondApe
{
    [Serializable] public sealed class OreRow { public TMP_Text name, count; public Image dot; }

    /// <summary>What is in my backpack, what the Crusher pays for it, and how far it is.</summary>
    public sealed class CrusherScreen : Panel
    {
        public OreRow[] rows = new OreRow[7]; public TMP_Text load, worth, xp, line; public RectTransform fill, done; public GameObject working;
        private void Awake() { for (int i = 0; i < rows.Length; i++) { Ore o = Wares.Ores[i]; rows[i].name.text = o.name; Color c = Palette.Hex(o.tint); rows[i].dot.color = Color.Lerp(c, Color.white, i == 0 ? 0.25f : 0.05f); } }
        protected override float Every => Crusher.Instance && Crusher.Instance.Mine >= 0 ? 0.1f : 1;
        protected override void Draw()
        {
            Account a = Bank.Account; Pack p = Wares.Packs[Bank.Bag]; Ledger.Worth(a.ore, out int amber, out int got); for (int i = 0; i < rows.Length; i++) { int n = a.ore[i]; Put(rows[i].count, n.ToString()); Color c = n > 0 ? Palette.Text : Palette.Faint; rows[i].count.color = c; rows[i].name.color = c; }
            Put(load, $"{a.Load} of {p.holds}"); load.color = Bank.Room == 0 ? Palette.Bad : Palette.Text; fill.anchorMax = new Vector2(Mathf.Clamp01(a.Load / (float)p.holds), 1); Put(worth, amber.ToString()); Put(xp, $"and {got} XP"); float k = Crusher.Instance ? Crusher.Instance.Mine : -1; working.SetActive(k >= 0); done.anchorMax = new Vector2(Mathf.Max(0, k), 1); Put(line, k >= 0 ? "Crushing" : a.Load == 0 ? "Bring ore from the mine" : "Pull the lever");
        }
    }
}
