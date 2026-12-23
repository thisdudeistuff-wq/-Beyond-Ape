using System;
using System.Collections.Generic;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>Every sound in the game by name. Names ending in a number are variations: asking for "slap_wall" picks one of slap_wall0, slap_wall1, ...</summary>
    [CreateAssetMenu(menuName = "Beyond Ape/Sound Bank")]
    public sealed class SoundBank : ScriptableObject
    {
        public AudioClip[] clips = new AudioClip[0];
        private Dictionary<string, AudioClip> one; private Dictionary<string, AudioClip[]> many; private int turn;

        private void Index()
        {
            one = new Dictionary<string, AudioClip>(); foreach (AudioClip c in clips) if (c) one[c.name] = c; many = new Dictionary<string, AudioClip[]>();
            foreach (string n in new List<string>(one.Keys)) if (n.EndsWith("0", StringComparison.Ordinal)) { string b = n.Substring(0, n.Length - 1); var l = new List<AudioClip>(); while (one.TryGetValue(b + l.Count, out AudioClip c)) l.Add(c); many[b] = l.ToArray(); }
        }
        public AudioClip Pick(string id)
        {
            if (one == null) Index(); if (one.TryGetValue(id, out AudioClip c)) return c; if (many.TryGetValue(id, out AudioClip[] l)) return l[(turn++ * 7 + UnityEngine.Random.Range(0, l.Length)) % l.Length]; Debug.LogWarning("No sound called " + id); return null;
        }
        private void OnDisable() { one = null; many = null; }
    }
}
