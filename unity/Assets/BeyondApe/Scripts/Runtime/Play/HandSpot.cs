using System;
using System.Collections.Generic;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>A place a hand can touch, grip or work: a lever, a valve, a cat. Hands always go to the nearest open one in reach.</summary>
    public sealed class HandSpot : MonoBehaviour
    {
        public static readonly List<HandSpot> All = new List<HandSpot>();

        [Tooltip("How close a palm or fingertip must be.")] public float radius = 0.2f;
        [Tooltip("Fires on every slap instead of once per visit.")] public bool repeats;
        [Tooltip("Shown above it when a hand comes near. Scripts may replace it.")] public string prompt = "";

        /// <summary>Can it be used right now? Null means always.</summary>
        public Func<bool> Open; public Func<string> Prompt;
        /// <summary>A hand arrived: which, and how fast.</summary>
        public Action<int, float> Touched; public Action<int> Gripped, Freed;
        /// <summary>Held with a gripping hand, every frame.</summary>
        public Action<int, float> Held;

        public Vector3 At => transform.position;
        public bool Ready => isActiveAndEnabled && (Open == null || Open());
        public string Text => Prompt != null ? Prompt() : prompt;
        private void OnEnable() => All.Add(this);
        private void OnDisable() => All.Remove(this);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Clear() => All.Clear();
#if UNITY_EDITOR
        private void OnDrawGizmosSelected() { Gizmos.color = new Color(1, 0.8f, 0.2f, 0.6f); Gizmos.DrawWireSphere(transform.position, radius); }
#endif
    }
}
