using System;
using BeyondApe.Core;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace BeyondApe
{
    /// <summary>One moulded key: where it is on the deck, in metres.</summary>
    [Serializable] public struct KeyCap { public string id; public Vector2 at, size; }

    /// <summary>
    /// The old terminal in Arrivals. Type your name, your colour and a lobby code with your fingertips, a pointer,
    /// or the keyboard on your desk if you play through a PC.
    /// </summary>
    public sealed class LobbyComputer : Panel, ITypingHost
    {
        /// <summary>The desk keyboard belongs to the computer right now, not to walking about.</summary>
        public static bool Focused { get; private set; }
        /// <summary>Close enough that a real keyboard types on the computer.</summary>
        public static bool Hears { get; private set; }
        [Header("Keyboard")] public Transform deck; public MeshFilter caps; public KeyCap[] keys = new KeyCap[45]; [Tooltip("Vertices per key in the caps mesh.")] public int perKey = 101; public Transform kit; public Canvas keyCanvas;
        [Header("Screen")] public GameObject idle; public GameObject work, namePage, colorPage, codePage; public UiButton[] tabs = new UiButton[3]; public TMP_Text typedName, typedCode, room, note; public TMP_Text[] values = new TMP_Text[3], labels = new TMP_Text[3]; public Image[] rows = new Image[3], bars = new Image[27]; public UiButton[] barButtons = new UiButton[27]; public Image you; public TMP_Text youText;
        private const float Top = 0.0275f, Travel = 0.013f; private static readonly Color Bright = Palette.Hex(0xffc247), Soft = Palette.Hex(0xd59a3a), Low = Palette.Hex(0x5a3c14); private static readonly Color[] Hues = { Palette.Hex(0xff5238), Palette.Hex(0x69d84a), Palette.Hex(0x4a8dff) };
        private Typing typing; private Mesh mesh; private Vector3[] rest, now; private float[] down, hit; private readonly bool[] pressed = new bool[90]; private bool blink, told, far = true; private Keyboard board;

        // ---- what typing asks for
        public bool Online => Session.Instance; public string OfflineReason => "The network isn\u2019t ready yet.";
        void ITypingHost.SetName(string n) => Profile.Rename(n); void ITypingHost.SetFur(int f) => Profile.Fur(f); void ITypingHost.JoinCode(string c) => Session.Instance.Join(c); void ITypingHost.JoinPublic() => Session.Instance.Quick();

        private void Awake()
        {
            typing = new Typing(this); typing.Changed += Dirty; mesh = Instantiate(caps.sharedMesh); mesh.MarkDynamic(); caps.sharedMesh = mesh; rest = mesh.vertices; now = mesh.vertices; down = new float[keys.Length]; hit = new float[keys.Length]; for (int i = 0; i < hit.Length; i++) hit[i] = -9;
            for (int i = 0; i < 3; i++) { int k = i; tabs[i].Clicked += () => { Focus(); typing.Open((TypingPage)k); }; } for (int i = 0; i < 27; i++) { int c = i / 9, v = i % 9 + 1; barButtons[i].Clicked += () => { Focus(); typing.Channel(c, v == typing.rgb[c] ? v - 1 : v); }; }
        }
        private void OnDestroy() { if (mesh) Destroy(mesh); }
        protected override void OnEnable() { base.OnEnable(); Profile.Changed += Mine; RoomState.Changed += Here; Session.Instance.Refused += typing.Refused; Mine(); Here(); board = Keyboard.current; if (board != null) board.onTextInput += Typed; }
        protected override void OnDisable() { base.OnDisable(); Profile.Changed -= Mine; RoomState.Changed -= Here; if (Session.Instance) Session.Instance.Refused -= typing.Refused; if (board != null) board.onTextInput -= Typed; board = null; Focused = Hears = false; }
        private void Mine() => typing.Profile(Profile.Data.name, Profile.Look.fur);
        private void Here() { if (Room) typing.Room(Room.Info.code.ToString(), Room.Info.open, Room.Count); }

        private void Focus() { if (Focused || PlayerRig.Instance.InHeadset) return; Focused = true; if (told) return; told = true; App.Say("Typing on the computer. Click anywhere else to move again."); }
        /// <summary>A key went down, however it was pressed.</summary>
        public void Press(string id) { int i = Array.FindIndex(keys, k => k.id == id); if (i >= 0) hit[i] = Time.time; Vector3 at = i >= 0 ? deck.TransformPoint(new Vector3(keys[i].at.x, 0, keys[i].at.y)) : deck.position; float r = 0.96f + UnityEngine.Random.value * 0.08f; if (id == "SPACE") Sound.Play("key_space", at, 0.8f, r); else if (id == "ENTER" || id == "DELETE" || id == "CLEAR") Sound.Play("key_enter", at, 0.8f, r); else Sound.Play("key", at, 0.8f, r); Focus(); typing.Press(id); }
        private bool Listening => !far && (PlayerRig.Instance.InHeadset || Focused);
        private void Typed(char c) { if (!Listening) return; c = char.ToUpperInvariant(c); if (c == ' ') Press("SPACE"); else if (c >= 'A' && c <= 'Z' || c >= '0' && c <= '9' || c == '-') Press(c.ToString()); }

        private void Update()
        {
            PlayerRig p = PlayerRig.Instance; if (!p) return; float t = Time.time, dt = Time.deltaTime, d = (p.Head - transform.position).magnitude; bool f = d > 3.2f; if (f != far) { far = f; Focused &= !f; Dirty(); } bool b = Mathf.FloorToInt(t * 1.8f) % 2 == 0; if (b != blink && !far) { blink = b; Dirty(); } if (keyCanvas.enabled == far) keyCanvas.enabled = !far; Hears = Listening;
            // Any new click hands the keyboard back to moving about; a click on the computer takes it again when the button comes up.
            if (Focused && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) { Focused = false; Dirty(); }
            if (Listening && Keyboard.current != null) { Keyboard k = Keyboard.current; if (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame) Press("ENTER"); if (k.backspaceKey.wasPressedThisFrame) Press("DELETE"); if (k.tabKey.wasPressedThisFrame) Press(typing.page == TypingPage.Name ? "COLOR" : typing.page == TypingPage.Color ? "CODE" : "NAME"); if (k.escapeKey.wasPressedThisFrame) { if (Focused) Focused = false; else Press("CLEAR"); } }
            if (d > 6) return; bool moved = false;
            for (int i = 0; i < keys.Length; i++)
            {
                float want = t - hit[i] < 0.1f ? -Travel * 0.85f : 0; KeyCap k = keys[i]; if (p.InHeadset && !far) for (int h = 0; h < 2; h++) { Vector3 q = deck.InverseTransformPoint(p.tips[h]); bool over = Mathf.Abs(q.x - k.at.x) < k.size.x / 2 && Mathf.Abs(q.z - k.at.y) < k.size.y / 2; float z = q.y - Top; int s = h * 45 + i; if (over && z < 0 && z > -0.07f) want = Mathf.Min(want, Mathf.Max(-Travel, z)); if (over && z < -0.002f && z > -0.07f) { if (!pressed[s]) { pressed[s] = true; Press(k.id); p.Buzz(h, 0.4f, 0.02f); } } else if (!over || z > 0.008f) pressed[s] = false; }
                float n = down[i] + (want - down[i]) * Mathf.Min(1, dt * (want < down[i] ? 60 : 22)); if (Mathf.Abs(n) < 1e-5f) n = 0; if (n == down[i]) continue; down[i] = n; moved = true; for (int j = i * perKey; j < (i + 1) * perKey; j++) now[j].y = rest[j].y + n;
            }
            if (moved) mesh.vertices = now;
        }

        protected override void Draw()
        {
            idle.SetActive(far); work.SetActive(!far); if (far) return; int page = (int)typing.page; for (int i = 0; i < 3; i++) tabs[i].Chosen = i == page; namePage.SetActive(page == 0); colorPage.SetActive(page == 1); codePage.SetActive(page == 2); string cur = blink ? "_" : "<color=#00000000>_</color>"; Put(note, Focused ? typing.note + "  (click away to move)" : typing.note); note.color = typing.tone == Tone.Good ? Palette.Hex(0xa8e06a) : typing.tone == Tone.Bad ? Palette.Hex(0xff7a4d) : Bright;
            if (page == 0) { Put(typedName, typing.name + cur); return; }
            if (page == 1)
            {
                for (int i = 0; i < 3; i++) { bool on = typing.row == i; rows[i].enabled = on; rows[i].color = new Color(1, 0.725f, 0.22f, blink ? 0.2f : 0.12f); labels[i].color = on ? Bright : Soft; Put(values[i], typing.rgb[i].ToString()); for (int k = 0; k < 9; k++) bars[i * 9 + k].color = k < typing.rgb[i] ? Hues[i] : new Color(1, 0.725f, 0.22f, 0.1f); }
                int fur = Catalog.TypedFur(typing.rgb[0], typing.rgb[1], typing.rgb[2]); Color c = Catalog.FurColor(fur); you.color = Palette.Fur(fur); youText.color = c.r * 0.3f + c.g * 0.6f + c.b * 0.1f > 0.22f ? Palette.Hex(0x17110a) : Palette.Hex(0xfff3d8); return;
            }
            Put(typedCode, typing.code + cur); RoomState r = Room; Put(room, r ? $"You\u2019re in {r.Info.code}, {(r.Info.open ? "public" : "private")}, {r.Count} of {Catalog.MaxPlayers}{(Session.Instance.Everywhere ? "" : ", Wi-Fi only. " + Session.Instance.Trouble)}" : ""); _ = Low;
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Clear() => Focused = Hears = false;
    }
}
