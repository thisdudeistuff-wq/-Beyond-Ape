using BeyondApe.Core;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>The Hark: blind, on all fours, with an ear where its face should be that opens like a flower to listen.</summary>
    public sealed class HarkBody : MonsterBody
    {
        protected override MonsterKind Kind => MonsterKind.Hark;
        private static readonly string[] Neck = { "neck1", "neck2", "head" };
        private static readonly Vector3[] Vents = { new Vector3(0.16f, 1.4f, -0.1f), new Vector3(-0.13f, 1.47f, 0.02f), new Vector3(0.1f, 1.27f, -0.42f), new Vector3(-0.19f, 1.2f, -0.33f) };
        private struct Leg { public Limb limb; public Transform end; public bool front; public float s; }
        private readonly Leg[] legs = new Leg[4]; private readonly Vector3[] petalAxis = new Vector3[6]; private readonly Transform[] petal = new Transform[6]; private float petals = 0.2f, lean, crouch, ventAt = 1;

        protected override void Awake()
        {
            base.Awake(); int k = 0;
            foreach (float s in new[] { -1f, 1f })
            {
                string n = s < 0 ? "L" : "R"; legs[k++] = new Leg { limb = MakeLimb("up" + n, "fore" + n, "hand" + n, new Vector3(s * 0.5f, 0, -1)), end = bone["hand" + n], front = true, s = s }; legs[k++] = new Leg { limb = MakeLimb("thigh" + n, "shin" + n, "foot" + n, Vector3.forward), end = bone["foot" + n], s = s };
                AddFoot("hand" + n, s < 0 ? 0 : 1); AddFoot("foot" + n, s < 0 ? 1 : 0);
            }
            for (int i = 0; i < 6; i++) { petal[i] = bone["petal" + i]; Vector3 p = at["petal" + i], r = new Vector3(p.x, p.y - 1.04f, 0).normalized; petalAxis[i] = Vector3.Cross(r, Vector3.forward).normalized; }
        }

        protected override void Animate(float dt)
        {
            MonsterState S = state; bool chase = S == MonsterState.Chase, grab = Holds, feed = S == MonsterState.Feed, stun = S == MonsterState.Stunned, listen = S == MonsterState.Listen, search = S == MonsterState.Search; float K(float r) => Turn.Ease(dt, r); float run = Mathf.Min(1, vel.magnitude / 6); bool wind = chase && speed < 0.3f;
            Walk(dt, 0.20f + run * 0.42f, 0.09f + run * 0.17f, 0.34f - run * 0.19f, 0.4f + run * 0.6f); float blow = Blow; crouch += ((feed ? 0.44f : wind ? 0.30f : stun ? 0.42f : listen ? -0.04f : search ? 0.16f : 0.05f + run * 0.08f) - crouch) * K(wind ? 14 : 5); lean += ((feed ? 0.3f : wind ? 0.24f : grab ? -0.35f + blow * 0.62f : listen ? -0.12f : 0) - lean) * K(blow > 0 ? 18 : 8); float shake = stun || wind ? 1 : 0;
            float gallop = Mathf.Sin(clock * 11) * run * 0.07f; hips.SetPositionAndRotation(World(new Vector3(0, 0.86f - crouch + gallop, -0.62f)), Q * Turn.XYZ(lean + gallop * 1.6f, 0, Mathf.Sin(clock * 1.3f) * 0.02f + shake * Mathf.Sin(clock * 41) * 0.03f));
            float w = Mathf.Sin(clock * (1.1f + run * 6)) * (0.05f + run * 0.10f); bone["spine"].localRotation = Turn.XYZ(-gallop * 1.5f + Mathf.Sin(clock * 1.5f) * 0.02f, w, 0); bone["chest"].localRotation = Turn.XYZ(-gallop, w, 0);
            Quaternion b = Quaternion.Slerp(bone["chest"].rotation, Q, 0.5f); if (stun) Aim(Neck, World(new Vector3(Mathf.Sin(clock * 11) * 2, Mathf.Cos(clock * 9), 2)), b, 1.4f, Mathf.Sin(clock * 15) * 0.4f); else Aim(Neck, look, b, 1.5f, listen ? Mathf.Sin(clock * 1.9f) * 0.55f : Mathf.Sin(clock * 0.7f) * 0.12f);
            // The ear: furled while it walks, opening to listen, blown wide when it strikes.
            float open = feed ? 0.55f + Mathf.Sin(clock * 8) * 0.45f : grab ? 1.15f + blow * 0.4f : wind ? 1.2f : chase ? 0.85f : listen ? 0.72f + Mathf.Sin(clock * 2.2f) * 0.12f : S == MonsterState.Investigate ? 0.55f : search ? 0.45f + Mathf.Sin(clock * 7) * 0.12f : stun ? 0.25f : 0.18f; petals += (open - petals) * K(wind || grab || feed ? 18 : 4);
            for (int i = 0; i < 6; i++) petal[i].localRotation = Turn.Axis(petalAxis[i], (0.85f - petals) * 0.95f + Mathf.Sin(clock * (wind ? 46 : 3.1f) + i * 1.7f) * (wind || grab ? 0.07f : 0.035f));
            Vector3? v = grab ? Victim(target) : null; Vector3 T0 = default;
            for (int i = 0; i < 4; i++)
            {
                Leg l = legs[i]; Foot f = feet[i]; bool take = v.HasValue && l.front, have = take && Killing.Hands(id, l.s < 0 ? 0 : 1, out T0); Vector3 T = have ? T0 : take ? v.Value + Q * new Vector3(l.s * (0.2f + blow * 0.35f), -0.12f - blow * 0.3f, blow * 0.1f) : f.pos + Vector3.up * (l.front ? 0.115f : 0.15f);
                l.limb.Reach(T, Q * (l.front ? new Vector3(l.s * 0.7f, 0.2f, -1) : new Vector3(l.s * 0.5f, 0.15f, 1))); l.end.rotation = Q * Turn.X(f.t < 1 && !take ? Mathf.Sin(f.t * Mathf.PI) * (l.front ? -0.7f : 0.5f) : take ? -0.9f : 0);
            }
            if ((ventAt -= dt) < 0) { ventAt = chase ? 0.05f : listen ? 1.4f : 0.35f + Random.value * 0.6f; int i = Random.Range(0, 4); string n = i < 2 ? "chest" : "spine"; Vent(bone[n].TransformPoint(Vents[i] - at[n]), chase ? 1 : 0.35f); }
        }
        private static void Vent(Vector3 p, float hard)
        {
            PlayerRig me = PlayerRig.Instance; if (!me || (p - me.Head).sqrMagnitude > 196 || !Effects.Instance) return; Effects.Instance.Steam(p, new Vector3(Random.value - 0.5f, 0.8f, Random.value - 0.5f), 0.12f + hard * 0.35f, 0.35f);
            if (hard > 0.6f || Random.value < 0.15f) Sound.Play("hiss", p, 0.2f + hard * 0.2f, 1, 1.2f, 14);
        }
    }
}
