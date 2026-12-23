using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace BeyondApe
{
    /// <summary>
    /// The big mirror. For each eye, a camera stands where that eye's reflection would be and looks back out through the glass,
    /// so the picture is exact from any angle and needs no mirrored geometry. It works only while somebody is looking at it.
    /// </summary>
    [DefaultExecutionOrder(200)]
    public sealed class MirrorSurface : MonoBehaviour
    {
        [Tooltip("The glass. Its local X and Y are the mirror's width and height; it faces local -Z.")] public MeshRenderer glass; public Vector2 size = new Vector2(7, 3.46f); public Camera eye; public float range = 13; [Tooltip("Pixels across, per eye, at full detail.")] public int pixels = 1280;
        private readonly RenderTexture[] pictures = new RenderTexture[2]; private readonly Matrix4x4[] seen = { Matrix4x4.identity, Matrix4x4.identity }; private Material m; private float live; private int turn;
        private static readonly int Left = Shader.PropertyToID("_LeftTex"), Right = Shader.PropertyToID("_RightTex"), Live = Shader.PropertyToID("_Live"), Seen = Shader.PropertyToID("_MirrorVP");

        /// <summary>
        /// What a mirror shows: the room and everyone in it. Not what floats in front of your own eyes (menus, messages, pointers and the
        /// ball that darkens the edges of your view while you move): from outside, that ball is a black disc right over your reflection.
        /// </summary>
        public const int Reflected = ~((1 << Layers.UI) | (1 << Layers.Loading) | (1 << Layers.Mirror));

        private void Start() { m = glass.material; eye.enabled = false; m.SetFloat(Live, 0); }
        private void OnDestroy() { if (m) Destroy(m); foreach (RenderTexture t in pictures) if (t) t.Release(); }

        private void LateUpdate()
        {
            PlayerRig p = PlayerRig.Instance; if (!p || !p.eyes) return; Camera cam = p.eyes; Vector3 n = -transform.forward, c = transform.position; float d = Vector3.Dot(cam.transform.position - c, n); bool on = p.Placed && d > 0.02f && (cam.transform.position - c).magnitude < range && glass.isVisible;
            live = Mathf.MoveTowards(live, on ? 1 : 0, Time.deltaTime * 4); m.SetFloat(Live, live); if (!on) return; bool stereo = p.InHeadset; int across = Quality.Level == 0 ? pixels / 2 : Quality.Level == 1 ? pixels * 3 / 4 : pixels; turn ^= 1;
            for (int i = 0; i < (stereo ? 2 : 1); i++)
            {
                if (stereo && Quality.Level == 0 && i != turn && pictures[i]) continue; // slower headsets redraw one eye at a time
                if (!pictures[i] || pictures[i].width != across) { if (pictures[i]) pictures[i].Release(); pictures[i] = new RenderTexture(across, across * 3 / 4, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = Quality.Level == 0 ? 2 : 4, name = "Mirror " + i }; m.SetTexture(i == 0 ? Left : Right, pictures[i]); }
                Matrix4x4 view = stereo ? cam.GetStereoViewMatrix((Camera.StereoscopicEye)i) : cam.worldToCameraMatrix, proj = stereo ? cam.GetStereoProjectionMatrix((Camera.StereoscopicEye)i) : cam.projectionMatrix; Look(view, proj, n, c, i);
            }
            Shader.SetGlobalMatrixArray(Seen, seen);
        }

        private void Look(Matrix4x4 view, Matrix4x4 proj, Vector3 n, Vector3 c, int i)
        {
            Matrix4x4 back = view.inverse; Vector3 from = back.GetColumn(3); float d = Mathf.Max(0.03f, Vector3.Dot(from - c, n)); Vector3 at = from - n * (2 * d); Transform t = eye.transform; t.SetPositionAndRotation(at, Quaternion.LookRotation(n, transform.up)); Vector3 r = t.right, u = t.up, to = c - at; float x = Vector3.Dot(to, r), y = Vector3.Dot(to, u), x0 = x - size.x / 2, x1 = x + size.x / 2, y0 = y - size.y / 2, y1 = y + size.y / 2;
            // Only the part of the glass inside the view needs drawing, which keeps the picture sharp up close.
            Matrix4x4 inv = proj.inverse; float a0 = 1e9f, a1 = -1e9f, b0 = 1e9f, b1 = -1e9f; bool all = true; for (int k = 0; k < 4; k++) { Vector3 q = inv.MultiplyPoint(new Vector3((k & 1) * 2 - 1, (k >> 1) * 2 - 1, 0.5f)); Vector3 dir = back.MultiplyVector(q); float f = Vector3.Dot(dir, n); if (f > -1e-3f * dir.magnitude) { all = false; break; } Vector3 hit = from + dir * (-Vector3.Dot(from - c, n) / f) - at; float hx = Vector3.Dot(hit, r), hy = Vector3.Dot(hit, u); a0 = Mathf.Min(a0, hx); a1 = Mathf.Max(a1, hx); b0 = Mathf.Min(b0, hy); b1 = Mathf.Max(b1, hy); }
            if (all) { float mx = (a1 - a0) * 0.06f, my = (b1 - b0) * 0.06f; x0 = Mathf.Max(x0, a0 - mx); x1 = Mathf.Min(x1, a1 + mx); y0 = Mathf.Max(y0, b0 - my); y1 = Mathf.Min(y1, b1 + my); } if (x1 - x0 < 0.02f || y1 - y0 < 0.02f) return;
            eye.nearClipPlane = d; eye.farClipPlane = 40; eye.fieldOfView = Mathf.Clamp(2 * Mathf.Atan(1 / proj.m11) * Mathf.Rad2Deg, 10, 150); /* picks how detailed the reflected apes are */ eye.projectionMatrix = Matrix4x4.Frustum(x0, x1, y0, y1, d, 40); eye.cullingMask = Reflected; seen[i] = eye.projectionMatrix * eye.worldToCameraMatrix;
            var ask = new UniversalRenderPipeline.SingleCameraRequest { destination = pictures[i] }; if (RenderPipeline.SupportsRenderRequest(eye, ask)) RenderPipeline.SubmitRenderRequest(eye, ask);
        }
    }
}
