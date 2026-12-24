using BeyondApe.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.XR;
using UnityEngine.XR.OpenXR.Features.Interactions;

namespace BeyondApe
{
    /// <summary>Which buttons a controller has. Quest Touch has two face buttons, Index has two plus a sensitive grip, Vive wands only have a trackpad.</summary>
    public enum PadStyle { Face, Index, Pad, Desk }

    /// <summary>
    /// One hand as the game sees it, whatever controller it comes from. Positions are relative to the rig.
    /// Hand frame used everywhere: +Z runs along the fingers, +Y points to the thumb side, the palm faces +X on the left hand and -X on the right.
    /// </summary>
    public sealed class HandControls
    {
        public readonly bool right;
        public Vector3 pos; public Quaternion rot = Quaternion.identity; public bool tracked;
        public float grip, trigger; public Vector2 stick;
        /// <summary>Lower face button: menu on one hand, push-to-talk on the other. Upper face button: lamp.</summary>
        public bool low, high;
        public bool lowDown, highDown, triggerDown, gripDown, gripUp;
        /// <summary>The stick was pressed in. A Vive pad has no stick to press, so there the top of the pad does it.</summary>
        public bool clickDown;
        public float curlIndex, curlRest;
        public PadStyle style;

        private readonly InputAction gripPos, gripRot, aimRot, state, triggerAxis, gripAxis, gripClick, primary, secondary, stickAxis, stickClick;
        private bool wasLow, wasHigh, wasTrigger, wasGrip, click, wasClick;
        private string zone = "";

        public HandControls(InputActionAsset a, bool right)
        {
            this.right = right; InputActionMap m = a.FindActionMap(right ? "Right" : "Left", true);
            gripPos = m.FindAction("Grip Position", true); gripRot = m.FindAction("Grip Rotation", true); aimRot = m.FindAction("Aim Rotation", true); state = m.FindAction("Tracking State", true);
            triggerAxis = m.FindAction("Trigger", true); gripAxis = m.FindAction("Grip", true); gripClick = m.FindAction("Grip Click", true); primary = m.FindAction("Primary", true); secondary = m.FindAction("Secondary", true); stickAxis = m.FindAction("Stick", true); stickClick = m.FindAction("Stick Click", true);
        }

        public bool Holding => wasGrip;

        public void Read()
        {
            var flags = (InputTrackingState)state.ReadValue<int>(); tracked = (flags & (InputTrackingState.Position | InputTrackingState.Rotation)) == (InputTrackingState.Position | InputTrackingState.Rotation);
            if (!tracked) { grip = trigger = 0; stick = Vector2.zero; low = high = click = false; zone = ""; Edges(); return; }
            Quaternion g = gripRot.ReadValue<Quaternion>(), a = aimRot.ReadValue<Quaternion>(); if (a.x * a.x + a.y * a.y + a.z * a.z + a.w * a.w < 0.5f) a = g;
            // Fingers follow the aiming direction, tipped down a little so a natural hold lays the palm flat when the wrist turns over.
            Vector3 x = g * Vector3.right, f = Quaternion.AngleAxis(0.32f * Mathf.Rad2Deg, x) * (a * Vector3.forward); x = (x - f * Vector3.Dot(x, f)).normalized;
            rot = Quaternion.LookRotation(f, Vector3.Cross(f, x)); pos = gripPos.ReadValue<Vector3>() + rot * new Vector3(0, 0, 0.03f);

            style = Style(state.activeControl?.device ?? gripPos.activeControl?.device);
            trigger = triggerAxis.ReadValue<float>(); float squeeze = gripAxis.ReadValue<float>(); bool squeezed = gripClick.IsPressed(); Vector2 s = stickAxis.ReadValue<Vector2>();
            // An Index grip senses fingers resting on it, so it only counts as a grab once it is really squeezed.
            grip = style == PadStyle.Index ? (squeeze > (grip > 0.5f ? 0.62f : 0.8f) ? 1 : 0) : style == PadStyle.Pad ? (squeezed ? 1 : squeeze) : squeeze;
            click = style != PadStyle.Pad && stickClick.IsPressed(); low = primary.IsPressed(); high = secondary.IsPressed(); stick = style == PadStyle.Pad ? Vector2.zero : s;
            if (style == PadStyle.Pad)
            {
                // A press belongs to the part of the pad where it began: sides turn, top is the lamp, bottom is menu or talk.
                if (!stickClick.IsPressed()) zone = "";
                else if (zone == "") zone = Mathf.Abs(s.x) > 0.4f && Mathf.Abs(s.x) > Mathf.Abs(s.y) ? (s.x < 0 ? "left" : "right") : s.y > 0 ? "high" : "low";
                if (zone == "high") high = click = true; else if (zone == "low") low = true; else if (zone != "") stick = new Vector2(zone == "left" ? -1 : 1, 0);
            }
            curlIndex += (0.02f + trigger * 0.98f - curlIndex) * 0.35f; curlRest += (0.12f + Mathf.Max(grip, squeeze) * 0.88f - curlRest) * 0.35f;
            Edges();
        }

