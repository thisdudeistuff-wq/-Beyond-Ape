using System.Collections.Generic;
using BeyondApe.Core;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>A rock with something in it. Five lumps come out of it, one after the other; then it is empty until it grows back. One spot on it is weak, and glows while somebody has their pickaxe out.</summary>
    public sealed class OreNode : MonoBehaviour
    {
        public static readonly List<OreNode> All = new List<OreNode>();
        public int index, area; [Tooltip("How far from its middle a pickaxe still finds it.")] public float reach = 0.34f; public MeshFilter lumps; public Renderer look, stone; [Tooltip("With one, two and three lumps left.")] public Mesh[] metal = new Mesh[3], gems = new Mesh[3]; [Tooltip("Pieces that fly off.")] public Mesh chip; public Material rock; public ProbeLit lighting;
        private static readonly int Base = Shader.PropertyToID("_BaseColor"), Glow = Shader.PropertyToID("_EmissionColor"), Rough = Shader.PropertyToID("_RoughnessOffset");
        private int ore = -1, left = -1; private float work, shake, grow = 1, seen; private Vector3 rest; private bool drawn = true, lit; private float glint;
        public int Ore => Mathf.Max(0, ore); public int Left => Mathf.Max(0, left);
        /// <summary>The middle of what sticks out of the wall.</summary>
        public Vector3 Middle => transform.position - transform.forward * 0.20f;
        /// <summary>The weak spot of the moment, as this player sees it, and where any of them is.</summary>
        public int Weak { get; private set; }
        public Vector3 SpotAt(int n) { Vector2 p = Digging.Spot(index, n); return transform.TransformPoint(p.x, p.y, -0.29f); }
        public Vector3 WeakSpot => SpotAt(Weak);
        public static OreNode Of(int i) { foreach (OreNode n in All) if (n.index == i) return n; return null; }

        private void Awake() { rest = lumps.transform.localPosition; glint = Random.value * 9; }
        private void OnEnable() { All.Add(this); Commons.Struck += Struck; }
        private void OnDisable() { All.Remove(this); Commons.Struck -= Struck; }

        private void Update()
        {
            PlayerRig me = PlayerRig.Instance; if (!me) return; float dt = Time.deltaTime; if ((seen -= dt) < 0) { seen = 0.25f; float d = (me.Head - transform.position).sqrMagnitude; bool on = d < 24 * 24; if (on != drawn) { drawn = on; stone.enabled = on; look.enabled = on && left > 0; } }
            if (Commons.Instance && Commons.Instance.Vein(index, out VeinNet v) && (v.ore != ore || v.left != left)) Become(v.ore, v.left); if (!drawn || left <= 0) return;
            grow = Mathf.MoveTowards(grow, 1, dt * 1.6f); shake = Mathf.MoveTowards(shake, 0, dt * 3.2f); float g = grow * grow * (3 - 2 * grow); lumps.transform.localScale = Vector3.one * Mathf.Max(0.02f, g); lumps.transform.localPosition = rest + new Vector3(Mathf.Sin(Time.time * 71), Mathf.Sin(Time.time * 83 + 1), Mathf.Sin(Time.time * 64 + 2)) * (0.011f * shake) + Vector3.back * (0.035f * work);
            Ore o = Wares.Ores[ore]; float rush = Commons.Rushing ? 0.16f + 0.14f * Mathf.Sin(Time.time * 7 + glint) : 0; if (o.glow > 0 || shake > 0 || work > 0 || rush > 0 || lit) { lit = rush > 0; float beat = rush + (o.glow > 0 ? o.glow * (0.7f + 0.3f * Mathf.Sin(Time.time * (ore == 6 ? 5.2f : 1.7f) + glint)) : 0); look.sharedMaterial.SetColor(Glow, Palette.Hex(o.tint).linear * (beat * 1.5f + shake * 0.35f + work * 0.08f)); }
            else if (Effects.Instance && Random.value < dt * 0.12f && (me.Head - transform.position).sqrMagnitude < 81) Effects.Instance.Sparkle(Middle - transform.forward * 0.12f + Random.insideUnitSphere * 0.15f, Palette.Hex(o.tint).linear * 1.6f, 1);
        }
        private void Become(int o, int n)
        {
            bool first = left < 0, back = left == 0 && n > 0; ore = Mathf.Clamp(o, 0, Wares.Ores.Length - 1); left = n; work = 0; look.enabled = drawn && n > 0; if (n <= 0) return; lumps.sharedMesh = (ore >= 5 ? gems : metal)[Mathf.Clamp(Mathf.CeilToInt(n * 3f / Digging.Lumps), 1, 3) - 1]; Material m = look.sharedMaterial; Color c = Palette.Hex(Wares.Ores[ore].tint) * 0.88f; c.a = 1; m.SetColor(Base, c); m.SetColor(Glow, Color.black); m.SetFloat(Rough, ore == 0 ? 0.05f : ore >= 5 ? -0.55f : -0.25f);
            if (back) { grow = 0; if (drawn && (PlayerRig.Instance.Head - transform.position).sqrMagnitude < 200) { Sound.Play("ore_back", Middle, 0.4f, 1, 1.5f, 14); if (Effects.Instance) Effects.Instance.Dust(Middle, -transform.forward, 2, Effects.DustOf(Surface.Concrete)); } } else if (first) grow = 1;
        }

        /// <summary>My own blow, shown before the host has answered.</summary>
        public void Chip(Vector3 p, float power, float k, int row)
        {
            work = Mathf.Clamp01(work + power * Digging.Force(row) / Wares.Ores[Ore].tough); Feel(p, 0.55f + 0.45f * k); if (row <= 0) return; Weak = (Weak + 1) % 100; shake = 1.3f; Sound.Play("pick_clean", p, 0.62f, 0.9f + 0.09f * Mathf.Min(row, Digging.Row), 1.3f, 22);
            if (Effects.Instance) { Effects.Instance.Sparkle(p, (Palette.Hex(Wares.Ores[Ore].tint).linear + Color.white * 0.25f) * 2.2f, 7 + 3 * Mathf.Min(row, Digging.Row)); Effects.Instance.Sparks(p, 6); } Splinters.Throw(chip, look.sharedMaterial, p, transform.right * 0.05f, transform.up * 0.05f, -transform.forward * 1.8f + Vector3.up * 0.8f, 2);
        }
        /// <summary>The pickaxe bounces off.</summary>
        public void Refuse(Vector3 p) { shake = 0.25f; Sound.Play("pick_bounce", p, 0.8f, 0.97f + Random.value * 0.06f, 1.2f, 20); if (Effects.Instance) Effects.Instance.Sparks(p, 12); }
        private void Feel(Vector3 p, float k)
        {
            shake = Mathf.Max(shake, 0.6f + 0.4f * k); Sound.Play((ore >= 5 ? "pick_gem" : "pick_hit") + Random.Range(0, 3), p, 0.6f + 0.35f * k, 0.94f + Random.value * 0.12f + 0.05f * work, 1.3f, 26); if (!Effects.Instance) return; Vector3 n = -transform.forward; Effects.Instance.Sparks(p, 4 + (int)(k * 5)); Effects.Instance.Dust(p, n, 1.6f, Effects.DustOf(Surface.Concrete)); Splinters.Throw(chip, rock, p, transform.right * 0.06f, transform.up * 0.06f, n * 1.6f, 1);
        }
        private void Struck(int vein, Knock what, int seat, Vector3 at)
        {
            if (vein != index) return; bool mine = NetPlayer.Mine && NetPlayer.Mine.Seat == seat; if (what == Knock.Chipped && mine) return; if (what == Knock.Bounced) { if (!mine) Refuse(at); return; } if (!mine) Feel(at, 0.7f); if (what != Knock.Lump && what != Knock.Broke) return; Vector3 n = -transform.forward;
            Splinters.Throw(chip, look.sharedMaterial, Middle, transform.right * 0.12f, transform.up * 0.12f, n * 1.5f + Vector3.up, what == Knock.Broke ? 5 : 2); Splinters.Throw(chip, rock, Middle, transform.right * 0.15f, transform.up * 0.15f, n * 1.8f, what == Knock.Broke ? 6 : 2); Sound.Play(what == Knock.Broke ? "ore_break" : "ore_lump", Middle, 0.85f, 0.96f + Random.value * 0.08f, 1.6f, 30); if (Effects.Instance) { Effects.Instance.Sparkle(Middle, Palette.Hex(Wares.Ores[Ore].tint).linear * 2, what == Knock.Broke ? 16 : 8); Effects.Instance.Dust(Middle, n, what == Knock.Broke ? 6 : 3, Effects.DustOf(Surface.Concrete)); }
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Clear() => All.Clear();
    }
}
