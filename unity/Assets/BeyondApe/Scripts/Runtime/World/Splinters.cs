using System.Collections.Generic;
using BeyondApe.Core;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>
    /// What is left of a door or a crate: planks that tumble away, bounce, and lie around for a while. Only for show, so every device throws its own.
    /// There is a fixed number of them, and the oldest are used again.
    /// </summary>
    public sealed class Splinters : MonoBehaviour
    {
        private const int Most = 28; private const float Lasts = 14;
        private sealed class Bit { public Transform at; public MeshFilter shape; public MeshRenderer look; public Vector3 vel, axis; public float turn, born, still; public bool on, rests; }
        private static Splinters me; private readonly List<Bit> bits = new List<Bit>(); private int next; private float heard; private static readonly int[] Ambient = { Shader.PropertyToID("_AmbientXP"), Shader.PropertyToID("_AmbientXN"), Shader.PropertyToID("_AmbientYP"), Shader.PropertyToID("_AmbientYN"), Shader.PropertyToID("_AmbientZP"), Shader.PropertyToID("_AmbientZN") };
        private readonly Color[] cube = new Color[6]; private MaterialPropertyBlock block;

        /// <summary>Some planks, spread over a surface. across and up are half its size, way is where they go and how fast.</summary>
        public static void Throw(Mesh plank, Material wood, Vector3 at, Vector3 across, Vector3 up, Vector3 way, int n)
        {
            if (!plank || !wood) return; if (!me) me = new GameObject("Splinters").AddComponent<Splinters>(); n = Quality.Some(Quality.Level == 0 ? (n + 1) / 2 : n); for (int i = 0; i < n; i++) me.One(plank, wood, at + across * (Random.value * 2 - 1) + up * (Random.value * 2 - 1), way);
        }
        private void Awake() => block = new MaterialPropertyBlock();
        private void OnDestroy() { if (me == this) me = null; }
        private void One(Mesh plank, Material wood, Vector3 at, Vector3 way)
        {
            Bit b; if (bits.Count < Most) { var g = new GameObject("Plank"); g.transform.SetParent(transform, false); b = new Bit { at = g.transform, shape = g.AddComponent<MeshFilter>(), look = g.AddComponent<MeshRenderer>() }; b.look.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; bits.Add(b); } else { b = bits[next]; next = (next + 1) % Most; }
            b.on = true; b.rests = false; b.still = 0; b.born = Time.time; b.vel = way * (0.5f + Random.value * 0.8f) + Random.insideUnitSphere * 1.6f + Vector3.up * (Random.value * 1.8f); b.axis = Random.onUnitSphere; b.turn = 200 + Random.value * 500; b.shape.sharedMesh = plank; b.look.sharedMaterial = wood; b.at.SetPositionAndRotation(at, Random.rotationUniform); b.at.localScale = new Vector3(0.6f + Random.value * 0.7f, 0.8f + Random.value * 0.5f, 0.35f + Random.value * 0.75f); b.look.enabled = true; Light(b);
        }
        private void Light(Bit b) { Level l = Level.Current; if (!l) return; l.Light(b.at.position + Vector3.up * 0.15f, cube); for (int i = 0; i < 6; i++) block.SetVector(Ambient[i], cube[i]); b.look.SetPropertyBlock(block); }
        private void Update()
        {
            float dt = Mathf.Min(0.04f, Time.deltaTime), now = Time.time; PhysicsWorld w = PhysicsWorld.Instance; foreach (Bit b in bits)
            {
                if (!b.on) continue; float age = now - b.born; if (age > Lasts) { b.on = false; b.look.enabled = false; continue; } if (age > Lasts - 1) { Vector3 s = b.at.localScale; b.at.localScale = s * Mathf.Exp(-dt * 5); } if (b.rests) continue;
                b.vel.y -= Weight.Pull * dt; Vector3 step = b.vel * dt; if (step.sqrMagnitude > 1e-10f && w.Sweep(b.at.position, 0.03f, step, 0, out SweepHit h))
                {
                    b.at.position += step.normalized * Mathf.Max(0, h.distance - 0.002f); float into = -Vector3.Dot(b.vel, h.normal); Vector3 along = b.vel + h.normal * into; b.vel = along * (into > 0.6f ? 0.6f : Mathf.Exp(-dt * 7)) + h.normal * (into > 0.6f ? into * 0.3f : 0); b.turn = b.vel.magnitude * 160;
                    if (h.normal.y > 0.7f && b.vel.magnitude < 0.9f) b.at.rotation = Quaternion.Slerp(b.at.rotation, Quaternion.FromToRotation(b.at.up, b.at.up.y < 0 ? -h.normal : h.normal) * b.at.rotation, Mathf.Min(1, dt * 14)); if (into > 1.6f && now > heard) { heard = now + 0.06f; Sound.Play("slap_wood" + Random.Range(0, 3), b.at.position, Mathf.Min(0.5f, into * 0.07f), 1.2f + Random.value * 0.4f, 1, 14); Light(b); }
                }
                else b.at.position += step; if (b.vel.sqrMagnitude < 0.03f) { if ((b.still += dt) > 0.3f) { b.rests = true; Light(b); } } else b.still = 0; if (b.at.position.y < -60) { b.on = false; b.look.enabled = false; continue; } b.at.rotation = Quaternion.AngleAxis(b.turn * dt, b.axis) * b.at.rotation;
            }
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Clear() => me = null;
    }
}
