using UnityEngine;

namespace BeyondApe
{
    /// <summary>The radio in the lounge. Whoever touches it switches it for everybody.</summary>
    public sealed class Radio : MonoBehaviour
    {
        public static bool Playing { get; private set; }
        public HandSpot spot; private Loop music; private float cool; private RoomState room;
        private void Awake() => spot.Touched = (h, _) => { if (Time.time < cool || !RoomState.Instance) return; cool = Time.time + 1; RoomState.Instance.EmoteRpc(new Unity.Collections.FixedString32Bytes("radio")); PlayerRig.Instance.Buzz(h, 0.5f, 0.04f); };
        private void Update() { if (room == RoomState.Instance) return; if (room) room.Emoted -= Heard; room = RoomState.Instance; if (room) room.Emoted += Heard; }
        private void OnDisable() { if (room) room.Emoted -= Heard; room = null; if (Playing) Switch(); }
        private void Heard(ulong who, string what) { if (what != "radio") return; Sound.Play("torch", transform.position, 0.8f); Switch(); }
        private void Switch() { Playing = !Playing; if (Playing) music = Sound.Loop("radio", transform.position, 0.85f, 1.6f, 20, 0.35f); else { music?.Stop(0.2f); music = null; } }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Clear() => Playing = false;
    }
}
