using BeyondApe.Core;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>A doorway in the lobby. Walk up to one and you are ready to go there; for the leader it also picks the destination.</summary>
    public sealed class Portal : MonoBehaviour
    {
        public MapId map; public Renderer surface; [Tooltip("Width and height of the opening.")] public Vector2 size = new Vector2(2.56f, 3.12f); public Color color = Color.white;
        private Material m; private float open = 0.18f, cool; private Loop hum; private static readonly int Open = Shader.PropertyToID("_Open");
        private void Start() => m = surface.material;
        private void OnEnable() => hum = Sound.Loop("portal", transform.position, 0.25f, 1.6f, 14);
        private void OnDisable() { hum?.Stop(0.3f); hum = null; }
        private void OnDestroy() { if (m) Destroy(m); }
        private void Update()
        {
            RoomState r = RoomState.Instance; PlayerRig p = PlayerRig.Instance; if (!r || !r.IsSpawned || !p) return; bool picked = r.Info.map == map, go = picked && r.Info.phase == Phase.Countdown; float t = Time.time, dt = Time.deltaTime, d = (p.Head - transform.position).magnitude;
            open += ((go ? 1.5f + Mathf.Sin(t * 9) * 0.3f : picked ? 0.75f : 0.18f) - open) * Mathf.Min(1, dt * 3); m.SetFloat(Open, open); if (hum != null) hum.gain = go ? 1 : picked ? 0.6f : 0.25f;
            if (d < 12 && Effects.Instance && Random.value < dt * (go ? 40 : picked ? 5 : 1.5f)) Effects.Instance.Ember(transform.TransformPoint(new Vector3((Random.value - 0.5f) * size.x, (Random.value - 0.5f) * size.y * 0.9f, -0.05f)), -transform.forward * (0.25f + Random.value * 0.5f) + Vector3.up * 0.1f, color * 2.4f);
            if ((cool -= dt) > 0 || !p.Placed || r.Info.phase != Phase.Lobby) return; Vector3 at = transform.InverseTransformPoint(p.Head); if (Mathf.Abs(at.x) > size.x / 2 || Mathf.Abs(at.z) > 0.75f) return; cool = 3;
            if (!picked && !r.Leader) { App.Say("The leader has picked another door."); return; } if (!picked) r.PickRpc(map, r.Info.difficulty); r.ReadyRpc(true); App.Say(r.Leader ? "Destination set. Start from the console when everyone is ready." : "You\u2019re ready.", Tone.Good, "ui_info");
        }
    }
}
