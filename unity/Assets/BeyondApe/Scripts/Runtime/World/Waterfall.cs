using UnityEngine;

namespace BeyondApe
{
    /// <summary>A sheet of falling water: its sound, and the spray where it lands.</summary>
    public sealed class Waterfall : MonoBehaviour
    {
        [Tooltip("How far it falls.")] public float high = 7.7f; public float wide = 2.3f; private Loop roar; private float due, through = -9;
        private Vector3 Foot => transform.position + Vector3.down * high;
        private void OnDisable() { roar?.Stop(); roar = null; }
        private void Update()
        {
            PlayerRig p = PlayerRig.Instance; if (!p) return; float d = Vector3.Distance(p.Head, Foot); if (d > 30) { roar?.Stop(); roar = null; return; } roar ??= Sound.Loop("falls", Foot + Vector3.up * 0.6f, 0.8f, 2.4f, 26, 0.35f);
            Vector3 l = transform.InverseTransformPoint(p.Head); if (Mathf.Abs(l.z) < 0.22f && Mathf.Abs(l.x) < wide / 2 && l.y < 0.2f && l.y > -high && Time.time - through > 1.2f) { through = Time.time; Sound.Play("splash_big" + Random.Range(0, 2), p.Head, 0.9f); p.Buzz(1, 0.25f); if (Effects.Instance) Effects.Instance.Splash(p.Head, 3); }
            if (d > 16 || Time.time < due || !Effects.Instance) return; due = Time.time + 0.07f; Vector3 at = Foot + transform.right * ((Random.value - 0.5f) * wide) + Vector3.up * 0.05f; Effects.Instance.Splash(at, 0.4f); if (Random.value < 0.35f) { Effects.Instance.Haze(at + Vector3.up * 0.3f, 0.6f); WaterVolume.Splash(at, 0.5f); }
        }
    }
}
