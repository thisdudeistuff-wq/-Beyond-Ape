using BeyondApe.Core;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>A shaft with a great fan at the bottom. The air in it carries players, toys and everybody else up; what the air does is in Weight.Lift, the same for all of them.</summary>
    public sealed class WindShaft : MonoBehaviour
    {
        [Tooltip("Half as wide as the column of air.")] public float wide = 3.3f; public float high = 15.4f; public Transform[] fans = new Transform[0]; [Tooltip("Turns a second.")] public float speed = 1.1f;
        private Loop roar; private float due, angle, told = -99; private Vector3 Foot => transform.position;

        private void OnEnable() => Weight.Column = new Wind { foot = Foot, wide = wide, high = high };
        private void OnDisable() { Weight.Column = null; roar?.Stop(); roar = null; }
        private void Update()
        {
            angle += Time.deltaTime * speed * 360; for (int i = 0; i < fans.Length; i++) fans[i].localRotation = Quaternion.Euler(0, i % 2 == 0 ? angle : -angle * 0.6f, 0); PlayerRig p = PlayerRig.Instance; if (!p) return;
            if (p.Aloft && Time.time - told > 120) { told = Time.time; App.Say("Spread your arms wide to rise. Pull them in to drop.", Tone.Good); }
            Vector3 d = p.Head - Foot; float up = Mathf.Clamp(d.y, 0, high), far = new Vector2(d.x, d.z).magnitude; if (far > 26) { roar?.Stop(); roar = null; return; }
            roar ??= Sound.Loop("gale", Foot + Vector3.up * 2, 0.9f, 2.5f, 24, 0.5f); if (roar != null) { roar.pos = Foot + Vector3.up * up; roar.gain = p.Aloft ? 1 : 0.75f; roar.rate = p.Aloft ? 1 + Mathf.Clamp(p.Velocity.magnitude * 0.03f, 0, 0.25f) : 1; }
            if (far > 14 || Time.time < due || !Effects.Instance) return; due = Time.time + 0.05f; for (int i = 0; i < 2; i++) { float a = Random.value * 6.283f, r = Mathf.Sqrt(Random.value) * wide * 0.92f; Effects.Instance.Gust(Foot + new Vector3(Mathf.Cos(a) * r, Random.value * high * 0.8f, Mathf.Sin(a) * r), 5 + Random.value * 4); }
        }
    }
}
