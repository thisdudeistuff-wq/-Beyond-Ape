using System.Collections.Generic;
using UnityEngine;

namespace BeyondApe.Core
{
    /// <summary>
    /// A body with nobody in it: a handful of weights joined together, that fall, hang, swing and flop against the real floor and walls.
    /// It needs no physics engine, only the question "what is in the way", so it works wherever the player can move.
    /// </summary>
    public sealed class Ragdoll
    {
        /// <summary>Something it knocked against, for sounds and stains.</summary>
        public struct Knock { public int point; public Vector3 at, normal, going; public float speed; public Surface surface; }
        private struct Link { public int a, b; public float min, max; }
        private float step = 1f / 60; private static float Gravity => Weight.Pull; private const float Skin = 0.004f; private const int Rounds = 6;

        public readonly Piece piece; /// <summary>For what a blade left. Null for everything else.</summary>
        public readonly Fragment shape;
        /// <summary>Where each weight is, how fast it goes, and where it belongs on the model, which has its eyes at zero.</summary>
        public readonly Vector3[] at, going, bind; private readonly Vector3[] was; public readonly float[] size; private readonly float[] light; private readonly List<Link> links = new List<Link>();
        /// <summary>Which weight is which. -1 where this piece has none. Left first.</summary>
        public readonly int[] shoulder = { -1, -1 }, elbow = { -1, -1 }, hand = { -1, -1 }; public readonly int skull = -1, hips = -1;
        /// <summary>For somebody on a blade: where it goes in at the front and comes out at the back. -1 for everybody else. The second one is held by whoever sets stakeAt.</summary>
        public readonly int front = -1, back = -1; public Vector3? stakeAt; public int staked = -1;
        /// <summary>The weight that follows the path the host agreed to.</summary>
        public readonly int core;
        public int Count => at.Length;
        /// <summary>Three weights that never bend, which is what the direction of the whole is read from. Single arms have none.</summary>
        public readonly bool solid; private readonly int ta, tb, tc; private readonly Quaternion bound = Quaternion.identity;
        public readonly List<Knock> knocks = new List<Knock>();
        public bool Asleep { get; private set; }
        private float still, awake;

