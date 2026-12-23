using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BeyondApe
{
    public enum ButtonStyle { Plain, Main, Danger, Card, Tube }

    /// <summary>A button for fingertips and pointers: a Unity Button plus the game's look, sound and vibration.</summary>
    [RequireComponent(typeof(Button))]
    public sealed class UiButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        public Button button; public Image face, edge, icon; public TMP_Text label, sub; public ButtonStyle style; public bool silent;
        public event Action Clicked;
        private bool over, down, chosen;

        private void Awake() { button.onClick.AddListener(Click); Paint(); }
        private void OnDisable() { over = down = false; Paint(); }
        private void Click() { if (!silent) Sound.Ui("ui_click", 0.7f); Clicked?.Invoke(); }

        public bool Usable { get => button.interactable; set { if (button.interactable == value) return; button.interactable = value; Paint(); } }
        /// <summary>Lit up: the current tab, the picked item.</summary>
        public bool Chosen { get => chosen; set { if (chosen == value) return; chosen = value; Paint(); } }
        public string Text { set { if (label && label.text != value) label.text = value; } }
        public string Sub { set { if (sub && sub.text != value) sub.text = value; } }
        public Sprite Icon { set { if (!icon) return; icon.sprite = value; if (icon.gameObject.activeSelf != (bool)value) icon.gameObject.SetActive(value); } }

        public void OnPointerEnter(PointerEventData e) { over = true; if (button.interactable) PlayerRig.Instance?.Buzz(HandOf(e), 0.08f, 0.008f); Paint(); }
        public void OnPointerExit(PointerEventData e) { over = down = false; Paint(); }
        public void OnPointerDown(PointerEventData e) { down = true; if (button.interactable) PlayerRig.Instance?.Buzz(HandOf(e), 0.35f, 0.02f); Paint(); }
        public void OnPointerUp(PointerEventData e) { down = false; Paint(); }
        /// <summary>Which hand is pointing: 0 left, 1 right.</summary>
        public static int HandOf(PointerEventData e) => e is UnityEngine.XR.Interaction.Toolkit.UI.TrackedDeviceEventData t && t.interactor is UnityEngine.XR.Interaction.Toolkit.Interactors.XRBaseInteractor i && i.handedness == UnityEngine.XR.Interaction.Toolkit.Interactors.InteractorHandedness.Left ? 0 : 1;

        private static readonly Color Plain = Palette.Hex(0x2b2c23), Lit = Palette.Hex(0x3a3522), DangerFill = Palette.Hex(0x3a1d15), DangerText = Palette.Hex(0xffb09e), Shut = Palette.Hex(0x1a1b15), ShutText = Palette.Hex(0x5d5b4c), Glow = Palette.Hex(0xffc247);
        private void Paint()
        {
            if (!face) return; bool on = button.interactable; Color f, t, l;
            if (style == ButtonStyle.Card) { f = chosen ? Palette.Chosen : Palette.Card; t = Palette.Text; l = chosen ? Palette.Accent : Palette.Line; }
            else if (style == ButtonStyle.Tube) { f = chosen ? Glow : new Color(1, 0.725f, 0.22f, 0.07f); t = chosen ? Palette.Hex(0x1a1003) : Palette.Hex(0xd59a3a); l = chosen ? Glow : Palette.Hex(0x5a3c14); }
            else if (!on) { f = Shut; t = ShutText; l = Palette.Off; } else if (style == ButtonStyle.Main) { f = Palette.Accent; t = Palette.Ink; l = Palette.Hex(0xffe07a); } else if (style == ButtonStyle.Danger) { f = DangerFill; t = DangerText; l = Palette.Hex(0x7a3a29); } else { f = chosen ? Lit : Plain; t = chosen ? Palette.Accent : Palette.Text; l = chosen ? Palette.Accent : Palette.Hex(0x4c4c3b); }
            if (on && over) f = Color.Lerp(f, style == ButtonStyle.Main ? Color.white : new Color(1, 0.93f, 0.7f), down ? 0.34f : 0.16f); face.color = f; if (edge) edge.color = l; if (style == ButtonStyle.Card) return; if (label) label.color = t; if (sub) sub.color = t; if (icon) icon.color = t;
        }
    }
}
