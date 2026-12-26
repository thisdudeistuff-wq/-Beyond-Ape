using System.Collections.Generic;
using BeyondApe.Core;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.XR;
using UnityEngine.XR.OpenXR.Features.Extensions.PerformanceSettings;

namespace BeyondApe
{
    /// <summary>
    /// Keeps the headset smooth. Knows which headset this is, starts at what that one can do, and on Auto lets the <see cref="Governor"/> trade a little of
    /// the picture for time whenever frames run late or the headset gets warm, and take it back afterwards. The rules are in the governor; this carries them out.
    /// </summary>
    public sealed class Quality : MonoBehaviour
    {
        /// <summary>How much detail there is in what only changes with the headset or by hand: 0 low, 1 medium, 2 high.</summary>
        public static int Level { get; private set; } = 1;
        /// <summary>Whose torches throw shadows: 0 nobody's, 1 your own, 2 everybody's.</summary>
        public static int Shadows { get; private set; } = 2;
        /// <summary>The processor is being let off some of the small stuff: 0 to 2.</summary>
        public static int Strain { get; private set; }
        /// <summary>What this is running on.</summary>
        public static Machine Device { get; private set; } = Machine.Pc;
        private static float bits = 1, detail = 1; private static int crowd;
        /// <summary>How many of these drops, sparks or splinters to make here. Never none.</summary>
        public static int Some(int n) => n <= 1 ? n : Mathf.Max(1, Mathf.RoundToInt(n * bits));
        /// <summary>How many apes and monsters are close by. In a crowd, simpler models take over a little nearer.</summary>
        public static void Crowd(int near) { if (near == crowd) return; crowd = near; QualitySettings.lodBias = detail * Turns.Crowd(near); }

        [Tooltip("The render pipeline assets for standalone headsets and for PCs.")] public UniversalRenderPipelineAsset standalone; public UniversalRenderPipelineAsset pc;
        private readonly List<XRDisplaySubsystem> displays = new List<XRDisplaySubsystem>(); private readonly FrameTiming[] times = new FrameTiming[1]; private Governor governor; private float again, view = 1, fovea; private bool there; private static volatile int hot; private int asked = -1;

        private void Awake() { me = this; Device = Which(); governor = new Governor(Device); }
        private void OnEnable() { Settings.Changed += Apply; XrPerformanceSettingsFeature.OnXrPerformanceChangeNotification += Told; Apply(); }
        private void OnDisable() { Settings.Changed -= Apply; XrPerformanceSettingsFeature.OnXrPerformanceChangeNotification -= Told; }
        private static Machine Which()
        {
            if (Application.platform != RuntimePlatform.Android) return Machine.Pc; string m = (SystemInfo.deviceModel + " " + SystemInfo.graphicsDeviceName).ToLowerInvariant();
            return m.Contains("quest 2") || m.Contains("adreno (tm) 650") ? Machine.Quest2 : m.Contains("quest 3") && !m.Contains("3s") ? Machine.Quest3 : Machine.Quest3S;
        }
        /// <summary>The headset says that it is getting warm, or that it is fine again. It may say so at any moment, so this only makes a note.</summary>
        private static void Told(PerformanceChangeNotification n) { if (n.subDomain == PerformanceSubDomain.Thermal) hot = n.toLevel == PerformanceNotificationLevel.Normal ? 0 : n.toLevel == PerformanceNotificationLevel.Warning ? 1 : 2; }

