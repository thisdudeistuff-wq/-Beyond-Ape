using BeyondApe.Core;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>All the particles in the game, as a handful of Unity particle systems that everything shares.</summary>
    public sealed class Effects : MonoBehaviour
    {
        public static Effects Instance { get; private set; }
        [Tooltip("Smoke puffs, sparks, drops and chips. Each uses the Beyond Ape/Particle shader.")] public Material puff; public Material spark, drop, chip, glow;
        [Tooltip("Stains, four across and two down.")] public Material splat;

        // One per kind of surface, in the order of the Surface list.
        private static readonly uint[] DustColors = { 0x9a917c, 0xb5a468, 0xc9b264, 0x9a958c, 0x6b625a, 0xb8c6c4, 0x9c7a55, 0x9fc6c6, 0x9fc6c6, 0x7a6e62, 0xb07060, 0x9c6a66, 0xc0d0d0, 0x6f8a4a };
        private ParticleSystem dust, steam, haze, sparks, drops, chips, sparkle, motes, embers, blood, mist;
        private sealed class Stain { public Transform at; public MeshRenderer show; public float born, size; }
        private readonly System.Collections.Generic.List<Stain> stains = new System.Collections.Generic.List<Stain>(); private Mesh[] shapes; private int next; private const int Stains = 64;

        private void Awake()
        {
            Instance = this; dust = Make("Dust", puff, 160, 0, 3, 3.4f, 1.6f); steam = Make("Steam", puff, 220, 0, 1.4f, 7, 1.2f); haze = Make("Haze", puff, 90, 0, 0.2f, 2.6f, 0); sparks = Make("Sparks", spark, 120, 0.7f, 0.6f, 1, 0); drops = Make("Drops", drop, 160, 0.92f, 0.3f, 1, 0); chips = Make("Chips", chip, 70, 0.92f, 0.4f, 1, 6); sparkle = Make("Sparkle", glow, 120, 0.12f, 2, 1, 0); embers = Make("Embers", glow, 160, 0, 0.8f, 1, 0); motes = Make("Motes", drop, 80, 0, 0.1f, 1, 0); blood = Make("Blood", drop, 260, 1, 0.4f, 1, 0); mist = Make("Mist", puff, 60, 0.1f, 2.4f, 3, 1.4f);
            ParticleSystemRenderer b = blood.GetComponent<ParticleSystemRenderer>(); b.renderMode = ParticleSystemRenderMode.Stretch; b.lengthScale = 1.7f; b.velocityScale = 0.035f;
            ParticleSystemRenderer r = sparks.GetComponent<ParticleSystemRenderer>(); r.renderMode = ParticleSystemRenderMode.Stretch; r.lengthScale = 2.4f; r.velocityScale = 0.02f;
        }
        private void OnDestroy() { if (Instance == this) Instance = null; if (shapes != null) foreach (Mesh m in shapes) if (m) Destroy(m); }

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
        public void Sparks(Vector3 p, int n, bool warm = true) { for (int i = 0; i < n; i++) Put(sparks, p, new Vector3(R(4), R(4) + 1.4f, R(4)), 0.035f, 0.25f + Random.value * 0.5f, warm ? new Color(1, 0.58f, 0.18f, 1) : new Color(0.75f, 0.88f, 1, 1)); }
        public void Steam(Vector3 p, Vector3 d, float k, float lit) { float life = 0.9f + Random.value * 0.9f, r = 0.5f * k; Put(steam, p, new Vector3(d.x * (0.4f + k) + R(r), d.y * (0.5f + k) + R(r) + 0.15f, d.z * (0.4f + k) + R(r)), 0.05f + 0.1f * k + (0.55f + k * 0.5f) * life, life, new Color(lit, lit, lit * 1.03f, 0.15f + 0.14f * k)); }
        public void Haze(Vector3 p, float lit) => Put(haze, p, new Vector3(R(0.2f), 0.12f, R(0.2f)), 1.9f, 4, new Color(lit, lit * 1.05f, lit * 1.08f, 0.09f));
        public void Shatter(Vector3 p) { for (int i = 0; i < 18; i++) Put(chips, p + Vector3.up * 0.05f, new Vector3(R(3.4f), 1 + Random.value * 2, R(3.4f)), 0.018f + Random.value * 0.03f, 0.7f + Random.value * 0.4f, new Color(0.18f, 0.5f, 0.3f, 0.9f)); }
        public void Splash(Vector3 p, float s) { float r = 1 + s * 0.6f; for (int i = 0; i < 6 + s * 5; i++) Put(drops, p, new Vector3(R(r), 0.8f + Random.value * r, R(r)), 0.012f + Random.value * 0.02f, 0.6f, new Color(0.5f, 0.72f, 0.72f, 0.6f)); }
        public void Sparkle(Vector3 p, Color c, int n = 14) { c.a = 0.9f; for (int i = 0; i < n; i++) Put(sparkle, p, new Vector3(R(1.5f), R(1.5f) + 0.7f, R(1.5f)), 0.012f + Random.value * 0.02f, 0.5f + Random.value * 0.5f, c); }
        /// <summary>How bright a thing would look here. Particles are light, so whatever is not a lamp has to be told.</summary>
        private static float Lit(Vector3 p) { Level l = Level.Current; return l && l.Nav != null ? 0.14f + 0.86f * l.Shown(l.Nav.ZoneAt(p)) : 1; }
        /// <summary>One slow spark rising from something that is not quite gone.</summary>
        public void Ember(Vector3 p) => Put(embers, p, new Vector3(R(0.12f), 0.28f + Random.value * 0.3f, R(0.12f)), 0.010f + Random.value * 0.012f, 1.4f + Random.value * 1.2f, new Color(1, 0.5f, 0.16f, 0.8f));
        public void Blood(Vector3 p, Vector3 way, int n)
        {
            float k = Lit(p), r = 1.2f + way.magnitude * 0.55f; for (int i = 0; i < n; i++) { float red = (0.10f + Random.value * 0.12f) * k; Put(blood, p + new Vector3(R(0.16f), R(0.16f), R(0.16f)), way * (0.35f + Random.value * 0.9f) + new Vector3(R(r), R(r) + 0.5f, R(r)), 0.012f + Random.value * Random.value * 0.05f, 0.5f + Random.value * 0.6f, new Color(red, red * 0.045f, red * 0.03f, 1)); }
            for (int i = 0; i < n / 7; i++) Put(mist, p, way * 0.3f + new Vector3(R(0.8f), R(0.6f), R(0.8f)), 0.3f + Random.value * 0.3f, 0.5f + Random.value * 0.4f, new Color(0.10f * k, 0.006f * k, 0.005f * k, 0.34f));
        }
        /// <summary>Black smoke that comes off something changing its shape.</summary>
        public void Smoke(Vector3 p, int n, float wide) { for (int i = 0; i < n; i++) Put(haze, p + new Vector3(R(0.5f), R(0.7f), R(0.5f)), new Vector3(R(wide), 0.25f + Random.value * 0.4f, R(wide)), 0.45f + Random.value * 0.6f, 0.8f + Random.value * 1.1f, new Color(0.006f, 0.005f, 0.006f, 0.42f)); }
        /// <summary>A stain on a wall or floor. The oldest ones go first.</summary>
        public void Splat(Vector3 at, Vector3 normal, float size)
        {
            if (!splat) return; Stain s; if (stains.Count < Stains) { s = Fresh(); stains.Add(s); } else { s = stains[next]; next = (next + 1) % Stains; } if (!s.at) return;
            s.born = Time.time; s.size = size; s.at.GetComponent<MeshFilter>().sharedMesh = shapes[Random.Range(0, shapes.Length)]; s.at.SetPositionAndRotation(at + normal * (0.004f + stains.IndexOf(s) * 0.00012f), Quaternion.LookRotation(-normal, Mathf.Abs(normal.y) > 0.7f ? Quaternion.Euler(0, Random.value * 360, 0) * Vector3.forward : Vector3.up)); s.at.localScale = Vector3.one * (size * 0.4f); s.show.enabled = true;
        }
        private Stain Fresh()
        {
            if (shapes == null) { shapes = new Mesh[8]; for (int i = 0; i < 8; i++) { float u = i % 4 / 4f, v = i / 4 / 2f; shapes[i] = new Mesh { name = "Stain " + i, vertices = new[] { new Vector3(-0.5f, -0.5f), new Vector3(0.5f, -0.5f), new Vector3(-0.5f, 0.5f), new Vector3(0.5f, 0.5f) }, uv = new[] { new Vector2(u, v), new Vector2(u + 0.25f, v), new Vector2(u, v + 0.5f), new Vector2(u + 0.25f, v + 0.5f) }, colors = new[] { Color.white, Color.white, Color.white, Color.white }, triangles = new[] { 0, 2, 1, 2, 3, 1 } }; shapes[i].RecalculateBounds(); } }
            var g = new GameObject("Stain", typeof(MeshFilter), typeof(MeshRenderer)); g.transform.SetParent(transform, false); MeshRenderer r = g.GetComponent<MeshRenderer>(); r.sharedMaterial = splat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off; r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off; return new Stain { at = g.transform, show = r };
        }
        private void Update() { foreach (Stain s in stains) { float a = Time.time - s.born; if (a < 0.4f && s.at) s.at.localScale = Vector3.one * (s.size * Mathf.Lerp(0.4f, 1, 1 - Mathf.Pow(1 - Mathf.Clamp01(a / 0.35f), 3))); } }
        /// <summary>A glowing speck drifting out of a doorway.</summary>
        public void Ember(Vector3 p, Vector3 v, Color c) { c.a = 0.7f; Put(embers, p, v, 0.012f, 1.6f, c); }
        /// <summary>One speck of dust hanging in the air near the player.</summary>
        public void Mote(Vector3 head, float light) => Put(motes, head + new Vector3(R(6), (Random.value - 0.3f) * 2, R(6)), new Vector3(R(0.12f), 0, R(0.12f)), 0.006f + Random.value * 0.007f, 5, new Color(0.6f, 0.55f, 0.4f, 0.22f * Mathf.Min(1, light)));
        public void ClearAll() { foreach (ParticleSystem p in GetComponentsInChildren<ParticleSystem>()) p.Clear(); foreach (Stain s in stains) if (s.show) s.show.enabled = false; }
    }
}
