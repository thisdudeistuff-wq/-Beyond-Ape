using BeyondApe.Core;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>The press: a block of steel on a rail. The host decides who is under it; this is what everybody sees, hears and feels.</summary>
    public sealed class PressRam : MonoBehaviour
    {
        public static PressRam Instance { get; private set; }
        [Tooltip("The part that comes down. Its lowest point is its origin.")] public Transform ram; public Renderer stain; public Light lamp; [Tooltip("Height of the block above the plate: waiting, and all the way down.")] public float high = 4.3f, low = 0.07f;
        private float began = -99; private bool hit = true; private float wet, wetShown = -1, bright; private MaterialPropertyBlock block; private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private void Awake() { Instance = this; block = new MaterialPropertyBlock(); if (lamp) { bright = lamp.intensity; lamp.enabled = false; } Set(high); }
        private void OnDestroy() { if (Instance == this) Instance = null; }

        public void Go() { began = Time.time; hit = false; Sound.Play("press_go", transform.position + Vector3.up * 3, 1, 1, 4, 50); }
        private void Set(float y) => ram.localPosition = new Vector3(0, y, 0);
        private void Update()
        {
            float t = Time.time - began, fall = Game.PressFalls; if (lamp) { bool on = t < fall + 0.6f; lamp.enabled = on; if (on) lamp.intensity = bright * (Mathf.Repeat(t * 3.4f, 1) < 0.55f ? 1 : 0.1f); } if (t > 5.5f) { if (!hit) hit = true; Paint(); return; }
            float y = high; if (t < fall - 0.17f) y = high + 0.10f * Mathf.SmoothStep(0, 1, t / (fall - 0.17f)) + Mathf.Sin(t * 70) * 0.006f; else if (t < fall) { float k = (t - fall + 0.17f) / 0.17f; y = Mathf.Lerp(high + 0.1f, low, k * k); } else if (t < fall + 0.75f) y = low + Mathf.Max(0, 0.05f - (t - fall) * 0.4f) * Mathf.Abs(Mathf.Sin(t * 60)); else y = Mathf.Lerp(low, high, Mathf.SmoothStep(0, 1, (t - fall - 0.75f) / 2.6f));
            Set(y); if (!hit && t >= fall) { hit = true; Hit(); } Paint();
        }
        private void Hit()
        {
            Vector3 p = transform.position; Sound.Play("press_hit", p + Vector3.up * 0.4f, 1.2f, 1, 4, 80); Effects fx = Effects.Instance; if (fx) { for (int i = 0; i < 16; i++) { Vector3 way = Angle.Forward(i * Mathf.PI / 8); fx.Dust(p + way * Game.PressHalf + Vector3.up * 0.12f, (way + Vector3.up * 0.25f).normalized, 3, Effects.DustOf(Surface.Concrete)); } fx.Sparks(p + Vector3.up * 0.2f, 18); }
            PlayerRig rig = PlayerRig.Instance; if (rig) { float d = (rig.Head - p).magnitude; if (d < 16) rig.Buzz(1 - d / 18, 0.25f); if (d < 7 && !Settings.Data.softScares) rig.Jolt(Vector3.down * 0.7f); }
            int under = 0; GameDirector g = Proving.Here; foreach (NetPlayer q in NetPlayer.All) if (q.HasShown && (!g || !g.Ghost(q.Seat)) && Under(q.Shown.head)) under++; if (Expedition.Props) foreach (Carryable c in Expedition.Props.Items) if (c.kind == ItemKind.Body && c.Net.state == ItemState.Rest && Under(c.At)) under++; if (under == 0 || Settings.Data.softScares || !Blood.Instance) return;
            // What was in between has to go somewhere, and the only way out is sideways.
            wet = Mathf.Min(1, wet + 0.4f + 0.15f * under); Sound.Play("splat_big", p, 1.1f, 0.85f, 3, 60); if (Chunks.Instance) for (int i = 0; i < 6; i++) { Vector3 way = Angle.Forward(i * Mathf.PI / 3 + Random.value); Chunks.Instance.Throw(p + way * (Game.PressHalf + 0.05f) + Vector3.up * 0.15f, way * 3 + Vector3.up * 1.5f, 1.4f + under, 1.2f); } for (int i = 0; i < 12; i++) { Vector3 way = Angle.Forward(i * Mathf.PI / 6 + Random.value * 0.4f), at = p + way * (Game.PressHalf * 0.9f) + Vector3.up * 0.12f; Blood.Instance.Burst(at, way * (3.2f + Random.value * 2) + Vector3.up * 1.1f, 4 + under, 1.1f); Blood.Instance.Splash(at + way * (0.3f + Random.value * 1.2f) + Vector3.up * 0.3f, Vector3.down, 2, 1.1f); }
        }
        private bool Under(Vector3 at) { Vector3 d = at - transform.position; return Mathf.Abs(d.x) < Game.PressHalf + 0.1f && Mathf.Abs(d.z) < Game.PressHalf + 0.1f && d.y < 4.4f; }
        /// <summary>Somebody has cleaned up.</summary>
        public void Wipe() => wet = 0;
        private void Paint() { if (!stain || Mathf.Abs(wet - wetShown) < 0.01f) return; wetShown = Mathf.MoveTowards(wetShown < 0 ? 0 : wetShown, wet, 0.2f); stain.enabled = wetShown > 0.02f && Gore.Blood > 0.05f; Color c = stain.sharedMaterial.GetColor(BaseColor); c.a = wetShown; block.SetColor(BaseColor, c); stain.SetPropertyBlock(block); }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Clear() => Instance = null;
    }
}
