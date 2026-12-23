using System;
using System.Collections.Generic;
using BeyondApe.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BeyondApe
{
    [Serializable] public sealed class FurCell { public UiButton cell; public Image swatch; public TMP_Text name, state; }
    [Serializable] public sealed class WearCell { public UiButton cell; public Image picture, nothing, amber; public TMP_Text name, blurb, price; }

    /// <summary>Change what you wear, by the mirror.</summary>
    public sealed class WardrobeScreen : Panel
    {
        public UiChoice tabs = new UiChoice(); public GameObject furs, wear; public FurCell[] furCells = new FurCell[12]; public WearCell[] wearCells = new WearCell[8]; private int tab; private readonly List<Cosmetic> shown = new List<Cosmetic>();
        private void Awake()
        {
            tabs.Bind(i => { tab = i; ShopScreen.Undress(); Dirty(); }); for (int i = 0; i < furCells.Length; i++) { int k = i; furCells[i].swatch.color = Palette.Fur(i); furCells[i].name.text = Catalog.Furs[i].name; furCells[i].cell.Clicked += () => { ShopScreen.Undress(); Profile.Fur(k); }; }
            for (int i = 0; i < wearCells.Length; i++) { int k = i; wearCells[i].cell.Clicked += () => { if (k >= shown.Count) return; Cosmetic c = shown[k]; ShopScreen.Undress(); if (c == null) Profile.Equip((Slot)(tab - 1), null); else if (Profile.Owns(c.id)) Profile.Equip(c.slot, c.id); else { ShopScreen.Try(c.id, false); App.Say($"{c.name} is for sale at the shop next door"); } }; }
        }
        protected override void Draw()
        {
            tabs.Show(tab); furs.SetActive(tab == 0); wear.SetActive(tab > 0); Look l = Profile.Look; if (tab == 0) { for (int i = 0; i < furCells.Length; i++) { bool on = l.fur == i; furCells[i].cell.Chosen = on; Put(furCells[i].state, on ? "Wearing" : "Wear"); furCells[i].state.color = on ? Palette.Good : Palette.Dim; } return; }
            var slot = (Slot)(tab - 1); shown.Clear(); shown.Add(null); foreach (Cosmetic c in Catalog.Cosmetics) if (c.slot == slot && Profile.Owns(c.id)) shown.Add(c); foreach (Cosmetic c in Catalog.Cosmetics) if (c.slot == slot && !Profile.Owns(c.id)) shown.Add(c);
            for (int i = 0; i < wearCells.Length; i++)
            {
                WearCell w = wearCells[i]; bool any = i < shown.Count; w.cell.gameObject.SetActive(any); if (!any) continue; Cosmetic c = shown[i]; bool have = c == null || Profile.Owns(c.id); w.cell.Chosen = l[slot] == (c?.id ?? ""); w.nothing.enabled = c == null; w.picture.enabled = c != null; if (c != null) w.picture.sprite = Library.Active.Image("wear_" + c.id); w.picture.color = new Color(1, 1, 1, have ? 1 : 0.38f);
                Put(w.name, c?.name ?? "Nothing"); w.name.color = have ? Palette.Text : Palette.Dim; Put(w.blurb, have ? c?.blurb ?? "Travel light." : ""); Put(w.price, have ? "" : c.price.ToString()); w.amber.enabled = !have;
            }
        }
    }
}
