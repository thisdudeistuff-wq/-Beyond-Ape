using System;
using System.Collections;
using BeyondApe.Core;
using TMPro;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>One captured corner of a horror map, and the thing that lives there.</summary>
    [Serializable] public sealed class LoadingScene { public GameObject root; public Renderer shell, figure, footprint; public Transform who; [Tooltip("Where it stands each time the lights come back, nearer and nearer.")] public Vector3[] spots = new Vector3[0]; public string bed = "hum"; }

    /// <summary>
    /// What you see while a place loads: you stand inside one of the horror maps, the lights fail, and each time they return something is closer.
    /// It is drawn on its own layer around the player, so nothing else has to exist yet.
    /// </summary>
    [DefaultExecutionOrder(55)]
    public sealed class LoadingRoom : MonoBehaviour
    {
        public LoadingScene[] scenes = new LoadingScene[3]; public Transform card; public CanvasGroup cardGroup; public TMP_Text title, tip; public RectTransform bar; public ParticleSystem dust;
        public bool On { get; private set; }
        public string Bed => pack != null ? pack.bed : "hum";
        private static readonly int Power = Shader.PropertyToID("_Power"), Fade = Shader.PropertyToID("_Fade"), Strength = Shader.PropertyToID("_Strength");
        private LoadingScene pack; private MaterialPropertyBlock block; private float glow, glowTo, shownAt, actAt, k, kShown; private int act, mask; private bool placed; private Vector3 anchor; private float flat;

        private void Awake() { block = new MaterialPropertyBlock(); foreach (LoadingScene s in scenes) s.root.SetActive(false); card.gameObject.SetActive(false); dust.gameObject.SetActive(false); }

        /// <summary>Put a place on show. The dark comes first.</summary>
        public void Open(MapId map, string name, string advice)
        {
            Camera cam = PlayerRig.Instance.eyes; if (!On) mask = cam.cullingMask; On = true; cam.cullingMask = 1 << Layers.Loading | 1 << Layers.UI; if (pack != null) pack.root.SetActive(false); pack = scenes[(int)map]; pack.root.SetActive(true); pack.who.gameObject.SetActive(false); dust.gameObject.SetActive(true); dust.Play(); card.gameObject.SetActive(true); title.text = name.ToUpperInvariant(); tip.text = advice; k = kShown = 0; glow = 0; glowTo = 1; act = 0; shownAt = Time.realtimeSinceStartup; actAt = shownAt + 1.5f; placed = false; PlayerRig.Instance.fadeTo = 0; PlayerRig.Instance.fadeRate = 3;
        }
        public void Progress(float v) => k = Mathf.Max(k, Mathf.Clamp01(v));
        /// <summary>Wait until it has been on show for a while, so it is never just a flash.</summary>
        public IEnumerator Settle(float seconds) { while (Time.realtimeSinceStartup - shownAt < seconds) yield return null; }
        public IEnumerator Close()
        {
            if (!On) yield break; glowTo = 0; PlayerRig r = PlayerRig.Instance; yield return new WaitForSecondsRealtime(0.42f); r.fade = 1; On = false; r.eyes.cullingMask = mask; if (pack != null) pack.root.SetActive(false); pack = null; card.gameObject.SetActive(false); dust.gameObject.SetActive(false);
        }

        /// <summary>The lights fail, and each time they come back it is somewhere else. Returns how bright the room is.</summary>
        private float Play(float t)
        {
            int n = Settings.Data.softScares ? Mathf.Min(1, pack.spots.Length) : pack.spots.Length; float s = t - actAt, ms = t * 1000; if (s < 0) return 0.96f + 0.04f * Mathf.Sin(ms * 0.011f) - (act == 0 && -s > 0.55f && -s < 0.8f && Mathf.Sin(ms * 0.09f) > 0 ? 0.6f : 0); const float dark = 0.42f; if (s < 0.22f) return Mathf.Sin(ms * 0.13f) > -0.1f ? 0.75f : 0.08f;
            if (s < 0.22f + dark) { bool on = act < n; if (pack.who.gameObject.activeSelf != on) pack.who.gameObject.SetActive(on); if (on) { Vector3 q = pack.spots[act]; pack.who.localPosition = q; pack.who.localRotation = Quaternion.Euler(0, Mathf.Atan2(q.x, q.z) * Mathf.Rad2Deg, 0); } return 0; }
            if (act >= n) { act = 0; actAt = t + 4.2f + UnityEngine.Random.value * 3.5f; return 0.9f; } if (s > 0.22f + dark + 1.9f) { act++; actAt = t; } float b = 0.62f + 0.1f * Mathf.Sin(ms * 0.023f) + (Mathf.Sin(ms * 0.071f) > 0.93f ? -0.35f : 0); return b * Mathf.Min(1, (s - 0.22f - dark) * 9);
        }

        private void LateUpdate()
        {
            if (!On || pack == null) return; float dt = Mathf.Min(0.05f, Time.unscaledDeltaTime); PlayerRig p = PlayerRig.Instance; Transform eye = p.eyes.transform; glow = Mathf.MoveTowards(glow, glowTo, dt * (glowTo > 0 ? 1.5f : 2.8f));
            // Stand the player at the spot the place was seen from, facing down the hall. Walking off it drags the place along, so it never comes apart.
            if (!placed) { placed = true; anchor = eye.position; flat = eye.eulerAngles.y; } Vector3 off = eye.position - anchor; if (off.magnitude > 1.2f) { anchor = eye.position; off = Vector3.zero; flat = eye.eulerAngles.y; } if (off.magnitude > 0.3f) anchor = eye.position - off.normalized * 0.3f; Quaternion q = Quaternion.Euler(0, flat, 0); pack.root.transform.SetPositionAndRotation(anchor, q); dust.transform.SetPositionAndRotation(anchor, q); card.SetPositionAndRotation(anchor + q * new Vector3(0, -0.34f, 1.75f), q * Quaternion.Euler(9.2f, 0, 0));
            float power = Play(Time.realtimeSinceStartup); block.Clear(); block.SetFloat(Power, power); block.SetFloat(Fade, glow); pack.shell.SetPropertyBlock(block); pack.figure.SetPropertyBlock(block); block.Clear(); block.SetFloat(Strength, 0.72f * glow * Mathf.Clamp01(power * 2)); pack.footprint.SetPropertyBlock(block); kShown = Mathf.Lerp(kShown, k, Turn.Ease(dt, 4)); bar.anchorMax = new Vector2(Mathf.Clamp(kShown, 0.02f, 1), 1); cardGroup.alpha = glow;
        }
    }
}
