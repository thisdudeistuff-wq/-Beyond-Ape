using System;
using System.Collections.Generic;
using BeyondApe.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace BeyondApe
{
    /// <summary>What a checkmate looks like, for one chess table: the meshes and materials that the board itself doesn't have.</summary>
    [Serializable] public sealed class MateKit { public Mesh talon, crown, shard, ball, disc, chip, stone; public Material ice, pit, claw, gold, rock; }

    /// <summary>
    /// The show after a checkmate. It plays over the board, with the pieces that are standing there, and changes nothing about the game.
    /// Everything is in the space of the board: its top is at zero, x and z run along its edges, and the floor is <see cref="Floor"/> below.
    /// Light is drawn into one mesh that is made anew every frame, so a whole storm is one draw call.
    /// </summary>
    public sealed class Checkmate
    {
        public const float Floor = 0.34f; private const int King = 5;
        private sealed class Bit { public Transform at; public MeshFilter shape; public MeshRenderer look; public int square = -1, side, man; public Vector3 home, vel, spin; public float grow = 1, rest; public bool free; }

        private readonly ChessTable table; private readonly Transform board; private readonly List<Bit> bits = new List<Bit>(); private readonly HashSet<int> gone = new HashSet<int>(); private readonly List<Transform> props = new List<Transform>(); private int used, style = -1, loser, kingAt, otherAt; private float t, was; private bool[] did = new bool[24]; private Chess game; private bool over;
        private readonly Mesh mesh; private readonly MeshRenderer look; private readonly List<Vector3> v = new List<Vector3>(); private readonly List<Color> c = new List<Color>(); private readonly List<Vector2> u = new List<Vector2>(); private readonly List<int> n = new List<int>(); private Vector3 eye; private uint seed = 7;

        public Checkmate(ChessTable table)
        {
            this.table = table; board = table.board; var g = new GameObject("Checkmate Light", typeof(MeshFilter), typeof(MeshRenderer)); g.transform.SetParent(board, false); mesh = new Mesh { name = "Checkmate Light" }; mesh.MarkDynamic(); g.GetComponent<MeshFilter>().sharedMesh = mesh; look = g.GetComponent<MeshRenderer>(); look.sharedMaterial = table.glow; look.shadowCastingMode = ShadowCastingMode.Off; look.receiveShadows = false; look.enabled = false;
        }
        public void Free() { if (mesh) UnityEngine.Object.Destroy(mesh); }

        public bool On => style >= 0;
        /// <summary>Pieces that are part of the show, or lost in it. The board doesn't draw them.</summary>
        public bool Took(int square) => gone.Contains(square);
        /// <summary>The show is over, and whatever it destroyed stays destroyed until somebody sets the pieces up again.</summary>
        public bool Over => over;

        /// <param name="wait">Seconds before it starts, so that the last move can arrive.</param>
        public void Begin(int which, Chess position, int lost, float wait)
        {
            Stop(); style = Mathf.Clamp(which, 0, Wares.Mates.Length - 1); game = position; loser = lost; t = was = -wait; kingAt = otherAt = -1; over = false; Array.Clear(did, 0, did.Length);
            for (int q = 0; q < 64; q++) if (game.At(q) == Man.King) { if (game.Side(q) == loser) kingAt = q; else otherAt = q; } if (kingAt < 0) style = -1;
        }
        public void Stop() { style = -1; over = false; gone.Clear(); used = 0; foreach (Bit b in bits) b.look.enabled = false; foreach (Transform p in props) p.gameObject.SetActive(false); look.enabled = false; }

        public void Tick(float dt)
        {
            if (style < 0) return; was = t; t += dt; if (t < 0) return; if (used == 0) Take(); PlayerRig me = PlayerRig.Instance; eye = board.InverseTransformPoint(me ? me.Head : board.position + Vector3.up); v.Clear(); c.Clear(); u.Clear(); n.Clear(); float ends = style switch { 1 => Storm(dt), 2 => Frost(dt), 3 => Crown(dt), 4 => Claw(dt), 5 => Star(dt), 6 => Void(dt), _ => Fall(dt) }; Loose(dt);
            mesh.Clear(); bool any = n.Count > 0; if (any) { mesh.SetVertices(v); mesh.SetUVs(0, u); mesh.SetColors(c); mesh.SetTriangles(n, 0); mesh.RecalculateBounds(); } look.enabled = any; if (t < ends) return; style = -1; over = true; look.enabled = false; foreach (Transform p in props) p.gameObject.SetActive(false);
        }

        // ================================================================================================ the shows
        private float Fall(float dt)
        {
            Bit k = The(kingAt); Vector3 p = k.home, way = Away(p); float a = Mathf.Clamp01(t / 0.9f), d = Mathf.Clamp01((t - 0.9f) / 0.75f), q = d * d * 88; if (t > 1.65f) q = 88 - 9 * Mathf.Abs(Mathf.Sin((t - 1.65f) * 11)) * Mathf.Exp(-(t - 1.65f) * 5); if (At(0)) Play("mate_fall", p, 0.9f);
            Pose(k, p + way * (0.018f * d) + Vector3.up * (0.012f * d), Quaternion.AngleAxis(q, Vector3.Cross(Vector3.up, way)) * Quaternion.Euler(Mathf.Sin(t * 57) * 2.4f * a * (1 - d), 0, Mathf.Sin(t * 49) * 2.4f * a * (1 - d)));
            if (At(1.65f)) { Shake(0.5f); Puff(p + way * 0.14f, 2.2f); } Beam(p, 1.9f, 0.16f + 0.05f * d, new Color(1, 0.82f, 0.5f), 0.20f * Mathf.Min(a * 1.4f, 1 - Mathf.Clamp01((t - 2.6f) / 0.9f)));
            if (t > 1.6f) { float r = (t - 1.6f) * 1.1f; Ring(p, r - 0.07f, r + 0.02f, new Color(1, 0.75f, 0.35f), 0.5f * (1 - Mathf.Clamp01(r / 1.0f))); foreach (Bit b in All(-1)) if (b != k) { float h = Flat(b.home, p), e = (r - h) * 6; Pose(b, b.home + Vector3.up * (e > 0 && e < 1 ? 0.045f * Mathf.Sin(e * Mathf.PI) / (1 + h * 2) : 0), Face(b)); } } return 4.2f;
        }

        private float Storm(float dt)
        {
            Bit k = The(kingAt); Vector3 p = k.home; float up = Mathf.Clamp01(t / 1.1f); up = up * up * (3 - 2 * up); if (At(0)) Play("mate_storm", p, 1); var blue = new Color(0.55f, 0.75f, 1); bool dead = t > 2.35f;
            float cloud = Mathf.Min(up, 1 - Mathf.Clamp01((t - 3.0f) / 1.2f)); for (int i = 0; i < 10; i++) { float a = i * 0.628f + t * (1.1f + 0.1f * (i % 3)), r = 0.18f + 0.085f * (i % 5); Glow(new Vector3(Mathf.Cos(a) * r, 1.55f + 0.06f * Mathf.Sin(t * 2 + i), Mathf.Sin(a) * r), 0.42f, new Color(0.28f, 0.34f, 0.62f), 0.30f * cloud); }
            if (!dead) { Pose(k, p + Vector3.up * (0.13f * up + 0.008f * Mathf.Sin(t * 9)), Quaternion.Euler(Mathf.Sin(t * 31) * 5 * up, t * 90 * up, Mathf.Cos(t * 27) * 5 * up)); Glow(p + Vector3.up * (0.1f + 0.13f * up), 0.22f, blue, 0.5f * up); if (up > 0.2f) Spark(p + Vector3.up * 0.2f, 0.13f, 3, blue); }
            Strike(1.15f, p + new Vector3(0.20f, 0, -0.16f), blue, 0.8f); Strike(1.60f, p + new Vector3(-0.17f, 0, 0.19f), blue, 0.9f); Strike(2.35f, p, new Color(0.85f, 0.92f, 1), 1.6f);
            if (At(2.35f)) { Shake(1); Scatter(p, 2.6f, 1.9f); Char(k); if (Effects.Instance) { Effects.Instance.Boom(World(p)); } } if (dead) { float r = (t - 2.35f) * 2.1f; Ring(p, r - 0.16f, r, blue, 1.1f * (1 - Mathf.Clamp01(r / 1.5f))); for (int i = 0; i < 3; i++) { Bit b = Pick(i * 7 + (int)(t * 9)); if (b != null && t < 3.6f) Spark(b.at.localPosition, 0.09f, 2, blue); } } return 5.2f;
        }
        private void Strike(float when, Vector3 p, Color tint, float k)
        {
            if (At(when) && Effects.Instance) { Effects.Instance.Sparks(World(p), 14); Puff(p, 2); Shake(0.4f * k); } float d = t - when; if (d < 0 || d > 0.34f) return; float s = (d < 0.06f ? 1 : d < 0.11f ? 0.25f : 1 - (d - 0.11f) / 0.23f) * k; Glow(p + Vector3.up * 0.05f, 0.9f * k, tint, 0.9f * s); Flat(p, 0.55f * k, tint, 0.8f * s); seed = (uint)(when * 100) + (uint)(d * 28) * 31 + 11; Vector3 a = new Vector3(p.x * 0.3f, 1.62f, p.z * 0.3f), b = p; Bolt(a, b, 11, 0.13f, 0.026f * k, tint, s * 1.6f); for (int i = 0; i < 3; i++) { Vector3 m = Vector3.Lerp(a, b, 0.25f + 0.2f * i); Bolt(m, m + new Vector3(Dice() * 0.4f, -0.35f - 0.1f * i, Dice() * 0.4f), 5, 0.06f, 0.011f * k, tint, s); }
        }

        private float Frost(float dt)
        {
            Bit k = The(kingAt); Vector3 p = k.home; var ice = new Color(0.55f, 0.88f, 1); float r = Mathf.Max(0, t - 0.2f) * 0.85f, set = Mathf.Clamp01((t - 1.0f) / 0.7f); set = 1 - (1 - set) * (1 - set); bool broke = t > 3.1f; if (At(0)) Play("mate_frost", p, 1);
            if (!broke)
            {
                Ring(p, r - 0.10f, r, ice, 0.9f * (1 - Mathf.Clamp01(r / 1.9f))); Flat(p, Mathf.Min(r, 0.75f) * 1.3f, ice, 0.22f * Mathf.Min(1, r)); foreach (Bit b in All(loser)) { float h = Flat(b.home, p); bool cold = r > h; if (cold && b.look.sharedMaterial != table.mate.ice) { b.look.sharedMaterial = table.mate.ice; if (Effects.Instance) Effects.Instance.Sparkle(World(b.home + Vector3.up * 0.1f), ice * 1.4f, 2); } Pose(b, b.home + (t > 2.5f && cold ? new Vector3(Mathf.Sin(t * 83 + h * 40), 0, Mathf.Cos(t * 71 + h * 30)) * 0.0022f * (t - 2.5f) : Vector3.zero), Face(b)); }
                for (int i = 0; i < 7; i++) { Transform s = Prop(table.mate.shard, table.mate.ice); float a = i * 0.898f, q = Mathf.Clamp01(set * 1.6f - i * 0.09f); s.localPosition = p + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 0.052f; s.localRotation = Quaternion.Euler(0, -a * Mathf.Rad2Deg + 90, 0) * Quaternion.Euler(14 + 6 * (i % 3), 0, 0); s.localScale = new Vector3(0.8f, (1.0f + 0.35f * (i % 3)) * Mathf.Max(0.01f, q), 0.8f); }
                Glow(p + Vector3.up * 0.12f, 0.34f, ice, 0.4f * set); if (t > 2.7f) Ring(p, 0, 0.9f, ice, (t - 2.7f) * 0.9f);
            }
            if (At(3.1f)) { foreach (Transform s in props) s.gameObject.SetActive(false); foreach (Bit b in All(loser)) { Hide(b); Splinters.Throw(table.mate.chip, table.mate.ice, World(b.home + Vector3.up * 0.07f), board.right * 0.03f, Vector3.up * 0.06f, (b.home - p) * 1.5f + Vector3.up * 1.3f, b == k ? 5 : 1); if (Effects.Instance) Effects.Instance.Sparkle(World(b.home + Vector3.up * 0.08f), ice * 1.8f, 4); } Shake(0.8f); if (Effects.Instance) Effects.Instance.Shatter(World(p + Vector3.up * 0.08f)); }
            if (broke) { float e = t - 3.1f; Ring(p, e * 2 - 0.2f, e * 2, ice, 1.2f * (1 - Mathf.Clamp01(e * 1.1f))); Glow(p + Vector3.up * 0.1f, 0.9f, Color.white, 0.8f * Mathf.Exp(-e * 7)); for (int i = 0; i < 16; i++) { float a = i * 2.4f, h = (i * 0.37f + e * 0.22f) % 1; Glow(new Vector3(Mathf.Cos(a + e * 0.4f) * (0.1f + 0.05f * i), 0.75f * (1 - h), Mathf.Sin(a + e * 0.4f) * (0.1f + 0.05f * i)), 0.028f, Color.white, 0.8f * Mathf.Sin(h * Mathf.PI) * (1 - Mathf.Clamp01((e - 1.4f) / 0.9f))); } } return 5.4f;
        }

        private static readonly Color[] Party = { new Color(1, 0.35f, 0.2f), new Color(1, 0.8f, 0.25f), new Color(0.35f, 1, 0.5f), new Color(0.35f, 0.7f, 1), new Color(0.9f, 0.4f, 1), new Color(1, 0.95f, 0.8f) };
        private float Crown(float dt)
        {
            Bit w = The(otherAt < 0 ? kingAt : otherAt), k = The(kingAt); Vector3 p = w.home; var gold = new Color(1, 0.74f, 0.25f); float a = Mathf.Clamp01(t / 0.8f), d = Mathf.Clamp01((t - 0.9f) / 1.1f), g = 1 + 0.55f * a * a * (3 - 2 * a); if (At(0)) Play("mate_crown", p, 1);
            Pose(w, p + Vector3.up * (0.02f * Mathf.Abs(Mathf.Sin(t * 5)) * Mathf.Clamp01(t - 2.1f) * (1 - Mathf.Clamp01((t - 5) / 0.8f))), Face(w) * Quaternion.Euler(0, 360 * Mathf.Clamp01((t - 2.1f) / 1.2f), 0), g); Transform s = Prop(table.mate.crown, table.mate.gold); float fall = 1 - (1 - d) * (1 - d); s.localPosition = w.at.localPosition + Vector3.up * (0.188f * g + 0.9f * (1 - fall)); s.localRotation = Quaternion.Euler(0, (1 - fall) * 700, 0); s.localScale = Vector3.one * g;
            float fade = 1 - Mathf.Clamp01((t - 5.2f) / 1.0f); Beam(p, 2.1f, 0.24f, gold, 0.34f * a * fade); Flat(p, 0.34f, gold, 0.7f * a * fade); Glow(p + Vector3.up * 0.36f, 0.32f, gold, 0.45f * d * fade); for (int i = 0; i < 8; i++) { float q = i * 0.785f + t * 0.5f; Ray(p + Vector3.up * 0.30f, q, 0.62f * d, gold, 0.16f * fade); }
            if (At(2.0f)) { Shake(0.4f); if (Effects.Instance) Effects.Instance.Sparkle(World(p + Vector3.up * 0.34f), gold * 2, 14); } float bow = Mathf.Clamp01((t - 2.3f) / 0.7f); if (k != w) Pose(k, k.home, Quaternion.AngleAxis(88 * bow * bow, Vector3.Cross(Vector3.up, Away(k.home)))); if (k != w && At(3.0f)) { Puff(k.home, 1); Sound.Play("chess_take", World(k.home), 0.6f, 0.8f, 1, 12); }
            for (int i = 0; i < 9; i++) Firework(2.2f + i * 0.36f, new Vector3(Mathf.Sin(i * 2.1f) * 0.8f, 1.15f + 0.28f * (i % 3), Mathf.Cos(i * 2.9f) * 0.8f), Party[i % Party.Length]); if (t > 2.1f && t < 5.4f) for (int i = 0; i < 26; i++) { float h = (i * 0.137f + (t - 2.1f) * 0.34f) % 1, q = i * 2.4f + t * 0.3f; Glow(new Vector3(Mathf.Cos(q) * (0.12f + 0.025f * i), 1.3f * (1 - h), Mathf.Sin(q) * (0.12f + 0.025f * i)), 0.022f + 0.008f * Mathf.Sin(t * 14 + i), Party[i % 6], 1.1f * Mathf.Min(1, (1 - h) * 5) * fade); } return 6.4f;
        }
        private void Firework(float when, Vector3 p, Color tint)
        {
            if (t > when - 0.35f && t < when) { float k = (when - t) / 0.35f; Vector3 a = Vector3.Lerp(p, new Vector3(p.x * 0.6f, 0.1f, p.z * 0.6f), k); Glow(a, 0.05f, tint, 1.4f); Glow(a - Vector3.up * 0.05f, 0.03f, tint, 0.8f); } float e = t - when; if (e < 0 || e > 0.95f) return; if (At(when)) Sound.Play("mate_pop", World(p), 0.55f, 0.9f + 0.25f * Mathf.Abs(Dice()), 1.5f, 18); float s = 1 - Mathf.Exp(-e * 5); Glow(p, 0.35f, tint, 1.2f * Mathf.Exp(-e * 9));
            for (int i = 0; i < 22; i++) { float y = 1 - (i + 0.5f) / 11, r = Mathf.Sqrt(Mathf.Max(0, 1 - y * y)), a = i * 2.4f; Vector3 d = new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r), q = p + d * (0.34f * s) + Vector3.down * (0.16f * e * e); Line(q - d * (0.07f * (1 - e)), q, 0.009f, tint, 1.5f * (1 - e / 0.95f)); }
        }

        private float Claw(float dt)
        {
            Bit k = The(kingAt); Vector3 p = k.home; var red = new Color(1, 0.12f, 0.05f); float open = Mathf.Clamp01(t / 0.9f), shut = 1 - Mathf.Clamp01((t - 4.0f) / 0.45f), o = open * open * (3 - 2 * open) * shut, rise = Ease((t - 0.9f) / 0.8f), grip = Ease((t - 2.0f) / 0.35f), pull = Mathf.Clamp01((t - 2.9f) / 0.9f); pull = pull * pull * pull; if (At(0)) Play("mate_claw", p, 1); var hit = new Vector3(p.x, 0, p.z);
            if (o > 0.01f) { Transform d = Prop(table.mate.disc, table.mate.pit); d.localPosition = hit + Vector3.up * 0.0045f; d.localRotation = Quaternion.identity; d.localScale = new Vector3(0.27f * o, 1, 0.27f * o); } Ring(hit, 0.118f * o, 0.165f * o, red, 0.9f * o * (0.8f + 0.2f * Mathf.Sin(t * 13))); Glow(hit + Vector3.up * 0.03f, 0.3f * o, red, 0.35f * o);
            for (int i = 0; i < 9; i++) { float q = i * 0.698f + 0.3f, l = o * (0.10f + 0.05f * (i % 3)); Vector3 a = hit + new Vector3(Mathf.Cos(q), 0.03f, Mathf.Sin(q)) * (0.13f * o); a.y = 0.005f; Line(a, a + new Vector3(Mathf.Cos(q + 0.25f), 0, Mathf.Sin(q + 0.25f)) * l, 0.006f, red, 0.8f * o); }
            if (rise > 0 && shut > 0) for (int i = 0; i < 5; i++) { Transform f = Prop(table.mate.talon, table.mate.claw); float q = i * 1.2566f + 0.4f, late = Mathf.Clamp01(rise * 1.5f - i * 0.1f), bend = Mathf.Lerp(-32 + 5 * Mathf.Sin(t * 7 + i * 1.9f), 21, grip); f.localPosition = hit + new Vector3(Mathf.Cos(q), 0, Mathf.Sin(q)) * 0.088f + Vector3.up * (-0.25f * (1 - late) - 0.30f * pull); f.localRotation = Quaternion.Euler(0, -q * Mathf.Rad2Deg - 90, 0) * Quaternion.Euler(bend, 0, 0); f.localScale = Vector3.one; }
            if (pull < 1) { float s = grip * 0.006f + open * 0.0015f; Pose(k, p + new Vector3(Mathf.Sin(t * 91) * s, -0.30f * pull, Mathf.Cos(t * 77) * s), Face(k) * Quaternion.Euler(Mathf.Sin(t * 19) * 9 * grip, 0, Mathf.Cos(t * 23) * 9 * grip)); } else Hide(k);
            if (At(0.95f) || At(2.0f)) { Shake(0.6f); Puff(p, 2.4f); } if (At(2.9f)) Shake(0.9f); if (At(4.4f)) { Shake(0.8f); Puff(p, 3); foreach (Bit b in All(loser)) if (b != k) Push(b, Away2(b.home, p) * 0.45f + Vector3.up * 0.25f); } if (t > 4.4f) { float r = (t - 4.4f) * 1.8f; Ring(hit, r - 0.1f, r, red, 0.9f * (1 - Mathf.Clamp01(r / 1.1f))); } return 5.8f;
        }

        private float Star(float dt)
        {
            Bit k = The(kingAt); Vector3 p = k.home, from = p + new Vector3(1.9f, 3.1f, 1.2f); var fire = new Color(1, 0.52f, 0.16f); float a = Mathf.Clamp01(t / 1.55f), f = a * a; if (At(0)) Play("mate_star", p, 1);
            if (t < 1.55f)
            {
                Vector3 m = Vector3.Lerp(from, p, f), back = (from - p).normalized; Transform r = Prop(table.mate.stone, table.mate.rock); r.localPosition = m; r.localRotation = Quaternion.Euler(t * 500, t * 380, 0); r.localScale = Vector3.one * 2.6f; Glow(m, 0.5f + 0.3f * f, fire, 1.3f); Glow(m, 0.24f, new Color(1, 0.9f, 0.7f), 1.5f); for (int i = 0; i < 12; i++) { float h = i / 12f; Glow(m + back * (h * 1.1f) + new Vector3(Mathf.Sin(t * 40 + i * 3), Mathf.Cos(t * 37 + i), 0) * 0.02f * i * 0.3f, 0.34f * (1 - h * 0.75f), Color.Lerp(fire, new Color(0.7f, 0.1f, 0.04f), h), 0.8f * (1 - h)); } Flat(p, 0.2f + 0.3f * f, fire, 0.7f * f);
                if (Effects.Instance && Random01() < dt * 40) Effects.Instance.Ember(World(m), board.TransformVector(back) * 0.8f + UnityEngine.Random.insideUnitSphere * 0.4f, fire); Pose(k, p + new Vector3(Mathf.Sin(t * 80), 0, Mathf.Cos(t * 70)) * 0.003f * f, Face(k) * Quaternion.Euler(-10 * f, 0, 0));
            }
            if (At(1.55f)) { foreach (Transform r in props) r.gameObject.SetActive(false); Shake(1.2f); if (Effects.Instance) Effects.Instance.Boom(World(p + Vector3.up * 0.05f)); Scatter(p, 3.0f, 2.3f); Hide(k); Splinters.Throw(table.men[King], Look(loser), World(p + Vector3.up * 0.1f), board.right * 0.02f, Vector3.up * 0.02f, Vector3.up * 3, 1); Splinters.Throw(table.mate.chip, table.mate.rock, World(p + Vector3.up * 0.06f), board.right * 0.08f, Vector3.up * 0.05f, Vector3.up * 2, 7); }
            if (t >= 1.55f) { float e = t - 1.55f; Glow(p + Vector3.up * 0.1f, 1.7f, new Color(1, 0.86f, 0.6f), 1.5f * Mathf.Exp(-e * 6)); for (int i = 0; i < 2; i++) { float r = e * (2.3f - 0.8f * i); Ring(p, r - 0.18f, r, fire, 1.1f * (1 - Mathf.Clamp01(r / (1.7f - 0.5f * i)))); } float hot = 1 - Mathf.Clamp01((e - 0.6f) / 3.0f); Flat(p, 0.34f, fire, 0.95f * hot * (0.9f + 0.1f * Mathf.Sin(t * 17))); Flat(p, 0.17f, new Color(1, 0.8f, 0.4f), 0.9f * hot * hot); for (int i = 0; i < 10; i++) { float q = i * 0.628f + 0.2f, l = 0.16f + 0.09f * (i % 3); Vector3 b = p + new Vector3(Mathf.Cos(q), 0, Mathf.Sin(q)) * 0.05f; b.y = 0.005f; Line(b, b + new Vector3(Mathf.Cos(q + 0.2f * (i % 2)), 0, Mathf.Sin(q + 0.2f * (i % 2))) * l, 0.007f, fire, 1.2f * hot); } if (Effects.Instance && e < 2.4f && Random01() < dt * 9) Effects.Instance.Ember(World(p + UnityEngine.Random.insideUnitSphere * 0.1f)); } return 5.6f;
        }

        private float Void(float dt)
        {
            Bit k = The(kingAt); var mid = new Vector3(k.home.x * 0.35f, 0.58f, k.home.z * 0.35f); var violet = new Color(0.62f, 0.34f, 1); var hot = new Color(1, 0.62f, 0.35f); float grow = Ease(t / 1.0f), end = Mathf.Clamp01((t - 4.5f) / 0.28f), size = grow * (1 - end) * (1 + 0.05f * Mathf.Sin(t * 11)) * (0.75f + 0.25f * Mathf.Clamp01((t - 1) / 3)); if (At(0)) Play("mate_void", mid, 1);
            if (size > 0.01f)
            {
                Transform s = Prop(table.mate.ball, table.mate.pit); s.localPosition = mid; s.localRotation = Quaternion.identity; s.localScale = Vector3.one * (0.26f * size); Vector3 tilt = new Vector3(0.35f, 1, 0.22f).normalized, x = Vector3.Cross(tilt, Vector3.forward).normalized, z = Vector3.Cross(x, tilt); Glow(mid, 0.62f * size, violet, 0.55f);
                for (int j = 0; j < 3; j++) for (int i = 0; i < 26; i++) { float q0 = i * 0.2417f + t * (5.5f - j * 1.3f), q1 = q0 + 0.2417f, r = (0.19f + 0.075f * j) * size, g = 0.35f + 0.65f * Mathf.Pow(0.5f + 0.5f * Mathf.Sin(q0 * (2 + j) - t * 3), 2); Line(mid + (x * Mathf.Cos(q0) + z * Mathf.Sin(q0)) * r, mid + (x * Mathf.Cos(q1) + z * Mathf.Sin(q1)) * r, 0.034f - 0.006f * j, Color.Lerp(hot, violet, j * 0.45f), 1.1f * g); }
                for (int i = 0; i < 18; i++) { float h = (i * 0.0771f * 3 + t * 0.9f) % 1, q = i * 2.4f + h * 3.5f, r = 0.75f * (1 - h) + 0.1f; Vector3 b = mid + new Vector3(Mathf.Cos(q) * r, (i % 5 - 2) * 0.10f * (1 - h), Mathf.Sin(q) * r); Line(b, Vector3.Lerp(b, mid, 0.14f), 0.006f, violet, h * size); }
            }
            int order = 0; foreach (Bit b in All(loser))
            {
                float start = b == k ? 3.2f : 1.0f + 0.15f * order++, q = Mathf.Clamp01((t - start) / 1.05f); if (q >= 1) { if (b.look.enabled) { Hide(b); if (Effects.Instance) Effects.Instance.Sparkle(World(mid), violet * 1.8f, b == k ? 10 : 3); Sound.Play("mate_gulp", World(mid), 0.45f, 0.8f + 0.03f * order, 1.2f, 14); } continue; }
                float e = q * q, spin = e * 7; Vector3 d = b.home + Vector3.up * (0.12f * Mathf.Sin(q * Mathf.PI * 0.5f)) - mid; d = Quaternion.AngleAxis(spin * Mathf.Rad2Deg, Vector3.up) * d * (1 - e); Vector3 shiver = t > start - 0.8f ? new Vector3(Mathf.Sin(t * 90 + order), 0, Mathf.Cos(t * 80 + order)) * 0.0015f : Vector3.zero; Pose(b, q > 0 ? mid + d : b.home + shiver, Face(b) * Quaternion.Euler(e * 700, e * 420, 0), 1 - 0.8f * e);
            }
            if (At(4.78f)) { Shake(1.2f); if (Effects.Instance) { Effects.Instance.Sparkle(World(mid), violet * 2.4f, 30); Effects.Instance.Sparks(World(mid), 24); } } if (t > 4.78f) { float e = t - 4.78f; Glow(mid, 2.2f * (0.3f + e), new Color(0.85f, 0.75f, 1), 1.6f * Mathf.Exp(-e * 6)); float r = e * 3; Hoop(mid, r - 0.16f, r, violet, 1.1f * (1 - Mathf.Clamp01(r / 1.9f))); } return 5.9f;
        }

        // ================================================================================================ the pieces
        private void Take() { for (int q = 0; q < 64; q++) if (game.At(q) != Man.None) { Bit b = used < bits.Count ? bits[used] : Make(); used++; b.square = q; b.side = game.Side(q); b.man = (int)game.At(q) - 1; b.home = table.Place(q); b.free = false; b.vel = b.spin = Vector3.zero; b.rest = 0; b.shape.sharedMesh = table.men[b.man]; b.look.sharedMaterial = Look(b.side); b.look.enabled = true; Pose(b, b.home, Face(b)); gone.Add(q); } table.Redraw(); }
        private Bit Make() { var g = new GameObject("Piece", typeof(MeshFilter), typeof(MeshRenderer)); g.transform.SetParent(board, false); var b = new Bit { at = g.transform, shape = g.GetComponent<MeshFilter>(), look = g.GetComponent<MeshRenderer>() }; b.look.shadowCastingMode = ShadowCastingMode.Off; bits.Add(b); return b; }
        private Material Look(int side) => table.sides[side].GetComponent<Renderer>().sharedMaterial;
        private IEnumerable<Bit> All(int side) { for (int i = 0; i < used; i++) if (side < 0 || bits[i].side == side) yield return bits[i]; }
        private Bit The(int square) { for (int i = 0; i < used; i++) if (bits[i].square == square) return bits[i]; return bits[0]; }
        private Bit Pick(int i) { int c0 = 0; for (int k = 0; k < used; k++) if (bits[k].side == loser && bits[k].look.enabled) c0++; if (c0 == 0) return null; i %= c0; for (int k = 0; k < used; k++) if (bits[k].side == loser && bits[k].look.enabled && i-- == 0) return bits[k]; return null; }
        private static Quaternion Face(Bit b) => b.side == 0 ? Quaternion.identity : new Quaternion(0, 1, 0, 0);
        private static void Pose(Bit b, Vector3 p, Quaternion r, float s = 1) { if (b.free) return; b.at.localPosition = p; b.at.localRotation = r; b.at.localScale = Vector3.one * s; }
        private static void Hide(Bit b) => b.look.enabled = false;
        private void Char(Bit k) => k.look.sharedMaterial = table.mate.pit;
        private static void Push(Bit b, Vector3 v) { b.free = true; b.vel = v; b.spin = new Vector3(v.z, 0, -v.x) * 900 + UnityEngine.Random.insideUnitSphere * 120; }
        /// <summary>Blow the loser's pieces off the board.</summary>
        private void Scatter(Vector3 p, float speed, float up) { foreach (Bit b in All(loser)) { Vector3 d = Away2(b.home, p); float near = 1 / (1 + 2.2f * Flat(b.home, p)); Push(b, d * (speed * near * (0.8f + 0.4f * Random01())) + Vector3.up * (up * near * (0.8f + 0.4f * Random01()))); } }
        /// <summary>Pieces that have been knocked away fall, bounce on the board or the floor, and lie still.</summary>
        private void Loose(float dt)
        {
            for (int i = 0; i < used; i++)
            {
                Bit b = bits[i]; if (!b.free || b.rest > 0.4f) continue; b.vel += Vector3.down * (9.8f * dt); Vector3 p = b.at.localPosition + b.vel * dt; float half = table.cell * 4.7f, low = Mathf.Abs(p.x) < half && Mathf.Abs(p.z) < half && b.at.localPosition.y > -0.05f ? 0.022f : 0.022f - Floor;
                if (p.y < low) { p.y = low; if (b.vel.y < -0.6f) Sound.Play("chess_put", World(p), Mathf.Clamp01(-b.vel.y * 0.25f), 0.85f + 0.3f * Random01(), 0.8f, 10); b.vel = new Vector3(b.vel.x * 0.62f, -b.vel.y * 0.36f, b.vel.z * 0.62f); b.spin *= 0.55f; if (b.vel.sqrMagnitude < 0.03f) b.rest += dt * 8; } b.at.localPosition = p;
                if (b.rest <= 0) b.at.localRotation = Quaternion.AngleAxis(b.spin.magnitude * dt, b.spin.sqrMagnitude > 0.01f ? b.spin.normalized : Vector3.up) * b.at.localRotation; Vector3 up = b.at.localRotation * Vector3.up; if (p.y < low + 0.05f) { Vector3 flat = new Vector3(up.x, 0, up.z); if (flat.sqrMagnitude < 0.01f) flat = Vector3.right; b.at.localRotation = Quaternion.Slerp(b.at.localRotation, Quaternion.FromToRotation(up, flat.normalized) * b.at.localRotation, Mathf.Min(1, dt * 9)); }
            }
        }

        // ---- things that are not pieces
        private int nextProp; private float propsAt = -1;
        private Transform Prop(Mesh m, Material look)
        {
            if (propsAt != t) { propsAt = t; nextProp = 0; for (int i = 0; i < props.Count; i++) if (props[i].gameObject.activeSelf) props[i].gameObject.SetActive(false); } if (nextProp == props.Count) { var g = new GameObject("Prop", typeof(MeshFilter), typeof(MeshRenderer)); g.transform.SetParent(board, false); g.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off; props.Add(g.transform); }
            Transform p = props[nextProp++]; p.gameObject.SetActive(true); p.GetComponent<MeshFilter>().sharedMesh = m; p.GetComponent<MeshRenderer>().sharedMaterial = look; return p;
        }

        // ================================================================================================ light, all of it in one mesh
        private void Quad(Vector3 a, Vector3 b, Vector3 d, Vector3 e, Color tint, float k, bool strip) { if (k <= 0.003f) return; int o = v.Count; v.Add(a); v.Add(b); v.Add(d); v.Add(e); u.Add(new Vector2(0, strip ? 0.5f : 0)); u.Add(new Vector2(1, strip ? 0.5f : 0)); u.Add(new Vector2(0, strip ? 0.5f : 1)); u.Add(new Vector2(1, strip ? 0.5f : 1)); tint *= Mathf.Max(1, k); tint.a = Mathf.Clamp01(k); for (int i = 0; i < 4; i++) c.Add(tint); n.Add(o); n.Add(o + 2); n.Add(o + 1); n.Add(o + 1); n.Add(o + 2); n.Add(o + 3); }
        /// <summary>A soft ball of light.</summary>
        private void Glow(Vector3 p, float wide, Color tint, float k) { Vector3 f = (p - eye).normalized, r = Vector3.Cross(Vector3.up, f); r = r.sqrMagnitude < 1e-4f ? Vector3.right : r.normalized; Vector3 w = Vector3.Cross(f, r) * (wide * 0.5f); r *= wide * 0.5f; Quad(p - r - w, p + r - w, p - r + w, p + r + w, tint, k, false); }
        /// <summary>Light lying on the board.</summary>
        private void Flat(Vector3 p, float r, Color tint, float k) { p.y = 0.006f; Quad(p + new Vector3(-r, 0, -r), p + new Vector3(r, 0, -r), p + new Vector3(-r, 0, r), p + new Vector3(r, 0, r), tint, k, false); }
        private void Line(Vector3 a, Vector3 b, float wide, Color tint, float k) { Vector3 s = Vector3.Cross(b - a, (a + b) * 0.5f - eye); if (s.sqrMagnitude < 1e-10f) return; s = s.normalized * (wide * 0.5f); Quad(a - s, a + s, b - s, b + s, tint, k, true); }
        private void Ring(Vector3 p, float r0, float r1, Color tint, float k) { p.y = 0.007f; r0 = Mathf.Max(0, r0); if (r1 <= 0 || k <= 0) return; for (int i = 0; i < 28; i++) { float a = i * 0.2244f, b = a + 0.2244f; Vector3 x = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)), y = new Vector3(Mathf.Cos(b), 0, Mathf.Sin(b)); Quad(p + x * r0, p + x * r1, p + y * r0, p + y * r1, tint, k, true); } }
        /// <summary>A ring that faces whoever looks at it.</summary>
        private void Hoop(Vector3 p, float r0, float r1, Color tint, float k) { r0 = Mathf.Max(0, r0); if (r1 <= 0 || k <= 0) return; Vector3 f = (p - eye).normalized, r = Vector3.Cross(Vector3.up, f).normalized, w = Vector3.Cross(f, r); for (int i = 0; i < 28; i++) { float a = i * 0.2244f, b = a + 0.2244f; Vector3 x = r * Mathf.Cos(a) + w * Mathf.Sin(a), y = r * Mathf.Cos(b) + w * Mathf.Sin(b); Quad(p + x * r0, p + x * r1, p + y * r0, p + y * r1, tint, k, true); } }
        private void Beam(Vector3 p, float high, float wide, Color tint, float k) { p.y = 0; Line(p, p + Vector3.up * high * 0.5f, wide, tint, k); Line(p + Vector3.up * high * 0.5f, p + Vector3.up * high, wide, tint, k * 0.5f); }
        private void Ray(Vector3 p, float a, float l, Color tint, float k) { Vector3 f = (p - eye).normalized, r = Vector3.Cross(Vector3.up, f).normalized, w = Vector3.Cross(f, r), d = r * Mathf.Cos(a) + w * Mathf.Sin(a); Line(p + d * 0.06f, p + d * l, 0.05f, tint, k); }
        private void Bolt(Vector3 a, Vector3 b, int parts, float wild, float wide, Color tint, float k) { Vector3 p = a; for (int i = 1; i <= parts; i++) { float f = i / (float)parts; Vector3 q = Vector3.Lerp(a, b, f); if (i < parts) q += new Vector3(Dice(), Dice() * 0.4f, Dice()) * wild; Line(p, q, wide * 3.2f, tint, k * 0.35f); Line(p, q, wide, Color.white, k); p = q; } }
        private void Spark(Vector3 p, float r, int many, Color tint) { seed = (uint)(t * 30) * 97 + 5; for (int i = 0; i < many; i++) { Vector3 a = p + new Vector3(Dice(), Dice(), Dice()) * r, b = p + new Vector3(Dice(), Dice(), Dice()) * r; Bolt(a, b, 4, 0.022f, 0.006f, tint, 1); } }

        // ---- small things
        private bool At(float when) => was < when && t >= when || was < 0 && when == 0;
        private static float Ease(float k) { k = Mathf.Clamp01(k); return k * k * (3 - 2 * k); }
        private float Dice() { seed = seed * 1664525 + 1013904223; return ((seed >> 8) & 0xffff) / 32767.5f - 1; }
        private static float Random01() => UnityEngine.Random.value;
        private static float Flat(Vector3 a, Vector3 b) { a.y = b.y = 0; return (a - b).magnitude; }
        private static Vector3 Away(Vector3 p) { p.y = 0; return p.sqrMagnitude < 1e-4f ? Vector3.forward : p.normalized; }
        private static Vector3 Away2(Vector3 a, Vector3 b) { a -= b; a.y = 0; return a.sqrMagnitude < 1e-4f ? Away(b) : a.normalized; }
        private Vector3 World(Vector3 p) => board.TransformPoint(p);
        private void Play(string s, Vector3 p, float g) => Sound.Play(s, World(p), g, 1, 2.4f, 26);
        private void Puff(Vector3 p, float s) { if (Effects.Instance) Effects.Instance.Dust(World(p) + Vector3.up * 0.03f, Vector3.up, s, new Color(0.5f, 0.45f, 0.38f)); }
        private void Shake(float k) { PlayerRig me = PlayerRig.Instance; if (!me) return; float d = (me.Head - board.position).magnitude; if (d > 4) return; k *= 1 - d / 4; for (int h = 0; h < 2; h++) me.Buzz(h, Mathf.Clamp01(k), 0.08f + 0.06f * k); }
    }
}
