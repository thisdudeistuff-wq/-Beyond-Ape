using BeyondApe.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace BeyondApe
{
    /// <summary>
    /// Lets you test in the Unity Editor without a headset. There is still no walking: the keys drive a pair of simulated arms
    /// through exactly the same physics a headset uses. WASD paddles, Space jumps, right mouse button looks, left mouse button reaches and grabs.
    /// 1 and 2 hold up the left and the right hand, 3 claps, 4 stretches both arms out, and 5 puts both hands on your head.
    /// </summary>
    public sealed class DeskControls
    {
        /// <summary>Heading and pitch in degrees; pitch is positive looking up.</summary>
        public float yaw, pitch;
        public bool menuDown, lampDown, talk;
        /// <summary>What a monster does besides taking hold of people, which is the left mouse button: hit them, use its blade, and change its skin.</summary>
        public bool punch, weapon, stab, mask;
        /// <summary>For the official mod menus: held to fly, and held to pull at a rope or draw.</summary>
        public bool lift, tug;
        private readonly DeskArms arms = new DeskArms(); private readonly bool[] want = new bool[2];

        /// <summary>The Editor and test builds on a computer. Never on the headset itself, and never in a finished build.</summary>
        public static bool Allowed => Application.isEditor || Debug.isDebugBuild && !Application.isMobilePlatform;
        public Vector3 HeadPos => DeskArms.Head;
        public Quaternion HeadRot => Quaternion.Euler(-pitch, yaw, 0);

        /// <summary>Somebody is pressing a key that would move them.</summary>
        public static bool Pressed
        {
            get { Keyboard k = Keyboard.current; return k != null && (k.wKey.isPressed || k.aKey.isPressed || k.sKey.isPressed || k.dKey.isPressed || k.spaceKey.isPressed || k.upArrowKey.isPressed || k.downArrowKey.isPressed || k.leftArrowKey.isPressed || k.rightArrowKey.isPressed); }
        }

        public void Read(HandControls[] hands, float dt, float clearance, float ahead, bool grounded)
        {
            Keyboard k = Keyboard.current; Mouse m = Mouse.current; EventSystem e = EventSystem.current; bool typing = LobbyComputer.Focused || e && e.currentSelectedGameObject && e.currentSelectedGameObject.GetComponent<TMPro.TMP_InputField>();
            bool On(Key a) => k != null && !typing && k[a].isPressed;
            // The arrows type nothing, so they always move you, even at the lobby computer.
            float Go(Key letter, Key arrow) => On(letter) || k != null && k[arrow].isPressed ? 1 : 0;
            float x = Go(Key.D, Key.RightArrow) - Go(Key.A, Key.LeftArrow), f = Go(Key.W, Key.UpArrow) - Go(Key.S, Key.DownArrow);
            menuDown = k != null && !typing && (k.mKey.wasPressedThisFrame || k.tabKey.wasPressedThisFrame); lampDown = k != null && !typing && k.fKey.wasPressedThisFrame; talk = On(Key.V); bool Now(Key a) => k != null && !typing && k[a].wasPressedThisFrame; punch = Now(Key.R); weapon = Now(Key.T); stab = Now(Key.Y); mask = Now(Key.G); lift = On(Key.G); tug = On(Key.R);
            if (m != null)
            {
                if (m.rightButton.isPressed) { Vector2 d = m.delta.ReadValue(); yaw += d.x * 0.13f; pitch = Mathf.Clamp(pitch + d.y * 0.13f, -84, 84); }
                bool over = e && e.IsPointerOverGameObject(); want[1] = m.leftButton.isPressed && (want[1] || !over);
            }
            want[0] = On(Key.Q); if (On(Key.E)) want[1] = true;

            arms.Step(dt, x, f, On(Key.LeftShift) || On(Key.RightShift), On(Key.Space), want[0], want[1], yaw, pitch, clearance, ahead, grounded, On(Key.Digit3) ? Stance.Clap : On(Key.Digit4) ? Stance.Wide : On(Key.Digit5) ? Stance.OnHead : On(Key.Digit1) ? On(Key.Digit2) ? Stance.BothUp : Stance.LeftUp : On(Key.Digit2) ? Stance.RightUp : Stance.None);
            for (int i = 0; i < 2; i++)
            {
                HandControls h = hands[i]; float s = i == 1 ? 1 : -1, r = arms.reach[i]; h.pos = arms.pos[i];
                h.rot = Quaternion.Euler(-(r * (pitch + 5.7f) - 4.6f), yaw, 0) * Quaternion.Slerp(Quaternion.identity, Quaternion.AngleAxis(s * 90, Vector3.forward), 1 - r * 0.75f);
                h.style = PadStyle.Desk; h.tracked = true; h.grip = h.trigger = want[i] ? 1 : 0; h.stick = Vector2.zero; h.low = h.high = false; h.curlIndex = 0.1f + r * 0.15f; h.curlRest = 0.15f + (want[i] ? 0.55f * r : 0); h.Edges();
            }
        }
    }
}
