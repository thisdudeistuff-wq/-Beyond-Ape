using System;
using BeyondApe.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BeyondApe
{
    [Serializable] public sealed class BanWindow { public GameObject root; public TMP_Text name, lines; public RectTransform gauge; public Image mark; }

    /// <summary>
    /// What somebody sees who brought a mod of their own: the game seems to turn on them. All of it is a picture in front of their eyes and nothing else happens.
    /// The last page says so in plain words, and says why they are seeing it.
    /// </summary>
    [DefaultExecutionOrder(60)]
    public sealed class BanScreen : MonoBehaviour
    {
        public Canvas canvas; public CanvasGroup group; public TMP_Text first; public BanWindow[] windows = new BanWindow[10]; public Image face, tear; public GameObject plain; public TMP_Text why, what; public RectTransform hold;
        private static BanScreen me; private static readonly (string name, string lines)[] Says =
        {
            ("HANDS", "counting fingers\n10\nthey move when I move them"), ("EYES", "two\nboth open\nkeep them open"), ("NAME", "{0}\n{0}\n{0}\n{0}\n{0}"), ("MODS", "you let something in\nit held the door for me"), ("VOICE", "I kept every word\nyou said in here"),
            ("DOOR", "locked\nfrom this side"), ("BODY", "this ape is not yours\nany more"), ("LIGHTS", "off\noff\noff\noff"), ("{0}", "do not turn round"), ("IT SEES YOU", "I SEE YOU I SEE YOU I SEE YOU I SEE YOU I SEE YOU I SEE YOU I SEE YOU"),
        };
        /// <summary>Where each window lands, in the order they come: from the edges in to the middle.</summary>
        private static readonly Vector2[] Places = { new(-330, 250), new(350, 200), new(-380, -170), new(330, -240), new(0, 330), new(-60, -330), new(440, 20), new(-460, 60), new(60, 90), new(0, 0) };
        private const float Start_ = 1.3f, Every = 0.52f, Typing = 30;
        private bool on, closes, soft; private float t, held; private int shown, said; private Vector3 at; private Vector3 full; private bool placed; private readonly string[] text = new string[10]; private readonly float[] came = new float[10];

        /// <summary>Is somebody looking at it now?</summary>
        public static bool On => me && me.on;
        private float Peak => Start_ + windows.Length * Every + 0.5f;
        private float Plain => soft ? 1.1f : Peak + 2.1f;

        private void Awake() { me = this; full = transform.localScale; canvas.enabled = false; plain.SetActive(false); }
        private void OnDestroy() { if (me == this) me = null; }

        /// <param name="reason">Plain words for the last page.</param>
        /// <param name="end">There is no game to go back to: the last page closes it.</param>
        public static void Show(string reason, bool end = false)
        {
            if (!me || me.on) return; BanScreen b = me; b.on = true; b.closes = end; b.soft = Settings.Data.softScares; b.t = b.held = 0; b.shown = b.said = 0; b.placed = false; b.why.text = reason; b.canvas.enabled = true; b.group.alpha = 1; b.plain.SetActive(false); b.first.text = ""; b.face.color = Clear(b.face.color, 0); b.tear.color = Clear(b.tear.color, 0); foreach (BanWindow w in b.windows) w.root.SetActive(false);
            Sound.Ui("ban_glitch", b.soft ? 0.35f : 1); if (!b.soft) PlayerRig.Instance?.Buzz(0.8f, 0.5f);
        }
        private static Color Clear(Color c, float a) { c.a = a; return c; }

        private void LateUpdate()
        {
            if (!on) return; PlayerRig p = PlayerRig.Instance; if (!p) return; float dt = Mathf.Min(0.05f, Time.unscaledDeltaTime); t += dt; Follow(p, dt);
            if (t >= Plain) { End(p, dt); return; }
            string who = NetPlayer.Mine ? NetPlayer.Mine.Row.name.ToString() : Profile.Data.name; if (string.IsNullOrEmpty(who)) who = "YOU";
            // The signal tears. A few times a second and never the whole view at once: it must not flicker at anybody's eyes.
            int beat = (int)(t * 2.5f); float part = t * 2.5f - beat; tear.color = Clear(tear.color, (soft ? 0.12f : t > Peak ? 0.5f : 0.26f) * Mathf.Clamp01(1 - part * 1.6f)); tear.rectTransform.localScale = new Vector3(beat % 2 == 0 ? 1 : -1, (beat & 2) == 0 ? 1 : -1, 1); tear.rectTransform.anchoredPosition3D = new Vector3(tear.rectTransform.anchoredPosition.x, Mathf.Floor(part * 9) * 14 - 60, 0);
            if (soft) { first.text = "Something is wrong"; return; }
            string hello = "hello " + who.ToLowerInvariant(); int n = Mathf.Clamp((int)((t - 0.25f) * 22), 0, hello.Length); if (n != said && shown == 0) { said = n; first.text = hello.Substring(0, n); Sound.Ui("key", 0.5f, 0.7f); } first.enabled = t < Peak;
            while (shown < windows.Length && t > Start_ + shown * Every) Pop(p, who);
            for (int i = 0; i < shown; i++)
            {
                BanWindow w = windows[i]; float age = t - came[i]; int c = Mathf.Clamp((int)(age * Typing * (i == 9 ? 2.4f : 1)), 0, text[i].Length); if (w.lines.maxVisibleCharacters != c) w.lines.maxVisibleCharacters = c; w.gauge.anchorMax = new Vector2(Mathf.Clamp01(0.06f + age * 0.34f), 1); float k = Mathf.Clamp01(age * 9); w.root.transform.localScale = Vector3.one * (0.7f + 0.3f * k * (2 - k)); w.root.SetActive(t < Peak + 0.5f); w.mark.enabled = (int)(age * 2.5f) % 2 == 0;
            }
            // And then whatever was typing looks up.
            float s = (t - Peak) / 0.9f; if (s < 0) return; if (said >= 0) { said = -1; Sound.Ui("ban_scream", 1); p.Buzz(1, 0.9f); } bool dark = s > 1; face.color = Clear(face.color, dark ? 0 : Mathf.Clamp01(s * 6)); float grow = Mathf.Lerp(0.35f, 2.6f, s * s); face.rectTransform.localScale = new Vector3(grow, grow, 1); if (dark) tear.color = Clear(tear.color, 0);
        }
        private void Pop(PlayerRig p, string who)
        {
            int i = shown++; BanWindow w = windows[i]; (string name, string lines) = Says[i]; w.name.text = string.Format(name, who.ToUpperInvariant()); text[i] = string.Format(lines, who); w.lines.text = text[i]; w.lines.maxVisibleCharacters = 0; w.root.SetActive(true); var r = (RectTransform)w.root.transform; r.localPosition = new Vector3(Places[i].x, Places[i].y, -18 * i); came[i] = t; Sound.Ui("ban_pop", 0.75f, 1 - i * 0.045f); p.Buzz(0.35f, 0.08f);
        }
        /// <summary>The joke is over. Say what really happened, and wait until they have read it.</summary>
        private void End(PlayerRig p, float dt)
        {
            if (!plain.activeSelf) { plain.SetActive(true); first.enabled = false; tear.color = Clear(tear.color, 0); face.color = Clear(face.color, 0); foreach (BanWindow w in windows) w.root.SetActive(false); Sound.Ui("ui_info", 0.6f); what.text = (p.InHeadset ? "Hold a grip button" : "Hold the left mouse button") + (closes ? " to close the game" : " to go on"); }
            bool down = false; for (int i = 0; i < 2; i++) down |= p.controls[i].grip > 0.6f || p.controls[i].trigger > 0.6f; held = t < Plain + 0.8f || !down ? 0 : held + dt / 1.1f; hold.anchorMax = new Vector2(Mathf.Clamp01(held), 1); if (held < 1) return;
            if (closes) { enabled = false; Application.Quit(); return; } on = false; canvas.enabled = false; plain.SetActive(false); Sound.Ui("ui_good", 0.6f);
        }
        private void Follow(PlayerRig p, float dt)
        {
            Transform e = p.eyes.transform; float d = 1.5f * p.Size; Vector3 want = e.position + e.forward * d; at = placed && p.InHeadset ? Vector3.Lerp(at, want, Turn.Ease(dt, 7)) : want; placed = true; Vector3 way = at - e.position; if (way.sqrMagnitude < 0.01f) way = e.forward; at = e.position + way.normalized * d; transform.SetPositionAndRotation(at, Quaternion.LookRotation(at - e.position, e.up)); transform.localScale = full * p.Size;
        }
    }
}
