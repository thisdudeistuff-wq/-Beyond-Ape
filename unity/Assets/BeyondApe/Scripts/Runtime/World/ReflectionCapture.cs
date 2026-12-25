using UnityEngine;
using UnityEngine.Rendering;

namespace BeyondApe
{
    /// <summary>
    /// Takes a picture of the surroundings when a map opens, for everything shiny to reflect. The picture keeps raw light, without the film look. On Quest 3 and PC it is taken
    /// again when you have walked into another room, one side at a time so that no frame has to wait for it. Quest 2 keeps the first one.
    /// </summary>
    [RequireComponent(typeof(ReflectionProbe))]
    public sealed class ReflectionCapture : MonoBehaviour
    {
        private static readonly int Capture = Shader.PropertyToID("_ProbeCapture"), From = Shader.PropertyToID("_ShineAt");
        private ReflectionProbe probe; private Vector3 from; private float next; private int busy = -1; private Vector3 going;
        private void Awake() => probe = GetComponent<ReflectionProbe>();
        private void OnEnable() { RenderPipelineManager.beginCameraRendering += Begin; RenderPipelineManager.endCameraRendering += End; }
        private void OnDisable() { RenderPipelineManager.beginCameraRendering -= Begin; RenderPipelineManager.endCameraRendering -= End; Shader.SetGlobalFloat(Capture, 0); Shader.SetGlobalVector(From, Vector4.zero); }
        private static void Begin(ScriptableRenderContext c, Camera cam) { if (cam.cameraType == CameraType.Reflection) Shader.SetGlobalFloat(Capture, 1); }
        private static void End(ScriptableRenderContext c, Camera cam) { if (cam.cameraType == CameraType.Reflection) Shader.SetGlobalFloat(Capture, 0); }
        public void Take(Vector3 at) { transform.position = at; from = at; busy = -1; next = Time.unscaledTime + 6; probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.NoTimeSlicing; probe.RenderProbe(); Mark(); }
        /// <summary>You are here now. Called all the time; does something only when the last picture is from another place.</summary>
        public void Follow(Vector3 at)
        {
            if (busy >= 0) { if (probe.IsFinishedRendering(busy)) { busy = -1; from = going; Mark(); } return; }
            if (Quality.Level == 0 || Time.unscaledTime < next || (at - from).sqrMagnitude < 49) return;
            next = Time.unscaledTime + 4; going = at; transform.position = at; probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.IndividualFaces; busy = probe.RenderProbe();
        }
        private void Mark() => Shader.SetGlobalVector(From, new Vector4(from.x, from.y, from.z, 1));
    }
}
