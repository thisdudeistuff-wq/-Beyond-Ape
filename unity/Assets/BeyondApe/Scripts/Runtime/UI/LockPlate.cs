using TMPro;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>The words on a lock: that it is one, and what opens it. Green once you have everything it asks for.</summary>
    public sealed class LockPlate : Panel
    {
        public TMP_Text title, line; private PickStand stand; private MineGate gate;
        private void Awake() { stand = GetComponentInParent<PickStand>(true); gate = GetComponentInParent<MineGate>(true); }
        protected override void OnEnable() { base.OnEnable(); Bank.Changed += Dirty; }
        protected override void OnDisable() { base.OnDisable(); Bank.Changed -= Dirty; }
        protected override float Every => 2;
        protected override void Draw() { bool can = false; string say = stand ? stand.Needs(out can) : gate ? gate.Needs(out can) : ""; Put(title, can ? "READY" : "LOCKED"); title.color = can ? Palette.Good : Palette.Accent; Put(line, say); }
    }
}
