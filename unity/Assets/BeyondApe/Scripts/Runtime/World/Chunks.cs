using System.Collections.Generic;
using BeyondApe.Core;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>
    /// The small bits that fly when somebody comes apart. They bounce, roll, leave a mark wherever they hit, float in water, and can be batted around.
    /// Only for show: every device throws its own, and how many depends on the gore setting there.
    /// </summary>
    public sealed class Chunks : MonoBehaviour
    {
        public static Chunks Instance { get; private set; }
        public Mesh[] shapes = new Mesh[0]; public Material material; [Tooltip("How many can lie around at once.")] public int most = 30;

        private sealed class Bit { public GameObject body; public MeshFilter shape; public ProbeLit light; public Vector3 at, vel, axis; public float turn, size, born, still, quiet; public Quaternion rot; public bool on, rests; }
        private readonly List<Bit> bits = new List<Bit>(); private int next; private float heard;
        private const float Radius = 0.017f, Lasts = 45;
        private void Awake() => Instance = this;
        private void OnDestroy() { if (Instance == this) Instance = null; }

        /// <summary>How many there are for one on the usual setting.</summary>
        private static float Share => !Gore.Insides ? 0 : Gore.Level switch { GoreLevel.Tame => 0.3f, GoreLevel.Savage => 2, _ => 1 } * Mathf.Clamp(Gore.Blood, 0, 1.25f);
        private Bit Make() { var g = new GameObject("Chunk"); g.transform.SetParent(transform, false); MeshFilter f = g.AddComponent<MeshFilter>(); MeshRenderer r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = material; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; ProbeLit l = g.AddComponent<ProbeLit>(); l.every = 0.2f; g.SetActive(false); return new Bit { body = g, shape = f, light = l }; }

        /// <summary>Some of them, from one place. way is where they go and how fast.</summary>
        public void Throw(Vector3 at, Vector3 way, float n, float wide)
        {
            if (shapes.Length == 0 || !PhysicsWorld.Instance) return; int k = Gore.Some(n * Share); for (int i = 0; i < k; i++)
            {
                if (bits.Count < most) bits.Add(Make()); if (next >= most) next = 0; if (next >= bits.Count) next = bits.Count - 1; Bit b = bits[next]; for (int j = 0; j < bits.Count && b.on; j++) { Bit o = bits[j]; if (!o.on || o.born < b.born) b = o; } next = (bits.IndexOf(b) + 1) % most;
                b.on = true; b.rests = false; b.still = 0; b.quiet = 0; b.born = Time.time + i * 0.001f; b.at = at + Random.insideUnitSphere * 0.04f; b.vel = way * (0.45f + Random.value * 0.8f) + Random.insideUnitSphere * wide + Vector3.up * (Random.value * 1.2f); b.axis = Random.onUnitSphere; b.turn = 300 + Random.value * 700; b.rot = Random.rotationUniform; b.size = 0.75f + Random.value * 0.75f; b.shape.sharedMesh = shapes[Random.Range(0, shapes.Length)]; b.body.transform.localScale = Vector3.one * b.size; b.body.transform.SetPositionAndRotation(b.at, b.rot); b.body.SetActive(true);
            }
        }
        /// <summary>Somebody cleaned up, or everybody left.</summary>
        public void Clear() { foreach (Bit b in bits) { b.on = false; b.body.SetActive(false); } }

        private void Update()
        {
            float dt = Mathf.Min(0.04f, Time.deltaTime), now = Time.time; if (dt <= 0) return; PhysicsWorld w = PhysicsWorld.Instance; if (!w) return; PlayerRig rig = PlayerRig.Instance; bool soft = Settings.Data.softScares;
            foreach (Bit b in bits)
            {
                if (!b.on) continue; float age = now - b.born; if (soft || age > Lasts) { b.on = false; b.body.SetActive(false); continue; } if (age > Lasts - 1.5f) b.body.transform.localScale = Vector3.one * (b.size * Mathf.Max(0.02f, (Lasts - age) / 1.5f)); if (rig && !rig.held) Bat(b, rig); if (b.rests) continue;
                float top = WaterVolume.Any ? WaterVolume.HeightAt(b.at) : float.NegativeInfinity; bool wet = b.at.y < top; if (wet) { if (b.vel.y < -1.5f && Blood.Instance) Blood.Instance.Cloud(b.at, 0.15f); b.vel *= Mathf.Exp(-dt * 3.5f); b.vel.y += (Mathf.Clamp((top - b.at.y) * 14, 0, 4) - 1.2f * Mathf.Exp(-age)) * dt; b.turn *= Mathf.Exp(-dt * 2); } else b.vel.y -= Weight.Pull * dt;
                Vector3 step = b.vel * dt; float r = Radius * b.size; if (step.sqrMagnitude > 1e-10f && w.Sweep(b.at, r, step, 0, out SweepHit h))
                {
                    b.at += step.normalized * Mathf.Max(0, h.distance - 0.002f); float into = -Vector3.Dot(b.vel, h.normal); Vector3 along = b.vel + h.normal * into; b.vel = along * (into > 0.6f ? 0.62f : Mathf.Exp(-dt * 6)) + h.normal * (into > 0.6f ? into * 0.36f : 0); b.turn = along.magnitude * 1500 / (1 + 8 * b.size); Vector3 roll = Vector3.Cross(h.normal, along); if (roll.sqrMagnitude > 1e-4f) b.axis = roll.normalized;
                    if (into > 1.4f && now > b.quiet) { b.quiet = now + 0.12f; if (Blood.Instance && age < 9) Blood.Instance.Splash(b.at + h.normal * 0.05f, -h.normal, 1, 0.45f + into * 0.05f); if (now > heard) { heard = now + 0.07f; Sound.Play("squish" + Random.Range(0, 3), b.at, Mathf.Min(0.5f, into * 0.07f), 1.35f + Random.value * 0.3f, 0.8f, 9); } }
                }
                else b.at += step; if (b.vel.sqrMagnitude < 0.02f && !wet) { if ((b.still += dt) > 0.25f) b.rests = true; } else b.still = 0; if (b.at.y < -60) { b.on = false; b.body.SetActive(false); continue; }
                b.rot = Quaternion.AngleAxis(b.turn * dt, b.axis) * b.rot; b.body.transform.SetPositionAndRotation(b.at, b.rot);
            }
        }
        /// <summary>A quick hand sends it flying.</summary>
        private static void Bat(Bit b, PlayerRig rig)
        {
            if (Time.time - b.born < 0.3f) return; for (int h = 0; h < 2; h++) { Vector3 v = rig.handVel[h]; if (v.sqrMagnitude < 1 || (rig.hands[h] - b.at).sqrMagnitude > 0.0081f * rig.Size * rig.Size) continue; b.vel = Vector3.ClampMagnitude(v, 8) * 0.9f + Vector3.up * 0.8f; b.turn = 700; b.rests = false; b.still = 0; b.born = Mathf.Max(b.born, Time.time - Lasts + 8); rig.Buzz(h, 0.25f, 0.03f); return; }
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Fresh() => Instance = null;
    }
}
