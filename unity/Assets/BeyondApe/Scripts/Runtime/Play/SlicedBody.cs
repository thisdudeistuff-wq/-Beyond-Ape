using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;
using BeyondApe.Core;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;

namespace BeyondApe
{
    /// <summary>
    /// The shape of a piece that a blade left. There are far too many different ones to have them ready, so each is made from the whole body at the moment
    /// it is needed: beside the game, on another core, while everything stands still for the blink that a cut lasts.
    /// </summary>
    [DefaultExecutionOrder(28)]
    public sealed class SlicedBody : MonoBehaviour
    {
        [Tooltip("The body as numbers, and the scan of its inside. Made by tools/unity/cut.py.")] public TextAsset scan;
        [Tooltip("One for every level of detail. Skin first, then what an open chest shows, then the cuts.")] public SkinnedMeshRenderer[] levels = new SkinnedMeshRenderer[0];
        [Tooltip("Put in the middle of every cut, facing out of it.")] public Transform[] marks = new Transform[0]; [Tooltip("Pinned to the chest, as long as that place is there.")] public GameObject lamp;
        private static readonly Vector3 LampAt = new Vector3(0.07f, -0.205f, 0.06f), Crown = new Vector3(0, 0.09f, -0.05f), Breast = new Vector3(0, -0.2f, 0);

        /// <summary>What came out of the slicer, on its way to the graphics card.</summary>
        private sealed class Baked { public int level, serial; public Vector3[] at, facing; public Vector4[] uv; public Color32[] colour; public BoneWeight[] weight; public int[] skin, inner, open; }
        private readonly ConcurrentQueue<Baked> done = new ConcurrentQueue<Baked>(); private readonly Mesh[] meshes = new Mesh[Anatomy.Levels]; private readonly bool[] has = new bool[Anatomy.Levels]; private int serial; private bool shown; private Matrix4x4[] binds;
        /// <summary>In this order: something to show first, then the good one, then the one for far away.</summary>
        private static readonly int[] Order = { 1, 0, 2 };

        public Fragment Shape { get; private set; }
        /// <summary>There is something to show.</summary>
        public bool Ready => has[1] || has[0]; public bool Shown => shown;
        public bool Head => Shape != null && Shape.head > 0.6f && Shape.Has(Crown); public bool Chest => Shape != null && Shape.body > 0.4f && Shape.Has(Breast);

        // ================================================================================================ the body it is all made from
        private static Task<Anatomy> body; private static readonly ConcurrentBag<Slicer> tools = new ConcurrentBag<Slicer>(); private static Texture3D near, tone, grain;
        private static readonly int NearId = Shader.PropertyToID("_FleshMap"), ToneId = Shader.PropertyToID("_FleshTone"), GrainId = Shader.PropertyToID("_FleshGrain"), BoxId = Shader.PropertyToID("_FleshBox");
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Fresh() { body = null; near = tone = grain = null; while (tools.TryTake(out _)) { } }
        private static void Read(TextAsset t) { if (body != null || !t) return; byte[] b = t.bytes; body = Task.Run(() => new Anatomy(b)); }
        /// <summary>What the cuts look like is looked up in the scan, so the graphics card needs that too. Once is enough.</summary>
        private static void Upload()
        {
            if (near || body == null || !body.IsCompleted || body.IsFaulted) return; Anatomy a = body.Result; Vector3Int n = a.size; Texture3D Made(string name, int x, int y, int z, GraphicsFormat f, byte[] data, TextureWrapMode wrap) { var t = new Texture3D(x, y, z, f, TextureCreationFlags.None) { name = name, filterMode = FilterMode.Bilinear, wrapMode = wrap, hideFlags = HideFlags.DontSave }; t.SetPixelData(data, 0); t.Apply(false, true); return t; }
            near = Made("Inside", n.x, n.y, n.z, GraphicsFormat.R8G8B8A8_UNorm, a.near, TextureWrapMode.Clamp); tone = Made("Inside, Colours", n.x / 2, n.y / 2, n.z / 2, GraphicsFormat.R8G8B8A8_UNorm, a.tone, TextureWrapMode.Clamp); var r = new Rng(11); var g = new byte[32 * 32 * 32]; for (int i = 0; i < g.Length; i++) g[i] = (byte)(r.Next() * 255.9f); grain = Made("Grain", 32, 32, 32, GraphicsFormat.R8_UNorm, g, TextureWrapMode.Repeat);
            Shader.SetGlobalTexture(NearId, near); Shader.SetGlobalTexture(ToneId, tone); Shader.SetGlobalTexture(GrainId, grain); Vector3 b = a.Box; Shader.SetGlobalVector(BoxId, new Vector4(1 / b.x, 1 / b.y, 1 / b.z, a.cell));
        }

