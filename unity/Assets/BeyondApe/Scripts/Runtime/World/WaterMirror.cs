using System;
using System.Collections;
using UnityEngine;
using BeyondApe.Core;
using UnityEngine.Rendering;

namespace BeyondApe
{
    /// <summary>
    /// What the water of a map reflects. For every bit of water you see, the shader sends a ray up into the room and follows it until it meets something: a wall, a column,
    /// the ceiling, or one of the apes and monsters near you. Headsets have no ray tracing hardware, so it is done the cheap way: the map comes with a small box of numbers that says
    /// how far it is from any point to the nearest wall, and a ray can jump that far in one go. What a wall looks like where the ray meets it comes from a picture taken over the middle
    /// of each pool when the map opens.
    /// </summary>
    public sealed class WaterMirror : MonoBehaviour
    {
        [Tooltip("How far it is to the nearest wall, for every spot near the water. Made by tools/unity/echo.py.")] public TextAsset rooms;
        [Tooltip("Every sheet of water in this map.")] public Renderer[] sheets = new Renderer[0];

        private const int Most = 12; private const uint Mark = 0x4f484345;
        /// <summary>How many jumps a ray may take, and how many bodies it is tested against: Quest 2, Quest 3 and 3S, PC.</summary>
        private static readonly int[] Jumps = { 8, 14, 28 }, Seen = { 3, 6, Most };
        private static readonly int Map = Shader.PropertyToID("_EchoMap"), Low = Shader.PropertyToID("_EchoLow"), Size = Shader.PropertyToID("_EchoSize"), Bodies = Shader.PropertyToID("_EchoBody"), Tones = Shader.PropertyToID("_EchoTone"), Count = Shader.PropertyToID("_EchoCount"), View = Shader.PropertyToID("_PoolView"), ViewHdr = Shader.PropertyToID("_PoolView_HDR"), From = Shader.PropertyToID("_PoolAt");
        private readonly Vector4[] at = new Vector4[Most], tone = new Vector4[Most]; private readonly Color[] cube = new Color[6]; private Texture3D field; private ReflectionProbe[] eyes; private MaterialPropertyBlock block; private int n;

        private void OnEnable()
        {
            if (!rooms || field) return; byte[] b = rooms.bytes; if (b.Length < 36 || BitConverter.ToUInt32(b, 0) != Mark) return; int x = BitConverter.ToInt32(b, 4), y = BitConverter.ToInt32(b, 8), z = BitConverter.ToInt32(b, 12); float step = BitConverter.ToSingle(b, 16); if (b.Length != 36 + x * y * z) return;
            field = new Texture3D(x, y, z, TextureFormat.R8, false) { name = "Distance to the walls", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave }; field.SetPixelData(b, 0, 36); field.Apply(false, true);
            Shader.SetGlobalTexture(Map, field); Shader.SetGlobalVector(Low, new Vector4(BitConverter.ToSingle(b, 20), BitConverter.ToSingle(b, 24), BitConverter.ToSingle(b, 28), BitConverter.ToSingle(b, 32))); Shader.SetGlobalVector(Size, new Vector4(1 / (x * step), 1 / (y * step), 1 / (z * step), step));
        }
        private void OnDisable() => Level.ShowAll = false;
        private void OnDestroy() { if (field) Destroy(field); Shader.SetGlobalVector(Count, Vector4.zero); }

