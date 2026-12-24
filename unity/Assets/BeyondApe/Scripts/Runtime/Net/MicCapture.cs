using System;
using BeyondApe.Core;
using UnityEngine;
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine.Android;
#endif

namespace BeyondApe
{
    public enum MicState { None, On, Off, Blocked }

    /// <summary>Listens to the microphone, decides when somebody is speaking, and sends 40 ms frames.</summary>
    public sealed class MicCapture : MonoBehaviour
    {
        public static MicCapture Instance { get; private set; }
        public const int Rate = 16000, Frame = 640;

        public MicState State { get; private set; } = MicState.None;
        public bool Talking { get; private set; }
        public float Level { get; private set; }
        /// <summary>What our own mouth is doing, for the mirror.</summary>
        public readonly MouthShape Lips = new MouthShape();
        /// <summary>Push-to-talk button held.</summary>
        [NonSerialized] public bool pushed;
        public event Action Changed;

        private AudioClip clip; private string device; private int read, hang; private float floor = 0.004f, frac, last, hp, hpIn, lp; private float[] chunk = new float[0]; private readonly float[] frame = new float[Frame]; private int filled; private byte seq; private Adpcm.State coder; private float retry;

        private void Awake() => Instance = this;
        private void OnDestroy() { Close(); if (Instance == this) Instance = null; }
        private void OnApplicationPause(bool paused) { if (paused) Close(); else if (State == MicState.On) Open(); }

        public void Enable()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!Permission.HasUserAuthorizedPermission(Permission.Microphone))
            {
                var c = new PermissionCallbacks(); c.PermissionGranted += _ => Open(); c.PermissionDenied += _ => Set(MicState.Blocked); Permission.RequestUserPermission(Permission.Microphone, c); return;
            }
#endif
            Open();
        }
        public void Mute() { Close(); Set(MicState.Off); }
        public void Toggle() { bool on = State != MicState.On; Settings.Set(s => s.mic = on); if (on) Enable(); else Mute(); }
        private void Set(MicState s) { State = s; if (s != MicState.On) { Talking = false; Level = 0; } Changed?.Invoke(); }

        private void Open()
        {
            Close(); if (Microphone.devices.Length == 0) { Set(MicState.Blocked); return; }
            device = null; foreach (string d in Microphone.devices) if (d.IndexOf("oculus", StringComparison.OrdinalIgnoreCase) >= 0 || d.IndexOf("quest", StringComparison.OrdinalIgnoreCase) >= 0 || d.IndexOf("index", StringComparison.OrdinalIgnoreCase) >= 0 || d.IndexOf("vive", StringComparison.OrdinalIgnoreCase) >= 0) { device = d; break; }
            Microphone.GetDeviceCaps(device, out int min, out int max); int rate = min == 0 && max == 0 ? Rate : Mathf.Clamp(Rate, min, max); clip = Microphone.Start(device, true, 1, rate); read = filled = 0; frac = 0; Set(clip ? MicState.On : MicState.Blocked);
        }
        private void Close() { if (clip) { Microphone.End(device); Destroy(clip); clip = null; } }

        private void Update()
        {
            Lips.Step(Time.unscaledDeltaTime, Talking); if (State != MicState.On || !clip) return; if (!Microphone.IsRecording(device)) { if ((retry -= Time.unscaledDeltaTime) < 0) { retry = 3; Open(); } return; }
            int at = Microphone.GetPosition(device), n = Mathf.Min((at - read + clip.samples) % clip.samples, clip.samples - read); if (n <= 0) return; // what lies past the end of the loop is read next frame
            if (chunk.Length < clip.samples * clip.channels) chunk = new float[clip.samples * clip.channels]; clip.GetData(chunk.AsSpan(0, n * clip.channels), read); read = (read + n) % clip.samples;
            float step = (float)clip.frequency / Rate, k = Mathf.Min(1, 2 * Mathf.PI * 7000f / clip.frequency / (1 + 2 * Mathf.PI * 7000f / clip.frequency) * 1.6f), a = 1 - 2 * Mathf.PI * 90f / clip.frequency;
            for (int i = 0; i < n; i++)
            {
                float x = chunk[i * clip.channels]; hp = a * (hp + x - hpIn); hpIn = x; float now = step > 1.05f ? lp += (hp - lp) * k : hp; // no rumble, no hiss folding back in
                while (frac <= 1) { frame[filled++] = last + (now - last) * frac; frac += step; if (filled == Frame) { filled = 0; Ship(); } }
                frac -= 1; last = now;
            }
        }
        private void Ship()
        {
            float s = 0; for (int i = 0; i < Frame; i++) s += frame[i] * frame[i]; float rms = Mathf.Sqrt(s / Frame);
            // The gate follows the room's noise floor, opens fast, and hangs on through short pauses.
            floor += (Mathf.Min(rms, 0.03f) - floor) * (rms < floor ? 0.08f : 0.0015f); bool open = Settings.Data.pushToTalk ? pushed : rms > Mathf.Max(0.0055f, floor * 2.6f); if (open) hang = 14; else if (hang > 0) hang--;
            Talking = hang > 0; Level += ((Talking ? Mathf.Min(1, rms * 7) : 0) - Level) * 0.5f; if (!Talking || !NetPlayer.Mine || !NetPlayer.Mine.IsSpawned) return;
            Lips.Hear(frame, Frame, 0); NetPlayer.Mine.SpeakRpc(++seq, Adpcm.Encode(frame, Frame, ref coder));
        }
    }
}
