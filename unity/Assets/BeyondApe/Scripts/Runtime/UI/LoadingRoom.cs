using System;
using System.Collections;
using BeyondApe.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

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
        public LoadingScene[] scenes = new LoadingScene[4]; public Transform card; public CanvasGroup cardGroup; public TMP_Text title, tip, percent, company, version, entering; [Tooltip("The title again, in red and in blue, for when the signal slips.")] public TMP_Text[] ghosts = new TMP_Text[2]; public RectTransform bar; public Image halo, spark, tear; [Tooltip("Wet hands on the glass, one more each time it has come closer.")] public Image[] prints = new Image[5]; [Tooltip("The glowing speck that hangs in the air.")] public Material speck; public Material mist;
        public bool On { get; private set; }
        public string Bed => pack != null ? pack.bed : "hum";
        private static readonly int Power = Shader.PropertyToID("_Power"), Fade = Shader.PropertyToID("_Fade"), Strength = Shader.PropertyToID("_Strength");
        private ParticleSystem dust, fog; private readonly float[] wet = new float[5]; private float tipAt, tipFade, slip, heard; private int percentShown = -1; private bool failing; private LoadingScene pack; private MaterialPropertyBlock block; private float glow, glowTo, shownAt, actAt, k, kShown; private int act, mask; private bool placed; private Vector3 anchor; private float flat;

        private void Awake() { block = new MaterialPropertyBlock(); foreach (LoadingScene s in scenes) s.root.SetActive(false); card.gameObject.SetActive(false); dust = Specks(); fog = Mist(); }

        /// <summary>Dust in the air, close enough to give the picture depth.</summary>
        private ParticleSystem Specks()
        {
            var g = new GameObject("Dust") { layer = Layers.Loading }; g.SetActive(false); g.transform.SetParent(transform, false); ParticleSystem p = g.AddComponent<ParticleSystem>(); ParticleSystem.MainModule a = p.main; a.loop = true; a.prewarm = true; a.playOnAwake = false; a.duration = 10; a.maxParticles = 260; a.simulationSpace = ParticleSystemSimulationSpace.Local; a.startSpeed = 0; a.startLifetime = new ParticleSystem.MinMaxCurve(7, 13); a.startSize = new ParticleSystem.MinMaxCurve(0.004f, 0.011f); a.startColor = new Color(0.75f, 0.70f, 0.58f, 0.5f);
            ParticleSystem.EmissionModule e = p.emission; e.rateOverTime = 26; ParticleSystem.ShapeModule s = p.shape; s.shapeType = ParticleSystemShapeType.Box; s.scale = new Vector3(6, 3.2f, 6); ParticleSystem.VelocityOverLifetimeModule v = p.velocityOverLifetime; v.enabled = true; v.x = new ParticleSystem.MinMaxCurve(-0.05f, 0.05f); v.y = new ParticleSystem.MinMaxCurve(-0.035f, 0.02f); v.z = new ParticleSystem.MinMaxCurve(-0.05f, 0.05f);
            ParticleSystem.ColorOverLifetimeModule c = p.colorOverLifetime; c.enabled = true; var k = new Gradient(); k.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.2f), new GradientAlphaKey(1, 0.8f), new GradientAlphaKey(0, 1) }); c.color = k;
            ParticleSystemRenderer r = g.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = speck; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; r.minParticleSize = 0; r.applyActiveColorSpace = false; return p;
        }

        /// <summary>A low mist that crawls along the floor.</summary>
        private ParticleSystem Mist()
        {
            var g = new GameObject("Mist") { layer = Layers.Loading }; g.SetActive(false); g.transform.SetParent(transform, false); ParticleSystem p = g.AddComponent<ParticleSystem>(); ParticleSystem.MainModule a = p.main; a.loop = true; a.prewarm = true; a.playOnAwake = false; a.duration = 12; a.maxParticles = 9; a.simulationSpace = ParticleSystemSimulationSpace.Local; a.startSpeed = 0; a.startLifetime = new ParticleSystem.MinMaxCurve(8, 12); a.startSize = new ParticleSystem.MinMaxCurve(1.6f, 2.6f); a.startRotation = new ParticleSystem.MinMaxCurve(0, 6.28f); a.startColor = new Color(0.36f, 0.34f, 0.28f, 0.16f);
            ParticleSystem.EmissionModule e = p.emission; e.rateOverTime = 0.8f; ParticleSystem.ShapeModule s = p.shape; s.shapeType = ParticleSystemShapeType.Box; s.position = new Vector3(0, -1.35f, 3.4f); s.scale = new Vector3(5, 0.2f, 2.4f); ParticleSystem.VelocityOverLifetimeModule v = p.velocityOverLifetime; v.enabled = true; v.x = new ParticleSystem.MinMaxCurve(0.05f, 0.16f); v.y = new ParticleSystem.MinMaxCurve(0, 0); v.z = new ParticleSystem.MinMaxCurve(-0.05f, 0.02f);
            ParticleSystem.ColorOverLifetimeModule c = p.colorOverLifetime; c.enabled = true; var k = new Gradient(); k.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.35f), new GradientAlphaKey(1, 0.65f), new GradientAlphaKey(0, 1) }); c.color = k;
            ParticleSystemRenderer r = g.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = mist; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; r.maxParticleSize = 3; r.applyActiveColorSpace = false; return p;
        }

        /// <summary>Who is coming along: that is what you want to know when you are about to go somewhere dark.</summary>
        private static string Company()
        {
            RoomState r = RoomState.Instance; if (!r || !r.IsSpawned) return ""; int me = r.MySeat, n = 0, more = 0; string s = ""; for (int i = 0; i < r.Count; i++) { PlayerRow w = r.Row(i); if (w.stray || w.seat == me) continue; if (n++ < 3) s += (s.Length > 0 ? ", " : "") + w.name; else more++; }
            return n == 0 ? "You are going alone" : "With " + s + (more > 0 ? $" and {more} more" : "");
        }

        /// <summary>Put a place on show. The dark comes first.</summary>
        public void Open(MapId map, string name, string advice)
        {
            Camera cam = PlayerRig.Instance.eyes; if (!On) mask = cam.cullingMask; On = true; cam.cullingMask = 1 << Layers.Loading | 1 << Layers.UI; if (pack != null) pack.root.SetActive(false); pack = scenes[Mathf.Clamp(Catalog.TripOf(map), 0, scenes.Length - 1)]; pack.root.SetActive(true); pack.who.gameObject.SetActive(false); dust.gameObject.SetActive(true); dust.Play(); fog.gameObject.SetActive(true); fog.Play(); card.gameObject.SetActive(true); title.text = name.ToUpperInvariant(); foreach (TMP_Text g in ghosts) g.text = title.text; entering.text = name == "Beyond Ape" ? "WELCOME TO" : "NOW ENTERING"; version.text = "Beyond Ape " + App.Version; tip.text = advice; tipAt = Time.realtimeSinceStartup + 7; tipFade = 1; company.text = Company(); percentShown = -1; slip = 1; failing = false; Array.Clear(wet, 0, wet.Length); k = kShown = 0; glow = 0; glowTo = 1; act = 0; shownAt = Time.realtimeSinceStartup; actAt = shownAt + 1.5f; placed = false; PlayerRig.Instance.fadeTo = 0; PlayerRig.Instance.fadeRate = 3;
        }
        public void Progress(float v) => k = Mathf.Max(k, Mathf.Clamp01(v));
        /// <summary>Wait until it has been on show for a while, so it is never just a flash.</summary>
        public IEnumerator Settle(float seconds) { while (Time.realtimeSinceStartup - shownAt < seconds) yield return null; }
        public IEnumerator Close()
        {
            if (!On) yield break; glowTo = 0; PlayerRig r = PlayerRig.Instance; yield return new WaitForSecondsRealtime(0.42f); r.fade = 1; Shut();
        }
        /// <summary>Take the place away at once and give the player their own eyes back.</summary>
        public void Shut()
        {
            if (!On) return; On = false; PlayerRig.Instance.eyes.cullingMask = mask; if (pack != null) pack.root.SetActive(false); pack = null; card.gameObject.SetActive(false); dust.gameObject.SetActive(false); fog.gameObject.SetActive(false);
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
            if (!placed) { placed = true; anchor = eye.position; flat = eye.eulerAngles.y; } Vector3 off = eye.position - anchor; if (off.magnitude > 1.2f) { anchor = eye.position; off = Vector3.zero; flat = eye.eulerAngles.y; } if (off.magnitude > 0.3f) anchor = eye.position - off.normalized * 0.3f; Quaternion q = Quaternion.Euler(0, flat, 0); pack.root.transform.SetPositionAndRotation(anchor, q); dust.transform.SetPositionAndRotation(anchor, q); fog.transform.SetPositionAndRotation(anchor, q); card.SetPositionAndRotation(anchor + q * new Vector3(0, -0.06f, 1.9f), q);
            float power = Play(Time.realtimeSinceStartup); block.Clear(); block.SetFloat(Power, power); block.SetFloat(Fade, glow); pack.shell.SetPropertyBlock(block); pack.figure.SetPropertyBlock(block); block.Clear(); block.SetFloat(Strength, 0.72f * glow * Mathf.Clamp01(power * 2)); pack.footprint.SetPropertyBlock(block); kShown = Mathf.Lerp(kShown, k, Turn.Ease(dt, 4)); bar.anchorMax = new Vector2(Mathf.Clamp(kShown, 0.02f, 1), 1); cardGroup.alpha = glow; Words(dt, power);
        }
        /// <summary>The card lives with the room: when the lights go the title slips, the bar gutters like a tube, and there is one more hand on the glass.</summary>
        private void Words(float dt, float power)
        {
            float now = Time.realtimeSinceStartup; bool gone = power < 0.1f; if (gone && !failing) { slip = 1; if (act < pack.spots.Length && act < prints.Length && !Settings.Data.softScares) wet[act] = 0.0001f; } failing = gone; slip = Mathf.MoveTowards(slip, gone ? 0.55f : 0, dt * 1.3f);
            float beat = Mathf.Floor(now * 14), j = Mathf.PerlinNoise(beat * 0.37f, 3) - 0.5f, h = Mathf.PerlinNoise(7, beat * 0.41f) - 0.5f; for (int i = 0; i < 2; i++) { ghosts[i].rectTransform.anchoredPosition = title.rectTransform.anchoredPosition + new Vector2((i == 0 ? -1 : 1) * (2.5f + slip * 26 * (0.5f + j)), slip * 10 * h); ghosts[i].alpha = 0.34f + 0.5f * slip; } title.alpha = 1 - 0.35f * slip; Color c = tear.color; c.a = slip * 0.30f * Mathf.Clamp01(j + 0.6f); tear.color = c; tear.rectTransform.localScale = new Vector3(1, (int)beat % 2 == 0 ? 1 : 0.82f, 1);
            // The bar is a tube like the ones on the ceiling.
            float lit = Mathf.Clamp01(0.30f + 0.75f * power); c = halo.color; c.a = 0.34f * lit; halo.color = c; c = spark.color; c.a = lit * (0.75f + 0.25f * Mathf.Sin(now * 9)); spark.color = c; int n = Mathf.RoundToInt(kShown * 100); if (n != percentShown) { percentShown = n; percent.text = n + "%"; }
            // Hands. They come down hard, hang there, and run.
            for (int i = 0; i < prints.Length; i++)
            {
                Image p = prints[i]; if (act == 0 && !gone && wet[i] > 0.5f) wet[i] = Mathf.Max(wet[i], 9); if (wet[i] <= 0) { if (p.enabled) p.enabled = false; continue; } if (wet[i] < 0.001f && now > heard + 0.3f) { heard = now; Sound.Ui("printslap", 0.55f); } wet[i] += dt; float a = wet[i], k = Mathf.Clamp01(a * 14), left = Mathf.Clamp01((10.5f - a) / 1.5f); p.enabled = left > 0; if (left <= 0) { wet[i] = 0; continue; } c = p.color; c.a = 0.86f * k * left; p.color = c; p.rectTransform.localScale = Vector3.one * (1.22f - 0.22f * k);
            }
            // Something new to read if this takes longer.
            if (now > tipAt) { tipFade -= dt * 2.5f; if (tipFade <= 0) { tip.text = App.Tip; tipAt = now + 7; } } else tipFade = Mathf.MoveTowards(tipFade, 1, dt * 2.5f); tip.alpha = Mathf.Clamp01(tipFade);
        }

    }
}