        public Ragdoll(Piece p) : this(p, null) { } public Ragdoll(Fragment f) : this(Piece.Sliced, f) { }
        private Ragdoll(Piece p, Fragment f)
        {
            piece = p; shape = f; var b = new List<Vector3>(); var r = new List<float>(); var m = new List<float>(); int Put(float x, float y, float z, float radius, float mass) { b.Add(new Vector3(x, y, z)); r.Add(radius); m.Add(1 / mass); return b.Count - 1; }
            void Tie(int i, int j, float lo = 1, float hi = 1) { float d = (b[i] - b[j]).magnitude; links.Add(new Link { a = i, b = j, min = d * lo, max = d * hi }); } void Apart(int i, int j, float d) => links.Add(new Link { a = i, b = j, min = d, max = 99 });
            void Arm(int s, int body) { float q = s == 1 ? 1 : -1; elbow[s] = Put(q * 0.402f, -0.402f, -0.07f, 0.055f, 0.8f); hand[s] = Put(q * 0.655f, -0.655f, -0.06f, 0.055f, 0.7f); Tie(shoulder[s], elbow[s]); Tie(elbow[s], hand[s]); Apart(hand[s], shoulder[s], 0.17f); if (body < 0) return; Apart(elbow[s], body, 0.19f); Apart(hand[s], body, 0.17f); if (skull >= 0) { Apart(hand[s], skull, 0.19f); Apart(elbow[s], skull, 0.2f); } }
            if (f != null && f.Loose)
            {
                // An arm, or a bit of one. It only bends when the elbow is well inside it.
                int s = f.Which, r0 = s + 1; float a = f.from[s], e = f.to[s]; void Put_(ref int to, float t, float r1, float m1) { Vector3 q = Slice.On(r0, t); to = Put(q.x, q.y, q.z, r1, m1); }
                if (a < 0.22f && e > 0.42f) { Put_(ref shoulder[s], Mathf.Clamp(a + 0.03f, 0.0636f, 0.2f), 0.058f, 1); Put_(ref elbow[s], 0.30f, 0.055f, 0.8f); Put_(ref hand[s], Mathf.Min(e - 0.02f, Slice.Knuckles), 0.05f, 0.7f); Tie(shoulder[s], elbow[s]); Tie(elbow[s], hand[s]); Apart(hand[s], shoulder[s], 0.17f); core = elbow[s]; }
                else { Vector3 c = Slice.On(r0, (a + e) / 2), u = Slice.Along(r0) * Mathf.Max(0.03f, (e - a) * 0.32f), v = new Vector3(-Slice.Along(r0).y, Slice.Along(r0).x, 0) * 0.026f; float r1 = a > 0.55f ? 0.038f : 0.05f; ta = Put(c.x - u.x - v.x, c.y - u.y - v.y, c.z, r1, 0.5f); tb = Put(c.x - u.x + v.x, c.y - u.y + v.y, c.z, r1, 0.5f); tc = Put(c.x + u.x, c.y + u.y, c.z, r1, 0.7f); solid = true; core = tc; }
            }
            else if (f != null)
            {
                bool whole = f.Has(new Vector3(-0.15f, -0.2f, -0.07f)) && f.Has(new Vector3(0.15f, -0.2f, -0.07f)) && f.Has(new Vector3(0, -0.35f, -0.06f)); solid = true; if (whole) { ta = Put(-0.19f, -0.19f, -0.07f, 0.095f, 3); tb = Put(0.19f, -0.19f, -0.07f, 0.095f, 3); core = tc = Put(0, -0.35f, -0.06f, 0.13f, 4); shoulder[0] = ta; shoulder[1] = tb; if (f.Has(new Vector3(0, -0.49f, -0.05f))) { hips = Put(0, -0.49f, -0.05f, 0.12f, 3); Tie(core, hips); Tie(ta, hips, 0.9f, 1.05f); Tie(tb, hips, 0.9f, 1.05f); } }
                else { Vector3 m0 = f.middle, l = f.longest * Mathf.Max(0.035f, f.half.x * 0.52f), v = f.second * Mathf.Max(0.03f, f.half.y * 0.5f); float r1 = Mathf.Clamp(Mathf.Min(f.half.y, f.half.z) * 0.8f, 0.035f, 0.12f), w1 = 0.6f + f.body * 7; Vector3 q = m0 + l - v; ta = Put(q.x, q.y, q.z, r1, w1); q = m0 + l + v; tb = Put(q.x, q.y, q.z, r1, w1); q = m0 - l; core = tc = Put(q.x, q.y, q.z, Mathf.Clamp(r1 * 1.1f, 0.035f, 0.12f), w1); }
                if (f.head > 0.12f && f.body > 0.2f) { Vector3 q = Vector3.zero; float w1 = 0; for (int i = 0; i < f.keep.Length; i++) if (f.keep[i] && Flesh.All[i].region == 0 && Flesh.All[i].at.y > Fragment.Neck) { q += Flesh.All[i].at; w1++; } q /= w1; skull = Put(q.x, q.y, q.z, 0.125f * Mathf.Pow(f.head, 0.34f), 0.4f + 1.4f * f.head); Tie(skull, ta, 0.86f, 1.08f); Tie(skull, tb, 0.86f, 1.08f); Tie(skull, core, 0.80f, 1.03f); }
                for (int s = 0; s < 2; s++)
                {
                    if (f.arm[s] <= 0 || f.to[s] < 0.17f) continue; if (shoulder[s] < 0) { Vector3 q = Slice.Shoulder(s + 1); shoulder[s] = Put(q.x, q.y, q.z, 0.06f, 1); Tie(shoulder[s], ta); Tie(shoulder[s], tb); Tie(shoulder[s], tc); } float e = f.to[s]; bool bends = e > 0.42f; Vector3 g = Slice.On(s + 1, bends ? 0.30f : e - 0.03f); elbow[s] = Put(g.x, g.y, g.z, 0.055f, 0.8f); Tie(shoulder[s], elbow[s]); Apart(elbow[s], core, whole ? 0.19f : 0.10f); if (skull >= 0) Apart(elbow[s], skull, 0.2f);
                    if (!bends) continue; g = Slice.On(s + 1, Mathf.Min(e - 0.02f, Slice.Knuckles)); hand[s] = Put(g.x, g.y, g.z, 0.055f, 0.7f); Tie(elbow[s], hand[s]); Apart(hand[s], shoulder[s], 0.17f); Apart(hand[s], core, whole ? 0.17f : 0.10f); if (skull >= 0) Apart(hand[s], skull, 0.19f);
                }
                if (whole) { if (elbow[0] >= 0) Apart(elbow[0], tb, 0.26f); if (elbow[1] >= 0) Apart(elbow[1], ta, 0.26f); }
            }
            else switch (p)
            {
                case Piece.Head: ta = Put(-0.065f, 0.06f, -0.05f, 0.095f, 1); tb = Put(0.065f, 0.06f, -0.05f, 0.095f, 1); tc = Put(0, -0.055f, -0.015f, 0.085f, 1); solid = true; core = tc; break;
                case Piece.Lower: ta = Put(-0.09f, -0.42f, -0.05f, 0.10f, 2); tb = Put(0.09f, -0.42f, -0.05f, 0.10f, 2); tc = Put(0, -0.53f, -0.05f, 0.10f, 2); solid = true; core = tc; hips = tc; break;
                case Piece.ArmL: case Piece.ArmR: { int s = p == Piece.ArmR ? 1 : 0; shoulder[s] = Put(s == 1 ? 0.235f : -0.235f, -0.235f, -0.07f, 0.06f, 1); Arm(s, -1); core = elbow[s]; break; }
                case Piece.Left: case Piece.Right:
                {
                    int s = p == Piece.Right ? 1 : 0; float q = s == 1 ? 1 : -1; shoulder[s] = Put(q * 0.19f, -0.19f, -0.07f, 0.09f, 2.5f); int neck = Put(q * 0.05f, -0.13f, -0.06f, 0.075f, 2); hips = core = Put(q * 0.065f, -0.47f, -0.05f, 0.10f, 3); ta = s == 1 ? neck : shoulder[s]; tb = s == 1 ? shoulder[s] : neck; tc = hips; solid = true;
                    if (s == 1) { skull = Put(0, 0.05f, -0.05f, 0.125f, 1.6f); Tie(skull, neck); Tie(skull, shoulder[s], 0.85f, 1.12f); Tie(skull, hips, 0.82f, 1.03f); } Arm(s, hips); break;
                }
                default:
                {
                    shoulder[0] = ta = Put(-0.19f, -0.19f, -0.07f, 0.095f, 3); shoulder[1] = tb = Put(0.19f, -0.19f, -0.07f, 0.095f, 3); core = tc = Put(0, -0.35f, -0.06f, 0.13f, 4); solid = true;
                    if (p != Piece.Upper) { hips = Put(0, -0.49f, -0.05f, 0.125f, 3); Tie(core, hips); Tie(ta, hips, 0.9f, 1.05f); Tie(tb, hips, 0.9f, 1.05f); }
                    if (p != Piece.NoHead) { skull = Put(0, 0.05f, -0.05f, 0.125f, 1.8f); Tie(skull, ta, 0.86f, 1.08f); Tie(skull, tb, 0.86f, 1.08f); Tie(skull, core, 0.78f, 1.03f); }
                    if (p != Piece.NoArmL && p != Piece.NoArms) { Arm(0, core); Apart(elbow[0], tb, 0.26f); } if (p != Piece.NoArmR && p != Piece.NoArms) { Arm(1, core); Apart(elbow[1], ta, 0.26f); } if (p == Piece.Pierced) { front = Put(0, -0.24f, 0.02f, 0.05f, 2); back = Put(0, -0.24f, -0.14f, 0.05f, 2); Tie(front, back); foreach (int i in new[] { front, back }) { Tie(i, ta); Tie(i, tb); Tie(i, core); } } break;
                }
            }
            if (solid) { Tie(ta, tb); Tie(tb, tc); Tie(ta, tc); } bind = b.ToArray(); size = r.ToArray(); light = m.ToArray(); int n = bind.Length; at = new Vector3[n]; going = new Vector3[n]; was = new Vector3[n]; if (solid) { Quaternion q = Frame(bind); bound = new Quaternion(-q.x, -q.y, -q.z, q.w); } Array(Vector3.zero, Quaternion.identity);
        }
        private Quaternion Frame(Vector3[] p) => Facing(p[tb] - p[ta], (p[ta] + p[tb]) * 0.5f - p[tc]);
        /// <summary>The turn that takes "right" and "up" to these directions. Worked out here, so that the rules can be tested without Unity running.</summary>
        private static Quaternion Facing(Vector3 x, Vector3 up)
        {
            Vector3 z = Vector3.Cross(x, up); float l = z.magnitude; if (l < 1e-6f) return Quaternion.identity; z /= l; Vector3 y = up.normalized; x = Vector3.Cross(y, z); float t = x.x + y.y + z.z, s;
            if (t > 0) { s = Mathf.Sqrt(t + 1) * 2; return new Quaternion((y.z - z.y) / s, (z.x - x.z) / s, (x.y - y.x) / s, s / 4); }
            if (x.x > y.y && x.x > z.z) { s = Mathf.Sqrt(1 + x.x - y.y - z.z) * 2; return new Quaternion(s / 4, (y.x + x.y) / s, (z.x + x.z) / s, (y.z - z.y) / s); }
            if (y.y > z.z) { s = Mathf.Sqrt(1 + y.y - x.x - z.z) * 2; return new Quaternion((y.x + x.y) / s, s / 4, (z.y + y.z) / s, (z.x - x.z) / s); }
            s = Mathf.Sqrt(1 + z.z - x.x - y.y) * 2; return new Quaternion((z.x + x.z) / s, (z.y + y.z) / s, s / 4, (x.y - y.x) / s);
        }
        private void Array(Vector3 o, Quaternion q) { for (int i = 0; i < bind.Length; i++) { at[i] = o + q * bind[i]; going[i] = Vector3.zero; } }

