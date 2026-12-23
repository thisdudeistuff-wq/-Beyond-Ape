using System;
using UnityEngine;

namespace BeyondApe
{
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
