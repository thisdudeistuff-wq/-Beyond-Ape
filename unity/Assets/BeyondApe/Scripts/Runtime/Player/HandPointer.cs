using BeyondApe.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Readers;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace BeyondApe
{
    /// <summary>
    /// How one hand works screens: a fingertip up close, or a thin beam and the trigger from further away.
    /// The beam and the fingertip are XR Interaction Toolkit interactors; this puts them on the ape's hand and decides when each is in use.
    /// </summary>
    [DefaultExecutionOrder(30)]
    public sealed class HandPointer : MonoBehaviour
    {
        public bool right; public XRRayInteractor ray; public XRPokeInteractor finger; [Tooltip("Glowing material for the beam.")] public Material glow; [Tooltip("Marks the spot on the screen.")] public Renderer dot; [Tooltip("How far away a screen can be, in metres.")] public float reach = 6;
        private const float Tilt = -0.32f * Mathf.Rad2Deg; // fingers rest a little below where the controller aims
        private LineRenderer beam; private bool pressed; private static readonly bool[] over = new bool[2];
        /// <summary>This hand is pointing at a screen, so its trigger is for that.</summary>
        public static bool Over(bool right) => over[right ? 1 : 0];

        private void Awake()
        {
            ray.uiPressInput.inputSourceMode = XRInputButtonReader.InputSourceMode.ManualValue; ray.gameObject.SetActive(false); finger.gameObject.SetActive(false); dot.enabled = false;
            beam = new GameObject("Beam") { layer = gameObject.layer }.AddComponent<LineRenderer>(); beam.transform.SetParent(transform, false); beam.sharedMaterial = glow; beam.positionCount = 2; beam.startWidth = 0.0052f; beam.endWidth = 0.0024f; beam.startColor = new Color(1, 0.82f, 0.35f, 0.1f); beam.endColor = new Color(1, 0.82f, 0.35f, 0.65f); beam.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; beam.receiveShadows = false; beam.sortingOrder = dot.sortingOrder = 70; beam.enabled = false;
        }

        private void LateUpdate()
        {
            PlayerRig p = PlayerRig.Instance; if (!p) return; int i = right ? 1 : 0; HandControls c = p.controls[i]; bool on = p.InHeadset && p.Placed && !p.held && c.tracked;
            bool near = finger.isActiveAndEnabled && finger.TryGetUIModel(out TrackedDeviceModel m) && m.currentRaycast.isValid; // a fingertip on a screen wins over the beam
            bool point = on && !near && !p.carrying[i] && !c.Holding && !p.Solver.hands[i].touching;
            if (finger.gameObject.activeSelf != on) finger.gameObject.SetActive(on); if (ray.gameObject.activeSelf != point) ray.gameObject.SetActive(point); if (on) finger.transform.SetPositionAndRotation(p.points[i], p.handRots[i]);
            bool show = false; pressed = c.trigger > (pressed ? 0.35f : 0.6f) && point; ray.uiPressInput.QueueManualState(pressed, c.trigger);
            if (point)
            {
                Quaternion q = p.transform.rotation * c.rot * Quaternion.AngleAxis(Tilt, Vector3.right); Vector3 o = p.hands[i] + q * new Vector3(0, 0.01f, 0.05f), d = q * Vector3.forward; ray.transform.SetPositionAndRotation(o, q);
                ray.maxRaycastDistance = PhysicsWorld.Instance.Sweep(o, 0, d * reach, 0, out SweepHit wall) ? wall.distance + 0.08f : reach; if (App.Instance.vote.IsOpen) ray.maxRaycastDistance = Mathf.Max(ray.maxRaycastDistance, VoteScreen.Reach); // never through a wall, except to the screen that floats in front of you
                if (ray.TryGetCurrentUIRaycastResult(out RaycastResult r) && r.gameObject)
                {
                    Transform t = r.gameObject.transform; float slope = Vector3.Dot(d, t.forward), k = slope > 0.02f ? Vector3.Dot(t.position - o, t.forward) / slope : 0;
                    if (k > 0.02f) { show = true; beam.SetPosition(0, o); beam.SetPosition(1, o + d * k); dot.transform.SetPositionAndRotation(o + d * (k - 0.004f), t.rotation); dot.transform.localScale = Vector3.one * (0.026f * Mathf.Max(0.6f, k * 0.75f)); }
                }
            }
            over[i] = show || on && near; if (beam.enabled != show) beam.enabled = dot.enabled = show;
        }
    }
}
