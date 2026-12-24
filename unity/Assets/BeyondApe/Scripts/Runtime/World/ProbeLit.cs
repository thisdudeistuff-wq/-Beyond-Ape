using System.Collections.Generic;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>
    /// Lights moving things from the map's baked probes, so an ape in a yellow corridor turns yellow and one in the dark goes dark.
    /// Gives each object its own copies of its materials, which keeps them in Unity's fast SRP batches.
    /// </summary>
    public sealed class ProbeLit : MonoBehaviour
    {
        private static readonly int[] Ids =
        {
            Shader.PropertyToID("_AmbientXP"), Shader.PropertyToID("_AmbientXN"), Shader.PropertyToID("_AmbientYP"), Shader.PropertyToID("_AmbientYN"), Shader.PropertyToID("_AmbientZP"), Shader.PropertyToID("_AmbientZN"),
        };
        [Tooltip("Left empty, every renderer below this object is used.")] public Renderer[] renderers = new Renderer[0];
        [Tooltip("Where to sample, relative to this object.")] public Vector3 offset = new Vector3(0, 0.2f, 0.25f);
        [Tooltip("Seconds between samples. 0 samples once, for things that never move.")] public float every;
        public float gain = 1, lift;

        private readonly List<Material> own = new List<Material>();
        private readonly Dictionary<Material, Material> copies = new Dictionary<Material, Material>();
        private readonly Color[] cube = new Color[6];
        private float next, power = -1; private int zone; private bool given; private Vector3 at, spot;

        /// <summary>Brightness of the last sample, 0 in pitch darkness.</summary>
        public float Brightness { get; private set; }

        private void Awake() { if (renderers.Length == 0) renderers = GetComponentsInChildren<Renderer>(true); foreach (Renderer r in renderers) Take(r); }
        private void OnEnable() => next = 0;
        private void OnDestroy() { foreach (Material m in own) Destroy(m); }

        /// <summary>Add something that was put on later, such as a hat.</summary>
        public void Take(Renderer r)
        {
            if (!r || r is ParticleSystemRenderer) return;
            Material[] ms = r.sharedMaterials;
            for (int i = 0; i < ms.Length; i++)
            {
                if (!ms[i] || !ms[i].HasProperty(Ids[0]) || own.Contains(ms[i])) continue;
                if (!copies.TryGetValue(ms[i], out Material c)) { c = new Material(ms[i]) { name = ms[i].name + " (lit)" }; copies[ms[i]] = c; own.Add(c); }
                ms[i] = c;
            }
            r.sharedMaterials = ms; next = 0; power = -1;
        }
        /// <summary>Sample from a world position chosen by somebody else.</summary>
        public void At(Vector3 world) { given = true; at = world; }

        private void LateUpdate()
        {
            Level l = Level.Current; if (!l) return;
            if (every > 0) { if ((next -= Time.deltaTime) > 0) return; next = every; }
            else if (power >= 0) { if ((next -= Time.deltaTime) > 0) return; next = 0.05f; if (Mathf.Abs(l.Strength(zone, spot) - power) < 0.012f) return; }
            Vector3 w = given ? at : transform.TransformPoint(offset); zone = l.Nav.ZoneAt(w); spot = w; power = l.Strength(zone, w); l.Light(w, cube); Apply();
        }
        private void Apply()
        {
            float b = 0; for (int i = 0; i < 6; i++) { cube[i] = new Color(cube[i].r * gain + lift, cube[i].g * gain + lift, cube[i].b * gain + lift, 1); b += (cube[i].r * 0.3f + cube[i].g * 0.59f + cube[i].b * 0.11f) / 6; }
            Brightness = b; foreach (Material m in own) for (int i = 0; i < 6; i++) m.SetVector(Ids[i], cube[i]);
        }
    }
}