        /// <summary>Which way the solid part is turned, compared to the model.</summary>
        public Quaternion Turned => Frame(at) * bound;
        /// <summary>Where a point of the model that belongs to the solid part is now.</summary>
        public Vector3 Point(Vector3 model, Quaternion turned) { Vector3 c = (at[ta] + at[tb] + at[tc]) / 3, c0 = (bind[ta] + bind[tb] + bind[tc]) / 3; return c + turned * (model - c0); }
        public Vector3 Middle => at[core];

        /// <summary>Put everything somewhere at once. Nothing starts inside a wall.</summary>
        public void Set(IWorldQuery w, System.Func<int, Vector3> where, Vector3 speed, bool sleep = false)
        {
            for (int i = 0; i < Count; i++) { at[i] = where(i); going[i] = speed; } Asleep = sleep; still = awake = 0; if (sleep || w == null) return;
            Vector3 c = at[core]; Out(w, core); for (int i = 0; i < Count; i++) { if (i == core) continue; Vector3 d = at[i] - c; if (w.Sweep(at[core], 0.03f, d + c - at[core], 0, out SweepHit h)) at[i] = at[core] + (d + c - at[core]).normalized * Mathf.Max(0, h.distance - 0.01f); Out(w, i); }
        }
        private void Out(IWorldQuery w, int i) { for (int k = 0; k < 3 && w.Overlap(at[i], size[i], out Vector3 off, out float deep); k++) at[i] += off * (deep + Skin); }
        /// <summary>Move everything by hand, as one piece.</summary>
        public void Carry(System.Func<int, Vector3> where, float dt) { knocks.Clear(); Asleep = false; still = awake = 0; for (int i = 0; i < Count; i++) { Vector3 p = where(i); if (dt > 1e-5f) going[i] = Vector3.ClampMagnitude((p - at[i]) / dt, 16); at[i] = p; } }
        public void Wake() { Asleep = false; still = awake = 0; }
        private bool pulled, lifted; private int pulls; private float kept; private Vector3 pull;
        /// <summary>
        /// It lies there, and this is where the host says it is. If it came to rest somewhere else, behind a corner or below a ledge, it slides over, or
        /// nobody could pick it up there. Where it can not stay by itself it is kept until it hangs still, and then left alone.
        /// </summary>
        /// <param name="late">It has had the time to get there by itself.</param>
        /// <returns>False when it can not get there, because an arm is caught around a corner and drags the rest back every time. Then somebody has to lay it down there.</returns>
        public bool Lie(IWorldQuery w, float dt, Vector3 home, float water, bool late)
        {
            Vector3 d = home - Middle; float up = water > home.y ? 0 : Mathf.Abs(d.y); d.y = 0; float flat = d.sqrMagnitude; if (!late) { pulled = false; pulls = 0; }
            else if (!pulled) { if (flat > 0.05f || up > 0.35f) { if (++pulls > 2) { pulls = 0; return false; } pulled = true; lifted = up > 0.35f; kept = 0; pull = Middle; Wake(); } }
            else if (flat < 0.0036f && up < 0.06f && (!lifted || (kept += dt) > 0.8f)) { pulled = false; if (lifted) { Asleep = true; for (int i = 0; i < Count; i++) going[i] = Vector3.zero; } }
            if (pulled) { pull = Vector3.MoveTowards(pull, home, dt * Mathf.Clamp((home - pull).magnitude * 4, 0.7f, 5)); Tick(w, dt, core, pull, null, water); } else Tick(w, dt, -1, default, home, water);
            return true;
        }
        public void Push(int i, Vector3 v) { Wake(); going[i] += v; }
        /// <summary>The weight nearest to a point, and how far its surface is from it.</summary>
        public int Nearest(Vector3 p, out float d) { d = 99; int n = 0; for (int i = 0; i < Count; i++) { float e = (at[i] - p).magnitude - size[i]; if (e < d) { d = e; n = i; } } return n; }

