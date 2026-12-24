using UnityEngine;

namespace BeyondApe
{
    /// <summary>The one flash of light that every explosion shares, so that ten at once cost no more than one.</summary>
    public sealed class KegLight : MonoBehaviour
    {
        private static KegLight me; public Light lamp; private float at = -9, power;
        private void Awake() { me = this; power = lamp.intensity; lamp.enabled = false; }
        private void OnDestroy() { if (me == this) me = null; }
        public static void Flash(Vector3 p) { if (!me) return; me.at = Time.time; me.transform.position = p + Vector3.up * 0.5f; me.lamp.enabled = true; }
        private void Update() { if (!lamp.enabled) return; float t = Time.time - at; if (t > 0.45f) { lamp.enabled = false; return; } lamp.intensity = power * Mathf.Exp(-t * 9); }
    }
}
