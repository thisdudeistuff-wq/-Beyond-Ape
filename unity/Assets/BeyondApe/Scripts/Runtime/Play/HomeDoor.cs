using BeyondApe.Core;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>The way back from the sandbox to the lobby. It waits a moment before it takes anybody, because it is easy to stumble into.</summary>
    public sealed class HomeDoor : MonoBehaviour
    {
        public Renderer surface; [Tooltip("Width and height of the opening.")] public Vector2 size = new Vector2(2.4f, 2.7f); public Color color = new Color(1, 0.72f, 0.3f);
        private Material m; private Loop hum; private float open = 0.3f, inside; private bool gone; private static readonly int Open = Shader.PropertyToID("_Open");
        private void Start() => m = surface.material;
        private void OnEnable() => hum = Sound.Loop("portal", transform.position, 0.25f, 1.6f, 14);
        private void OnDisable() { hum?.Stop(0.3f); hum = null; }
        private void OnDestroy() { if (m) Destroy(m); }
        private void Update()
        {
            PlayerRig p = PlayerRig.Instance; if (!p || !p.Placed || !Proving.On) return; float dt = Time.unscaledDeltaTime; Vector3 at = transform.InverseTransformPoint(p.Head); bool facing = Mathf.Abs(at.x) < size.x / 2, now = facing && Mathf.Abs(at.z) < 0.8f && App.Instance.There && !p.held; inside = now ? inside + dt : 0; open += ((now ? 0.6f + inside * 1.2f : 0.35f) - open) * Mathf.Min(1, dt * 4); m.SetFloat(Open, open); if (hum != null) hum.gain = now ? 0.9f : 0.3f;
            if ((p.Head - transform.position).sqrMagnitude < 144 && Effects.Instance && Random.value < dt * (now ? 30 : 2)) Effects.Instance.Ember(transform.TransformPoint(new Vector3((Random.value - 0.5f) * size.x, (Random.value - 0.5f) * size.y * 0.9f, -0.05f)), -transform.forward * (0.25f + Random.value * 0.5f) + Vector3.up * 0.1f, color * 2.4f);
            if (facing && !now && at.z < 0 && at.z > -3) { bool all = RoomState.Instance.Leader && NetPlayer.All.Exists(q => !q.Local && !q.IsStray); App.Hint(all ? "Step in to take everyone back to the lobby" : "Step in to go back to the lobby", transform.TransformPoint(new Vector3(0, -0.25f, -0.3f))); }
            if (inside < 1.1f || gone) return; gone = true; Proving.Home();
        }
    }
}
