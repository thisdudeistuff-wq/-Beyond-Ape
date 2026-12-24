using System;
using BeyondApe.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BeyondApe
{
    [Serializable] public sealed class ModSwitch { public UiButton button; public TMP_Text state, help; public Graphic lamp; }

    /// <summary>The Mods page of the wrist menu. Each of the three official menus has its own look; whoever owns a bigger one turns the pages of the smaller ones too.</summary>
    public sealed class ModMenu : Panel
    {
        public UiChoice tiers = new UiChoice(); public GameObject[] looks = new GameObject[3]; public ModSwitch[] switches = new ModSwitch[12]; public GameObject none, off; public TMP_Text why; public UiButton allOff; public Color[] lit = new Color[3]; private int at = -1;
        private void Awake() { tiers.Bind(i => { if (i < Mods.Tier) at = i; Dirty(); }); for (int i = 0; i < 12; i++) { Mod m = (Mod)i; switches[i].button.Clicked += () => { if (Mods.Instance) Mods.Instance.Flip(m, !Mods.Set(m)); }; } allOff.Clicked += () => { if (Mods.Instance) Mods.Instance.AllOff(); }; }
        protected override void OnEnable() { base.OnEnable(); Mods.Switched += Dirty; at = -1; }
        protected override void OnDisable() { base.OnDisable(); Mods.Switched -= Dirty; }
        protected override float Every => 0.5f;
        protected override void Draw()
        {
            int have = Mods.Tier; bool can = Mods.Allowed; if (at < 0 || at >= have) at = Mathf.Max(0, have - 1); none.SetActive(have == 0); off.SetActive(have > 0 && !can); Put(why, Hunter.Hunting && !GameDirector.Instance.Sandbox ? "Mod menus do not work in Be the Monster" : "Mod menus work in the lobby and in the sandbox"); allOff.gameObject.SetActive(can); tiers.Show(at); for (int i = 0; i < 3; i++) { tiers.options[i].gameObject.SetActive(have > 0); tiers.options[i].Usable = i < have; looks[i].SetActive(can && i == at); } if (!can) return;
            PadStyle pad = PlayerRig.Instance.controls[1].style; for (int k = 0; k < 4; k++) { int i = at * 4 + k; bool on = Mods.Set((Mod)i); ModSwitch s = switches[i]; s.button.Chosen = on; Put(s.state, on ? "On" : "Off"); s.lamp.color = on ? lit[at] : Palette.Off; Put(s.help, Mods.Help((Mod)i, pad)); }
        }
    }
}
