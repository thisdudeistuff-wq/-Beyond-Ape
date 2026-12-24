using System;
using BeyondApe.Core;
using TMPro;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>One button of the sandbox: what it asks for, and the number that goes with it.</summary>
    [Serializable] public sealed class SandKey { public UiButton button; public SandAct act; public int n; }

    /// <summary>A board on a wall of the sandbox. Each has its own buttons; switches light up while they are on.</summary>
    public sealed class SandBoard : Panel
    {
        public SandKey[] keys = new SandKey[0]; public TMP_Text crowd; [Tooltip("How bloody it is, for this player only.")] public UiChoice gore = new UiChoice(); private float pressed;
        private void Awake()
        {
            foreach (SandKey k in keys) { SandKey q = k; q.button.Clicked += () => { if (Time.unscaledTime - pressed < 0.12f) return; pressed = Time.unscaledTime; Proving.Ask(q.act, q.n); Dirty(); }; } gore.Bind(i => { Gore.Pick((GoreLevel)i); Dirty(); });
        }
        protected override float Every => 0.4f;
        protected override void Draw()
        {
            bool on = Proving.On; if (crowd) Put(crowd, on ? Proving.Crowd() : "Warming up"); Hunter.Me(out PlayerRow me); int form = me.beast ? (int)me.kind + 1 : 0; if (gore.options.Length > 0) gore.Show((int)Gore.Level);
            foreach (SandKey k in keys) { k.button.Usable = on; k.button.Chosen = on && (k.act == SandAct.Switch ? Proving.Has((SandFlag)(1 << k.n)) : k.act == SandAct.Ghost ? Proving.Ghost : k.act == SandAct.Become && k.n == form); }
        }
    }
}
