using BeyondApe.Core;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>The Lank: far too tall, stands very still, and has one wrong movement every few seconds.</summary>
    public sealed class LankBody : MonsterBody
    {
        protected override MonsterKind Kind => MonsterKind.Lank;
        private static readonly string[] Neck = { "neck1", "neck2", "head" };
        private readonly Limb[] legs = new Limb[2], arms = new Limb[2]; private readonly Vector3[] hand = new Vector3[2], axis = new Vector3[2]; private readonly Transform[] foot = new Transform[2]; private readonly Transform[,] finger = new Transform[2, 8];
        private float lean, crouch, twitch, twitchAt = 4, jaw, sway, tilt;

        protected override void Awake()
        {
            base.Awake();
            for (int i = 0; i < 2; i++)
            {
                string n = i == 1 ? "R" : "L"; legs[i] = MakeLimb("thigh" + n, "shin" + n, "foot" + n, Vector3.forward); arms[i] = MakeLimb("up" + n, "fore" + n, "hand" + n, new Vector3(i == 1 ? 0.6f : -0.6f, 0.5f, -0.6f)); foot[i] = bone["foot" + n]; AddFoot("foot" + n, i); axis[i] = CurlAxis(i);
                for (int j = 0; j < 4; j++) { finger[i, j * 2] = bone[FingerNames[j] + "1" + n]; finger[i, j * 2 + 1] = bone[FingerNames[j] + "2" + n]; }
            }
        }

        protected override void Animate(float dt)
        {
            MonsterState S = state; bool chase = S == MonsterState.Chase, stun = S == MonsterState.Stunned, grab = Holds, feed = S == MonsterState.Feed, reach = S == MonsterState.Reach, stalk = S == MonsterState.Stalk, search = S == MonsterState.Search, loom = S == MonsterState.Loom; float rise = loom ? Mathf.SmoothStep(0, 1, since / 0.9f) : 0; float K(float r) => Turn.Ease(dt, r); float run = Mathf.Min(1, vel.magnitude / 5);
            Walk(dt, 0.24f + run * 0.42f, 0.10f + run * 0.16f, 0.44f - run * 0.24f, 0.35f + run * 0.65f);
            float blow = Blow; float wantLean = loom ? -0.14f : feed ? 1.02f : chase ? 0.5f : grab ? 0.62f + blow * 0.35f : stalk ? 0 : search ? 0.42f : S == MonsterState.Retreat ? 0.1f : reach ? -0.12f : 0.16f; lean += ((stun ? 0.75f + Mathf.Sin(clock * 9) * 0.1f : wantLean) - lean) * K(S == MonsterState.Maul ? 16 : 5);
            crouch += ((loom ? -0.05f : feed ? 0.66f : chase ? 0.17f : search ? 0.26f : stun ? 0.45f : grab ? 0.30f : reach ? -0.02f : stalk ? 0 : 0.08f) - crouch) * K(5); sway += ((stalk ? Mathf.Sin(clock * 0.5f) * 0.10f : 0) - sway) * K(1.5f);
            Foot f0 = feet[0], f1 = feet[1]; float bob = (Mathf.Sin(f0.t * Mathf.PI) + Mathf.Sin(f1.t * Mathf.PI)) * 0.035f * (0.4f + run); Vector3 h = new Vector3(pos.x, (f0.pos.y + f1.pos.y) / 2, pos.z) + Q * new Vector3(sway, 1.36f - crouch - 0.04f + bob, -0.02f); h.x += ((f0.pos.x + f1.pos.x) / 2 - pos.x) * 0.25f; h.z += ((f0.pos.z + f1.pos.z) / 2 - pos.z) * 0.25f;
            float roll = ((f0.t < 1 ? 1 : 0) - (f1.t < 1 ? 1 : 0)) * 0.05f, tw = Mathf.Sin(clock * (1 + run * 7)) * (0.05f + run * 0.12f); hips.SetPositionAndRotation(h, Q * Turn.XYZ(-lean * 0.35f, 0, roll)); bone["spine"].localRotation = Turn.XYZ(-lean * 0.35f, tw, -roll); bone["chest"].localRotation = Turn.XYZ(-lean * 0.3f + Mathf.Sin(clock * 1.1f) * 0.02f, tw * 0.8f, sway * 1.2f);

            if ((twitchAt -= dt) < 0) { twitch = (Random.value < 0.5f ? -1 : 1) * (0.5f + Random.value * 0.5f); twitchAt = 1.6f + Random.value * (chase ? 1 : 5); }
            twitch *= Mathf.Exp(-dt * 7); Quaternion b = Quaternion.Slerp(bone["chest"].rotation, Q, 0.65f); tilt += ((loom ? 0.95f * rise + (since > 0.33f ? 0.12f : 0) + (since > 0.7f ? 0.12f : 0) : 0) - tilt) * K(loom ? 20 : 8);
            if (stun) Aim(Neck, World(new Vector3(Mathf.Sin(clock * 13) * 2, 0.4f, 1)), b, 1.3f, Mathf.Sin(clock * 17) * 0.5f); else Aim(Neck, look, b, 1.45f, (stalk ? 0.42f : 0.08f) * Mathf.Sin(clock * 0.37f) * (1 - rise) + twitch * 0.8f + tilt);
            jaw += ((loom ? 1.05f * Mathf.SmoothStep(0, 1, (since - 0.25f) / 0.8f) : feed ? 0.35f + Mathf.Sin(clock * 9) * 0.35f : chase || grab ? 0.75f + Mathf.Sin(clock * 21) * 0.08f + blow * 0.35f : reach ? 0.5f : stun ? 0.6f : stalk ? 0 : 0.08f) - jaw) * K(grab || feed ? 16 : 5); bone["jaw"].localRotation = Turn.X(-jaw);

            Vector3? v = grab ? Victim(target) : null; Vector3 T0 = default;
            for (int i = 0; i < 2; i++)
            {
                float s = i == 1 ? 1 : -1; Foot F = feet[i], O = feet[1 - i]; legs[i].Reach(F.pos + Vector3.up * (0.075f + (F.t < 1 ? 0.03f : 0)), Q * new Vector3(s * 0.18f, 0.1f, 1)); foot[i].rotation = Q * Turn.X(F.t < 1 ? -Mathf.Sin(F.t * Mathf.PI) * 0.5f : 0);
                float swing = Mathf.Sin((O.t < 1 ? O.t : 0) * Mathf.PI) * (0.3f + run * 0.3f); Vector3 T;
                bool have = grab && Killing.Hands(id, i, out T0); if (have) T = T0; else if (v.HasValue) T = v.Value + Q * new Vector3(s * (0.17f + blow * 0.42f), -0.10f + Mathf.Sin(clock * 30 + i) * 0.008f - blow * 0.28f * (i == 0 ? 1 : 0.4f), -0.04f + blow * 0.12f);
                else if (feed) T = look + Q * new Vector3(s * 0.22f, 0.12f + Mathf.Max(0, Mathf.Sin(clock * 3.4f + i * 2.6f)) * 0.38f, -0.12f);
                else if (reach) T = look + Q * new Vector3(s * 0.24f, Mathf.Sin(clock * 6 + i * 2) * 0.22f - (pose != 0 ? 0 : 0.25f), 0);
                else if (chase) T = World(new Vector3(s * (0.36f - 0.1f * Mathf.Sin(clock * 8)), 1.42f + Mathf.Sin(clock * 8.5f + i * Mathf.PI) * 0.26f, (look - pos).magnitude < 4 ? 1.15f : 0.62f + swing * 0.4f));
                else if (stun) T = World(new Vector3(s * 0.32f, 1.9f + Mathf.Sin(clock * 19 + i) * 0.12f, 0.28f));
                else if (search) T = World(new Vector3(s * 0.52f, 0.32f + Mathf.Max(0, Mathf.Sin(clock * 2.6f + i * Mathf.PI)) * 0.35f, 0.5f - Mathf.Sin(clock * 2.6f + i * Mathf.PI) * 0.25f));
                else if (loom) T = World(new Vector3(s * (0.34f + 0.30f * rise), 0.66f + 0.10f * rise, 0.10f + 0.16f * rise)); // the arms come away from the body, and the fingers open
                else if (stalk) T = World(new Vector3(s * 0.30f, 0.74f + (i == 1 ? 0.62f : 0) * Mathf.Max(0, Mathf.Sin(clock * 0.6f)), i == 1 ? 0.36f : 0.02f));
                else T = World(new Vector3(s * 0.34f, 0.70f, -0.05f + swing - Mathf.Sin(clock * 0.9f + i) * 0.03f));
                if (fresh) hand[i] = T; else hand[i] = Vector3.Lerp(hand[i] + vel * dt, T, K(grab ? 22 : chase || reach ? 12 : 6)); arms[i].Reach(hand[i], Q * new Vector3(s * 0.8f, chase || reach ? 0.7f : 0.05f, -0.75f));
                float curl = loom ? 0.42f - 0.5f * rise : grab || feed ? 0.75f : chase || reach ? 0.22f + Mathf.Sin(clock * 9 + i) * 0.18f : 0.42f; for (int j = 0; j < 4; j++) { float c = curl + Mathf.Sin(clock * 3 + j * 1.3f) * 0.05f; finger[i, j * 2].localRotation = Turn.Axis(axis[i], c); finger[i, j * 2 + 1].localRotation = Turn.Axis(axis[i], c * 1.1f); }
            }
            float g = loom ? 2.6f + 4.4f * rise : chase || grab || feed ? 5 : stalk ? 2.6f : 1.2f; Glow(g, g * 0.86f, g * 0.55f);
        }
    }
}
