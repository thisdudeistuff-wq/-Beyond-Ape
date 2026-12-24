using System;
using BeyondApe.Core;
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
        private readonly Acoustics feel = new Acoustics(); private RoomFilter room; private float felt; private bool ringing;
        /// <summary>What their mouth is doing while they speak.</summary>
        public readonly MouthShape Lips = new MouthShape();
        /// <summary>The room this voice is speaking in.</summary>
        public RoomShape Around => feel.Now;

        /// <summary>Heard within the last quarter second.</summary>
        public bool Live => Time.unscaledTime - heard < 0.26f;

        private void Awake()
        {
            outRate = AudioSettings.outputSampleRate; source = GetComponent<AudioSource>(); if (!ones) { ones = AudioClip.Create("Voice carrier", 4096, 1, outRate, false); var d = new float[4096]; for (int i = 0; i < d.Length; i++) d[i] = 1; ones.SetData(d, 0); }
            source.clip = ones; source.loop = true; source.spatialBlend = 1; source.dopplerLevel = 0; source.volume = 0; Sound.Flat(source); room = new RoomFilter(outRate);
        }
        private void OnEnable() => source.Play();

        public void Receive(byte seq, byte[] data)
        {
            if (Off || lastSeq >= 0 && (byte)(seq - lastSeq) > 200) return; lastSeq = seq; int n = Adpcm.Decode(data, pcm); if (n == 0) return; float s = 0; for (int i = 0; i < n; i++) s += pcm[i] * pcm[i]; level = Mathf.Min(1, Mathf.Sqrt(s / n) * 7); heard = Time.unscaledTime; Lips.Hear(pcm, n, target);
            Remember(n);
            lock (gate) { if (write - readAt > Size * 0.6) readAt = write - MicCapture.Rate * target; for (int i = 0; i < n; i++) ring[(write + i) % Size] = pcm[i]; write += n; }
        }

        // ---- the last thing they said, for a few minutes, in this headset only. Nothing is saved and nothing is sent.
        private const float Shortest = 0.7f, Longest = 2.4f; private float[] saying; private int said; private float spokeAt = -9, keptAt; private float[] kept; private bool hushed;
        private void Remember(int n)
        {
            if (hushed || Settings.Data.softScares) { said = 0; kept = null; return; } saying ??= new float[(int)(MicCapture.Rate * Longest)]; float now = Time.unscaledTime; if (now - spokeAt > 0.45f) Keep(); spokeAt = now; if (said == 0 && level < 0.05f) return;
            int k = Mathf.Min(n, saying.Length - said); if (k <= 0) return; Array.Copy(pcm, 0, saying, said, k); said += k;
        }
        private void Keep()
        {
            if (said > MicCapture.Rate * Shortest) { kept = new float[said]; int edge = MicCapture.Rate / 40; for (int i = 0; i < said; i++) kept[i] = saying[i] * Mathf.Min(1, Mathf.Min(i, said - 1 - i) / (float)edge) * 1.5f; keptAt = Time.unscaledTime; } said = 0;
        }
        /// <summary>The last whole thing they said, if it was not long ago. Null when there is none, or when this player has been muted.</summary>
        public AudioClip Echo()
        {
            if (said > 0 && Time.unscaledTime - spokeAt > 0.45f) Keep(); if (kept == null || hushed || Settings.Data.softScares || Time.unscaledTime - keptAt > 420) return null;
            AudioClip c = AudioClip.Create("Something they said", kept.Length, 1, MicCapture.Rate, false); c.SetData(kept, 0); kept = null; return c;
        }

        /// <summary>Keep the voice at the speaker's mouth.</summary>
        /// <returns>Loudness, for moving their jaw.</returns>
        public float Place(Vector3 at, bool muted, float dt)
        {
            hushed = muted || Off; if (hushed) { said = 0; kept = null; } transform.position = at; Vector3 ear = Sound.Ear; float d = Vector3.Distance(at, ear); if ((check -= dt) < 0) { check = 0.2f; walled = Sound.Dulled(at); }
            float near = 1.5f / (1.5f + 1.25f * Mathf.Max(0, d - 1.5f)), edge = d > 24 ? 0 : 1 - Mathf.Pow(Mathf.Max(0, (d - 14) / 10), 2), want = muted || Off ? 0 : near * edge * (walled > 0 ? 0.7f : 1) * Mathf.Pow(Settings.Data.voice, 1.5f) * Mathf.Pow(Settings.Data.master, 1.5f) * 1.35f;
            source.volume = Mathf.MoveTowards(source.volume, want, dt * 6); source.reverbZoneMix = 0; Room(at, d, dt); muffle.cutoffFrequency = Mathf.Lerp(muffle.cutoffFrequency, Mathf.Min(Sound.Pitch, walled > 0 ? 750 : 12000 - Mathf.Min(8000, d * 320)), Mathf.Min(1, dt * 12)); if (!Live) level = 0; if (muted || Off) Lips.Shut(); Lips.Step(dt, Live && !hushed); return muted ? 0 : level;
        }

        /// <summary>
        /// A voice takes on the room it is spoken in, and a little of the one it is heard in. Next to you it is nearly dry; across a hall you hear more hall than voice.
        /// </summary>
        private void Room(Vector3 at, float d, float dt)
        {
            if (!PhysicsWorld.Ready || !Level.Current || feel.Known && (felt -= dt) > 0) return; Zone z = Level.Current.Here; int id = Level.Current.Nav.ZoneAt(at); if (z.id != id) foreach (Zone q in Level.Current.zones) if (q.id == id) { z = q; break; }
            if (feel.Feel(PhysicsWorld.Instance, at, feel.Known ? 3 : 18, z.reverb)) felt = 0.35f; RoomShape r = RoomShape.Mix(feel.Now, Sound.Room, 0.35f); float away = Mathf.Clamp01(d / 14); room.Tail = r.tail; room.Bright = Mathf.Min(r.bright, 5200); room.Wet = Mathf.Max(0, r.wet - 0.07f) * (0.75f + 1.15f * away); room.Echo = r.echo * (0.32f + 0.5f * away); room.EchoTime = Mathf.Clamp(2 * Mathf.Min(r.far, 48) / 343, 0.06f, 0.42f);
        }

        private void OnAudioFilterRead(float[] data, int channels)
        {
            lock (gate)
            {
                room.Prepare(); double have = (write - readAt) / MicCapture.Rate; if (!running && have >= target) running = true; if (running && have < 0.004) { running = false; target = Mathf.Min(0.16f, target + 0.012f); } if (have > target) target = Mathf.Max(0.05f, target - 0.00002f);
                double step = (double)MicCapture.Rate / outRate * (have > target + 0.08 ? 1.05 : have > target + 0.03 ? 1.01 : 1); // catch up gently rather than skip
                for (int i = 0; i < data.Length; i += channels)
                {
                    bool on = running && write - readAt > 1.01; gain += ((on ? 1 : 0) - gain) * 0.02f; float v = 0; if (on) { long a = (long)readAt; float f = (float)(readAt - a); v = (ring[a % Size] * (1 - f) + ring[(a + 1) % Size] * f) * gain; readAt += step; }
                    if (on || ringing) { room.Step(v, out float l, out float q); float mid = channels > 1 ? (data[i] + data[i + 1]) * 0.5f : data[i]; for (int c = 0; c < channels; c++) data[i + c] = data[i + c] * v + mid * ((c & 1) == 0 ? l : q); } else for (int c = 0; c < channels; c++) data[i + c] = 0;
                }
                ringing = running || !room.Silent;
            }
        }
    }
}
