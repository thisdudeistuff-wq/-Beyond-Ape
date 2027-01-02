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
        private readonly Arm[] arms = new Arm[2]; private Spring bow, tilt, split, lunge; private float curl = 0.3f, snap, snapAt; private Vector3 glide;

        protected override void Awake()
        {
            base.Awake(); for (int i = 0; i < 2; i++) arms[i] = MakeArm(i, new Vector3(i == 1 ? 0.6f : -0.6f, 0.4f, -0.7f));
        }

        protected override void Animate(float dt)
        {
            bool grab = Holds, feed = state == MonsterState.Feed; if (state == MonsterState.Frozen && !fresh) return; // porcelain
            Attitude P = Attitudes[grab || feed ? 4 : Mathf.Clamp(pose, 0, 4)]; if (fresh) { bow.Put(P.bow); tilt.Put(P.tilt); split.Put(P.split); lunge.Put(0); curl = P.curl; } curl += (P.curl - curl) * Turn.Ease(dt, 20); float jitter = state == MonsterState.Stunned ? 1 : 0;
            // Fired clay does not bend. While she has you she moves in small hard clicks, each one a little past where it should be.
            if (grab && (snapAt -= dt) < 0) { snapAt = 0.10f + Random.value * 0.34f; snap = (Random.value - 0.5f) * 0.7f; tilt.v += (snap - tilt.x) * 22; Sound.Play("tick", bone["head"].position, 0.25f, 0.8f + Random.value * 0.3f, 0.8f, 7); } float B = bow.To(P.bow + Blow * 0.5f + (feed ? 0.85f + Mathf.Sin(clock * 6) * 0.1f : 0), grab ? 3.6f : 4.5f, grab ? 0.42f : 0.8f, dt), TL = tilt.To(grab ? snap : P.tilt, grab ? 5 : 4.5f, grab ? 0.3f : 0.8f, dt), SP = Mathf.Max(0, split.To(P.split + Blow * 0.5f + (feed ? Mathf.Max(0, Mathf.Sin(clock * 7)) * 0.35f : 0), 2.8f, 0.4f, dt));
            // Taking someone, she glides the last step, sinks into her gown and bows over them, so her arms reach without stretching.
            Vector3? prey = grab ? Victim(target) : null; float G = lunge.To(prey.HasValue ? 1 : 0, 2.2f, 0.62f, dt); if (prey.HasValue) { Vector3 d = prey.Value - pos; d.y = 0; float l = d.magnitude; glide = l > 1e-3f ? d * (Mathf.Min(0.6f, Mathf.Max(0, l - 0.62f)) / l) : Vector3.zero; }
            hips.SetPositionAndRotation(World(new Vector3(Mathf.Sin(clock * 37) * 0.012f * jitter, 1.05f - 0.42f * G, 0)) + glide * G, Q * Turn.XYZ(-B * 0.25f + jitter * 0.3f, 0, TL * 0.08f)); bone["spine"].localRotation = Turn.XYZ(-B * 0.4f, TL * 0.10f, -TL * 0.06f); bone["chest"].localRotation = Turn.XYZ(-B * 0.35f, TL * 0.12f, -TL * 0.10f);
            Aim(Neck, look, Quaternion.Slerp(bone["chest"].rotation, Q, 0.6f), 1.3f, TL); bone["faceL"].localRotation = Turn.Y(SP * 1.25f) * Turn.Z(SP * 0.14f); bone["faceR"].localRotation = Turn.Y(-SP * 1.25f) * Turn.Z(-SP * 0.14f);
            for (int i = 0; i < 2; i++)
            {
                Arm A = arms[i]; float s = A.S; bool have = Killing.Hands(id, i, out Vector3 T) && prey.HasValue; if (!have) T = prey.HasValue ? prey.Value + Q * new Vector3(s * 0.13f, -0.05f, -0.2f) : World(i == 1 ? P.r : P.l); Swing(A, T, new Vector3(s * 0.9f, -0.25f, -0.45f), prey.HasValue ? 6 : 5, prey.HasValue ? 0.62f : 0.9f, dt, prey.HasValue ? 0.5f : 0);
                for (int j = 0; j < 4; j++) { A.finger[j * 2].localRotation = Turn.Axis(A.axis, curl * (0.6f + j * 0.25f)); A.finger[j * 2 + 1].localRotation = Turn.Axis(A.axis, curl * (0.7f + j * 0.2f)); }
            }
            float g = 0.25f + SP * 7; Glow(g * 0.7f, g * 0.92f, g);
        }
    }
}
