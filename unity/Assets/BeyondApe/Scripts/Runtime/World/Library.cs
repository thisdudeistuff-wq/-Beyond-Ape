using System;
using System.Collections.Generic;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>Every prefab the game puts in the world while it runs, by name. One asset, referenced from the App prefab.</summary>
    [CreateAssetMenu(menuName = "Beyond Ape/Library")]
    public sealed class Library : ScriptableObject
    {
        [Serializable] public struct Entry { public string id; public GameObject prefab; }
        [Serializable] public struct Picture { public string id; public Sprite sprite; }

        public static Library Active { get; set; }

        [Tooltip("Hats, glasses, scarves and packs.")] public Entry[] wear = new Entry[0];
        [Tooltip("Puzzle parts and things to carry.")] public Entry[] props = new Entry[0];
        [Tooltip("Pictures of shop items, maps and moves.")] public Picture[] pictures = new Picture[0];

        private Dictionary<string, GameObject> wearBy, propBy; private Dictionary<string, Sprite> pictureBy;

        public GameObject Wear(string id) { wearBy ??= Index(wear); return id != null && wearBy.TryGetValue(id, out GameObject g) ? g : null; }
        public GameObject Prop(string id) { propBy ??= Index(props); return propBy.TryGetValue(id, out GameObject g) ? g : throw new KeyNotFoundException("The library has no prop called " + id); }
        public Sprite Image(string id)
        {
            if (pictureBy == null) { pictureBy = new Dictionary<string, Sprite>(); foreach (Picture p in pictures) pictureBy[p.id] = p.sprite; }
            return id != null && pictureBy.TryGetValue(id, out Sprite s) ? s : null;
        }
        /// <summary>Everything in it.</summary>
        public IEnumerable<GameObject> All { get { foreach (Entry e in wear) yield return e.prefab; foreach (Entry e in props) yield return e.prefab; } }
        private static Dictionary<string, GameObject> Index(Entry[] l) { var d = new Dictionary<string, GameObject>(); foreach (Entry e in l) d[e.id] = e.prefab; return d; }
        private void OnDisable() { wearBy = propBy = null; pictureBy = null; }
    }
}
