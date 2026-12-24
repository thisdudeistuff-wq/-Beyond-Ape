using System.Collections.Generic;
using BeyondApe.Core;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>Stand on it and it throws you at the ceiling. Players are thrown by their own device, so that it feels like their own jump; apes nobody plays, and what is left of them, by the host.</summary>
    public sealed class LaunchPad : MonoBehaviour
    {
        public static readonly List<LaunchPad> All = new List<LaunchPad>();
        [Tooltip("Its place among the pad markers.")] public int index; public Transform plate; public Renderer glow; [Tooltip("How near the middle somebody has to be.")] public float radius = 0.62f;
        private float kicked = -9, mine = -9; private Vector3 rest; private MaterialPropertyBlock block; private static readonly int Emission = Shader.PropertyToID("_EmissionColor"); private Color lit;
        private void Awake() { rest = plate.localPosition; block = new MaterialPropertyBlock(); if (glow) lit = glow.sharedMaterial.GetColor(Emission); }
        private void OnEnable() => All.Add(this);
        private void OnDisable() => All.Remove(this);

        public void Kick() { if (Time.time - kicked < 0.25f) return; kicked = Time.time; Sound.Play("pad", transform.position, 0.9f, 1, 2, 30); if (Effects.Instance) Effects.Instance.Dust(transform.position + Vector3.up * 0.1f, Vector3.up, 2.4f, Effects.DustOf(Surface.Concrete)); }
        private bool On(Vector3 head, float size) { Vector3 d = head - transform.position; float high = d.y; d.y = 0; return high > -0.1f && high < 0.45f + 0.75f * size && d.magnitude < radius; }
        private void Update()
        {
            PlayerRig rig = PlayerRig.Instance; if (rig && rig.Placed && !rig.held && App.Instance.There && Time.time - mine > 1.1f && rig.Velocity.y < 2 && On(rig.Head, rig.Size) && NetPlayer.Mine && NetPlayer.Mine.Row.status == Status.Alive) { mine = Time.time; Vector3 v = rig.Velocity; v.y = 0; rig.Throw(Vector3.ClampMagnitude(v, 4) + Vector3.up * (Game.PadSpeed * 1.12f)); rig.Buzz(1, 0.12f); Kick(); }
            foreach (NetPlayer q in NetPlayer.All) if (!q.Local && !q.IsStray && q.HasShown && q.Shown.velocity.y > 4 && On(q.Shown.head, q.Size)) Kick();
            float t = Time.time - kicked, up = t < 1.2f ? Mathf.Exp(-t * 5) * Mathf.Cos(t * 26) * 0.17f * Mathf.Clamp01(t * 25) : 0; plate.localPosition = rest + Vector3.up * Mathf.Max(-0.03f, up); if (!glow) return; block.SetColor(Emission, lit * (0.75f + 0.25f * Mathf.Sin(Time.time * 3 + index) + (t < 0.6f ? 2.4f * (1 - t / 0.6f) : 0))); glow.SetPropertyBlock(block);
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Clear() => All.Clear();
    }
}
