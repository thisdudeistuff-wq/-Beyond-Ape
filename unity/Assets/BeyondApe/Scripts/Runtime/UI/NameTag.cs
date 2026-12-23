using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BeyondApe
{
    /// <summary>The name over a friend's head: level, leader's crown, and whether they are speaking.</summary>
    public sealed class NameTag : MonoBehaviour
    {
        public Canvas canvas; public CanvasGroup group; public RectTransform box; public Image edge, crown, voice; public TMP_Text level, label; public Sprite mic, muted; private bool talk, quiet, mate; private float wide = 330;
        public void Set(PlayerRow p)
        {
            label.text = p.name.ToString(); label.color = p.status == Status.Caught ? Palette.Hex(0xffb09e) : Palette.Text; level.text = p.level.ToString(); crown.gameObject.SetActive(RoomState.Instance.Info.leader == p.client); mate = Party.In && p.party == Party.Code; wide = Mathf.Min(330, label.GetPreferredValues(label.text).x); label.rectTransform.sizeDelta = new Vector2(wide + 4, label.rectTransform.sizeDelta.y); Lay();
        }
        private void Lay()
        {
            float x = 86; if (crown.gameObject.activeSelf) { crown.rectTransform.anchoredPosition = new Vector2(x + 17, 0); x += 44; } label.rectTransform.anchoredPosition = new Vector2(x, 0); x += wide + 16; bool v = talk || quiet; voice.enabled = v; if (v) { voice.rectTransform.anchoredPosition = new Vector2(x + 18, 0); x += 48; voice.sprite = quiet ? muted : mic; voice.color = quiet ? Palette.Dim : Palette.Good; } box.sizeDelta = new Vector2(x + 14, box.sizeDelta.y); edge.enabled = talk || mate; edge.color = talk ? Palette.Good : Palette.Info;
        }
        public void Follow(Vector3 head, Vector3 me, bool talking, bool silenced)
        {
            if (talking != talk || silenced != quiet) { talk = talking; quiet = silenced; Lay(); } float d = (head - me).magnitude; group.alpha = Mathf.Clamp01((22 - d) / 6) * Mathf.Clamp01((d - 0.35f) / 0.4f); if (canvas.enabled != group.alpha > 0.01f) canvas.enabled = group.alpha > 0.01f;
            transform.position = head + Vector3.up * (0.27f + Mathf.Max(0, d - 4) * 0.012f); transform.rotation = Quaternion.LookRotation(transform.position - me); transform.localScale = Vector3.one * (0.46f / 512 * Mathf.Clamp(d * 0.24f, 0.75f, 2.4f));
        }
    }
}
