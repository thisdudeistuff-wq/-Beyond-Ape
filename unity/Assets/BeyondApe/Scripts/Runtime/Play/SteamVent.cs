using System.Collections.Generic;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>A burst pipe that scalds until the valves are shut, or the gentle haze over warm water.</summary>
    public sealed class SteamVent : MonoBehaviour
    {
        private static readonly List<SteamVent> all = new List<SteamVent>();
        public int index; [Tooltip("Haze over water: harmless and quiet.")] public bool soft; [Tooltip("How bright steam looks in this place.")] public float lit = 0.28f; [System.NonSerialized] public bool On = true; private Loop hiss;
        public static SteamVent Find(int i) { foreach (SteamVent v in all) if (v.index == i && !v.soft) return v; return null; }
        private void OnEnable() => all.Add(this);
        private void OnDisable() { all.Remove(this); hiss?.Stop(0.3f); hiss = null; }
        private void Update()
        {
            PlayerRig p = PlayerRig.Instance; if (!p || !Effects.Instance) return; float d = (p.Head - transform.position).magnitude; bool loud = On && !soft && d < 26; if (loud && hiss == null) hiss = Sound.Loop("steam", transform.position, 0.8f, 1.6f, 18); else if (!loud && hiss != null) { hiss.Stop(0.6f); hiss = null; }
            if (!On || d > 18) return; Vector3 at = transform.position; if (soft) { if (Random.value < Time.deltaTime * 5) Effects.Instance.Haze(at + new Vector3((Random.value - 0.5f) * 3, Random.value * 0.6f, (Random.value - 0.5f) * 3), lit); } else if (Random.value < Time.deltaTime * 34) Effects.Instance.Steam(at, new Vector3((Random.value - 0.5f) * 0.4f, 1.7f, (Random.value - 0.5f) * 0.4f), 0.95f, lit);
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Clear() => all.Clear();
    }
}
