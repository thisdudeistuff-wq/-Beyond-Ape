using System.Collections.Generic;
using BeyondApe.Core;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>Says what a collider is made of. The arm movement, slap sounds, dust and haptics all ask for it.</summary>
    [RequireComponent(typeof(Collider)), DisallowMultipleComponent]
    public sealed class SurfaceTag : MonoBehaviour
    {
        private static readonly Dictionary<Collider, SurfaceTag> All = new Dictionary<Collider, SurfaceTag>();

        public Surface surface;
        [Tooltip("Set on doors and other things that move, so a hand holding on goes with them.")] public bool moves;
        [Tooltip("Set on things that never move at all. The movement code remembers where they are, so that many of them cost next to nothing.")] public bool still;
        private Collider own;

        private void OnEnable() { own = GetComponent<Collider>(); All[own] = this; if (own is BoxCollider b) SolidBox.All.Add(new SolidBox(b, this)); }
        private void OnDisable() { if (own is BoxCollider) SolidBox.All.RemoveAll(b => b.Is(own)); if (own) All.Remove(own); }

        public static Surface Of(Collider c, out Transform body)
        {
            if (c != null && All.TryGetValue(c, out SurfaceTag t)) { body = t.moves ? t.transform : null; return t.surface; }
            body = null; return Surface.Default;
        }
        public static bool Is(Collider c, Surface s) => c != null && All.TryGetValue(c, out SurfaceTag t) && t.surface == s;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Clear() { All.Clear(); SolidBox.All.Clear(); }
    }
}
