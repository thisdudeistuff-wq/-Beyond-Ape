using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.XR;

namespace BeyondApe
{
    /// <summary>
    /// Keeps the headset smooth. Picks a detail level for the device, and on Auto lowers it a step whenever frames run late for a while.
    /// </summary>
    public sealed class Quality : MonoBehaviour
    {
        /// <summary>0 low, 1 medium, 2 high.</summary>
        public static int Level { get; private set; } = 1;
        public static bool LampShadows => Level > 0;
        [Tooltip("The render pipeline assets for standalone headsets and for PCs.")] public UniversalRenderPipelineAsset standalone; public UniversalRenderPipelineAsset pc;
        private static readonly float[] Scale = { 0.85f, 1, 1.15f }, Fovea = { 1, 0.75f, 0.4f }; private readonly List<XRDisplaySubsystem> displays = new List<XRDisplaySubsystem>(); private int auto = -1; private float late, settle = 8; private bool set;

        private void OnEnable() { Settings.Changed += Apply; Apply(); }
        private void OnDisable() => Settings.Changed -= Apply;
        /// <summary>Quest 2 starts lower than Quest 3 and 3S; PCs start high.</summary>
        private static int Best() { if (Application.platform != RuntimePlatform.Android) return 2; string m = (SystemInfo.deviceModel + " " + SystemInfo.graphicsDeviceName).ToLowerInvariant(); return m.Contains("quest 2") || m.Contains("adreno (tm) 650") ? 0 : 1; }
        private void Apply()
        {
            if (auto < 0) auto = Best(); int want = Settings.Data.detail == Detail.Auto ? auto : (int)Settings.Data.detail - 1; bool android = Application.platform == RuntimePlatform.Android; UniversalRenderPipelineAsset a = android ? standalone : pc; if (set && want == Level) { Bright(); return; } set = true; Level = want; BeamBudget.Max = Level == 0 ? 1 : Level == 1 ? 2 : 3; if (!Application.isEditor) a.renderScale = Scale[Level]; QualitySettings.lodBias = Level == 0 ? 1 : Level == 1 ? 1.3f : 2; Fove(); Bright();
        }
        private static void Bright() => Shader.SetGlobalFloat("_ExposureOffset", Settings.Data.brightness - 1);
        private void Fove() { SubsystemManager.GetSubsystems(displays); foreach (XRDisplaySubsystem d in displays) { d.foveatedRenderingFlags = XRDisplaySubsystem.FoveatedRenderingFlags.GazeAllowed; d.foveatedRenderingLevel = Fovea[Level]; } }

        private void Update()
        {
            if (settle > 0) { settle -= Time.unscaledDeltaTime; if (settle <= 0) Fove(); return; } if (Settings.Data.detail != Detail.Auto || Level == 0 || !XRSettings.isDeviceActive || !App.Instance || !App.Instance.There) return;
            float goal = 1 / Mathf.Max(60, XRDevice.refreshRate); late = Mathf.Max(0, late + (Time.unscaledDeltaTime > goal * 1.35f ? 3 : -0.35f) * Time.unscaledDeltaTime); if (late < 4) return; late = 0; settle = 6; auto = Level - 1; Debug.Log("Frames are running late; detail lowered to " + auto); Apply();
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Clear() => Level = 1;
    }
}
