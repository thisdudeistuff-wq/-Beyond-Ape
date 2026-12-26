using BeyondApe.Core;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>All the particles in the game, as a handful of Unity particle systems that everything shares.</summary>
    public sealed class Effects : MonoBehaviour
    {
        public static Effects Instance { get; private set; }
        [Tooltip("Smoke puffs, sparks, drops and chips. Each uses the Beyond Ape/Particle shader.")] public Material puff; public Material spark, drop, chip, glow;

        // One per kind of surface, in the order of the Surface list.
        private static readonly uint[] DustColors = { 0x9a917c, 0xb5a468, 0xc9b264, 0x9a958c, 0x6b625a, 0xb8c6c4, 0x9c7a55, 0x9fc6c6, 0x9fc6c6, 0x7a6e62, 0xb07060, 0x9c6a66, 0xc0d0d0, 0x6f8a4a };
        private ParticleSystem dust, steam, haze, sparks, drops, chips, sparkle, motes, embers, mist, bits;

        private void Awake()
        {
            Instance = this; dust = Make("Dust", puff, 160, 0, 3, 3.4f, 1.6f); steam = Make("Steam", puff, 220, 0, 1.4f, 7, 1.2f); haze = Make("Haze", puff, 90, 0, 0.2f, 2.6f, 0); sparks = Make("Sparks", spark, 120, 0.7f, 0.6f, 1, 0); drops = Make("Drops", drop, 160, 0.92f, 0.3f, 1, 0); chips = Make("Chips", chip, 70, 0.92f, 0.4f, 1, 6); sparkle = Make("Sparkle", glow, 120, 0.12f, 2, 1, 0); embers = Make("Embers", glow, 160, 0, 0.8f, 1, 0); motes = Make("Motes", drop, 80, 0, 0.1f, 1, 0); mist = Make("Mist", puff, 80, 0.06f, 2.6f, 2.6f, 1.2f); bits = Make("Bits", chip, 140, 0.95f, 0.5f, 1, 7);
            ParticleSystemRenderer r = sparks.GetComponent<ParticleSystemRenderer>(); r.renderMode = ParticleSystemRenderMode.Stretch; r.lengthScale = 2.4f; r.velocityScale = 0.02f;
        }
        private void OnDestroy() { if (Instance == this) Instance = null; }

        private ParticleSystem Make(string n, Material m, int max, float gravity, float drag, float grow, float spin)
        {
            var g = new GameObject(n); g.SetActive(false); g.transform.SetParent(transform, false); ParticleSystem p = g.AddComponent<ParticleSystem>(); ParticleSystem.MainModule a = p.main; a.playOnAwake = false; a.loop = false; a.maxParticles = max; a.simulationSpace = ParticleSystemSimulationSpace.World; a.gravityModifier = gravity; a.startSpeed = 0; 
            ParticleSystem.EmissionModule e = p.emission; e.enabled = false; ParticleSystem.ShapeModule s = p.shape; s.enabled = false; ParticleSystem.LimitVelocityOverLifetimeModule l = p.limitVelocityOverLifetime; l.enabled = drag > 0; l.drag = drag; l.multiplyDragByParticleSize = false; l.multiplyDragByParticleVelocity = false; l.limit = 100;
            if (grow > 1) { ParticleSystem.SizeOverLifetimeModule z = p.sizeOverLifetime; z.enabled = true; z.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, 1f / grow, 1, 1)); }
            if (spin > 0) { ParticleSystem.RotationOverLifetimeModule o = p.rotationOverLifetime; o.enabled = true; o.z = new ParticleSystem.MinMaxCurve(-spin * 0.5f, spin * 0.5f); }
            ParticleSystem.ColorOverLifetimeModule c = p.colorOverLifetime; c.enabled = true; var k = new Gradient(); k.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(0.15f, 0), new GradientAlphaKey(1, 0.12f), new GradientAlphaKey(1, 0.4f), new GradientAlphaKey(0, 1) }); c.color = k;
            ParticleSystemRenderer r = g.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; r.minParticleSize = 0; r.maxParticleSize = 3; r.applyActiveColorSpace = false; // colours here are light, not paint
            r.sortingFudge = 0; g.SetActive(true); return p;
        }
        private static float R(float s) => (Random.value - 0.5f) * s;
        private static void Put(ParticleSystem p, Vector3 at, Vector3 v, float size, float life, Color c) { var e = new ParticleSystem.EmitParams { position = at, velocity = v, startSize = size, startLifetime = life, startColor = c, rotation = Random.value * 360 }; p.Emit(e, 1); }

        public static Color DustOf(Surface s) { uint c = DustColors[(int)s]; return new Color(((c >> 16) & 255) / 255f, ((c >> 8) & 255) / 255f, (c & 255) / 255f).linear; }
        public void Dust(Vector3 p, Vector3 n, float s, Color c) { int k = Mathf.Min(9, 2 + Mathf.RoundToInt(s * 1.6f)); float r = 0.5f + s * 0.14f; c.a = 0.16f + s * 0.02f; for (int i = 0; i < k; i++) { float life = 0.5f + Random.value * 0.5f; Put(dust, p, n * 0.3f + new Vector3(R(r), R(r) * 0.6f + 0.08f, R(r)), 0.05f + Random.value * 0.05f + 0.22f * life, life, c); } }
        public void Sparks(Vector3 p, int n, bool warm = true) { n = Quality.Some(n); for (int i = 0; i < n; i++) Put(sparks, p, new Vector3(R(4), R(4) + 1.4f, R(4)), 0.035f, 0.25f + Random.value * 0.5f, warm ? new Color(1, 0.58f, 0.18f, 1) : new Color(0.75f, 0.88f, 1, 1)); }
        public void Steam(Vector3 p, Vector3 d, float k, float lit) { float life = 0.9f + Random.value * 0.9f, r = 0.5f * k; Put(steam, p, new Vector3(d.x * (0.4f + k) + R(r), d.y * (0.5f + k) + R(r) + 0.15f, d.z * (0.4f + k) + R(r)), 0.05f + 0.1f * k + (0.55f + k * 0.5f) * life, life, new Color(lit, lit, lit * 1.03f, 0.15f + 0.14f * k)); }
        public void Haze(Vector3 p, float lit) => Put(haze, p, new Vector3(R(0.2f), 0.12f, R(0.2f)), 1.9f, 4, new Color(lit, lit * 1.05f, lit * 1.08f, 0.09f));
        public void Shatter(Vector3 p) { for (int i = 0; i < 18; i++) Put(chips, p + Vector3.up * 0.05f, new Vector3(R(3.4f), 1 + Random.value * 2, R(3.4f)), 0.018f + Random.value * 0.03f, 0.7f + Random.value * 0.4f, new Color(0.18f, 0.5f, 0.3f, 0.9f)); }
        public void Splash(Vector3 p, float s) { float r = 1 + s * 0.6f; for (int i = 0; i < 6 + s * 5; i++) Put(drops, p, new Vector3(R(r), 0.8f + Random.value * r, R(r)), 0.012f + Random.value * 0.02f, 0.6f, new Color(0.5f, 0.72f, 0.72f, 0.6f)); }
        public void Sparkle(Vector3 p, Color c, int n = 14) { n = Quality.Some(n); c.a = 0.9f; for (int i = 0; i < n; i++) Put(sparkle, p, new Vector3(R(1.5f), R(1.5f) + 0.7f, R(1.5f)), 0.012f + Random.value * 0.02f, 0.5f + Random.value * 0.5f, c); }
        /// <summary>How bright a thing would look here. Particles are light, so whatever is not a lamp has to be told.</summary>
        public static float Lit(Vector3 p)
        {
            Level l = Level.Current; if (!l || l.Nav == null) return 1; if (Mathf.Abs(Time.time - litAt) < 0.05f && (p - litFor).sqrMagnitude < 0.04f) return lit; // a whole spray starts in one place
            l.Light(p, cube); float b = 0; for (int i = 0; i < 6; i++) b += cube[i].r * 0.3f + cube[i].g * 0.59f + cube[i].b * 0.11f; litAt = Time.time; litFor = p; return lit = Mathf.Clamp(b / 6 * 1.6f, 0.02f, 1.2f);
        }
        private static readonly Color[] cube = new Color[6]; private static float lit = 1, litAt = -1; private static Vector3 litFor;
        /// <summary>One slow spark rising from something that is not quite gone.</summary>
        /// <summary>A streak of air on its way up.</summary>
        public void Gust(Vector3 p, float up) => Put(motes, p, new Vector3(R(0.3f), up, R(0.3f)), 0.010f + Random.value * 0.014f, 0.9f, new Color(0.75f, 0.85f, 0.9f, 0.35f));
        /// <summary>A keg going up.</summary>
        public void Boom(Vector3 p)
        {
            for (int i = 0; i < 26; i++) { Vector3 d = Random.onUnitSphere; d.y = Mathf.Abs(d.y) * 0.8f; Put(embers, p, d * (4 + Random.value * 7), 0.03f + Random.value * 0.05f, 0.5f + Random.value * 0.7f, new Color(1, 0.5f + Random.value * 0.3f, 0.15f, 0.95f)); }
            for (int i = 0; i < 9; i++) Put(sparkle, p + Random.insideUnitSphere * 0.4f, Random.insideUnitSphere * 1.5f, 0.9f + Random.value * 0.7f, 0.16f + Random.value * 0.14f, new Color(1, 0.72f, 0.32f, 0.8f)); Sparks(p, 30); Smoke(p + Vector3.up * 0.4f, 22, 3.2f); Dust(p, Vector3.up, 7, DustOf(Surface.Concrete));
        }
        public void Ember(Vector3 p) => Put(embers, p, new Vector3(R(0.12f), 0.28f + Random.value * 0.3f, R(0.12f)), 0.010f + Random.value * 0.012f, 1.4f + Random.value * 1.2f, new Color(1, 0.5f, 0.16f, 0.8f));
        /// <summary>Red mist: what is too fine to fall.</summary>
        public void RedMist(Vector3 p, Vector3 way, int n, float size, float life = 0.7f) { float k = Lit(p); for (int i = 0; i < n; i++) Put(mist, p, way + new Vector3(R(0.5f), R(0.4f), R(0.5f)), size * (0.8f + Random.value * 0.6f), life * (0.7f + Random.value * 0.5f), new Color(0.13f * k, 0.007f * k, 0.006f * k, 0.30f)); }

        // ---- what breaks off, or jumps up, when something hits a surface hard
        private static readonly Color Grey = new Color(0.34f, 0.32f, 0.29f), Plank = new Color(0.36f, 0.21f, 0.10f), Glaze = new Color(0.55f, 0.72f, 0.72f), Leaf = new Color(0.10f, 0.20f, 0.05f), Rust = new Color(0.22f, 0.10f, 0.05f);
        public void Bits(Vector3 p, Vector3 n, int count, Color c, float size, float thin, float speed)
        {
            float k = Lit(p); count = Quality.Some(count); c = new Color(c.r * k, c.g * k, c.b * k, 1); for (int i = 0; i < count; i++) { float s = size * (0.5f + Random.value), t = 0.75f + Random.value * 0.5f; var e = new ParticleSystem.EmitParams { position = p + n * 0.02f, velocity = n * (speed * (0.4f + Random.value * 0.8f)) + new Vector3(R(speed * 1.3f), R(speed * 0.6f), R(speed * 1.3f)), startSize3D = new Vector3(s * thin, s, s), startLifetime = 0.45f + Random.value * 0.5f, startColor = new Color(c.r * t, c.g * t, c.b * t, 1), rotation = Random.value * 360 }; bits.Emit(e, 1); }
        }
        /// <summary>Something heavy has hit something solid. Every kind of surface answers in its own way.</summary>
        /// <param name="k">How hard, from 0 to 1.</param>
        public void Impact(Vector3 p, Vector3 n, Surface on, float k)
        {
            k = Mathf.Clamp01(k); int m = 2 + (int)(k * 10); float v = 0.9f + k * 1.8f; Color dust = DustOf(on); switch (on)
            {
                case Surface.Carpet: case Surface.Fabric: Dust(p, n, 2 + k * 5, dust); Bits(p, n, m / 2, dust * 0.6f, 0.012f, 0.4f, v * 0.5f); break;
                case Surface.Wood: Dust(p, n, 1 + k * 3, dust); Bits(p, n, m + 2, Plank, 0.045f, 0.18f, v); break;
                case Surface.Metal: case Surface.Climb: Sparks(p + n * 0.02f, 3 + (int)(k * 13)); Bits(p, n, m / 3, Rust, 0.014f, 1, v * 0.7f); Dust(p, n, k * 2, dust); break;
                case Surface.Tile: case Surface.Glass: Dust(p, n, 1 + k * 2.5f, dust); Bits(p, n, m, Glaze, 0.022f, 0.7f, v * 1.1f); break;
                case Surface.Water: case Surface.Wet: Splash(p, 0.8f + k * 2.4f); break;
                case Surface.Foliage: Bits(p, n, m, Leaf, 0.04f, 0.5f, v * 0.6f); break;
                case Surface.Bouncy: Dust(p, n, 1, dust); break;
                default: Dust(p, n, 2 + k * 5, dust); Bits(p, n, m, Grey, 0.022f, 0.8f, v); break;
            }
        }
        /// <summary>Something has hit a body: tufts of fur, and a little blood that goes the way it was hit.</summary>
        public void Flesh(Vector3 p, Vector3 way, float k) { Bits(p, way * 0.5f + Vector3.up * 0.3f, 4 + (int)(k * 6), new Color(0.11f, 0.065f, 0.04f), 0.030f, 0.22f, 1.1f); Dust(p, way, 1.5f, new Color(0.10f, 0.07f, 0.05f)); if (BeyondApe.Blood.Instance) BeyondApe.Blood.Instance.Burst(p, way * 1.5f + Vector3.up * 0.6f, 3 + (int)(k * 6), 0.8f); }
        /// <summary>Black smoke that comes off something changing its shape.</summary>
        public void Smoke(Vector3 p, int n, float wide) { n = Quality.Some(n); for (int i = 0; i < n; i++) Put(haze, p + new Vector3(R(0.5f), R(0.7f), R(0.5f)), new Vector3(R(wide), 0.25f + Random.value * 0.4f, R(wide)), 0.45f + Random.value * 0.6f, 0.8f + Random.value * 1.1f, new Color(0.006f, 0.005f, 0.006f, 0.42f)); }
        /// <summary>A glowing speck drifting out of a doorway.</summary>
        public void Ember(Vector3 p, Vector3 v, Color c) { c.a = 0.7f; Put(embers, p, v, 0.012f, 1.6f, c); }
        /// <summary>One speck of dust hanging in the air near the player.</summary>
        public void Mote(Vector3 head, float light) => Put(motes, head + new Vector3(R(6), (Random.value - 0.3f) * 2, R(6)), new Vector3(R(0.12f), 0, R(0.12f)), 0.006f + Random.value * 0.007f, 5, new Color(0.6f, 0.55f, 0.4f, 0.22f * Mathf.Min(1, light)));
        public void ClearAll() { foreach (ParticleSystem p in GetComponentsInChildren<ParticleSystem>()) p.Clear(); if (BeyondApe.Blood.Instance) BeyondApe.Blood.Instance.ClearAll(); if (Chunks.Instance) Chunks.Instance.Clear(); }
    }
}
