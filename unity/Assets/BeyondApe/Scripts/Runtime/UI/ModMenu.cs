using System;
using BeyondApe.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BeyondApe
{
    [Serializable] public sealed class ModSwitch { public UiButton button; public TMP_Text state, help; public Graphic lamp; }

    /// <summary>
    /// The Mods page of the wrist menu. Its first part is there for everybody: call up any ore in any size, and any backpack. The other three belong to the official menus,
    /// each with a look of its own; whoever owns a bigger one turns the pages of the smaller ones too.
    /// </summary>
    public sealed class ModMenu : Panel
    {
        [Tooltip("Spawn, and then the three official menus.")] public UiChoice tiers = new UiChoice(); public GameObject[] looks = new GameObject[3]; public ModSwitch[] switches = new ModSwitch[12]; public GameObject spawn, elsewhere; public TMP_Text why; public UiButton allOff; public Color[] lit = new Color[3];
        [Tooltip("How big the ore should be.")] public UiChoice sizes = new UiChoice(); [Tooltip("One for every ore, and one for every backpack.")] public UiButton[] ores = new UiButton[6], bags = new UiButton[5]; public UiButton bare, clear; public TMP_Text tip, more;
        private static int size; private int at = -1; private float pressed;
        private void Awake()
        {
            tiers.Bind(i => { if (i <= Mods.Tier) at = i; Dirty(); }); for (int i = 0; i < 12; i++) { Mod m = (Mod)i; switches[i].button.Clicked += () => { if (Mods.Instance) Mods.Instance.Flip(m, !Mods.Set(m)); }; } allOff.Clicked += () => { if (Mods.Instance) Mods.Instance.AllOff(); };
            for (int i = 0; i < ores.Length; i++) { int n = i; ores[i].Clicked += () => Call(ItemKind.Lump, Wares.Lump(n, size)); } sizes.Bind(i => { size = i; Dirty(); }); for (int i = 0; i < bags.Length; i++) { int n = i; bags[i].Clicked += () => Call(ItemKind.Bag, n); } bare.Clicked += () => { if (Commons.Instance) Commons.Instance.Bare(); }; clear.Clicked += () => { if (Commons.Instance) Commons.Instance.Sweep(); };
        }
        /// <summary>Ask the host for one. With a keyboard there is no reaching behind a shoulder, so a backpack goes straight onto the back.</summary>
        private void Call(ItemKind kind, int which) { if (!Commons.Instance || Time.unscaledTime - pressed < 0.13f) return; pressed = Time.unscaledTime; Commons.Instance.Spawn(kind, which, kind == ItemKind.Bag && !PlayerRig.Instance.InHeadset); Dirty(); }
        protected override void OnEnable() { base.OnEnable(); Mods.Switched += Dirty; at = -1; }
        protected override void OnDisable() { base.OnDisable(); Mods.Switched -= Dirty; }
        protected override float Every => 0.3f;
        protected override void Draw()
        {
            int have = Mods.Tier; bool can = Mods.Place && !Hunter.Is; if (at < 0 || at > have) at = have; elsewhere.SetActive(!can); spawn.SetActive(can && at == 0); Put(why, Hunter.Hunting && !GameDirector.Instance.Sandbox ? "Mod menus do not work in Be the Monster" : "Mod menus work in the lobby and in the sandbox"); allOff.gameObject.SetActive(can && have > 0); tiers.Show(at);
            for (int i = 0; i < 4; i++) { tiers.options[i].Usable = i <= have; if (i > 0) looks[i - 1].SetActive(can && i == at); } if (!can) return; bool xr = PlayerRig.Instance.InHeadset;
            if (at == 0) { sizes.Show(size); int lent = RoomState.Instance && RoomState.Instance.Me(out PlayerRow me) ? me.Lent : 0; for (int i = 0; i < bags.Length; i++) bags[i].Chosen = lent == i + 1; bare.Usable = lent > 0; Put(tip, xr ? "Grab a bag, then let go behind your shoulder to wear it" : "Click a bag to wear it"); more.gameObject.SetActive(have < 3); return; }
            PadStyle pad = PlayerRig.Instance.controls[1].style; for (int k = 0; k < 4; k++) { int i = (at - 1) * 4 + k; bool on = Mods.Set((Mod)i); ModSwitch s = switches[i]; s.button.Chosen = on; Put(s.state, on ? "On" : "Off"); s.lamp.color = on ? lit[at - 1] : Palette.Off; Put(s.help, Mods.Help((Mod)i, pad)); }
        }
    }
}
