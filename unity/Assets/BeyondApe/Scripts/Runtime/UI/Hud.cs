using System;
using System.Collections.Generic;
using BeyondApe.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BeyondApe
{
    [Serializable] public sealed class Pill { public CanvasGroup group; public RectTransform box; public TMP_Text text; public Image dot; }

    /// <summary>Short messages that drift along in front of you, sound captions, titles, and the small prompts that hang over things you can use.</summary>
    [DefaultExecutionOrder(60)]
    public sealed class Hud : MonoBehaviour
    {
        private struct Note { public string text; public Tone tone; public float until; }
        public Canvas view, prompt; public Pill[] notes = new Pill[4], captions = new Pill[3]; public TMP_Text big, small; public CanvasGroup title; public RectTransform hintBox; public TMP_Text hint;
        private readonly List<Note> said = new List<Note>(), heard = new List<Note>(); private float titleUntil, hintAt = -9; private Vector3 at; private bool first = true, dirty = true;
        private static readonly (string key, string text)[] Sounds =
        {
            ("lank_notice", "joints cracking"), ("lank_charge", "a rising shriek"), ("lank_step", "heavy footsteps"), ("hark_screech", "a tearing screech"), ("hark_listen", "wet clicking"), ("hark_step", "claws on metal"), ("bather_freeze", "porcelain clinking"), ("bather_step", "bare porcelain feet"), ("whisper", "a whisper behind you"), ("knock", "three knocks"), ("drag", "something being dragged"),
            ("footsteps", "footsteps"), ("phone", "a phone ringing"), ("groan", "metal groaning"), ("tannoy", "an announcement"), ("arrive", "a distant cry"), ("blackout", "the power failing"), ("doors", "lift doors opening"), ("burst", "steam bursting"), ("shatter", "glass breaking"), ("tone", "a sung note"),
            ("maul", "somebody being torn apart"), ("scream", "a scream"), ("flesh", "something wet tearing"), ("bones", "bones breaking"), ("bite", "a bite"), ("hurl", "somebody being thrown"), ("slam_body", "a body hitting hard"), ("crunch", "a crunch"), ("splat_big", "a big wet splat"), ("press_hit", "the press coming down"), ("cannon", "a cannon"), ("chew", "chewing"), ("turn", "bones shifting"), ("reveal", "skin tearing open"), ("rise", "something getting up"), ("beast_roar", "a roar"), ("beast_step", "heavy hands"), ("skulk_roar", "a rattling hiss"), ("skulk_step", "nails on the floor"), ("vanish", "something slipping away"), ("goliath_roar", "a deep bellow"), ("goliath_step", "the floor shaking"), ("loose", "a door being torn open"),
            ("punch_wall", "a fist against a wall"), ("punch", "a heavy punch"), ("shove", "a shove"), ("cut", "a blade cutting"), ("draw", "a blade being drawn"), ("clang", "steel on stone"), ("scrape", "steel scraping"), ("hook_throw", "a chain flying"), ("hook_hit", "a hook catching somebody"), ("hook_stick", "a hook biting into a wall"), ("chain_run", "a chain running out"), ("chain_pull", "a chain pulled tight"), ("chain_snap", "a chain slipping off"), ("chain_idle", "a chain rattling"),
            ("near_breath", "breathing right behind you"), ("printslap", "wet hands slapping closer"), ("skitter", "too many hands, running"), ("pound", "something pounding on a door"), ("nails", "nails giving way"), ("gloom", "a deep rumble"), ("tv_face", "a voice in the static"), ("again", "somebody you know"), ("bone", "a neck cracking"), ("lamp_die", "a lamp going out"),
            ("yellow_scratch", "scratching inside a wall"), ("yellow_step", "footsteps upstairs"), ("yellow_door", "a door closing"), ("pipes_bang", "a pipe being struck"), ("pipes_scrape", "metal scraping"), ("pipes_moan", "a low moan"), ("pool_moan", "a moan across the water"), ("pool_far", "a splash far away"), ("pool_song", "somebody humming"), ("pool_tile", "a tile falling"), ("pool_gurgle", "a drain swallowing"),
        };
        private void OnEnable() => Sound.Heard += Caption;
        private void OnDisable() => Sound.Heard -= Caption;

        public void Toast(string text, Tone tone)
        {
            if (string.IsNullOrEmpty(text)) return; int i = said.FindIndex(n => n.text == text); var note = new Note { text = text, tone = tone, until = Time.time + 3.4f + text.Length * 0.035f }; if (i >= 0) said[i] = note; else { said.Add(note); if (said.Count > notes.Length) said.RemoveAt(0); } dirty = true;
        }
        private void Caption(string id, Vector3? where)
        {
            if (!Settings.Data.captions || App.Instance.InLobby || where.HasValue && (where.Value - Sound.Ear).sqrMagnitude > 484) return; foreach (var s in Sounds) if (id.StartsWith(s.key, StringComparison.Ordinal)) { int i = heard.FindIndex(n => n.text == s.text); var note = new Note { text = s.text, until = Time.time + 2.2f }; if (i >= 0) heard[i] = note; else { heard.Add(note); if (heard.Count > captions.Length) heard.RemoveAt(0); } dirty = true; return; }
        }
        public void Title(string text, string under, float seconds) { big.text = text; small.text = under; big.fontSize = text.Length < 4 ? 190 : 82; titleUntil = Time.time + seconds; }
        private struct Shout { public TextMeshPro text; public float born; public Vector3 at; public Color tone; }
        private readonly Shout[] shouts = new Shout[4]; private int nextShout; private const float Lasts = 1.5f;
        /// <summary>A word in the world, where something just happened. It jumps up, hangs for a moment and is gone.</summary>
        public void Cheer(string text, Vector3 where, Tone tone)
        {
            nextShout = (nextShout + 1) % shouts.Length; ref Shout s = ref shouts[nextShout]; if (!s.text) { var o = new GameObject("Shout"); o.transform.SetParent(transform, false); s.text = o.AddComponent<TextMeshPro>(); s.text.font = big.font; s.text.fontSharedMaterial = big.fontSharedMaterial; s.text.fontStyle = big.fontStyle; s.text.alignment = TextAlignmentOptions.Center; s.text.fontSize = 3.2f; s.text.enableWordWrapping = false; }
            s.text.text = text; s.born = Time.time; s.at = where + UnityEngine.Random.insideUnitSphere * 0.08f; s.tone = tone == Tone.Bad ? Palette.Bad : tone == Tone.Good ? Palette.Good : Palette.Accent; s.text.gameObject.SetActive(true);
        }
        private void Shouts(PlayerRig p, float t)
        {
            for (int i = 0; i < shouts.Length; i++)
            {
                if (!shouts[i].text || !shouts[i].text.gameObject.activeSelf) continue; Shout s = shouts[i]; float u = (t - s.born) / Lasts; if (u >= 1) { s.text.gameObject.SetActive(false); continue; } Vector3 at = s.at + Vector3.up * (0.35f * (1 - (1 - u) * (1 - u))), e = at - p.eyes.transform.position; float pop = u < 0.08f ? u / 0.08f * 1.25f : u < 0.18f ? Mathf.Lerp(1.25f, 1, (u - 0.08f) / 0.1f) : 1;
                s.text.transform.SetPositionAndRotation(at, Quaternion.LookRotation(e.sqrMagnitude > 1e-4f ? e : Vector3.forward)); s.text.transform.localScale = Vector3.one * (pop * Mathf.Clamp(e.magnitude * 0.42f, 0.4f, 4)); Color c = s.tone; c.a = Mathf.Clamp01((1 - u) * 3); s.text.color = c;
            }
        }
        /// <summary>Show a prompt this frame. Stop calling and it goes away.</summary>
        public void Hint(string text, Vector3 where) { if (string.IsNullOrEmpty(text)) return; hintAt = Time.time; if (hint.text != text) { hint.text = text; hintBox.sizeDelta = new Vector2(Mathf.Min(710, hint.GetPreferredValues(text).x + 56), hintBox.sizeDelta.y); } prompt.transform.position = where; }

        private void LateUpdate()
        {
            PlayerRig p = PlayerRig.Instance; float t = Time.time, dt = Time.deltaTime; if (!p) return; if (said.RemoveAll(n => n.until < t) + heard.RemoveAll(n => n.until < t) > 0) dirty = true; if (dirty) { dirty = false; Fill(notes, said, true, noteFoot); Fill(captions, heard, false, captionFoot); }
            bool show = t < titleUntil && big.text.Length > 0; title.alpha = Mathf.MoveTowards(title.alpha, show ? 1 : 0, dt * 3.5f); bool black = p.fade > 0.5f || !p.Placed; Quaternion q = p.HeadRot; float d = (p.InHeadset ? 1.05f : 0.8f) * p.Size; view.transform.localScale = full * p.Size; Vector3 want = p.eyes.transform.position + p.eyes.transform.rotation * new Vector3(0, black ? 0 : -0.04f * p.Size, d);
            view.enabled = title.alpha > 0 || said.Count > 0 || heard.Count > 0; at = first || !p.InHeadset || (at - want).sqrMagnitude > 2.56f * p.Size * p.Size ? want : Vector3.Lerp(at, want, Turn.Ease(dt, black ? 20 : 5)); first = false; view.transform.position = at; Vector3 look = at - p.eyes.transform.position; if (look.sqrMagnitude > 1e-4f) view.transform.rotation = p.InHeadset ? Quaternion.LookRotation(look) : p.eyes.transform.rotation; _ = q;
            Shouts(p, t); bool h = t - hintAt < 0.2f; if (prompt.enabled != h) prompt.enabled = h; if (h) { Vector3 e = prompt.transform.position - p.eyes.transform.position; prompt.transform.rotation = Quaternion.LookRotation(e); prompt.transform.localScale = Vector3.one * (0.56f / 720 * Mathf.Clamp(e.magnitude * 0.9f, 0.55f, 1.5f)); }
        }
        private Vector3 full; private const float Wide = 760; private float noteFoot, captionFoot;
        private void Awake() { full = view.transform.localScale; noteFoot = notes[0].box.anchoredPosition.y - 30; captionFoot = captions[0].box.anchoredPosition.y - 21; }
        /// <summary>The newest message is at the bottom and older ones stack up from its top edge. Long ones take several lines, because a wide one would leave the view.</summary>
        private static void Fill(Pill[] pills, List<Note> list, bool dots, float foot)
        {
            float side = dots ? 92 : 44, line = dots ? 60 : 42;
            for (int i = 0; i < pills.Length; i++)
            {
                Pill w = pills[i]; int k = list.Count - 1 - i; bool on = k >= 0; w.group.alpha = on ? 1 : 0; if (!on) continue; Note n = list[k]; w.text.text = n.text;
                Vector2 size = w.text.GetPreferredValues(n.text, Wide - side, 0); float high = Mathf.Max(line, size.y + 20); w.box.sizeDelta = new Vector2(Mathf.Min(Wide, size.x + side + 2), high); w.box.anchoredPosition = new Vector2(0, foot + high / 2); foot += high + (dots ? 10 : 4);
                if (dots) w.dot.color = n.tone == Tone.Good ? Palette.Good : n.tone == Tone.Bad ? Palette.Bad : Palette.Accent;
            }
        }
    }
}
