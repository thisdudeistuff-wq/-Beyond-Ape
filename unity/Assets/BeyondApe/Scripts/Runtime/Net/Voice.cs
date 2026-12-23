using System;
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
            if (State != MicState.On || !clip) return; if (!Microphone.IsRecording(device)) { if ((retry -= Time.unscaledDeltaTime) < 0) { retry = 3; Open(); } return; }
            int at = Microphone.GetPosition(device), n = (at - read + clip.samples) % clip.samples; if (n <= 0) return; if (chunk.Length != n * clip.channels) chunk = new float[n * clip.channels]; clip.GetData(chunk, read); read = at;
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
            NetPlayer.Mine.SpeakRpc(++seq, Adpcm.Encode(frame, Frame, ref coder));
        }
    }

    /// <summary>
    /// A friend's voice, coming from their mouth. The audio source plays a steady "1" so Unity does the 3D placement,
    /// and the received speech is multiplied in as it goes past, which keeps the delay short.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public sealed class VoiceOut : MonoBehaviour
    {
        public AudioLowPassFilter muffle; [NonSerialized] public bool Off;
        private const int Size = MicCapture.Rate;
        private readonly float[] ring = new float[Size], pcm = new float[MicCapture.Frame]; private readonly object gate = new object();
        private long write; private double readAt; private bool running; private float target = 0.06f, gain, level, heard = -9, check, walled; private int outRate = 48000, lastSeq = -1; private AudioSource source; private static AudioClip ones;

        /// <summary>Heard within the last quarter second.</summary>
        public bool Live => Time.unscaledTime - heard < 0.26f;

        private void Awake()
        {
            outRate = AudioSettings.outputSampleRate; source = GetComponent<AudioSource>(); if (!ones) { ones = AudioClip.Create("Voice carrier", 4096, 1, outRate, false); var d = new float[4096]; for (int i = 0; i < d.Length; i++) d[i] = 1; ones.SetData(d, 0); }
            source.clip = ones; source.loop = true; source.spatialBlend = 1; source.dopplerLevel = 0; source.volume = 0; Sound.Flat(source);
        }
        private void OnEnable() => source.Play();

        public void Receive(byte seq, byte[] data)
        {
            if (Off || lastSeq >= 0 && (byte)(seq - lastSeq) > 200) return; lastSeq = seq; int n = Adpcm.Decode(data, pcm); if (n == 0) return; float s = 0; for (int i = 0; i < n; i++) s += pcm[i] * pcm[i]; level = Mathf.Min(1, Mathf.Sqrt(s / n) * 7); heard = Time.unscaledTime;
            lock (gate) { if (write - readAt > Size * 0.6) readAt = write - MicCapture.Rate * target; for (int i = 0; i < n; i++) ring[(write + i) % Size] = pcm[i]; write += n; }
        }

        /// <summary>Keep the voice at the speaker's mouth.</summary>
        /// <returns>Loudness, for moving their jaw.</returns>
        public float Place(Vector3 at, bool muted, float dt)
        {
            transform.position = at; Vector3 ear = Sound.Ear; float d = Vector3.Distance(at, ear); if ((check -= dt) < 0) { check = 0.2f; walled = PhysicsWorld.Instance.Sees(ear, at) ? 0 : 1; }
            float near = 1.5f / (1.5f + 1.25f * Mathf.Max(0, d - 1.5f)), edge = d > 24 ? 0 : 1 - Mathf.Pow(Mathf.Max(0, (d - 14) / 10), 2), want = muted || Off ? 0 : near * edge * (walled > 0 ? 0.7f : 1) * Mathf.Pow(Settings.Data.voice, 1.5f) * Mathf.Pow(Settings.Data.master, 1.5f) * 1.35f;
            source.volume = Mathf.MoveTowards(source.volume, want, dt * 6); source.reverbZoneMix = Mathf.Min(0.6f, d * 0.05f); muffle.cutoffFrequency = Mathf.Lerp(muffle.cutoffFrequency, walled > 0 ? 750 : 12000 - Mathf.Min(8000, d * 320), Mathf.Min(1, dt * 12)); if (!Live) level = 0; return muted ? 0 : level;
        }

        private void OnAudioFilterRead(float[] data, int channels)
        {
            lock (gate)
            {
                double have = (write - readAt) / MicCapture.Rate; if (!running && have >= target) running = true; if (running && have < 0.004) { running = false; target = Mathf.Min(0.16f, target + 0.012f); } if (have > target) target = Mathf.Max(0.05f, target - 0.00002f);
                double step = (double)MicCapture.Rate / outRate * (have > target + 0.08 ? 1.05 : have > target + 0.03 ? 1.01 : 1); // catch up gently rather than skip
                for (int i = 0; i < data.Length; i += channels)
                {
                    bool on = running && write - readAt > 1.01; gain += ((on ? 1 : 0) - gain) * 0.02f; float v = 0; if (on) { long a = (long)readAt; float f = (float)(readAt - a); v = (ring[a % Size] * (1 - f) + ring[(a + 1) % Size] * f) * gain; readAt += step; }
                    for (int c = 0; c < channels; c++) data[i + c] *= v;
                }
            }
        }
    }
}
