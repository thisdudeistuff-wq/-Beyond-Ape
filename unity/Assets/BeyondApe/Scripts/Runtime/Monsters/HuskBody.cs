using BeyondApe.Core;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>
    /// The Husk: a scarecrow, until it isn't. On its post it hangs like the others. Off it, it moves in jerks, as if somebody else were working the limbs:
    /// the body only changes its pose a few times a second, while it comes towards you without stopping.
    /// </summary>
    public sealed class HuskBody : MonsterBody
    {
        protected override MonsterKind Kind => MonsterKind.Husk;
        private static readonly string[] Neck = { "neck1", "neck2", "head" };
        private readonly Limb[] legs = new Limb[2], arms = new Limb[2]; private readonly Vector3[] hand = new Vector3[2], axis = new Vector3[2]; private readonly Transform[] foot = new Transform[2]; private readonly Transform[,] finger = new Transform[2, 8];
        private float lean, hang = 1, jaw, tilt, tick, kink, glowing, sway, drop;
        /// <summary>The arms out along the bar, and how far the wrists hang: what every scarecrow in the field looks like.</summary>
        private static Vector3 Nailed(float s) => new Vector3(s * 1.22f, 2.08f, 0.05f);

        protected override void Awake()
        {
            base.Awake(); sway = Random.value * 6; drop = Random.value < 0.5f ? -1 : 1;
            for (int i = 0; i < 2; i++)
            {
                string n = i == 1 ? "R" : "L"; legs[i] = MakeLimb("thigh" + n, "shin" + n, "foot" + n, Vector3.forward); arms[i] = MakeLimb("up" + n, "fore" + n, "hand" + n, new Vector3(i == 1 ? 0.6f : -0.6f, 0.5f, -0.6f)); foot[i] = bone["foot" + n]; AddFoot("foot" + n, i); axis[i] = CurlAxis(i);
                for (int j = 0; j < 4; j++) { finger[i, j * 2] = bone[FingerNames[j] + "1" + n]; finger[i, j * 2 + 1] = bone[FingerNames[j] + "2" + n]; }
            }
        }

        protected override void Animate(float dt)
        {
            bool held = Holds, still = state is MonsterState.Idle or MonsterState.Stalk; Walk(dt, 0.34f, 0.16f, state == MonsterState.Chase ? 0.17f : 0.34f, state == MonsterState.Chase ? 0.9f : 0.4f);
            float goal = state == MonsterState.Idle ? pose != 0 ? 0.25f : 0 : state == MonsterState.Loom ? 1 + 5 * Mathf.Clamp01(since / 0.5f) : state == MonsterState.Stalk ? 2.2f : state == MonsterState.Chase || held || state == MonsterState.Feed ? 5 : 2; glowing = Mathf.MoveTowards(glowing, goal * (0.86f + 0.14f * Mathf.PerlinNoise(Time.time * 11, id)), dt * 9); Glow(glowing, glowing * 0.42f, glowing * 0.12f);
            tick += dt; float every = held ? 0 : still ? 0.05f : state == MonsterState.Chase ? 0.085f : 0.125f; if (tick < every && !fresh) return; float step = Mathf.Min(tick, 0.2f); tick = 0; kink = (Random.value - 0.5f) * (state == MonsterState.Chase ? 0.34f : state == MonsterState.Idle ? 0 : 0.2f); Strike(step);
        }

        private void Strike(float dt)
        {
            MonsterState S = state; bool idle = S == MonsterState.Idle, chase = S == MonsterState.Chase, stun = S == MonsterState.Stunned, grab = Holds, feed = S == MonsterState.Feed, loom = S == MonsterState.Loom, stalk = S == MonsterState.Stalk, search = S is MonsterState.Search or MonsterState.Investigate; float K(float r) => Turn.Ease(dt, r); float run = Mathf.Min(1, vel.magnitude / 4.5f), blow = Blow;
            float off = loom ? Mathf.SmoothStep(0, 1, (since - 0.15f) / 0.45f) : 0, post = idle ? 1 : loom ? 1 - off : 0; hang += (post - hang) * (fresh ? 1 : K(loom ? 22 : 5)); // 1: hanging from the bar, with its feet off the ground
            lean += ((idle ? 0.03f : loom ? 0.25f + 0.25f * off : feed ? 1.05f : chase ? 0.62f : grab ? 0.50f + blow * 0.4f : search ? 0.36f : stun ? 0.8f : stalk ? 0.02f : 0.20f) - lean) * K(S == MonsterState.Maul ? 16 : 7);
            float dip = Mathf.Lerp(feed ? 0.62f : chase ? 0.24f : search ? 0.20f : stun ? 0.5f : grab ? 0.24f : stalk ? 0.02f : 0.12f, 0, hang), breeze = idle || stalk ? Mathf.Sin(clock * 0.7f + sway) * 0.018f : 0; Foot f0 = feet[0], f1 = feet[1];
            Vector3 h = new Vector3(pos.x, Mathf.Lerp((f0.pos.y + f1.pos.y) / 2, pos.y, hang), pos.z) + Q * new Vector3(breeze, 1.26f - dip + 0.24f * hang + (1 - hang) * (Mathf.Sin(f0.t * Mathf.PI) + Mathf.Sin(f1.t * Mathf.PI)) * 0.05f, -0.02f);
            hips.SetPositionAndRotation(h, Q * Turn.XYZ(-lean * 0.35f, kink * 0.5f, breeze + kink * 0.5f)); bone["spine"].localRotation = Turn.XYZ(-lean * 0.35f, -kink, kink * 0.6f); bone["chest"].localRotation = Turn.XYZ(-lean * 0.3f, kink * 0.8f, -kink);

            // The head hangs on one shoulder. When it has noticed you it comes up, and never quite straight.
            bool dead = idle && pose == 0; float want = dead ? 0.52f * drop : idle ? 0.30f * drop : loom ? 0.75f * drop : stalk ? 0.34f * drop : (chase ? 0.25f : 0.45f) * drop + kink * 2; tilt += (want - tilt) * K(loom ? 24 : idle ? 2.2f : 14); Quaternion b = Quaternion.Slerp(bone["chest"].rotation, Q, 0.65f);
            Aim(Neck, dead ? World(new Vector3(0.25f * drop, 0.5f, 1.3f)) : look, b, 1.5f, tilt); jaw += ((loom ? 0.95f * off : feed ? 0.3f + Mathf.Sin(clock * 9) * 0.3f : chase || grab ? 0.72f + kink * 0.5f + blow * 0.35f : stun ? 0.7f : idle || stalk ? 0.10f : 0.24f) - jaw) * K(grab || feed ? 16 : 12); bone["jaw"].localRotation = Turn.X(-jaw);

            Vector3? v = grab ? Victim(target) : null; Vector3 T0 = default;
            for (int i = 0; i < 2; i++)
            {
                float s = i == 1 ? 1 : -1; Foot F = feet[i], O = feet[1 - i]; Vector3 walk = F.pos + Vector3.up * (0.07f + (F.t < 1 ? 0.03f : 0)), loose = World(new Vector3(s * 0.11f, 0.30f, -0.03f)) + Q * new Vector3(breeze * 2, 0, 0); legs[i].Reach(Vector3.Lerp(walk, loose, hang), Q * new Vector3(s * (chase ? 0.7f : 0.25f), 0.1f, 1)); foot[i].rotation = Q * Turn.X(Mathf.Lerp(F.t < 1 ? -Mathf.Sin(F.t * Mathf.PI) * 0.5f : 0, 0.9f, hang)) * Turn.Y(-s * 0.3f);
                float swing = Mathf.Sin((O.t < 1 ? O.t : 0) * Mathf.PI); bool high = ((int)(clock * 3.5f) + i) % 2 == 0; Vector3 T;
                if (grab && Killing.Hands(id, i, out T0)) T = T0; else if (v.HasValue) T = v.Value + Q * new Vector3(s * (0.18f + blow * 0.4f), -0.10f - blow * 0.25f * (i == 0 ? 1 : 0.4f), -0.04f + blow * 0.12f);
                else if (feed) T = look + Q * new Vector3(s * 0.22f, 0.12f + Mathf.Max(0, Mathf.Sin(clock * 4 + i * 2.6f)) * 0.42f, -0.12f);
                else if (chase) T = (look - pos).magnitude < 3.4f ? World(new Vector3(s * 0.26f, 1.55f + kink, 1.12f)) : World(new Vector3(s * (high ? 0.95f : 0.5f), (high ? 2.15f : 1.05f) + kink, high ? 0.45f : 0.75f)); // flung about, as if nothing held them but string
                else if (loom) T = Vector3.Lerp(World(Nailed(s)), World(new Vector3(s * 0.62f, 1.05f, 0.62f)), i == 0 ? Mathf.Clamp01(since / 0.3f) : Mathf.Clamp01((since - 0.3f) / 0.3f)); // one comes off the bar, then the other
                else if (stun) T = World(new Vector3(s * 0.34f, 1.9f + kink, 0.28f));
                else if (idle || stalk) T = World(Nailed(s) + new Vector3(0, breeze * 2 * s, 0));
                else if (search) T = World(new Vector3(s * (0.50f + swing * 0.2f), 1.18f + kink * 0.6f, 0.72f)); // feeling its way
                else T = World(new Vector3(s * 0.52f, 0.86f + kink * 0.5f, 0.12f + swing * 0.35f));
                if (fresh || idle && hang > 0.98f) hand[i] = T; else hand[i] = Vector3.Lerp(hand[i] + vel * dt, T, K(grab ? 22 : chase || loom ? 20 : 11)); arms[i].Reach(hand[i], Q * new Vector3(s * 0.6f, idle || stalk ? -0.9f : chase && high ? 0.2f : 0.5f, -0.75f));
                float curl = idle || stalk ? 0.30f : grab || feed ? 0.8f : loom ? 0.3f - 0.4f * off : 0.14f; for (int j = 0; j < 4; j++) { float c = curl + Mathf.Sin(j * 2.3f + i) * 0.10f + (chase ? kink * 0.6f : 0); finger[i, j * 2].localRotation = Turn.Axis(axis[i], c); finger[i, j * 2 + 1].localRotation = Turn.Axis(axis[i], c * 1.1f); }
            }
        }
    }
}
