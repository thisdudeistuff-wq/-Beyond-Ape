using UnityEngine;
using UnityEngine.InputSystem.XR;
using UnityEngine.XR;
using UnityEngine.XR.Management;

namespace BeyondApe
{
    /// <summary>
    /// Whether VR is running, and how to leave it. A headset that is plugged in but lying on the desk would otherwise
    /// own the picture and the controls, and the keyboard would do nothing.
    /// </summary>
    public static class Headset
    {
        /// <summary>Editor setting behind Beyond Ape > Play Without Headset.</summary>
        public const string SkipKey = "BeyondApe.NoHeadset";
#if UNITY_EDITOR
        public static bool Skip => UnityEditor.EditorPrefs.GetBool(SkipKey, false);
#else
        public static bool Skip => false;
#endif
        private static XRManagerSettings Manager => XRGeneralSettings.Instance ? XRGeneralSettings.Instance.Manager : null;
        /// <summary>Field of view on a computer screen, the same as in the App prefab.</summary>
        private const float DeskView = 75;
        /// <summary>VR has been started, whether or not the headset is awake.</summary>
        public static bool Running => XRSettings.isDeviceActive || Manager && Manager.activeLoader;

        /// <summary>Shut VR down until the game is next started, and hand the camera back to the computer's screen.</summary>
        public static void Stop(Camera eyes)
        {
            XRManagerSettings m = Manager; if (m && m.isInitializationComplete && m.activeLoader) m.DeinitializeLoader();
            TrackedPoseDriver d = eyes.GetComponent<TrackedPoseDriver>(); if (d) d.enabled = false;
            eyes.ResetStereoProjectionMatrices(); eyes.ResetStereoViewMatrices(); eyes.ResetProjectionMatrix(); eyes.ResetAspect(); eyes.fieldOfView = DeskView;
        }
    }
}
