using BeyondApe.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BeyondApe
{
    /// <summary>A shop plinth with something turning on it. The stock moves along every five minutes; touch it to try it on.</summary>
    public sealed class Plinth : MonoBehaviour
    {
        public int slot; public Transform stage; public Canvas label; public TMP_Text title, price, owned; public Image amber; public UiButton pick; public HandSpot spot; public ProbeLit lighting; [Tooltip("Longest side of whatever is shown, in metres.")] public float size = 0.5f; private int shown = -1; private GameObject item; private Vector3 home; private float check;
        private void Awake() { home = stage.localPosition; pick.Clicked += Try; spot.Touched = (h, _) => { Try(); PlayerRig.Instance.Buzz(h, 0.5f, 0.04f); }; }
        private void OnEnable() { Profile.Changed += Label; }
        private void OnDisable() { Profile.Changed -= Label; }
        private void Try() { if (shown >= 0) ShopScreen.Try(Catalog.Cosmetics[shown].id, true); }
        private void Label() { if (shown < 0) return; Cosmetic c = Catalog.Cosmetics[shown]; bool own = Profile.Owns(c.id); title.text = c.name; owned.gameObject.SetActive(own); price.gameObject.SetActive(!own); amber.enabled = !own; price.text = c.price.ToString(); }
        private void Update()
        {
            PlayerRig p = PlayerRig.Instance; if (!p) return; bool near = (p.Head - transform.position).sqrMagnitude < 196; if (stage.gameObject.activeSelf != near) { stage.gameObject.SetActive(near); label.enabled = near; } if (!near) return; float t = Time.time; stage.localRotation = Turn.Y(t * 0.5f + slot); stage.localPosition = home + Vector3.up * (Mathf.Sin(t * 1.3f + slot) * 0.012f);
            if ((check -= Time.deltaTime) > 0) return; check = 1; int n = Catalog.Cosmetics.Length, k = (int)((slot + System.DateTimeOffset.UtcNow.ToUnixTimeSeconds() / 300) % n); if (k == shown) return; if (item) { Destroy(item); if (Effects.Instance) Effects.Instance.Sparkle(stage.position, new Color(1, 0.8f, 0.4f), 16); } shown = k; item = Instantiate(Library.Active.Wear(Catalog.Cosmetics[k].id), stage);
            Bounds b = default; bool first = true; foreach (MeshFilter f in item.GetComponentsInChildren<MeshFilter>()) { Bounds m = f.sharedMesh.bounds; if (first) { b = m; first = false; } else b.Encapsulate(m); } float s = size / Mathf.Max(b.size.x, b.size.y, b.size.z); item.transform.localScale = Vector3.one * s; item.transform.localPosition = -b.center * s; item.transform.localRotation = Quaternion.identity; foreach (Renderer r in item.GetComponentsInChildren<Renderer>()) lighting.Take(r); Label();
        }
    }
}
