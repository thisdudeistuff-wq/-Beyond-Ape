using UnityEngine;

namespace BeyondApe
{
    /// <summary>Where a fuel canister or a golden idol belongs.</summary>
    public sealed class SocketPart : PuzzlePart
    {
        [Tooltip("Shown once something has been placed.")] public GameObject filled; public Color flash = new Color(0.38f, 0.88f, 1);
        protected override void Changed(EntityNet was, bool first) { bool on = E.state == 1; if (on && !filled.activeSelf && !first) Effects.Instance.Sparkle(Near(0, 0.3f, -0.1f), flash, 24); filled.SetActive(on); }
    }
}