        private void Apply()
        {
            bool own = Settings.Data.detail == Detail.Auto; int want = own ? Governor.Detail(Device) : (int)Settings.Data.detail - 1; Load l = Governor.At(Device, own ? governor.Rung : 0); if (!own) { l.shadows = want; l.beams = want + 1; l.lod = want == 0 ? 1 : want == 1 ? 1.4f : 2; l.fovea = want == 0 ? 1 : want == 1 ? 0.75f : 0.4f; }
            Level = want; Shadows = l.shadows; BeamBudget.Max = l.beams; Strain = own ? governor.Strain : 0; bits = Governor.Bits(Device, Strain); detail = l.lod; QualitySettings.lodBias = detail * Turns.Crowd(crowd); view = l.view; fovea = l.fovea;
            // The size of the picture itself is chosen once, because changing it makes the headset stop for a moment. From then on only a part of it is used.
            float size = Governor.Size(Device) * (own ? 1 : want == 0 ? 0.85f : want == 1 ? 1 : 1.1f); UniversalRenderPipelineAsset a = Application.platform == RuntimePlatform.Android ? standalone : pc; if (!Application.isEditor && Mathf.Abs(a.renderScale - size) > 0.01f) a.renderScale = size; Show(); Bright();
        }
        private static void Bright() => Shader.SetGlobalFloat("_ExposureOffset", Settings.Data.brightness - 1);
        /// <summary>Tell the headset how large the picture is now, and how much its edges may be simplified. It forgets when it is put down, so this is said again now and then.</summary>
        private void Show()
        {
            again = 3; SubsystemManager.GetSubsystems(displays); foreach (XRDisplaySubsystem d in displays) { if (!d.running) continue; if (Mathf.Abs(d.scaleOfAllViewports - view) > 0.001f) d.scaleOfAllViewports = view; if (Device == Machine.Pc) continue; d.foveatedRenderingFlags = XRDisplaySubsystem.FoveatedRenderingFlags.GazeAllowed; if (Mathf.Abs(d.foveatedRenderingLevel - fovea) > 0.001f) d.foveatedRenderingLevel = fovea; }
        }

        private void Update()
        {
            bool now = App.Instance && App.Instance.There; if (now != there) { there = now; governor.Forget(); Clock(now ? 1 : 2); } if ((again -= Time.unscaledDeltaTime) < 0) Show();
            if (!XRSettings.isDeviceActive || Settings.Data.detail != Detail.Auto) return; if (governor.Heat(hot)) { Apply(); Clock(1); } if (!there) return;
            FrameTimingManager.CaptureFrameTimings(); float gpu = FrameTimingManager.GetLatestTimings(1, times) > 0 ? (float)times[0].gpuFrameTime / 1000 : 0; if (governor.Frame(Time.unscaledDeltaTime, 1 / Mathf.Max(60, XRDevice.refreshRate), gpu)) Apply();
        }
        private void OnApplicationPause(bool gone) { governor?.Forget(); asked = -1; again = 0.5f; }
        /// <summary>Ask a standalone headset for the speed that suits the moment: all of it while a place loads, a steady pace while playing, and less when it is hot.</summary>
        private void Clock(int how)
        {
            if (hot > 0) how = 0; if (Device == Machine.Pc || how == asked) return; asked = how; PerformanceLevelHint h = how == 2 ? PerformanceLevelHint.Boost : how == 1 ? PerformanceLevelHint.SustainedHigh : PerformanceLevelHint.SustainedLow; XrPerformanceSettingsFeature.SetPerformanceLevelHint(PerformanceDomain.Cpu, h); XrPerformanceSettingsFeature.SetPerformanceLevelHint(PerformanceDomain.Gpu, how == 2 ? PerformanceLevelHint.SustainedHigh : h);
        }
        private static Quality me;
        /// <summary>For the settings page and the report: what it runs on, and what it has settled on.</summary>
        public static string Now => (Device == Machine.Quest2 ? "Quest 2" : Device == Machine.Quest3S ? "Quest 3S" : Device == Machine.Quest3 ? "Quest 3" : "PC") + $", picture {(me ? Mathf.RoundToInt(me.view * 100) : 100)}%{(Device == Machine.Pc ? "" : hot == 0 ? ", cool" : hot == 1 ? ", warm" : ", hot")}";
        /// <summary>How many frames a second this headset wants.</summary>
        public static int Wanted => XRSettings.isDeviceActive && XRDevice.refreshRate > 1 ? Mathf.RoundToInt(XRDevice.refreshRate) : 0;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Clear() { Level = 1; Shadows = 2; Strain = 0; bits = detail = 1; crowd = 0; hot = 0; }
    }
}
