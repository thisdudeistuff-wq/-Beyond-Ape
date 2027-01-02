using BeyondApe.Core;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>The furnace in the middle of the Pipeworks. It beats, and everybody hears the same beat. When something there is hunting, it beats faster, so listening to it is worth your while.</summary>
    public sealed class BeatingHeart : MonoBehaviour
    {
        public Transform body; public Renderer ember; [ColorUsage(false, true)] public Color hot = new Color(1.5f, 0.42f, 0.06f); private Material own; private float phase, fear; private int beats; private static readonly int Glow = Shader.PropertyToID("_EmissionColor");
        private void Start() { if (ember) ember.sharedMaterial = own = new Material(ember.sharedMaterial); }
        private void OnDestroy() { if (own) Destroy(own); }
        /// <summary>One beat: a hard squeeze and a softer one after it. t runs from 0 to 1.</summary>
        private static float Squeeze(float t) => Mathf.Exp(-Mathf.Pow((t - 0.10f) / 0.055f, 2)) + 0.62f * Mathf.Exp(-Mathf.Pow((t - 0.32f) / 0.075f, 2));
        private void Update()
        {
            if (!body) return; float worst = 0; foreach (MonsterActor m in MonsterActor.All) if (m.State.state == MonsterState.Chase || m.State.state == MonsterState.Grab || m.State.state == MonsterState.Maul) worst = 1; else if (m.State.state == MonsterState.Investigate || m.State.state == MonsterState.Search || m.State.state == MonsterState.Stalk) worst = Mathf.Max(worst, 0.4f);
            fear = Mathf.MoveTowards(fear, worst, Time.deltaTime * (worst > fear ? 0.6f : 0.12f)); phase += Time.deltaTime * Mathf.Lerp(0.62f, 1.9f, fear); if ((int)phase != beats) { beats = (int)phase; Beat(); }
            float s = Squeeze(phase - Mathf.Floor(phase)), slow = Mathf.Sin(Time.time * 0.7f) * 0.012f; body.localScale = new Vector3(1 - s * 0.075f + slow, 1 + s * 0.045f - slow, 1 - s * 0.075f + slow); if (own) own.SetColor(Glow, hot * (0.55f + s * 1.0f + fear * 0.35f));
        }
        private void Beat() { PlayerRig me = PlayerRig.Instance; if (!me || (me.Head - transform.position).sqrMagnitude > 1600) return; Sound.Play("heart_wet", transform.position, 0.9f, 0.62f + fear * 0.16f, 5, 38, 0.9f); }
    }
}
