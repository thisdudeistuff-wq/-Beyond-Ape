using Unity.Netcode;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>The sails of the mill. There is next to no wind, and still they go round. Everybody in the map sees the same turn at the same moment.</summary>
    public sealed class MillSails : MonoBehaviour
    {
        public Transform cross; private float wait = 4;
        /// <summary>How far round they are at this time, in radians: a slow drift that now and then nearly stops.</summary>
        private static float Turned(float t) => t * 0.21f + Mathf.Sin(t * 0.23f) * 0.62f;
        private void Update()
        {
            if (!cross) return; cross.localRotation = Turn.Z(Turned(NetworkManager.Singleton && NetworkManager.Singleton.IsListening ? (float)(NetworkManager.Singleton.ServerTime.Time % 100000) : Time.time)); PlayerRig me = PlayerRig.Instance; if (!me || (wait -= Time.deltaTime) > 0) return;
            wait = 7 + Random.value * 9; if ((me.Head - transform.position).sqrMagnitude < 2500) Sound.Play("mill_creak", transform.position, 0.8f, 0.9f + Random.value * 0.2f, 8, 60, 0.9f);
        }
    }
}
