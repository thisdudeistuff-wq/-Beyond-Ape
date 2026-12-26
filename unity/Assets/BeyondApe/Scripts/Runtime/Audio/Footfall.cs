using BeyondApe.Core;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>
    /// The sound of moving. These apes walk on their hands, so every hand that comes down is a footstep: soft when you walk, hard when you run,
    /// and different on carpet, tile, metal, wood, concrete or water. The same rules are used for you and for everybody else.
    /// </summary>
    public static class Footfall
    {
        // One per kind of surface, in the order of the Surface list.
        private static readonly string[] On = { "wall", "carpet", "wall", "concrete", "metal", "tile", "wood", "wet", "wet", "metal", "bounce", "carpet", "glass", "leaf" };
        public static string Name(Surface s) => s == Surface.Concrete && Rough ? "rock" : On[Mathf.Min((int)s, On.Length - 1)];
        /// <summary>Down in the caves what is as hard as concrete is loose stone.</summary>
        private static bool Rough => Level.Current && (Level.Current.Here.ambience == "mine" || Level.Current.Here.ambience == "drip" || Level.Current.Here.ambience == "crater");
        /// <summary>Faster than this the body is running, in metres a second.</summary>
        public const float Run = 3.1f;

        /// <summary>One hand has come down on something.</summary>
        /// <param name="speed">How fast the hand was, relative to the surface.</param><param name="body">How fast the body is going.</param><param name="who">Which monster it is, or nothing for an ape.</param>
        public static void Step(Surface s, Vector3 at, float speed, float body, BeastInfo who, bool own)
        {
            if (speed < 0.12f && body < 0.5f) return; string on = Name(s); float hit = Mathf.Clamp01(speed / 5.5f), gain = Mathf.Min(1, 0.42f + hit * 0.45f) * (own ? 1 : 1.1f), rate = 1.04f - hit * 0.07f; bool run = body > Run || speed > 3.6f;
            if (on == "bounce") { Sound.Play("bounce", at, gain * 0.8f, 1.2f, 1.6f, 28); return; }
            if (who != null) { float low = Mathf.Min(1, who.loud); Sound.Play(who.step, at, Mathf.Min(1.2f, (0.6f + hit * 0.4f) * who.loud), 1, 3 * low, who.carry, 0.7f); Sound.Play((run ? "run_" : "step_") + on, at, gain * 0.7f * low, 0.74f * Mathf.Lerp(1, who.voice, 0.6f), 2 * low, Mathf.Min(34, who.carry), 0.7f); return; }
            Sound.Play((run ? "run_" : "step_") + on, at, gain, rate, 1.6f, run ? 34 : 24, 0.65f); if (speed > 4.2f) Sound.Play(Slap(s), at, (speed - 3.6f) * 0.12f, 1, 1.4f, 26);
        }
        private static readonly string[] SlapNames = { "slap_wall", "slap_carpet", "slap_wall", "slap_concrete", "slap_metal", "slap_tile", "slap_wood", "slap_wet", "slap_wet", "slap_climb", "bounce", "slap_carpet", "slap_glass", "slap_leaf" };
        public static string Slap(Surface s) => s == Surface.Concrete && Rough ? "slap_rock" : SlapNames[Mathf.Min((int)s, SlapNames.Length - 1)];
        /// <summary>Pushing off with enough strength to leave the ground.</summary>
        public static void Jump(Surface s, Vector3 at, float up, BeastInfo who) { float k = Mathf.Clamp01((up - 2) / 4); Sound.Play("jump", at, (0.45f + k * 0.45f) * Quiet(who), who != null ? 0.7f * who.voice : 1.02f, 1.6f, 26, 0.6f); Sound.Play("run_" + (Name(s) == "bounce" ? "wood" : Name(s)), at, (0.5f + k * 0.3f) * Quiet(who), 0.9f, 1.6f, 28, 0.6f); }
        private static float Quiet(BeastInfo who) => who == null ? 1 : Mathf.Clamp(who.loud, 0.4f, 1.2f);
        /// <summary>Coming down.</summary>
        public static void Land(Surface s, Vector3 at, float speed, BeastInfo who)
        {
            float k = Mathf.Clamp01(speed / 8); string on = Name(s); if (on == "bounce") { Sound.Play("bounce", at, 0.4f + k * 0.6f, 1, 1.8f, 34); return; } Sound.Play(k > 0.55f ? "land_hard" : "land_soft", at, (0.45f + k * 0.55f) * Quiet(who), who != null ? 0.72f * who.voice : 1, 2, 36, 0.7f); Sound.Play("run_" + on, at, (0.35f + k * 0.5f) * Quiet(who), 0.86f, 1.8f, 32, 0.7f); if (on == "wet") App.Splash(at, 0.6f + k);
        }
        /// <summary>What is under or in front of somebody else's hand.</summary>
        public static Surface Under(Vector3 head, Vector3 hand)
        {
            PhysicsWorld w = PhysicsWorld.Instance; if (w == null) return Surface.Default; if (w.Sweep(hand + Vector3.up * 0.22f, 0, Vector3.down * 0.5f, 0, out SweepHit h)) return h.surface; Vector3 way = hand - head; return way.sqrMagnitude > 0.01f && w.Sweep(head, 0, way + way.normalized * 0.3f, 0, out h) ? h.surface : Surface.Default;
        }
    }

    /// <summary>Listens to one friend's body and makes the sounds their movement would make.</summary>
    public sealed class FriendSteps
    {
        private readonly bool[] down = new bool[2]; private readonly float[] since = new float[2]; private bool air; private float fell, high, breath; private Loop pant; private string pants;
        public void Tick(in BodyPose p, float[] handSpeed, BeastInfo who, bool shown, float dt, ApeBody body)
        {
            if (!shown) { Quiet(); return; } float size = who?.size ?? 1, fast = p.velocity.magnitude; bool any = false;
            for (int i = 0; i < 2; i++)
            {
                bool now = (p.flags & (i == 0 ? PoseFlags.TouchL : PoseFlags.TouchR)) != 0; since[i] += dt; any |= now | (p.flags & (i == 0 ? PoseFlags.LatchL : PoseFlags.LatchR)) != 0; if (now == down[i]) continue; down[i] = now; Vector3 at = i == 0 ? p.left : p.right; if (!now || since[i] < 0.09f) continue; since[i] = 0; Print(p, i, at, size, body);
                if (air && fell < -2.2f) Footfall.Land(Footfall.Under(p.head, at), at, -fell, who); else Footfall.Step(Footfall.Under(p.head, at), at, Mathf.Max(0.6f, handSpeed[i]), fast, who, false);
            }
            if (any) { if (p.velocity.y > 2.6f && high < 0.5f) { Footfall.Jump(Footfall.Under(p.head, p.head + Vector3.down * 0.9f), p.head + Vector3.down * (0.6f * size), p.velocity.y, who); high = 1; } air = false; fell = 0; } else { air = true; fell = Mathf.Min(fell, p.velocity.y); } if (p.velocity.y < 0.5f) high = 0;
            if (pant != null && who?.breath != pants) Quiet(); if (who != null) { pants = who.breath; pant ??= Sound.Loop(pants, p.head, 0, 2.2f, Mathf.Clamp(who.carry * 0.5f, 10, 32), 0.6f); breath += ((0.45f + Mathf.Clamp01(fast / 6) * 0.45f) * Mathf.Clamp(who.loud, 0.5f, 1.2f) - breath) * Mathf.Min(1, dt * 2); pant.pos = p.head; pant.gain = breath; pant.rate = 0.92f + Mathf.Clamp01(fast / 6) * 0.25f; } else Quiet();
        }
        /// <summary>Their hands leave prints too.</summary>
        private static void Print(in BodyPose p, int i, Vector3 at, float size, ApeBody body)
        {
            if (!Blood.Instance || body.ink[i] < 0.12f && !Blood.Instance.Wet(at)) return; Vector3 way = at - p.head; if (PhysicsWorld.Instance.Sweep(at + Vector3.up * 0.2f, 0, Vector3.down * 0.45f, 0, out SweepHit h) || PhysicsWorld.Instance.Sweep(p.head, 0, way + way.normalized * 0.25f, 0, out h)) if (!h.body) Blood.Step(ref body.ink[i], i, h.point, h.normal, (i == 0 ? p.leftRot : p.rightRot) * Vector3.forward, size);
        }
        public void Quiet() { if (pant == null) return; pant.Stop(0.4f); pant = null; }
    }
}