        /// <summary>Move on by a frame.</summary>
        /// <param name="pin">A weight that something else decides about, or -1.</param><param name="pinAt">Where that one is now.</param><param name="home">Where the core belongs once it lies still, or nothing.</param><param name="water">Height of the water here.</param>
        public void Tick(IWorldQuery w, float dt, int pin, Vector3 pinAt, Vector3? home = null, float water = float.NegativeInfinity)
        {
            knocks.Clear(); if (Asleep && pin < 0 || dt <= 1e-5f) return; Asleep = false; dt = Mathf.Min(dt, 0.05f); int n = Mathf.Clamp(Mathf.CeilToInt(dt * 60 - 0.05f), 1, 3); step = dt / n;
            if (pin >= 0) { Vector3 leap = pinAt - at[pin]; if (leap.sqrMagnitude > 1) for (int i = 0; i < Count; i++) at[i] += leap; } // whoever has it was put somewhere else, and all of it comes along, or the rest stays caught behind the walls in between
            Vector3 from = pin >= 0 ? at[pin] : default;
            for (int k = 1; k <= n; k++) One(w, pin, pin >= 0 ? Vector3.Lerp(from, pinAt, k / (float)n) : default, home, water);
            if (pin >= 0) { still = awake = 0; return; } awake += n * step; float most = 0; for (int i = 0; i < Count; i++) most = Mathf.Max(most, going[i].sqrMagnitude); still = most < 0.012f ? still + n * step : 0; bool wet = at[core].y < water + 0.05f; if (still > 0.45f && !wet || awake > (wet ? 14 : 7)) { Asleep = true; for (int i = 0; i < Count; i++) going[i] = Vector3.zero; }
        }
        private bool Staked(int i, int pin) => pin >= 0 && i == staked && stakeAt.HasValue;
        private void One(IWorldQuery w, int pin, Vector3 pinAt, Vector3? home, float water)
        {
            for (int i = 0; i < Count; i++)
            {
                was[i] = at[i]; if (i == pin) { at[i] = pinAt; continue; } if (pin >= 0 && i == staked && stakeAt.HasValue) { at[i] = Vector3.Lerp(at[i], stakeAt.Value, 0.6f); continue; } Vector3 v = going[i]; float under = water - at[i].y; if (under > -size[i]) { v *= 0.93f; v.y += (Mathf.Clamp01(0.5f + under / (size[i] * 2)) * 1.65f - 1) * Gravity * step; } else v.y -= Gravity * step;
                if (home.HasValue && i == core) { Vector3 d = home.Value - at[i]; d.y = 0; v += Vector3.ClampMagnitude(d * 14, 6) * step; } v *= 0.996f; if (v.sqrMagnitude > 400) v = v.normalized * 20; going[i] = v; at[i] += v * step;
            }
            for (int r = 0; r < Rounds; r++) foreach (Link l in links)
            {
                Vector3 d = at[l.b] - at[l.a]; float e = d.magnitude; float want = e < l.min ? l.min : e > l.max ? l.max : e; if (want == e) continue; float a = l.a == pin || Staked(l.a, pin) ? 0 : light[l.a], b = l.b == pin || Staked(l.b, pin) ? 0 : light[l.b]; if (a + b <= 0) continue; d = e > 1e-5f ? d * ((e - want) / e / (a + b)) : Vector3.up * (-want / (a + b)); at[l.a] += d * a; at[l.b] -= d * b;
            }
            // An arm caught on the far side of something thin comes back to the rest, instead of being drawn out like string.
            foreach (Link l in links) if (l.max < 9 && l.b != pin) { Vector3 d = was[l.b] - was[l.a]; if (d.sqrMagnitude > l.max * l.max * 2) { was[l.b] = was[l.a] + d.normalized * l.max; at[l.b] = was[l.b]; } }
            for (int i = 0; i < Count; i++)
            {
                if (i == pin || Staked(i, pin)) { going[i] = (at[i] - was[i]) / step; continue; } Vector3 m = at[i] - was[i]; float len = m.magnitude; if (len < 1e-6f || !w.Sweep(was[i], size[i], m, Skin, out SweepHit h)) { going[i] = m / step; continue; }
                Vector3 to = was[i] + m * (Mathf.Max(0, h.distance - Skin) / len), over = at[i] - to; float into = Vector3.Dot(over, h.normal); Vector3 slide = over - h.normal * into; Vector3 v = m / step; float hard = -Vector3.Dot(v, h.normal); if (hard > 1.4f) knocks.Add(new Knock { point = i, at = h.point, normal = h.normal, going = v, speed = hard, surface = h.surface });
                slide *= 0.86f; if (slide.sqrMagnitude > 1e-8f && w.Sweep(to, size[i], slide, Skin, out SweepHit g)) slide *= Mathf.Max(0, g.distance - Skin) / slide.magnitude; at[i] = to + slide;
                Vector3 along = v - h.normal * Vector3.Dot(v, h.normal); float speed = along.magnitude; along *= Mathf.Max(0, 1 - 0.05f - 1.1f * step * Gravity / Mathf.Max(0.05f, speed)); going[i] = along + h.normal * (hard > 1 ? hard * 0.18f : 0);
            }
        }
    }
}
