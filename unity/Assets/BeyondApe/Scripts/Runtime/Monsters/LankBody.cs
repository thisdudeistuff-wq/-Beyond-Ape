using BeyondApe.Core;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>The Lank: far too tall, stands very still, and has one wrong movement every few seconds.</summary>
    public sealed class LankBody : MonsterBody
    {
        protected override MonsterKind Kind => MonsterKind.Lank;
        private static readonly string[] Neck = { "neck1", "neck2", "head" };
        private readonly Limb[] legs = new Limb[2]; private readonly Arm[] arms = new Arm[2]; private readonly Transform[] foot = new Transform[2]; private Spring lean, crouch, jaw, tilt, sway; private float twitchAt = 4, claw;

        protected override void Awake()
        {
            base.Awake(); for (int i = 0; i < 2; i++) { string n = i == 1 ? "R" : "L"; legs[i] = MakeLimb("thigh" + n, "shin" + n, "foot" + n, Vector3.forward); arms[i] = MakeArm(i, new Vector3(i == 1 ? 0.6f : -0.6f, 0.5f, -0.6f)); foot[i] = bone["foot" + n]; AddFoot("foot" + n, i); }
        }

        protected override void Animate(float dt)
        {
            MonsterState S = state; bool chase = S == MonsterState.Chase, stun = S == MonsterState.Stunned, grab = Holds, feed = S == MonsterState.Feed, reach = S == MonsterState.Reach, stalk = S == MonsterState.Stalk, search = S == MonsterState.Search, loom = S == MonsterState.Loom; float rise = loom ? Mathf.SmoothStep(0, 1, since / 0.9f) : 0, run = Mathf.Min(1, vel.magnitude / 5), blow = Blow; if (fresh) { lean.Put(0.1f); crouch.Put(0.08f); jaw.Put(0); tilt.Put(0); sway.Put(0); }
            Walk(dt, 0.26f + run * 0.50f, 0.11f + run * 0.19f, 0.52f - run * 0.29f, 0.35f + run * 0.65f);
            // Every move of the back is a swing with a weight on the end of it. Standing in the dark it does not breathe; after a hunt its whole chest heaves.
            float L = lean.To(loom ? -0.14f : feed ? 1.02f : chase ? 0.46f : grab ? 0.62f + blow * 0.42f : stalk ? 0 : search ? 0.44f + 0.10f * Mathf.Sin(clock * 1.3f) : S == MonsterState.Retreat ? 0.1f : reach ? -0.12f : stun ? 0.78f : 0.16f, S == MonsterState.Maul ? 4.4f : grab ? 3 : chase ? 1.9f : 1.15f, 0.5f, dt) + push.x + (stun ? Mathf.Sin(clock * 9) * 0.1f : 0);
            float C = crouch.To(loom ? -0.05f : feed ? 0.66f : chase ? 0.10f : search ? 0.30f : stun ? 0.45f : grab ? 0.30f : reach ? -0.02f : stalk ? 0 : 0.01f, grab ? 3 : 1.5f, 0.55f, dt), sw = sway.To(stalk ? Mathf.Sin(clock * 0.5f) * 0.10f : 0, 0.5f, 0.8f, dt), air = (stalk ? 0 : 0.012f + tired * 0.034f) * breath, roll = gait * (0.055f + run * 0.03f) + bank.x * 0.5f, hip = gait * (0.07f + run * 0.11f), t = twist * 0.5f;
            hips.SetPositionAndRotation(Hips(1.345f - C, -0.02f - L * 0.13f, 0.045f + run * 0.02f, 0.030f + run * 0.05f) + Q * new Vector3(sw, 0, 0), Qh * Turn.XYZ(-L * 0.35f, -hip, roll)); bone["spine"].localRotation = Turn.XYZ(-L * 0.35f - air * 0.5f, hip * 0.9f - t, -roll * 0.8f + bank.x * 0.25f); bone["chest"].localRotation = Turn.XYZ(-L * 0.3f + air, hip * 0.9f - t, -roll * 0.5f + sw * 1.2f + bank.x * 0.25f);

            if ((twitchAt -= dt) < 0) { tilt.v += (Random.value < 0.5f ? -1 : 1) * (9 + Random.value * 12); twitchAt = 1.6f + Random.value * (chase ? 1 : 5); } // the one wrong movement: the head is thrown to a side, and swings back
            Quaternion b = Quaternion.Slerp(bone["chest"].rotation, Q, 0.65f); float T1 = tilt.To(loom ? 0.95f * rise + (since > 0.33f ? 0.12f : 0) + (since > 0.7f ? 0.12f : 0) : (stalk ? 0.42f : 0.08f) * Mathf.Sin(clock * 0.37f) - gait * 0.03f, loom ? 3.6f : 2.6f, 0.30f, dt);
            if (stun) Aim(Neck, World(new Vector3(Mathf.Sin(clock * 13) * 2, 0.4f, 1)), b, 1.3f, Mathf.Sin(clock * 17) * 0.5f); else if (search) Aim(Neck, Vector3.Lerp(gaze, World(new Vector3(Mathf.Sin(clock * 1.1f) * 1.6f, 0.2f, 1.5f)), 0.6f), b, 1.45f, T1); else Aim(Neck, gaze, b, 1.45f, T1);
            float J = jaw.To(loom ? 1.05f * Mathf.SmoothStep(0, 1, (since - 0.25f) / 0.8f) : feed ? 0.35f + Mathf.Sin(clock * 9) * 0.35f : chase || grab ? 0.72f + Mathf.Sin(clock * 21) * 0.08f + blow * 0.4f : reach ? 0.5f : stun ? 0.6f : stalk ? 0 : 0.06f + tired * 0.3f + breath * tired * 0.12f, grab || feed ? 5 : 2, 0.45f, dt); bone["jaw"].localRotation = Turn.X(-Mathf.Max(0, J));

            Vector3? v = grab ? Victim(target) : null; float near = (look - pos).magnitude; if (chase) claw += dt * (near < 4 ? 10 : 6.5f);
            for (int i = 0; i < 2; i++)
            {
                Arm A = arms[i]; float s = A.S, fore = s * gait; Foot F = feet[i]; legs[i].Reach(Ankle(F, 0.075f, 0.17f, out Quaternion lie), Q * new Vector3(s * (0.18f + C * 0.5f), 0.1f, 1)); foot[i].rotation = lie; Vector3 T, pole = new Vector3(s * 0.8f, chase && near < 4 || reach ? 0.7f : chase ? -0.5f : 0.05f, -0.75f); float hz = 2, damp = 0.5f, loose = 1; // fore: the arm swings against the leg on its own side
                if (grab && Killing.Hands(id, i, out T)) { hz = 7; damp = 0.8f; } else if (v.HasValue) { T = v.Value + Q * new Vector3(s * (0.17f + blow * 0.42f), -0.10f + Mathf.Sin(clock * 30 + i) * 0.008f - blow * 0.28f * (i == 0 ? 1 : 0.4f), -0.04f + blow * 0.12f); hz = 6; damp = 0.6f; }
                else if (feed) { T = look + Q * new Vector3(s * 0.22f, 0.12f + Mathf.Max(0, Mathf.Sin(clock * 3.4f + i * 2.6f)) * 0.38f, -0.12f); hz = 4; }
                else if (reach) { T = look + Q * new Vector3(s * 0.24f, Mathf.Sin(clock * 6 + i * 2) * 0.22f - (pose != 0 ? 0 : 0.25f), 0); hz = 3.4f; }
                else if (chase) { float c = Mathf.Sin(claw + i * Mathf.PI), up = Mathf.Max(0, c); T = near < 4 ? World(new Vector3(s * (0.34f - 0.18f * up), 1.36f + up * 0.52f, 1.22f - up * 0.46f)) : World(new Vector3(s * (0.38f - 0.08f * fore), 0.80f + 0.56f * Mathf.Max(0, fore) + 0.08f * Mathf.Max(0, -fore), 0.26f + 0.66f * fore)); hz = near < 4 ? 3.6f : 2.8f; damp = 0.45f; } // close to you they are raised, and come down, one after the other
                else if (stun) { T = World(new Vector3(s * 0.32f, 1.9f + Mathf.Sin(clock * 19 + i) * 0.12f, 0.28f)); hz = 4; }
                else if (search) { float c = Mathf.Sin(clock * 2.1f + i * Mathf.PI); T = World(new Vector3(s * (0.50f + 0.10f * c), 0.29f + Mathf.Max(0, c) * 0.30f, 0.66f - c * 0.26f)); hz = 2.6f; damp = 0.6f; } // it feels along the floor, hand after hand
                else if (loom) { T = World(new Vector3(s * (0.34f + 0.34f * rise), 0.66f + 0.14f * rise, 0.10f + 0.20f * rise)); hz = 1.6f; damp = 0.7f; } // the arms come away from the body, and the fingers open
                else if (stalk) { T = World(new Vector3(s * 0.30f, 0.74f + (i == 1 ? 0.62f : 0) * Mathf.Max(0, Mathf.Sin(clock * 0.6f)), i == 1 ? 0.36f : 0.02f)); hz = 1.2f; damp = 0.9f; loose = 0.4f; }
                else { T = World(new Vector3(s * (0.34f + Mathf.Abs(gait) * 0.03f), 0.68f + Mathf.Abs(fore) * 0.05f + breath * 0.008f, -0.04f + fore * (0.30f + run * 0.25f))); hz = 1.35f; damp = 0.28f; } // they only hang there, and every step sets them swinging
                Swing(A, T, pole, hz, damp, dt, loose); Fingers(A, loom ? 0.42f - 0.62f * rise : grab || feed ? 0.75f : chase ? 0.12f + 0.45f * Mathf.Max(0, Mathf.Sin(claw + i * Mathf.PI)) : reach ? 0.20f : search ? 0.05f : 0.40f, chase || reach ? 0.5f : stalk ? 0 : 0.12f, dt);
            }
            float g = loom ? 2.6f + 4.4f * rise : chase || grab || feed ? 5 : stalk ? 2.6f : 1.2f; Glow(g, g * 0.86f, g * 0.55f);
        }
    }
}
