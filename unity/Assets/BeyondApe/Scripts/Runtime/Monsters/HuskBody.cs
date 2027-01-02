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
        private readonly Limb[] legs = new Limb[2]; private readonly Arm[] arms = new Arm[2]; private readonly Transform[] foot = new Transform[2]; private readonly Vector3[] want = new Vector3[2]; private readonly float[] bend = new float[2];
        private Spring hang, lean, dip, jaw, tilt, kink; private float tick, glowing, sway, drop_, leanTo, dipTo, jawTo, tiltTo, kinkTo;
        /// <summary>The arms out along the bar, and how far the wrists hang: what every scarecrow in the field looks like.</summary>
        private static Vector3 Nailed(float s) => new Vector3(s * 1.22f, 2.08f, 0.05f);

        protected override void Awake()
        {
            base.Awake(); sway = Random.value * 6; drop_ = Random.value < 0.5f ? -1 : 1; for (int i = 0; i < 2; i++) { string n = i == 1 ? "R" : "L"; legs[i] = MakeLimb("thigh" + n, "shin" + n, "foot" + n, Vector3.forward); arms[i] = MakeArm(i, new Vector3(i == 1 ? 0.6f : -0.6f, 0.5f, -0.6f)); foot[i] = bone["foot" + n]; AddFoot("foot" + n, i); }
        }

        protected override void Animate(float dt)
        {
            MonsterState S = state; bool idle = S == MonsterState.Idle, chase = S == MonsterState.Chase, stun = S == MonsterState.Stunned, grab = Holds, feed = S == MonsterState.Feed, loom = S == MonsterState.Loom, stalk = S == MonsterState.Stalk, still = idle || stalk; float run = Mathf.Min(1, vel.magnitude / 4.5f), blow = Blow; if (fresh) { hang.Put(idle ? 1 : 0); tick = 9; } Walk(dt, 0.36f + run * 0.16f, 0.17f + run * 0.06f, chase ? 0.18f : 0.34f, chase ? 0.9f : 0.4f);
            float goal = idle ? pose != 0 ? 0.25f : 0 : loom ? 1 + 5 * Mathf.Clamp01(since / 0.5f) : stalk ? 2.2f : chase || grab || feed ? 5 : 2; glowing = Mathf.MoveTowards(glowing, goal * (0.86f + 0.14f * Mathf.PerlinNoise(Time.time * 11, id)), dt * 9); Glow(glowing, glowing * 0.42f, glowing * 0.12f);
            // Its feet walk like anybody's. Everything above them is thrown into a new pose a few times a second, all at once, and rattles there until the next pull on the strings.
            tick += dt; if (tick >= (grab || still ? 0 : chase ? 0.15f : 0.24f)) { tick = 0; Pull(); } float off = loom ? Mathf.SmoothStep(0, 1, (since - 0.15f) / 0.45f) : 0, hz = still ? 0.9f : grab ? 4 : 5.2f, damp = still ? 0.8f : grab ? 0.6f : 0.34f, breeze = still ? Mathf.Sin(clock * 0.7f + sway) * 0.018f : 0;
            float H = Mathf.Clamp(hang.To(idle ? 1 : loom ? 1 - off : 0, loom ? 3 : 1.2f, 0.7f, dt), -0.05f, 1), L = lean.To(leanTo + blow * 0.45f, hz, damp, dt) + push.x * 0.6f * (1 - H), D = dip.To(dipTo, hz, damp, dt) * (1 - H), K = kink.To(kinkTo, hz, damp, dt), roll = gait * 0.07f * (1 - H) + bank.x * 0.5f; Foot f0 = feet[0], f1 = feet[1]; Vector3 h = Vector3.Lerp(Hips(1.29f - D, -0.02f - L * 0.10f, 0.05f, 0.05f), pos + Q * new Vector3(breeze, 1.50f, -0.02f), H);
            hips.SetPositionAndRotation(h, Qh * Turn.XYZ(-L * 0.35f, K * 0.5f - gait * 0.10f, breeze + K * 0.5f + roll)); bone["spine"].localRotation = Turn.XYZ(-L * 0.35f, -K - twist * 0.5f, K * 0.6f - roll); bone["chest"].localRotation = Turn.XYZ(-L * 0.3f, K * 0.8f - twist * 0.5f, -K);

            // The head hangs on one shoulder. When it has noticed you it comes up, and never quite straight.
            bool dead = idle && pose == 0; Quaternion b = Quaternion.Slerp(bone["chest"].rotation, Q, 0.65f); Aim(Neck, dead ? World(new Vector3(0.25f * drop_, 0.5f, 1.3f)) : idle ? gaze : look, b, 1.5f, tilt.To(tiltTo, loom ? 4.4f : idle ? 0.5f : 4, still ? 0.8f : 0.26f, dt)); bone["jaw"].localRotation = Turn.X(-Mathf.Max(0, jaw.To(loom ? 0.95f * off : feed ? 0.3f + Mathf.Sin(clock * 9) * 0.3f : jawTo + blow * 0.35f, 4, 0.36f, dt)));

            Vector3? v = grab ? Victim(target) : null;
            for (int i = 0; i < 2; i++)
            {
                Arm A = arms[i]; float s = A.S; Foot F = feet[i]; Vector3 walk = Ankle(F, 0.07f, 0.15f, out Quaternion lie), loose = World(new Vector3(s * 0.11f, 0.30f, -0.03f)) + Q * new Vector3(breeze * 2, 0, 0); legs[i].Reach(Vector3.Lerp(walk, loose, H), Q * new Vector3(s * (chase ? 0.7f : 0.25f), 0.1f, 1)); foot[i].rotation = Quaternion.Slerp(lie, Q * Turn.X(0.9f) * Turn.Y(-s * 0.3f), H);
                Vector3 T; float z = hz, d = damp; if (grab && Killing.Hands(id, i, out T)) { z = 7; d = 0.8f; } else if (v.HasValue) { T = v.Value + Q * new Vector3(s * (0.18f + blow * 0.4f), -0.10f - blow * 0.25f * (i == 0 ? 1 : 0.4f), -0.04f + blow * 0.12f); z = 6; }
                else if (feed) { T = look + Q * new Vector3(s * 0.22f, 0.12f + Mathf.Max(0, Mathf.Sin(clock * 4 + i * 2.6f)) * 0.42f, -0.12f); z = 4; } else if (loom) { T = Vector3.Lerp(World(Nailed(s)), World(new Vector3(s * 0.62f, 1.05f, 0.62f)), i == 0 ? Mathf.Clamp01(since / 0.16f) : Mathf.Clamp01((since - 0.3f) / 0.16f)); z = 3.2f; d = 0.3f; } // one is torn off the bar, then the other, and they swing
                else T = World(still ? Nailed(s) + new Vector3(0, breeze * 2 * s, 0) : want[i]);
                Swing(A, T, new Vector3(s * 0.6f, still ? -0.9f : chase && want[i].y > 1.8f ? 0.2f : 0.5f, -0.75f), z, d, dt, still ? 0.3f : 1.3f); Fingers(A, still ? 0.30f : grab || feed ? 0.8f : loom ? 0.3f - 0.4f * off : bend[i], chase ? 0.25f : 0.05f, dt);
            }
        }

        /// <summary>The next pose.</summary>
        private void Pull()
        {
            MonsterState S = state; bool idle = S == MonsterState.Idle, chase = S == MonsterState.Chase, stun = S == MonsterState.Stunned, grab = Holds, feed = S == MonsterState.Feed, loom = S == MonsterState.Loom, stalk = S == MonsterState.Stalk, search = S is MonsterState.Search or MonsterState.Investigate; float off = loom ? Mathf.SmoothStep(0, 1, (since - 0.15f) / 0.45f) : 0; kinkTo = grab || idle || stalk ? 0 : (Random.value - 0.5f) * (chase ? 0.46f : 0.30f);
            leanTo = idle ? 0.03f : loom ? 0.25f + 0.25f * off : feed ? 1.05f : chase ? 0.58f + kinkTo * 0.3f : grab ? 0.50f : search ? 0.36f : stun ? 0.8f : stalk ? 0.02f : 0.20f; dipTo = feed ? 0.62f : chase ? 0.12f + Random.value * 0.1f : search ? 0.14f : stun ? 0.5f : grab ? 0.24f : stalk ? 0.02f : 0.06f; jawTo = chase || grab ? 0.72f + kinkTo * 0.5f : stun ? 0.7f : idle || stalk ? 0.10f : 0.24f;
            tiltTo = idle && pose == 0 ? 0.52f * drop_ : idle ? 0.30f * drop_ : loom ? 0.75f * drop_ : stalk ? 0.34f * drop_ : (chase ? 0.25f : 0.45f) * drop_ + kinkTo * 2.4f; for (int i = 0; i < 2; i++)
            {
                float s = i == 1 ? 1 : -1, k = (Random.value - 0.5f) * 0.3f; bool high = gait * s > 0; bend[i] = 0.14f + Random.value * 0.2f;
                want[i] = chase ? (look - pos).magnitude < 3.4f ? new Vector3(s * (0.26f + k * 0.5f), 1.50f + k, 1.16f) : new Vector3(s * (high ? 0.95f : 0.5f), (high ? 2.10f : 1.05f) + k, high ? 0.45f : 0.75f) : stun ? new Vector3(s * 0.34f, 1.9f + k, 0.28f) : search ? new Vector3(s * (0.50f + k * 0.5f), 1.18f + k * 0.8f, 0.72f) : new Vector3(s * 0.52f, 0.86f + k * 0.5f, 0.12f + s * gait * 0.35f); // flung about, as if nothing held them but string
            }
        }
    }
}
