using BeyondApe.Core;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>The Bather: porcelain. She is only ever seen holding one of five attitudes, never moving between them, until she has you.</summary>
    public sealed class BatherBody : MonsterBody
    {
        protected override MonsterKind Kind => MonsterKind.Bather;
        private struct Attitude { public Vector3 l, r; public float bow, tilt, curl, split; }
        private static readonly Attitude[] Attitudes =
        {
            new Attitude { l = new Vector3(-0.10f, 1.12f, 0.17f), r = new Vector3(0.07f, 1.10f, 0.19f), bow = 0.10f, tilt = 0.10f, curl = 0.35f }, new Attitude { l = new Vector3(-0.42f, 1.10f, 0.10f), r = new Vector3(0.12f, 1.58f, 0.26f), bow = 0.02f, tilt = 0.34f, curl = 0.15f },
            new Attitude { l = new Vector3(-0.22f, 1.40f, 0.44f), r = new Vector3(0.24f, 1.32f, 0.48f), bow = 0.16f, tilt = -0.22f, curl = 0.1f, split = 0.12f }, new Attitude { l = new Vector3(-0.26f, 1.66f, 0.46f), r = new Vector3(0.22f, 1.50f, 0.52f), bow = 0.38f, tilt = 0.18f, curl = 0.45f, split = 0.55f },
            new Attitude { l = new Vector3(-0.17f, 1.0f, 0.5f), r = new Vector3(0.17f, 1.0f, 0.5f), bow = 0.6f, curl = 0.8f, split = 1 },
        };
        private static readonly string[] Neck = { "neck", "head" };
        private readonly Limb[] arms = new Limb[2]; private readonly Vector3[] axis = new Vector3[2], hand = { new Vector3(-0.1f, 1.12f, 0.17f), new Vector3(0.07f, 1.1f, 0.19f) }; private readonly Transform[,] finger = new Transform[2, 8]; private float bow = 0.1f, tilt = 0.1f, curl = 0.3f, split, lunge; private Vector3 step;

        protected override void Awake()
        {
            base.Awake(); for (int i = 0; i < 2; i++) { string n = i == 1 ? "R" : "L"; arms[i] = MakeLimb("up" + n, "fore" + n, "hand" + n, new Vector3(i == 1 ? 0.6f : -0.6f, 0.4f, -0.7f)); axis[i] = CurlAxis(i); for (int j = 0; j < 4; j++) { finger[i, j * 2] = bone[FingerNames[j] + "1" + n]; finger[i, j * 2 + 1] = bone[FingerNames[j] + "2" + n]; } }
        }

        protected override void Animate(float dt)
        {
            bool grab = Holds, feed = state == MonsterState.Feed; if (state == MonsterState.Frozen && !fresh) return; // porcelain
            Attitude P = Attitudes[grab || feed ? 4 : Mathf.Clamp(pose, 0, 4)]; float k = fresh ? 1 : Turn.Ease(dt, grab ? 14 : 20); bow += (P.bow + Blow * 0.45f + (feed ? 0.85f + Mathf.Sin(clock * 6) * 0.1f : 0) - bow) * k; tilt += (P.tilt - tilt) * k; curl += (P.curl - curl) * k; split += (P.split + Blow * 0.5f + (feed ? Mathf.Max(0, Mathf.Sin(clock * 7)) * 0.35f : 0) - split) * (fresh ? 1 : Turn.Ease(dt, 9)); float jitter = state == MonsterState.Stunned ? 1 : 0;
            // Taking someone, she glides the last step, sinks into her gown and bows over them, so her arms reach without stretching.
            Vector3? prey = grab ? Victim(target) : null; lunge += ((prey.HasValue ? 1 : 0) - lunge) * Turn.Ease(dt, 11); if (prey.HasValue) { Vector3 d = prey.Value - pos; d.y = 0; float l = d.magnitude; step = l > 1e-3f ? d * (Mathf.Min(0.6f, Mathf.Max(0, l - 0.62f)) / l) : Vector3.zero; }
            hips.SetPositionAndRotation(World(new Vector3(Mathf.Sin(clock * 37) * 0.012f * jitter, 1.05f - 0.42f * lunge, 0)) + step * lunge, Q * Turn.X(-bow * 0.25f + jitter * 0.3f)); bone["spine"].localRotation = Turn.X(-bow * 0.4f); bone["chest"].localRotation = Turn.X(-bow * 0.35f);
            Aim(Neck, look, Quaternion.Slerp(bone["chest"].rotation, Q, 0.6f), 1.3f, tilt); bone["faceL"].localRotation = Turn.Y(split * 1.25f) * Turn.Z(split * 0.14f); bone["faceR"].localRotation = Turn.Y(-split * 1.25f) * Turn.Z(-split * 0.14f);
            for (int i = 0; i < 2; i++)
            {
                float s = i == 1 ? 1 : -1; hand[i] = Vector3.Lerp(hand[i], i == 1 ? P.r : P.l, k); arms[i].Reach(prey.HasValue && Killing.Hands(id, i, out Vector3 T0) ? T0 : prey.HasValue ? prey.Value + Q * new Vector3(s * 0.13f, -0.05f, -0.2f) : World(hand[i]), Q * new Vector3(s * 0.9f, -0.25f, -0.45f));
                for (int j = 0; j < 4; j++) { finger[i, j * 2].localRotation = Turn.Axis(axis[i], curl * (0.6f + j * 0.25f)); finger[i, j * 2 + 1].localRotation = Turn.Axis(axis[i], curl * (0.7f + j * 0.2f)); }
            }
            float g = 0.25f + split * 7; Glow(g * 0.7f, g * 0.92f, g);
        }
    }
}
