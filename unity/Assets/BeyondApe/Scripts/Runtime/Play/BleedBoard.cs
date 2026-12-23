using BeyondApe.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BeyondApe
{
    /// <summary>The board in the Pipeworks: which order to turn the valves in, and a plan of the works drawn from the real floor.</summary>
    public sealed class BleedBoard : PuzzlePart
    {
        public ValveStyle[] styles = new ValveStyle[4]; public Image[] shapes = new Image[4]; public Image[] ticks = new Image[4]; public TMP_Text[] names = new TMP_Text[4]; public RawImage plan; public Image[] pins = new Image[4]; public RectTransform here; private readonly int[] order = new int[4]; private Texture2D map; private int done = -1;

        protected override void Begin()
        {
            int v = E.value; for (int i = 3; i >= 0; i--) { order[i] = v % 10; v /= 10; } for (int i = 0; i < 4; i++) { ValveStyle s = styles[order[i]]; shapes[i].sprite = s.shape; names[i].text = s.name; }
            LevelNav n = Level.Current.Nav; map = new Texture2D(n.nx, n.nz, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp }; var c = new Color32[n.nx * n.nz]; for (int i = 0; i < c.Length; i++) c[i] = n.Walkable(i) ? new Color32(58, 74, 60, 255) : new Color32(28, 36, 29, 255); map.SetPixels32(c); map.Apply(); plan.texture = map;
            foreach (LevelMarker m in Level.Current.Markers("valve")) { Image p = pins[m.index]; p.sprite = styles[m.index].shape; p.color = styles[m.index].color; Pin(p.rectTransform, m.transform.position, n); } Pin(here, transform.position, n); d.EntityUpdated += Any; Count();
        }
        private static void Pin(RectTransform r, Vector3 p, LevelNav n) { r.anchorMin = r.anchorMax = new Vector2(p.x / (n.nx * n.step), p.z / (n.nz * n.step)); r.anchoredPosition = Vector2.zero; }
        private void OnDestroy() { if (d) d.EntityUpdated -= Any; if (map) Destroy(map); }
        private void Any(EntityNet e) { if (e.kind == EntityKind.Valve) Count(); }
        protected override void Changed(EntityNet was, bool first) => Count();
        private void Count()
        {
            int k = 0; for (int i = 0; i < d.EntityCount; i++) { EntityNet e = d.EntityAt(i); if (e.kind == EntityKind.Valve && e.state == 1) k++; } if (k == done) return; done = k;
            for (int i = 0; i < 4; i++) { Color c = styles[order[i]].color; c.a = i < k ? 0.35f : 1; shapes[i].color = c; ticks[i].enabled = i < k; names[i].color = i == k ? new Color(0.94f, 0.77f, 0.19f) : new Color(0.95f, 0.94f, 0.87f); }
        }
    }
}
