using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BeyondApe
{
    /// <summary>One of several: a row of buttons where one is lit.</summary>
    [Serializable] public sealed class UiChoice
    {
        public UiButton[] options = new UiButton[0];
        public void Bind(Action<int> pick) { for (int i = 0; i < options.Length; i++) { int k = i; options[i].Clicked += () => pick(k); } }
        public void Show(int at) { for (int i = 0; i < options.Length; i++) options[i].Chosen = i == at; }
    }
    /// <summary>A slider with its value beside it.</summary>
    [Serializable] public sealed class UiSlide
    {
        public GameObject row; public Slider slider; public TMP_Text value;
        public void Bind(Action<float> set) => slider.onValueChanged.AddListener(v => set(v));
        public void Show(float v, string text = null) { if (!Mathf.Approximately(slider.value, v)) slider.SetValueWithoutNotify(v); value.text = text ?? Mathf.RoundToInt(v * 100) + "%"; }
    }
    /// <summary>An on-off switch.</summary>
    [Serializable] public sealed class UiSwitch
    {
        public Toggle toggle; public Image track; public RectTransform knob; public TMP_Text sub;
        public void Bind(Action<bool> set) => toggle.onValueChanged.AddListener(v => { Sound.Ui("ui_click", 0.7f); set(v); });
        public void Show(bool on) { toggle.SetIsOnWithoutNotify(on); track.color = on ? Palette.Accent : Palette.Off; knob.anchorMin = knob.anchorMax = new Vector2(on ? 0.74f : 0.26f, 0.5f); knob.anchoredPosition = Vector2.zero; knob.GetComponent<Image>().color = on ? Palette.Ink : Palette.Dim; }
    }

    /// <summary>
    /// A screen in the world, on a canvas of its own or, like the lobby computer, with one among its children. It redraws only when something it shows has changed and somebody is close enough to read it.
    /// </summary>
    public abstract class Panel : MonoBehaviour
    {
        [Tooltip("Farther than this it stops updating, in metres.")] public float readable = 18; private bool dirty = true; private float check;
        protected virtual void OnEnable() { RoomState.Changed += Dirty; Profile.Changed += Dirty; Settings.Changed += Dirty; Party.Changed += Dirty; if (Session.Instance) Session.Instance.Changed += Dirty; if (MicCapture.Instance) MicCapture.Instance.Changed += Dirty; dirty = true; }
        protected virtual void OnDisable() { RoomState.Changed -= Dirty; Profile.Changed -= Dirty; Settings.Changed -= Dirty; Party.Changed -= Dirty; if (Session.Instance) Session.Instance.Changed -= Dirty; if (MicCapture.Instance) MicCapture.Instance.Changed -= Dirty; }
        public void Dirty() => dirty = true;
        protected virtual void LateUpdate()
        {
            if (Every > 0 && (check -= Time.deltaTime) < 0) { check = Every; dirty = true; } if (!dirty) return; PlayerRig p = PlayerRig.Instance; if (p && (p.Head - transform.position).sqrMagnitude > readable * readable) return; dirty = false; Draw();
        }
        /// <summary>Seconds between redraws for things that change by themselves, such as clocks. 0 for never.</summary>
        protected virtual float Every => 0;
        protected abstract void Draw();
        protected static RoomState Room => RoomState.Instance && RoomState.Instance.IsSpawned ? RoomState.Instance : null;
        /// <summary>Set text only when it differs, which saves rebuilding the letters.</summary>
        protected static void Put(TMP_Text t, string s) { if (t.text != s) t.text = s; }
    }
}
