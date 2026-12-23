using System.Collections.Generic;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>A pool or puddle: something to swim in, with a surface that ripples where it is hit.</summary>
    [RequireComponent(typeof(BoxCollider))]
    public sealed class WaterVolume : MonoBehaviour
    {
        private static readonly List<WaterVolume> All = new List<WaterVolume>();
        private static readonly int Splashes = Shader.PropertyToID("_Splash");
        private static readonly Vector4[] ring = new Vector4[8];
        private static readonly float[] born = new float[8];
        private static int next;

        public Renderer surface;
        private Bounds area;

        private void OnEnable()
        {
            // Worked out here rather than read from the collider, which only knows its own size while Unity's physics is running.
            BoxCollider b = GetComponent<BoxCollider>(); area = new Bounds(transform.TransformPoint(b.center), Vector3.zero);
            for (int i = 0; i < 8; i++) area.Encapsulate(transform.TransformPoint(b.center + Vector3.Scale(b.size / 2, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1)))); All.Add(this);
        }
        private void OnDisable() => All.Remove(this);

        /// <summary>Height of the water over a spot, or minus infinity on dry land.</summary>
        public static float HeightAt(Vector3 p)
        {
            foreach (WaterVolume w in All) if (p.x > w.area.min.x && p.x < w.area.max.x && p.z > w.area.min.z && p.z < w.area.max.z && p.y > w.area.min.y - 0.5f) return w.area.max.y;
            return float.NegativeInfinity;
        }
        public static bool Any => All.Count > 0;

        public static void Splash(Vector3 at, float strength) { next = (next + 1) % 8; ring[next] = new Vector4(at.x, at.z, 0, Mathf.Min(1.4f, strength * 0.6f)); born[next] = Time.time; }

        private void LateUpdate()
        {
            if (All.Count == 0 || All[0] != this) return; // one of them speaks for all
            for (int i = 0; i < 8; i++) { float age = Time.time - born[i]; ring[i].z = age; if (age > 6) ring[i].w = 0; }
            Shader.SetGlobalVectorArray(Splashes, ring);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Clear() { All.Clear(); System.Array.Clear(ring, 0, 8); }
    }
}