        private void Awake()
        {
            Read(scan); Transform[] bones = levels[0].bones; binds = new Matrix4x4[bones.Length]; for (int i = 0; i < bones.Length; i++) binds[i] = Matrix4x4.Translate(-transform.InverseTransformPoint(bones[i].position)); /* nothing has moved yet, and nothing is turned */ foreach (SkinnedMeshRenderer r in levels) r.enabled = false;
        }
        private void OnDestroy() { serial = -1; foreach (Mesh m in meshes) if (m) Destroy(m); }

        // ================================================================================================ one piece
        /// <summary>Become this piece. It takes a moment until there is something to see.</summary>
        public void Become(Fragment f)
        {
            Shape = f; int mine = ++serial; Hide(); for (int i = 0; i < has.Length; i++) has[i] = false; while (done.TryDequeue(out _)) { } Read(scan); if (body == null) return; Task<Anatomy> from = body; ConcurrentQueue<Baked> to = done;
            Task.Run(() =>
            {
                try { Anatomy a = from.Result; if (!tools.TryTake(out Slicer s)) s = new Slicer(a); foreach (int l in Order) { if (serial != mine) break; s.Build(f, l); to.Enqueue(new Baked { level = l, serial = mine, at = s.at.ToArray(), facing = s.facing.ToArray(), uv = s.uv.ToArray(), colour = s.colour.ToArray(), weight = s.weight.ToArray(), skin = s.skin.ToArray(), inner = s.inner.ToArray(), open = s.open.ToArray() }); } tools.Add(s); }
                catch (Exception e) { Debug.LogException(e); }
            });
        }
        /// <summary>Where every cut is, the newest first.</summary>
        public Transform[] Place(System.Func<string, Transform> bone, System.Func<string, Vector3> bind)
        {
            int n = Mathf.Min(Shape.faces.Length, marks.Length); var o = new Transform[n]; for (int i = 0; i < n; i++) { Fragment.Face f = Shape.faces[Shape.faces.Length - 1 - i]; Transform t = o[i] = marks[i]; t.SetParent(bone(f.bone), false); t.localPosition = f.at - bind(f.bone); t.localRotation = Quaternion.LookRotation(f.facing, Mathf.Abs(f.facing.y) > 0.9f ? Vector3.forward : Vector3.up); t.localScale = Vector3.one; }
            if (lamp) lamp.SetActive(Shape.Has(LampAt)); return o;
        }
        public void Hide() { shown = false; foreach (SkinnedMeshRenderer r in levels) r.enabled = false; }
        /// <summary>From here on it can be seen.</summary>
        public void Show() { if (shown) return; shown = true; for (int i = 0; i < levels.Length; i++) Give(i); }
        private void Give(int l) { int k = has[l] ? l : has[1] ? 1 : has[0] ? 0 : 2; if (!has[k]) return; levels[l].sharedMesh = meshes[k]; levels[l].enabled = true; }

        /// <summary>Take what is finished, one level each frame. Called by the piece, which knows when it may be seen.</summary>
        public void Tick()
        {
            Upload(); if (!done.TryDequeue(out Baked b) || b.serial != serial) return; Mesh m = meshes[b.level]; if (!m) { m = meshes[b.level] = new Mesh { name = "Cut Body LOD" + b.level, hideFlags = HideFlags.DontSave }; m.MarkDynamic(); }
            m.Clear(); m.indexFormat = b.at.Length > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16; m.vertices = b.at; m.normals = b.facing; m.SetUVs(0, b.uv); m.colors32 = b.colour; m.boneWeights = b.weight; m.bindposes = binds; m.subMeshCount = 3; m.SetTriangles(b.skin, 0, false); m.SetTriangles(b.inner, 1, false); m.SetTriangles(b.open, 2, false); m.bounds = new Bounds(new Vector3(0, -0.2f, 0), new Vector3(2, 1.2f, 0.9f));
            has[b.level] = true; if (shown) for (int i = 0; i < levels.Length; i++) Give(i);
        }
    }
}
