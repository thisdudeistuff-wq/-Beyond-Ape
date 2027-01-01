using UnityEngine;

namespace BeyondApe
{
    /// <summary>A small, sick light under the face of whatever has you, so that you see all of it. There is only ever one, and only the one who is held has it.</summary>
    public sealed class ScareLight : MonoBehaviour
    {
        private static ScareLight me; private Light lamp; private float until, want, seed;
        private static ScareLight Get()
        {
            if (me) return me; me = new GameObject("Scare Light").AddComponent<ScareLight>(); Light l = me.lamp = me.gameObject.AddComponent<Light>(); l.type = LightType.Point; l.range = 1.7f; l.shadows = LightShadows.None; l.color = new Color(1, 0.78f, 0.56f); l.intensity = 0; l.enabled = false; return me;
        }
        public static void On(Vector3 at) { ScareLight s = Get(); s.seed = Random.value * 50; s.lamp.intensity = 2.6f; At(at, 1); }
        /// <summary>Keep it there for another moment.</summary>
        public static void At(Vector3 at, float power) { ScareLight s = Get(); s.transform.position = at; s.want = power; s.until = Time.time + 0.12f; s.lamp.enabled = true; }
        public static void Off() { if (me) { me.until = 0; me.lamp.intensity = 0; me.lamp.enabled = false; } }
        private void Update()
        {
            if (!lamp.enabled) return; bool on = Time.time < until; // it wavers like a flame, slowly enough not to flash
            float k = 0.72f + 0.28f * Mathf.PerlinNoise(Time.time * 4, seed); lamp.intensity = Mathf.MoveTowards(lamp.intensity, on ? 1.9f * want * k : 0, Time.deltaTime * 14); if (!on && lamp.intensity <= 0) lamp.enabled = false;
        }
        private void OnDestroy() { if (me == this) me = null; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Clear() => me = null;
    }
}
