using System;
using System.Collections.Generic;
using BeyondApe.Core;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>A sound that keeps going, attached to something that moves.</summary>
    public sealed class Loop
    {
        internal AudioSource source; internal AudioLowPassFilter muffle; internal float check, walled, fade = 0.12f; internal bool ending;
        public Vector3 pos; public float gain, rate = 1, near = 1.2f, max = 30;
        public void Stop(float seconds = 0.15f) { ending = true; fade = Mathf.Max(0.02f, seconds); }
        public bool Alive => source;
    }

    /// <summary>
    /// Everything audible. A fixed pool of 3D audio sources; each is placed in the world, quietens with distance, is muffled behind walls,
    /// and picks up the echo of the room you are standing in: a tail that fits its size, and separate echoes from far walls.
    /// </summary>
    [DefaultExecutionOrder(40)]
    public sealed class Sound : MonoBehaviour
    {
        private sealed class Shot { public bool sharp; public AudioSource s; public AudioLowPassFilter lp; public float gain, near, max, check, walled, until, dull = 22000; public bool world; public string id; }
        private sealed class Bed { public AudioSource s; public AudioLowPassFilter lp; public float want, now; }

        private static Sound me;
        public static Vector3 Ear { get; private set; }
        /// <summary>Something was played that a caption might describe, and where.</summary>
        public static event Action<string, Vector3?> Heard;

        public SoundBank bank; public AudioReverbZone echo; [Range(8, 48)] public int voices = 28;
        private readonly List<Shot> shots = new List<Shot>(); private readonly List<Loop> loops = new List<Loop>(); private readonly Dictionary<string, Bed> beds = new Dictionary<string, Bed>(); private readonly Stack<AudioSource> spare = new Stack<AudioSource>();
        private static AnimationCurve flat; private Transform ear; private readonly Acoustics feel = new Acoustics(); private RoomShape now; private static string character = "room";
        private struct Later { public AudioClip clip; public Vector3 at; public float when, gain, rate, near, max; } private readonly List<Later> later = new List<Later>();
        /// <summary>What the place the listener is in does to sound.</summary>
        public static RoomShape Room => me ? me.now : default;

        private void Awake()
        {
            me = this; for (int i = 0; i < voices; i++) { AudioSource s = Make(); shots.Add(new Shot { s = s, lp = s.GetComponent<AudioLowPassFilter>() }); } now = feel.Now; Echo();
        }
        private void OnDestroy() { if (me == this) me = null; }
        /// <summary>Distance is worked out here, with walls in mind, so Unity's own falloff is switched off.</summary>
        public static void Flat(AudioSource s) { flat ??= AnimationCurve.Constant(0, 1, 1); s.rolloffMode = AudioRolloffMode.Custom; s.maxDistance = 500; s.SetCustomCurve(AudioSourceCurveType.CustomRolloff, flat); }
        private AudioSource Make()
        {
            if (spare.Count > 0) return spare.Pop(); var g = new GameObject("Voice"); g.transform.SetParent(transform, false); AudioSource s = g.AddComponent<AudioSource>(); s.playOnAwake = false; s.dopplerLevel = 0; Flat(s); g.AddComponent<AudioLowPassFilter>().cutoffFrequency = 22000; return s;
        }

        private static float Master => Mathf.Pow(Settings.Data.master, 1.5f) * still; private static float Effects => Mathf.Pow(Settings.Data.master, 1.15f) * Mathf.Pow(Settings.Data.effects, 1.15f); private static float Ambience => Master * Mathf.Pow(Settings.Data.ambience, 1.5f);
        private static float Falloff(float d, float near, float max) { float k = d / max; return near / (near + 1.15f * Mathf.Max(0, d - near)) * (k >= 1 ? 0 : 1 - Mathf.Pow(Mathf.Max(0, (k - 0.6f) / 0.4f), 2)); }

        private static float still = 1, hushed;
        /// <summary>The whole building holds its breath for a moment: everything but voices goes quiet. Zero ends it at once.</summary>
        public static void Hush(float seconds) { hushed = seconds > 0 ? Time.time + seconds : 0; if (seconds <= 0) still = 1; }
        private static bool sharp;
        /// <summary>A sound that is heard even while the building holds its breath.</summary>
        public static void Sharp(string id, Vector3 at, float gain = 1, float rate = 1, float near = 1.2f, float max = 30, float wet = 0.5f) { sharp = true; Play(id, at, gain, rate, near, max, wet); sharp = false; }
        /// <summary>Something that was said once, said again from somewhere else.</summary>
        public static void Again(AudioClip c, Vector3 at, float gain, float rate)
        {
            if (!me || !c) return; Shot free = null; foreach (Shot x in me.shots) if (!x.s.isPlaying) { free = x; break; } if (free == null) return;
            free.world = true; free.gain = gain; free.near = 2.2f; free.max = 40; free.check = 0.18f; free.id = "again"; free.sharp = true; Heard?.Invoke("again", at); free.walled = Dulled(at); free.dull = 3600; AudioSource s = free.s; s.Stop(); s.clip = c; s.loop = false; s.pitch = rate; s.spatialBlend = 1; s.reverbZoneMix = 1; s.priority = 64; s.transform.position = at; free.lp.cutoffFrequency = free.walled > 0 ? 900 : free.dull; s.volume = me.Volume(free); s.Play();
        }

        // ================================================================================================ one-shots
        /// <summary>A sound with no place, such as a menu click.</summary>
        public static void Ui(string id, float gain = 1, float rate = 1) => me?.Emit(id, null, gain * 0.7f, rate, 1, 1, 0, 0);
        /// <summary>A sound at a point in the world.</summary>
        /// <param name="near">Within this distance it is at full volume.</param><param name="max">Beyond this it is silent.</param>
        public static void Play(string id, Vector3 at, float gain = 1, float rate = 1, float near = 1.2f, float max = 30, float wet = 0.5f) => me?.Emit(id, at, gain, rate, near, max, wet, 0.08f);

        private void Emit(string id, Vector3? at, float gain, float rate, float near, float max, float wet, float vary)
        {
            float d = at.HasValue ? Vector3.Distance(at.Value, Ear) : 0; if (at.HasValue && d > max) return; Heard?.Invoke(id, at); AudioClip c = bank.Pick(id); if (!c) return;
            Shot free = null; float quiet = gain / (1 + d); foreach (Shot x in shots) { if (!x.s.isPlaying) { free = x; break; } float v = x.gain / (1 + (x.world ? Vector3.Distance(x.s.transform.position, Ear) : 0)); if (v < quiet) { quiet = v; free = x; } } if (free == null) return;
            free.world = at.HasValue; free.gain = gain; free.near = near; free.max = max; free.check = 0.18f; free.sharp = sharp; free.id = id; free.walled = 0; free.dull = 22000; AudioSource s = free.s; s.Stop(); s.clip = c; s.loop = false; s.pitch = rate * (1 + (UnityEngine.Random.value - 0.5f) * vary) * (at.HasValue && Time.timeScale < 0.99f ? 0.62f : 1); s.spatialBlend = at.HasValue ? 1 : 0; s.reverbZoneMix = at.HasValue ? wet * Mathf.Min(1.1f, 0.75f + d * 0.05f) : 0; s.priority = at.HasValue ? 128 : 32;
            if (at.HasValue) { s.transform.position = at.Value; free.walled = Dulled(at.Value); } free.lp.cutoffFrequency = Mathf.Min(Pitch, free.walled > 0 ? 900 : 22000); s.volume = Volume(free); s.Play(); if (at.HasValue) Bounce(c, at.Value, gain, s.pitch, near, max, d);
        }
        /// <summary>A loud sound comes back from the far end of a big room or a long hallway, once from each end, later the farther it is.</summary>
        private void Bounce(AudioClip c, Vector3 at, float gain, float rate, float near, float max, float d)
        {
            float heard = gain * Falloff(d, near, max); if (now.echo < 0.12f || heard < 0.16f || later.Count > 7 || c.length > 4) return; One(now.farEnd, 0.42f); if (now.narrow > 2.4f || now.volume > 900) One(now.backEnd, 0.26f);
            void One(Vector3 wall, float k) { float way = (wall - at).magnitude + (Ear - wall).magnitude, gap = (way - d) / 343; if (gap < 0.045f || gap > 0.6f) return; later.Add(new Later { clip = c, at = wall, when = Time.time + gap, gain = heard * k * now.echo * 1.5f, rate = rate, near = 60, max = 400 }); }
        }
        private void Echoes()
        {
            for (int i = later.Count - 1; i >= 0; i--)
            {
                Later e = later[i]; if (Time.time < e.when) continue; later.RemoveAt(i); Shot free = null; foreach (Shot x in shots) if (!x.s.isPlaying) { free = x; break; } if (free == null) continue;
                free.world = true; free.gain = e.gain; free.near = e.near; free.max = e.max; free.check = 99; free.id = "echo"; free.sharp = false; free.walled = 0; free.dull = 2600 + 1400 * Mathf.Clamp01(now.bright / 7000); AudioSource s = free.s; s.clip = e.clip; s.loop = false; s.pitch = e.rate * 0.995f; s.spatialBlend = 1; s.reverbZoneMix = 1; s.priority = 160; s.transform.position = e.at; free.lp.cutoffFrequency = free.dull; s.volume = Volume(free); s.Play();
            }
        }
        /// <summary>Is there a wall between this and the ear, or the surface of a pool?</summary>
        public static float Dulled(Vector3 at) => !PhysicsWorld.Instance.Sees(Ear, at) || WaterVolume.Any && Deep(at) != under ? 1 : 0;
        private static bool Deep(Vector3 at) => WaterVolume.HeightAt(at) > at.y + 0.04f;
        private static bool under; private static float sunk;
        /// <summary>The highest pitch that still gets through to the ear: everything, unless the head is under water.</summary>
        public static float Pitch => sunk < 0.01f ? 22000 : Mathf.Lerp(6500, 520, Mathf.Sqrt(sunk));
        private float Volume(Shot x) => x.gain * Effects * (x.sharp ? 1 : still) * (x.world ? Falloff(Vector3.Distance(x.s.transform.position, Ear), x.near, x.max) * (x.walled > 0 ? 0.75f : 1) : 1);

        // ================================================================================================ loops and beds
        public static Loop Loop(string id, Vector3 at, float gain, float near = 1.2f, float max = 30, float wet = 0.5f, bool fromStart = false)
        {
            var l = new Loop { pos = at, gain = gain, near = near, max = max }; if (!me) return l; AudioClip c = me.bank.Pick(id); if (!c) return l; AudioSource s = me.Make(); l.source = s; l.muffle = s.GetComponent<AudioLowPassFilter>();
            s.clip = c; s.loop = true; s.spatialBlend = 1; s.volume = 0; s.pitch = 1; s.priority = 90; s.reverbZoneMix = wet; s.transform.position = at; s.timeSamples = fromStart ? 0 : UnityEngine.Random.Range(0, c.samples); s.Play(); me.loops.Add(l); return l;
        }
        /// <summary>Ask for a background layer this frame. Layers nobody asks for fade away.</summary>
        public static void Layer(string id, float gain) { if (!me) return; if (me.beds.TryGetValue(id, out Bed b)) b.want = Mathf.Max(b.want, gain); else if (gain > 0.004f) me.AddBed(id, gain); }
        private void AddBed(string id, float gain)
        {
            AudioClip c = bank.Pick(id); if (!c) return; AudioSource s = Make(); s.clip = c; s.loop = true; s.spatialBlend = 0; s.reverbZoneMix = 0; s.volume = 0; s.pitch = 1; s.priority = 16; s.GetComponent<AudioLowPassFilter>().cutoffFrequency = 22000; if (!id.StartsWith("m_", StringComparison.Ordinal)) s.timeSamples = UnityEngine.Random.Range(0, c.samples); s.Play(); beds[id] = new Bed { s = s, lp = s.GetComponent<AudioLowPassFilter>(), want = gain };
        }
        /// <summary>The character of the place the listener is in: room, hall, shaft, wet, tunnel, metal, baths or open. Its size is measured, not told.</summary>
        public static void Space(string kind) { if (kind != null) character = kind; }
        /// <summary>Somewhere else entirely: forget the last room at once.</summary>
        public static void Moved() { if (me) { me.feel.Forget(); me.later.Clear(); } }
        private void Echo()
        {
echo.reverbPreset = AudioReverbPreset.User; echo.minDistance = 40; echo.maxDistance = 60; float mean = Mathf.Sqrt(now.near * Mathf.Max(now.near, now.far));
            echo.room = Mathf.RoundToInt(Mathf.Clamp(2000 * Mathf.Log10(now.wet * 1.9f), -5000, 0)); echo.roomHF = Mathf.RoundToInt(Mathf.Lerp(-2600, -250, Mathf.InverseLerp(2600, 7000, now.bright))); echo.roomLF = Mathf.RoundToInt(Mathf.Lerp(-900, 0, now.deep)); echo.LFReference = 250; echo.HFReference = 5000; echo.decayTime = Mathf.Clamp(now.tail, 0.15f, 12); echo.decayHFRatio = Mathf.Clamp(now.bright / 7400, 0.3f, 0.95f);
            echo.reflections = Mathf.RoundToInt(Mathf.Lerp(-900, -2200, Mathf.InverseLerp(3, 25, mean))); echo.reflectionsDelay = Mathf.Clamp(2 * mean / 343, 0.004f, 0.12f); echo.reverb = Mathf.RoundToInt(Mathf.Lerp(-200, 300, Mathf.InverseLerp(60, 2000, now.volume))); echo.reverbDelay = Mathf.Clamp(mean / 343, 0.005f, 0.09f); echo.diffusion = now.narrow > 3 ? 62 : 100; echo.density = 100;
        }

        // ================================================================================================ every frame
        private readonly List<string> gone = new List<string>();
        private void LateUpdate()
        {
            float dt = Time.deltaTime; still = Mathf.MoveTowards(still, Time.time < hushed ? 0.03f : 1, dt * (Time.time < hushed ? 1.1f : 0.8f)); if (!ear || !ear.gameObject.activeInHierarchy) { var l = FindAnyObjectByType<AudioListener>(); ear = l ? l.transform : null; } if (ear) { Ear = ear.position; echo.transform.position = Ear; } under = WaterVolume.Any && Deep(Ear); sunk = Mathf.MoveTowards(sunk, under ? 1 : 0, dt * (under ? 9 : 5)); if (sunk > 0) Layer("a_under", 0.95f * sunk);
            if (PhysicsWorld.Ready && Level.Current) { bool known = feel.Known; feel.Feel(PhysicsWorld.Instance, Ear, known ? 3 : 18, character); RoomShape to = feel.Now; if (feel.Known && !known) { now = to; Echo(); } else if (Mathf.Abs(now.tail - to.tail) + Mathf.Abs(now.wet - to.wet) * 4 + Mathf.Abs(now.echo - to.echo) > 0.01f) { now = RoomShape.Mix(now, to, Mathf.Min(1, dt * 2.6f)); Echo(); } else { now.farEnd = to.farEnd; now.backEnd = to.backEnd; } } Echoes();
            int budget = 4;
            foreach (Shot x in shots) { if (!x.s.isPlaying) continue; if (x.world && budget > 0 && (x.check -= dt) < 0) { x.check = 0.18f; budget--; x.walled = Dulled(x.s.transform.position); } x.s.volume = Volume(x); if (x.world) x.lp.cutoffFrequency = Mathf.Lerp(x.lp.cutoffFrequency, Mathf.Min(Pitch, x.walled > 0 ? 900 : x.dull), Mathf.Min(1, dt * (under ? 30 : 11))); }
            for (int i = loops.Count - 1; i >= 0; i--)
            {
                Loop l = loops[i]; float d = Vector3.Distance(l.pos, Ear); if (budget > 0 && d < l.max && (l.check -= dt) < 0) { l.check = 0.2f; budget--; l.walled = Dulled(l.pos); }
                float v = l.ending ? 0 : l.gain * Effects * still * Falloff(d, l.near, l.max) * (l.walled > 0 ? 0.62f : 1); l.source.transform.position = l.pos; l.source.pitch = Mathf.Lerp(l.source.pitch, l.rate, Mathf.Min(1, dt * 12)); l.source.volume = l.ending ? Mathf.MoveTowards(l.source.volume, 0, dt / l.fade) : Mathf.Lerp(l.source.volume, v, Mathf.Min(1, dt * 16)); l.muffle.cutoffFrequency = Mathf.Lerp(l.muffle.cutoffFrequency, Mathf.Min(Pitch, l.walled > 0 ? 900 : 22000), Mathf.Min(1, dt * (under ? 30 : 11)));
                if (l.ending && l.source.volume <= 0.001f) { Rest(l.source); l.source = null; loops.RemoveAt(i); }
            }
            foreach (KeyValuePair<string, Bed> b in beds)
            {
                Bed x = b.Value; bool sea = b.Key == "a_under"; float r = b.Key == "m_chase" ? x.want > x.now ? 3.2f : 0.7f : sea ? 9 : 1.1f; x.now += (x.want - x.now) * Mathf.Min(1, dt * r); x.s.volume = x.now * Ambience * (sea ? 1 : 1 - 0.55f * sunk); if (!sea) x.lp.cutoffFrequency = Pitch; if (x.want < 0.004f && x.now < 0.004f) gone.Add(b.Key); x.want = 0;
            }
            foreach (string k in gone) { Rest(beds[k].s); beds.Remove(k); } gone.Clear();
        }
        private void Rest(AudioSource s) { s.Stop(); s.clip = null; s.loop = false; s.volume = 0; spare.Push(s); }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Clear() { me = null; Heard = null; still = 1; hushed = 0; sharp = false; under = false; sunk = 0; flat = null; Ear = Vector3.zero; character = "room"; }
    }
}