        /// <summary>Take the pictures. Called once, while the loading screen is still up.</summary>
        public void Take() { if (field && isActiveAndEnabled) StartCoroutine(Taking()); }
        private IEnumerator Taking()
        {
            block ??= new MaterialPropertyBlock(); eyes ??= new ReflectionProbe[sheets.Length]; Level.ShowAll = true; int wide = Quality.Level == 0 ? 128 : 256;
            for (int i = 0; i < sheets.Length; i++)
            {
                if (!sheets[i]) continue; Bounds b = sheets[i].bounds; Vector3 p = Open(b);
                if (!eyes[i])
                {
                    var g = new GameObject("Seen from " + sheets[i].name) { layer = gameObject.layer }; g.transform.SetParent(transform, false); ReflectionProbe e = eyes[i] = g.AddComponent<ReflectionProbe>(); e.mode = ReflectionProbeMode.Realtime; e.refreshMode = ReflectionProbeRefreshMode.ViaScripting; e.timeSlicingMode = ReflectionProbeTimeSlicingMode.NoTimeSlicing;
                    e.importance = 0; e.size = Vector3.one * 0.01f; e.hdr = true; e.resolution = wide; e.nearClipPlane = 0.05f; e.farClipPlane = 90; e.shadowDistance = 0; e.clearFlags = ReflectionProbeClearFlags.SolidColor; e.backgroundColor = Color.black; e.cullingMask = 1 | 1 << Layers.World | 1 << Layers.SeeThrough; // walls and lamps, not the water itself
                }
                eyes[i].transform.position = p; yield return null; int id = eyes[i].RenderProbe(); for (int k = 0; k < 40 && !eyes[i].IsFinishedRendering(id); k++) yield return null; yield return null;
                if (!eyes[i].texture) continue; sheets[i].GetPropertyBlock(block); block.SetTexture(View, eyes[i].texture); block.SetVector(ViewHdr, eyes[i].textureHDRDecodeValues); block.SetVector(From, new Vector4(p.x, p.y, p.z, 1)); sheets[i].SetPropertyBlock(block);
            }
            Level.ShowAll = false;
        }
        /// <summary>A spot over the pool with nothing in the way: the one of a few that is furthest from any wall.</summary>
        private static Vector3 Open(Bounds b)
        {
            Vector3 best = b.center + Vector3.up * 1.3f; float most = -1; if (!PhysicsWorld.Instance) return best;
            for (int i = 0; i < 9; i++) { Vector3 p = b.center + new Vector3((i % 3 - 1) * b.extents.x * 0.35f, 1.3f, (i / 3 - 1) * b.extents.z * 0.35f); float near = 6; for (int k = 0; k < 8; k++) { Vector3 d = Quaternion.Euler(0, k * 45, 0) * Vector3.forward; if (PhysicsWorld.Instance.Sweep(p, 0, d * 6, 0, out SweepHit h)) near = Mathf.Min(near, h.distance); } near -= i == 4 ? 0 : 0.2f; if (near > most) { most = near; best = p; } }
            return best;
        }

        private void LateUpdate()
        {
            if (!field) return; int q = Mathf.Clamp(Quality.Level, 0, 2); n = 0; Vector3 eye = PlayerRig.Instance ? PlayerRig.Instance.Head : Vector3.zero; bool near = false; foreach (Renderer r in sheets) near |= r && r.isVisible;
            if (near)
            {
                foreach (NetPlayer p in NetPlayer.All) if (p && p.Seen) { float s = p.Form?.size ?? 1; Color fur = p.body.Tone; Body(p.Shown.head + Vector3.down * (0.40f * s), 0.24f * s, fur, eye, Seen[q]); Body(p.Shown.head, 0.155f * s, fur, eye, Seen[q]); if (q == 2) { Body(p.Shown.left, 0.07f * s, fur * 0.7f, eye, Most); Body(p.Shown.right, 0.07f * s, fur * 0.7f, eye, Most); } }
                foreach (MonsterActor m in MonsterActor.All) if (m && m.Body) { Vector3 p = m.transform.position; Body(p + Vector3.up * 1.5f, 0.34f, new Color(0.10f, 0.09f, 0.08f), eye, Seen[q]); Body(p + Vector3.up * 0.85f, 0.30f, new Color(0.10f, 0.09f, 0.08f), eye, Seen[q]); }
            }
            Shader.SetGlobalVectorArray(Bodies, at); Shader.SetGlobalVectorArray(Tones, tone); Shader.SetGlobalVector(Count, new Vector4(n, Jumps[q], q == 0 ? 0.06f : q == 1 ? 0.035f : 0.02f, 0));
        }
        /// <summary>One more round thing for the rays to meet. When there are too many, the nearest to you stay.</summary>
        private void Body(Vector3 p, float r, Color c, Vector3 eye, int most)
        {
            int k = n; if (n >= most) { k = 0; for (int i = 1; i < n; i++) if (Off(at[i], eye) > Off(at[k], eye)) k = i; if ((p - eye).sqrMagnitude >= Off(at[k], eye)) return; } else n++;
            float lit = 0.4f; if (Level.Current && Level.Current.Nav != null) { Level.Current.Light(p, cube); lit = 0; for (int i = 0; i < 6; i++) lit += cube[i].grayscale; lit /= 6; } at[k] = new Vector4(p.x, p.y, p.z, r); tone[k] = new Vector4(c.r * lit, c.g * lit, c.b * lit, 0);
        }
        private static float Off(Vector4 a, Vector3 b) => ((Vector3)a - b).sqrMagnitude;
    }
}
