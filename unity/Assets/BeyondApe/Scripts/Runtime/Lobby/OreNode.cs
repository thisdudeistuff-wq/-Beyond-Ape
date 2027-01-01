using System.Collections.Generic;
using BeyondApe.Core;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>
    /// A place where ore grows: a small clump on a wall, or a large one on the ground. It gets smaller with every lump that comes out of it, and when the last one
    /// is out only its bed is left until it grows back. One spot on it is weak, and glows while somebody has their pickaxe out.
    /// </summary>
    public sealed class OreNode : MonoBehaviour
    {
        public static readonly List<OreNode> All = new List<OreNode>();
        public int index, area; public bool large; [Tooltip("The middle of the clump from its foot to its top, and how far from there a pickaxe still finds it.")] public Vector3 foot = new Vector3(0, 0, -0.1f), top = new Vector3(0, 0, -0.3f); public float reach = 0.34f;
        public Transform clump; public Renderer look, stone; [Tooltip("What hands and things bump into while it stands.")] public Collider[] solid = new Collider[0]; [Tooltip("One for every ore.")] public Material[] ores = new Material[6]; [Tooltip("Places a pickaxe can aim at, and which way each of them faces.")] public Vector3[] spots = new Vector3[0], faces = new Vector3[0];
        [Tooltip("Every lump: each ore small, medium and large.")] public Mesh[] lumps = new Mesh[18]; [Tooltip("Pieces that fly off.")] public Mesh chip; public Material rock; public ProbeLit lighting;
        private static readonly int Glow = Shader.PropertyToID("_EmissionColor");
        private int ore = -1, left = -1; private float work, shake, size, grow = 1, seen; private Vector3 rest; private bool drawn = true, lit, standing = true; private float glint; private Color heat;
        public int Ore => Mathf.Max(0, ore); public int Left => Mathf.Max(0, left); private int Holds => Wares.ClumpHolds[large ? 1 : 0];
        /// <summary>The middle of what is left of it.</summary>
        public Vector3 Middle => transform.TransformPoint((foot + top) * (0.5f * Mathf.Max(0.6f, Digging.Stands(Left, Holds))));
        /// <summary>The nearest point in the heart of the clump, and how far something is from its surface, more or less.</summary>
        public Vector3 Heart(Vector3 p) { float k = Mathf.Max(0.6f, Digging.Stands(Left, Holds)); Vector3 a = transform.TransformPoint(foot * k), d = transform.TransformPoint(top * k) - a; return a + d * Mathf.Clamp01(Vector3.Dot(p - a, d) / Mathf.Max(1e-6f, d.sqrMagnitude)); }
        /// <summary>How near a swing from a to b comes to the clump: to its thick middle, or to any of the places all over it that can be aimed at, so that every crystal counts.</summary>
        /// <param name="on">Where on its way the swing was nearest.</param>
        /// <param name="goal">What it was near to. A blow has to go towards that.</param>
        public float Near(Vector3 a, Vector3 b, out Vector3 on, out Vector3 goal)
        {
            float s = transform.lossyScale.x, k = Digging.Stands(Left, Holds); goal = Heart(b); on = On(a, b, goal); float best = (on - goal).magnitude - reach * s * Mathf.Max(0.6f, k); Vector3 la = transform.InverseTransformPoint(a), lb = transform.InverseTransformPoint(b); int at = -1;
            for (int i = 0; i < spots.Length; i++) { Vector3 c = spots[i] * k; float d = ((On(la, lb, c) - c).magnitude - 0.06f) * s; if (d < best) { best = d; at = i; } } if (at >= 0) { on = transform.TransformPoint(On(la, lb, spots[at] * k)); goal = transform.TransformPoint((spots[at] - faces[at] * 0.12f) * k); } return best;
        }
        public static Vector3 On(Vector3 a, Vector3 b, Vector3 p) { Vector3 d = b - a; float m = d.sqrMagnitude; return m < 1e-8f ? a : a + d * Mathf.Clamp01(Vector3.Dot(p - a, d) / m); }
        /// <summary>Which way it grows: out of the wall, or up from the ground.</summary>
        public Vector3 Out => -transform.forward;
        /// <summary>The weak spot of the moment, as this player sees it, and where any of them is.</summary>
        public int Weak { get; private set; }
        public Vector3 SpotAt(int n) => spots.Length == 0 ? Middle : transform.TransformPoint(spots[Which(n)] * Digging.Stands(Left, Holds));
        private int Which(int n) => (index * 5 + n) % spots.Length;
        public Vector3 WeakSpot => SpotAt(Weak);
        /// <summary>The weak spot has to be where this player can see it and reach it, so it stays on their side of the clump and off the ground if it can. Turns to the next one that is there.</summary>
        public void Face(Vector3 head, bool next = false)
        {
            float near = 99, then = 99; for (int i = 0; i < spots.Length; i++) if (Faces(i, head, out float d)) { if (d < near) { then = near; near = d; } else then = Mathf.Min(then, d); } if (near > 90) return; float most = then > 90 ? near + 0.38f : Mathf.Max(near + 0.38f, then + 0.01f); if (!next && Faces(Which(Weak), head, out float now) && now < most + 0.17f) return;
            for (int i = 0; i < spots.Length; i++) { Weak = (Weak + 1) % 100; if (Faces(Which(Weak), head, out float d) && d < most) return; }
        }
        private bool Faces(int i, Vector3 head, out float far) { Vector3 to = head - transform.TransformPoint(spots[i] * Digging.Stands(Left, Holds)); float d = to.magnitude; far = d + 3 * Mathf.Max(0, to.y - 0.20f); return Vector3.Dot(transform.TransformDirection(faces[i]), to) > 0.22f * d; }
        public static OreNode Of(int i) { foreach (OreNode n in All) if (n.index == i) return n; return null; }

        private void Awake() { rest = clump.localPosition; glint = Random.value * 9; }
        private void OnEnable() { All.Add(this); Commons.Struck += Struck; }
        private void OnDisable() { All.Remove(this); Commons.Struck -= Struck; }

        private void Update()
        {
            PlayerRig me = PlayerRig.Instance; if (!me) return; float dt = Time.deltaTime, near = (me.Head - transform.position).sqrMagnitude; if ((seen -= dt) < 0) { seen = 0.25f; bool on = near < (large ? 30 * 30 : 24 * 24); if (on != drawn) { drawn = on; stone.enabled = on; look.enabled = on && left > 0; } }
            if (Commons.Instance && Commons.Instance.Vein(index, out VeinNet v) && (v.ore != ore || v.left != left)) Become(v.ore, v.left);
            bool up = left > 0; if (up != standing && (!up || near > 1.5f * 1.5f)) { standing = up; foreach (Collider c in solid) c.enabled = up; } if (!drawn || !up) return; // it never grows solid around somebody
            grow = Mathf.MoveTowards(grow, 1, dt * (large ? 0.9f : 1.6f)); shake = Mathf.MoveTowards(shake, 0, dt * 3.2f); size = Mathf.MoveTowards(size, Digging.Stands(left, Holds), dt * 1.4f); float g = size * grow * grow * (3 - 2 * grow); clump.localScale = Vector3.one * Mathf.Max(0.02f, g * (1 + 0.025f * shake * Mathf.Sin(Time.time * 58)));
            clump.localPosition = rest + new Vector3(Mathf.Sin(Time.time * 71), Mathf.Sin(Time.time * 83 + 1), Mathf.Sin(Time.time * 64 + 2)) * (0.011f * shake);
            Ore o = Wares.Ores[ore]; float rush = Commons.Rushing ? 0.16f + 0.14f * Mathf.Sin(Time.time * 7 + glint) : 0; if (o.glow > 0 || shake > 0 || work > 0 || rush > 0 || lit) { lit = rush > 0; float beat = rush + (o.glow > 0 ? o.glow * (0.75f + 0.25f * Mathf.Sin(Time.time * (ore == Wares.Ores.Length - 1 ? 3.4f : 1.7f) + glint)) : 0); Color now = Palette.Hex(o.tint).linear * (beat + shake * 0.30f + work * 0.07f); if (now != heat) { heat = now; look.sharedMaterial.SetColor(Glow, now); } }
            else if (Effects.Instance && Random.value < dt * (large ? 0.3f : 0.12f) && near < 81) Effects.Instance.Sparkle(SpotAt(Random.Range(0, 100)), Palette.Hex(o.tint).linear * 1.6f, 1);
        }
        private void Become(int o, int n)
        {
            bool first = left < 0, back = left == 0 && n > 0; o = Mathf.Clamp(o, 0, ores.Length - 1); if (o != ore) { ore = o; look.sharedMaterial = ores[o]; lighting.Take(look); } left = n; work = 0; look.enabled = drawn && n > 0; if (n <= 0) return; look.sharedMaterial.SetColor(Glow, heat = Color.black); if (first || back) size = Digging.Stands(n, Holds);
            if (back) { grow = 0; if (drawn && (PlayerRig.Instance.Head - transform.position).sqrMagnitude < 200) { Sound.Play("ore_back", Middle, large ? 0.6f : 0.4f, large ? 0.8f : 1, 1.5f, 14); if (Effects.Instance) Effects.Instance.Dust(Middle, Out, large ? 5 : 2, Effects.DustOf(Surface.Concrete)); } } else if (first) grow = 1;
        }

        /// <summary>My own blow, shown before the host has answered.</summary>
        public void Chip(Vector3 p, float power, float k, int row)
        {
            work = Mathf.Clamp01(work + power * Digging.Force(row) / Wares.Ores[Ore].tough); Feel(p, 0.55f + 0.45f * k); if (row <= 0) return; Face(PlayerRig.Instance.Head, true); shake = 1.3f; Sound.Play("pick_clean", p, 0.62f, 0.9f + 0.09f * Mathf.Min(row, Digging.Row), 1.3f, 22);
            if (Effects.Instance) { Effects.Instance.Sparkle(p, (Palette.Hex(Wares.Ores[Ore].tint).linear + Color.white * 0.25f) * 2.2f, 7 + 3 * Mathf.Min(row, Digging.Row)); Effects.Instance.Sparks(p, 6); } Splinters.Throw(chip, look.sharedMaterial, p, transform.right * 0.05f, transform.up * 0.05f, Off(p) * 1.8f + Vector3.up * 0.8f, 3);
        }
        /// <summary>The pickaxe bounces off.</summary>
        public void Refuse(Vector3 p) { shake = 0.25f; Sound.Play("pick_bounce", p, 0.8f, 0.97f + Random.value * 0.06f, 1.2f, 20); if (Effects.Instance) Effects.Instance.Sparks(p, 12); }
        private Vector3 Off(Vector3 p) => (p - Heart(p) + Out * 0.1f).normalized;
        private void Feel(Vector3 p, float k)
        {
            shake = Mathf.Max(shake, 0.6f + 0.4f * k); Sound.Play((Wares.Ores[Ore].glow > 0 ? "pick_gem" : "pick_hit") + Random.Range(0, 3), p, 0.6f + 0.35f * k, 0.94f + Random.value * 0.12f + 0.05f * work, 1.3f, 26); Vector3 n = Off(p); Splinters.Throw(chip, look.sharedMaterial, p, transform.right * 0.06f, transform.up * 0.06f, n * 1.6f, 1); if (!Effects.Instance) return; Effects.Instance.Sparks(p, 4 + (int)(k * 5)); Effects.Instance.Dust(p, n, 1.6f, Effects.DustOf(Surface.Concrete));
        }
        private void Struck(int vein, Knock what, int seat, Vector3 at)
        {
            if (vein != index) return; bool mine = NetPlayer.Mine && NetPlayer.Mine.Seat == seat; if (what == Knock.Chipped && mine) return; if (what == Knock.Bounced) { if (!mine) Refuse(at); return; } if (!mine) Feel(at, 0.7f); if (what != Knock.Lump && what != Knock.Broke) return; bool all = what == Knock.Broke; float w = large ? 0.34f : 0.14f;
            Splinters.Throw(chip, look.sharedMaterial, Middle, transform.right * w, transform.up * w, Out * 1.5f + Vector3.up, (all ? 7 : 3) + (large ? 3 : 0)); Splinters.Throw(chip, rock, Middle, transform.right * w, transform.up * w, Out * 1.8f, all ? 5 : 1); Sound.Play(all ? "ore_break" : "ore_lump", Middle, 0.85f, (large ? 0.88f : 0.96f) + Random.value * 0.08f, 1.6f, 30); if (Effects.Instance) { Effects.Instance.Sparkle(Middle, Palette.Hex(Wares.Ores[Ore].tint).linear * 2, all ? 20 : 8); Effects.Instance.Dust(Middle, Out, all ? large ? 9 : 6 : 3, Effects.DustOf(Surface.Concrete)); }
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Clear() => All.Clear();
    }
}