        public void Edges()
        {
            lowDown = low && !wasLow; highDown = high && !wasHigh; bool t = trigger > (wasTrigger ? 0.35f : 0.6f), g = grip > (wasGrip ? 0.35f : 0.6f);
            triggerDown = t && !wasTrigger; gripDown = g && !wasGrip; gripUp = !g && wasGrip; clickDown = click && !wasClick; wasClick = click; wasLow = low; wasHigh = high; wasTrigger = t; wasGrip = g;
        }

        private static PadStyle Style(UnityEngine.InputSystem.InputDevice d)
        {
            if (d is ValveIndexControllerProfile.ValveIndexController) return PadStyle.Index;
            if (d is HTCViveControllerProfile.ViveController) return PadStyle.Pad;
            return PadStyle.Face;
        }

        public void Pulse(float strength, float seconds)
        {
            strength *= Settings.Data.haptics; if (strength < 0.01f || style == PadStyle.Desk) return;
            UnityEngine.XR.InputDevice d = InputDevices.GetDeviceAtXRNode(right ? XRNode.RightHand : XRNode.LeftHand); if (d.isValid) d.SendHapticImpulse(0, Mathf.Clamp01(strength), seconds);
        }

        public HandInput ToSolver(bool carrying, float size = 1) => new HandInput { pos = pos * size, tracked = tracked, grip = carrying ? Mathf.Min(grip, 0.5f) : grip };
    }

    /// <summary>What to call each control, for the controllers in the player's hands.</summary>
    public static class ControlNames
    {
        public static string Lamp(PadStyle s) => s == PadStyle.Desk ? "Press F" : s == PadStyle.Pad ? "Press the top of either pad" : s == PadStyle.Index ? "Press B" : "Press Y or B";
        public static string Menu(PadStyle s) { bool l = Settings.Data.leftMenu; return s == PadStyle.Desk ? "Press M" : s == PadStyle.Pad ? $"Press the bottom of the {(l ? "left" : "right")} pad" : s == PadStyle.Index ? $"Press A on the {(l ? "left" : "right")} controller" : l ? "Press X" : "Press A"; }
        public static string Talk(PadStyle s) { bool l = Settings.Data.leftMenu; return s == PadStyle.Desk ? "Hold V to talk" : s == PadStyle.Pad ? $"Hold the bottom of the {(l ? "right" : "left")} pad to talk" : s == PadStyle.Index ? $"Hold A on the {(l ? "right" : "left")} controller to talk" : l ? "Hold A to talk" : "Hold X to talk"; }
        /// <summary>How a monster does the three things it can do, and how it changes its skin.</summary>
        public static string Of(Core.BeastKind b, int move, PadStyle s)
        {
            bool d = s == PadStyle.Desk; string grip = s == PadStyle.Index ? "Squeeze on them" : s == PadStyle.Pad ? "Side button on them" : "Grip on them"; if (move == 3) return d ? "G" : s == PadStyle.Pad ? "Top of a pad" : "Press a stick in"; if (b == Core.BeastKind.Howler) return move == 0 ? d ? "Left click" : grip : move == 1 ? d ? "Click again" : "Swing, let go" : d ? "R" : "Trigger, then hit";
            if (b == Core.BeastKind.Skulk) return move == 0 ? d ? "T" : "Grip at a shoulder" : move == 1 ? d ? "T again" : "Swing it" : d ? "Left click" : grip; return move == 0 ? d ? "T" : "Trigger, swing, let go" : move == 1 ? d ? "T again" : "Pull your arm back" : d ? "Left click" : grip;
        }
        public static string Turn(PadStyle s) => s == PadStyle.Desk ? "Hold the right mouse button to look" : s == PadStyle.Pad ? "Press the sides of the right pad to turn" : "Push the right stick sideways to turn";
    }
}
