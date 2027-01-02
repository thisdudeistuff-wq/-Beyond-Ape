using BeyondApe.Core;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>The Hark: blind, burnt, on all fours. Its face is six flaps of teeth that open to listen, and behind its ribs the fire it came out of is still going.</summary>
    public sealed class HarkBody : MonsterBody
    {
        protected override MonsterKind Kind => MonsterKind.Hark;
        private static readonly string[] Neck = { "neck1", "neck2", "head" };
        /// <summary>It was modelled on something smaller.</summary>
        private const float Big = 1.3f;
        private static readonly Vector3[] Vents = { new Vector3(0.19f, 1.62f, -0.15f) * Big, new Vector3(-0.17f, 1.74f, -0.02f) * Big, new Vector3(0.11f, 1.33f, -0.45f) * Big, new Vector3(-0.20f, 1.28f, -0.38f) * Big };
        private struct Leg { public Limb limb; public Transform end; public bool front; public float s; }
        private readonly Leg[] legs = new Leg[4]; private readonly Vector3[] petalAxis = new Vector3[6]; private readonly Transform[] petal = new Transform[6]; private Spring petals, lean, crouch, flex, sway; private readonly float[] ear = new float[6]; private float ventAt = 1, fire = 1, wag;

        protected override void Awake()
        {
            base.Awake(); int k = 0;
            foreach (float s in new[] { -1f, 1f })
            {
                string n = s < 0 ? "L" : "R"; legs[k++] = new Leg { limb = MakeLimb("up" + n, "fore" + n, "hand" + n, new Vector3(s * 0.5f, 0, -1)), end = bone["hand" + n], front = true, s = s }; legs[k++] = new Leg { limb = MakeLimb("thigh" + n, "shin" + n, "foot" + n, Vector3.forward), end = bone["foot" + n], s = s };
                AddFoot("hand" + n, s < 0 ? 0 : 1); AddFoot("foot" + n, s < 0 ? 1 : 0);
            }
            for (int i = 0; i < 6; i++) { petal[i] = bone["petal" + i]; Vector3 p = at["petal" + i], r = new Vector3(p.x, p.y - 1.04f * Big, 0).normalized; petalAxis[i] = Vector3.Cross(r, Vector3.forward).normalized; }
        }

        protected override void Animate(float dt)
        {
            MonsterState S = state; bool chase = S == MonsterState.Chase, grab = Holds, feed = S == MonsterState.Feed, stun = S == MonsterState.Stunned, listen = S == MonsterState.Listen, search = S == MonsterState.Search; float run = Mathf.Min(1, vel.magnitude / 6), blow = Blow; bool wind = chase && speed < 0.3f; if (fresh) { petals.Put(0.2f); lean.Put(0); crouch.Put(0); flex.Put(0); sway.Put(0); }
            // At a walk the legs go in pairs across the body. At a run it throws both hands forward, and both feet land past them.
            bool gallop = run > 0.55f; feet[0].group = 0; feet[1].group = 1; feet[2].group = gallop ? 0 : 1; feet[3].group = gallop ? 1 : 0; Walk(dt, 0.28f + run * 0.66f, 0.10f + run * 0.26f, 0.38f - run * 0.20f, 0.4f + run * 0.6f);
            float hands = (feet[0].Up + feet[2].Up) * 0.5f, hind = (feet[1].Up + feet[3].Up) * 0.5f, side = feet[0].Up - feet[2].Up, fl = flex.To((hands - hind) * run, 3.4f, 0.5f, dt), sw = sway.To(side * (1 - run), 3, 0.5f, dt); wag += dt * (wind ? 15 : 0);
            float C = crouch.To(feed ? 0.44f : wind ? 0.34f : stun ? 0.42f : listen ? -0.04f : search ? 0.18f : 0.05f + run * 0.08f, wind ? 3.2f : 2, 0.5f, dt), L = lean.To(feed ? 0.3f : wind ? 0.26f : grab ? -0.35f + blow * 0.66f : listen ? -0.12f : 0, blow > 0 ? 4.4f : 2.4f, 0.46f, dt) + push.x * 0.5f, shake = stun || wind ? 1 : 0, air = (0.012f + tired * 0.03f) * breath;
            hips.SetPositionAndRotation(World(new Vector3(sw * 0.045f, 0.84f - C + drop.x * 0.8f + hind * run * 0.16f, -0.66f + fl * 0.10f) * Big), Qh * Turn.XYZ(L + fl * 0.30f, sw * 0.06f - twist * 0.2f, bank.x * 0.7f + sw * 0.05f + (wind ? Mathf.Sin(wag) * 0.05f : 0) + (stun ? Mathf.Sin(clock * 41) * 0.03f : 0))); // before it springs, its haunches go from side to side
            bone["spine"].localRotation = Turn.XYZ(-fl * 0.34f + air, -sw * 0.10f - twist * 0.35f, -sw * 0.05f + bank.x * 0.2f); bone["chest"].localRotation = Turn.XYZ(-fl * 0.22f + air * 1.5f + (wind ? 0.12f : 0), -sw * 0.08f - twist * 0.35f, -sw * 0.06f + shake * Mathf.Sin(clock * 37) * 0.02f);
            Quaternion b = Quaternion.Slerp(bone["chest"].rotation, Q, 0.6f); if (stun) Aim(Neck, World(new Vector3(Mathf.Sin(clock * 11) * 2, Mathf.Cos(clock * 9), 2)), b, 1.4f, Mathf.Sin(clock * 15) * 0.4f); else if (search || S == MonsterState.Roam || S == MonsterState.Investigate) Aim(Neck, Vector3.Lerp(gaze, World(new Vector3(Mathf.Sin(clock * 1.4f) * 1.3f, 0.15f + 0.1f * Mathf.Sin(clock * 5), 2.2f)), search ? 0.75f : 0.45f), b, 1.5f, Mathf.Sin(clock * 0.7f) * 0.16f); else Aim(Neck, gaze, b, 1.5f, listen ? 0.55f * Mathf.Sin(Mathf.Floor(clock * 0.9f) * 2.1f) : Mathf.Sin(clock * 0.7f) * 0.12f + fl * 0.06f); // it has no eyes: it casts about with its head close to the ground
            // The ear: furled while it walks, opening to listen, blown wide when it strikes. The flaps do not all move at once.
            float open = feed ? 0.55f + Mathf.Sin(clock * 8) * 0.45f : grab ? 1.15f + blow * 0.4f : wind ? 1.25f : chase ? 0.85f + hands * 0.25f : listen ? 0.72f + Mathf.Sin(clock * 2.2f) * 0.12f : S == MonsterState.Investigate ? 0.55f : search ? 0.45f + Mathf.Sin(clock * 7) * 0.12f : stun ? 0.25f : 0.16f + breath * 0.05f; bool kill = S == MonsterState.Maul; float bite = kill ? Bite(since) : 0; if (kill && since > Takedowns.Strain + 0.1f) open = 0.10f + Mathf.Max(0, Mathf.Sin(clock * 13)) * 0.3f; else if (kill) open = Mathf.Lerp(1.5f, -0.25f, bite); if (bite > 0 && !shut) { shut = true; Sound.Play("maw_shut", bone["head"].position, Settings.Data.softScares ? 0.35f : 1, 1, 2.4f, 46); } if (!kill) shut = false;
            float P = petals.To(open, bite > 0 ? 9 : wind || grab || feed ? 4 : 1.6f, bite > 0 ? 0.9f : 0.42f, dt); for (int i = 0; i < 6; i++) { ear[i] = fresh || bite > 0 ? P : Mathf.Lerp(ear[i], P, Turn.Ease(dt, 20 - (i * 5 % 6) * 2.6f)); petal[i].localRotation = Turn.Axis(petalAxis[i], (0.85f - ear[i]) * 0.95f + Mathf.Sin(clock * (wind ? 46 : 3.1f) + i * 1.7f) * (wind || grab ? 0.07f : 0.035f)); }
            Vector3? v = grab ? Victim(target) : null; Vector3 T0 = default; float paw = listen ? Mathf.SmoothStep(0, 1, (since - 0.4f) / 0.5f) : 0;
            for (int i = 0; i < 4; i++)
            {
                Leg l = legs[i]; Foot f = feet[i]; bool take = v.HasValue && l.front, have = take && Killing.Hands(id, l.s < 0 ? 0 : 1, out T0); Quaternion lie = Quaternion.identity; Vector3 T = have ? T0 : take ? v.Value + Q * new Vector3(l.s * (0.2f + blow * 0.35f), -0.12f - blow * 0.3f, blow * 0.1f) : Ankle(f, (l.front ? 0.120f : 0.16f) * Big, (l.front ? 0.08f : 0.13f) * Big, out lie); reach[i] = fresh || !take ? T : Vector3.Lerp(reach[i] + vel * dt, T, Turn.Ease(dt, 24)); T = reach[i];
                if (i == 0 && paw > 0 && f.t >= 1) { T += Q * new Vector3(0.05f, 0.24f + 0.02f * Mathf.Sin(clock * 11), 0.10f) * (paw * Big); lie = Q * Turn.X(-1.1f * paw); } // while it listens, one hand stays in the air
                l.limb.Reach(T, Q * (l.front ? new Vector3(l.s * 0.7f, 0.2f, -1) : new Vector3(l.s * 0.5f, 0.15f, 1))); l.end.rotation = take ? Q * Turn.X(-0.9f) : lie;
            }
            // What is left of the fire breathes with it, and flares up when it runs.
            float heat = grab || chase ? 3.4f + Mathf.Sin(clock * 23) * 0.5f + Mathf.Sin(clock * 37) * 0.35f : listen ? 1.5f + Mathf.Sin(clock * 2.2f) * 0.7f : feed ? 2.2f : 1.15f + Mathf.Sin(clock * 1.5f) * 0.35f; fire += (heat - fire) * Turn.Ease(dt, chase || grab ? 12 : 3); Glow(fire, fire * 0.26f, fire * 0.035f);
            if ((ventAt -= dt) < 0) { ventAt = chase ? 0.05f : listen ? 1.4f : 0.35f + Random.value * 0.6f; int i = Random.Range(0, 4); string n = i < 2 ? "chest" : "spine"; Vent(bone[n].TransformPoint(Vents[i] - at[n]), chase ? 1 : 0.35f); }
        }
        private bool shut; private readonly Vector3[] reach = new Vector3[4];
        /// <summary>The flaps are as long as a forearm. It does not bring its face to yours, it brings it around yours.</summary>
        public override float Near(float t) => t < 0 ? 0.56f : Mathf.Lerp(0.54f, 0.17f, Mathf.SmoothStep(0, 1, t / (Takedowns.Strain - 0.2f))) - Bite(t) * 0.07f;
        private static void Vent(Vector3 p, float hard)
        {
            PlayerRig me = PlayerRig.Instance; if (!me || (p - me.Head).sqrMagnitude > 196 || !Effects.Instance) return; Effects.Instance.Steam(p, new Vector3(Random.value - 0.5f, 0.8f, Random.value - 0.5f), 0.12f + hard * 0.35f, 0.35f);
            if (hard > 0.6f || Random.value < 0.15f) Sound.Play("hiss", p, 0.2f + hard * 0.2f, 1, 1.2f, 14);
        }
    }
}
