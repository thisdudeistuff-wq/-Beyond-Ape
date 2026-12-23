using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace BeyondApe
{
    /// <summary>
    /// Lets you test in the Unity Editor without a headset. There is still no walking: the keys drive a pair of simulated arms
    /// through exactly the same physics a headset uses. WASD paddles, Space jumps, right mouse button looks, left mouse button reaches and grabs.
    /// </summary>
    public sealed class DeskControls
    {
        /// <summary>Heading and pitch in degrees; pitch is positive looking up.</summary>
        public float yaw, pitch;
        public bool menuDown, lampDown, talk;
        private float phase, jumpT = -1;
        private readonly Vector3[] pose = { new Vector3(-0.22f, -0.3f, 0.2f), new Vector3(0.22f, -0.3f, 0.2f) };
        private readonly float[] reach = new float[2];
        private readonly bool[] want = new bool[2];
        private const float Eye = 0.6f;

        public static bool Allowed => Application.isEditor || Debug.isDebugBuild;
        public Vector3 HeadPos => new Vector3(0, Eye, 0);
        public Quaternion HeadRot => Quaternion.Euler(-pitch, yaw, 0);

        public void Read(HandControls[] hands, float dt, float clearance, float ahead, bool grounded)
        {
            Keyboard k = Keyboard.current; Mouse m = Mouse.current; bool typing = LobbyComputer.Focused || EventSystem.current && EventSystem.current.currentSelectedGameObject && EventSystem.current.currentSelectedGameObject.GetComponent<TMPro.TMP_InputField>();
            float K(Key a, Key b) => k != null && !typing && (k[a].isPressed || k[b].isPressed) ? 1 : 0;
            float x = K(Key.D, Key.RightArrow) - K(Key.A, Key.LeftArrow), f = K(Key.W, Key.UpArrow) - K(Key.S, Key.DownArrow), l = Mathf.Sqrt(x * x + f * f); if (l > 1) { x /= l; f /= l; }
            float go = Mathf.Min(1, l), run = K(Key.LeftShift, Key.RightShift) > 0 ? 1 : 0.62f;
            menuDown = k != null && !typing && (k.mKey.wasPressedThisFrame || k.tabKey.wasPressedThisFrame); lampDown = k != null && !typing && k.fKey.wasPressedThisFrame; talk = k != null && !typing && k.vKey.isPressed;
            if (m != null)
            {
                if (m.rightButton.isPressed) { Vector2 d = m.delta.ReadValue(); yaw += d.x * 0.13f; pitch = Mathf.Clamp(pitch + d.y * 0.13f, -84, 84); }
                bool over = EventSystem.current && EventSystem.current.IsPointerOverGameObject(); want[1] = m.leftButton.isPressed && (want[1] || !over);
            }
            want[0] = K(Key.Q, Key.Q) > 0; if (K(Key.E, Key.E) > 0) want[1] = true;
            if (k != null && !typing && k.spaceKey.isPressed && jumpT < 0 && grounded) jumpT = 0;
            if (jumpT >= 0) { jumpT += dt; if (jumpT > 0.36f) jumpT = -1; }
            if (go > 0.05f) phase = (phase + dt * (1.5f + run * 1.35f)) % 1; else phase += (Mathf.Round(phase * 2) / 2 - phase) * Mathf.Min(1, dt * 8);

            const float low = -0.56f; Quaternion turn = Quaternion.Euler(0, yaw, 0), head = HeadRot;
            for (int i = 0; i < 2; i++)
            {
                float s = i == 1 ? 1 : -1, p = (phase + (i == 1 ? 0.5f : 0)) % 1, fx = 0, fz = 0, y = low; HandControls h = hands[i];
                if (go > 0.05f) { bool st = p < 0.55f; float u = st ? p / 0.55f : (p - 0.55f) / 0.45f, a = st ? 0.5f - u : -0.5f + u, amp = 0.52f * run; fx = x * a * amp * 1.6f; fz = f * a * amp * 1.6f; y = st ? low : low + Mathf.Sin(u * Mathf.PI) * 0.2f; }
                var t = new Vector3(s * 0.21f + fx, y, 0.12f + fz);
                if (jumpT >= 0) { float u = jumpT, up = u < 0.12f ? 0.22f * (u / 0.12f) : 0.22f - 0.62f * Mathf.Min(1, (u - 0.12f) / 0.11f), back = (u < 0.12f ? -0.1f : 0.36f) * go; t = new Vector3(s * 0.2f - x * back, Mathf.Max(low + up, -0.78f), 0.1f - f * back); }
                else if (!grounded && go < 0.05f && clearance > 1.05f) t = new Vector3(s * 0.26f, -0.3f, 0.24f);
                reach[i] += ((want[i] ? 1 : 0) - reach[i]) * Mathf.Min(1, dt * 14); pose[i] = Vector3.Lerp(pose[i], t, Mathf.Min(1, dt * 30));
                h.pos = turn * pose[i] + HeadPos;
                if (reach[i] > 0.01f) h.pos = Vector3.Lerp(h.pos, HeadPos + head * new Vector3(s * 0.09f, -0.07f, Mathf.Clamp(ahead - 0.02f, 0.2f, 0.74f)), reach[i]);
                float r = reach[i]; h.rot = Quaternion.Euler(-(r * (pitch + 5.7f) - 4.6f), yaw, 0) * Quaternion.Slerp(Quaternion.identity, Quaternion.AngleAxis(s * 90, Vector3.forward), 1 - r * 0.75f);
                h.style = PadStyle.Desk; h.tracked = true; h.grip = h.trigger = want[i] ? 1 : 0; h.stick = Vector2.zero; h.low = h.high = false; h.curlIndex = 0.1f + r * 0.15f; h.curlRest = 0.15f + (want[i] ? 0.55f * r : 0); h.Edges();
            }
        }
    }
}
