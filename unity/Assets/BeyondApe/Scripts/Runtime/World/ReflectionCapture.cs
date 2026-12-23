using UnityEngine;
using UnityEngine.Rendering;

namespace BeyondApe
{
    /// <summary>Takes one picture of the surroundings when a map opens, for everything shiny to reflect. The picture keeps raw light, without the film look.</summary>
    [RequireComponent(typeof(ReflectionProbe))]
    public sealed class ReflectionCapture : MonoBehaviour
    {
        private static readonly int Capture = Shader.PropertyToID("_ProbeCapture");
        private ReflectionProbe probe;
        private void Awake() => probe = GetComponent<ReflectionProbe>();
        private void OnEnable() { RenderPipelineManager.beginCameraRendering += Begin; RenderPipelineManager.endCameraRendering += End; }
        private void OnDisable() { RenderPipelineManager.beginCameraRendering -= Begin; RenderPipelineManager.endCameraRendering -= End; Shader.SetGlobalFloat(Capture, 0); }
        private static void Begin(ScriptableRenderContext c, Camera cam) { if (cam.cameraType == CameraType.Reflection) Shader.SetGlobalFloat(Capture, 1); }
        private static void End(ScriptableRenderContext c, Camera cam) { if (cam.cameraType == CameraType.Reflection) Shader.SetGlobalFloat(Capture, 0); }
        public void Take(Vector3 at) { transform.position = at; probe.RenderProbe(); }
    }
}
