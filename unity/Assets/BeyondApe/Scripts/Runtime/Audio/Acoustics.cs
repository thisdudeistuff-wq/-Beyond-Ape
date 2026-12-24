using System.Collections.Generic;
using BeyondApe.Core;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>What a place does to sound, measured by feeling for its walls.</summary>
    public struct RoomShape
    {
        /// <summary>Seconds a sound takes to die away, how much of it there is, the pitch above which it dies sooner, and how deep it is.</summary>
        public float tail, wet, bright, deep;
        /// <summary>The nearest and the farthest hard thing in metres, the height of the room, and how much longer it is than wide.</summary>
        public float near, far, high, narrow;
        /// <summary>Strength of separate echoes, and where they come back from: the far end, and the end behind you.</summary>
        public float echo; public Vector3 farEnd, backEnd;
        /// <summary>Room size in cubic metres.</summary>
        public float volume;
        public static RoomShape Mix(in RoomShape a, in RoomShape b, float k) => new RoomShape { tail = Mathf.Lerp(a.tail, b.tail, k), wet = Mathf.Lerp(a.wet, b.wet, k), bright = Mathf.Lerp(a.bright, b.bright, k), deep = Mathf.Lerp(a.deep, b.deep, k), near = Mathf.Lerp(a.near, b.near, k), far = Mathf.Lerp(a.far, b.far, k), high = Mathf.Lerp(a.high, b.high, k), narrow = Mathf.Lerp(a.narrow, b.narrow, k), echo = Mathf.Lerp(a.echo, b.echo, k), farEnd = k < 0.5f ? a.farEnd : b.farEnd, backEnd = k < 0.5f ? a.backEnd : b.backEnd, volume = Mathf.Lerp(a.volume, b.volume, k) };
        /// <summary>In words, for the Console report.</summary>
        public string Kind => volume < 45 ? "small room" : narrow > 3.2f && far > 14 ? "long hallway" : volume < 260 ? "room" : volume < 1100 ? "large room" : "huge hall";
    }

    /// <summary>
    /// Works out how a place should sound from its real size: rays from a head to the walls, floor and ceiling, a few each frame.
    /// A cupboard is dry, a hall rings, a long corridor throws a sound back from its far end, and a flooded cellar keeps the low notes.
    /// The same place gives the same answer on every device, so everyone hears the same echo.
    /// </summary>
    public sealed class Acoustics
    {
        private const int Around = 12, Rays = Around + 6; private const float Reach = 55;
        private static readonly Vector3[] Ways = Fan();
        /// <summary>How much of a sound each kind of surface swallows, in the order of the Surface list.</summary>
        private static readonly float[] Soak = { 0.10f, 0.38f, 0.16f, 0.045f, 0.09f, 0.022f, 0.13f, 0.02f, 0.028f, 0.12f, 0.30f, 0.42f, 0.05f, 0.45f };
        private readonly float[] d = new float[Rays], soak = new float[Rays]; private int next; private Vector3 from; private bool started;
        public RoomShape Now { get; private set; } = new RoomShape { tail = 0.4f, wet = 0.1f, bright = 5000, near = 1.5f, far = 4, high = 2.8f, narrow = 1, volume = 60 };
        /// <summary>A full look round has been finished at least once since the last <see cref="Forget"/>.</summary>
        public bool Known { get; private set; }

        private static Vector3[] Fan()
        {
            var w = new Vector3[Rays]; for (int i = 0; i < Around; i++) w[i] = Angle.Forward(i * Mathf.PI * 2 / Around); w[Around] = Vector3.up; w[Around + 1] = Vector3.down; for (int i = 0; i < 4; i++) w[Around + 2 + i] = (Angle.Forward((i + 0.5f) * Mathf.PI / 2) + Vector3.up).normalized; return w;
        }
        public void Forget() { started = Known = false; next = 0; }

        /// <summary>Send out a few more rays. True each time a look round is complete.</summary>
        public bool Feel(IWorldQuery world, Vector3 at, int rays, string character)
        {
            if (!started || next == 0) { from = at; started = true; }
            for (int k = 0; k < rays; k++)
            {
                bool hit = world.Sweep(from, 0, Ways[next] * Reach, 0, out SweepHit h); d[next] = hit ? Mathf.Max(0.15f, h.distance) : Reach; soak[next] = hit ? Soak[Mathf.Min((int)h.surface, Soak.Length - 1)] : 1; if (++next < Rays) continue;
                next = 0; Now = Read(character); Known = true; return true;
            }
            return false;
        }

        /// <summary>Under the sky nothing rings. What is left is the slap that comes back from the nearest big wall, late and dull, and almost nothing of that in the middle of a field.</summary>
        private RoomShape Outside(float sky)
        {
            float near = Reach, wall = 0, best = 0; int to = 0; for (int i = 0; i < Around; i++) { near = Mathf.Min(near, d[i]); if (d[i] >= Reach) continue; float hard = 1 - Mathf.Clamp01(soak[i] * 2.6f); wall += hard / Around; float worth = hard * Mathf.Clamp01((d[i] - 5) / 5) * Mathf.Clamp01((48 - d[i]) / 14); if (worth > best) { best = worth; to = i; } }
            int back = (to + Around / 2) % Around; float shut = 1 - sky, far = best > 0 ? d[to] : near;
            return new RoomShape { tail = 0.45f + 1.1f * wall + 0.6f * shut, wet = Mathf.Clamp(0.03f + 0.13f * wall + 0.12f * shut, 0.03f, 0.22f), bright = 3600, deep = 0, near = near, far = far, high = 30, narrow = 1, echo = 0.42f * best, volume = 900, farEnd = from + Ways[to] * Mathf.Min(far, 42), backEnd = from + Ways[back] * Mathf.Min(d[back], 42) };
        }

        private RoomShape Read(string character)
        {
            int sky = 0; for (int i = Around; i < Rays; i++) if (i != Around + 1 && d[i] >= Reach) sky++; if (sky >= 3) return Outside(sky / 5f);
            // The walls as a polygon seen from above, the ceiling from the rays that go up.
            float area = 0, edge = 0, near = Reach, far = 0; int longest = 0; float slice = Mathf.Sin(Mathf.PI * 2 / Around);
            for (int i = 0; i < Around; i++) { float a = Mathf.Min(d[i], 40), b = Mathf.Min(d[(i + 1) % Around], 40); area += a * b * slice / 2; edge += Mathf.Sqrt(Mathf.Max(0, a * a + b * b - 2 * a * b * Mathf.Cos(Mathf.PI * 2 / Around))); near = Mathf.Min(near, d[i]); if (d[i] > far) { far = d[i]; longest = i; } }
            float slant = 0; for (int i = 0; i < 4; i++) slant = Mathf.Max(slant, Mathf.Min(d[Around + 2 + i], 30) * 0.7071f); float up = Mathf.Min(30, Mathf.Max(d[Around], slant * 0.8f)), high = up + Mathf.Min(d[Around + 1], 12), volume = Mathf.Max(4, area * high);
            float walls = 0; for (int i = 0; i < Around; i++) walls += soak[i]; walls /= Around; float open = 0; for (int i = 0; i < 4; i++) open += soak[Around + 2 + i]; float ceiling = (soak[Around] + open) / 5, swallowed = area * (soak[Around + 1] + ceiling) + edge * high * walls + volume * 0.004f;
            float tail = Mathf.Clamp(0.161f * volume / Mathf.Max(0.5f, swallowed), 0.18f, 9);
            float across = 1e9f, along = 0; for (int i = 0; i < Around / 2; i++) { float l = Mathf.Min(d[i], 45) + Mathf.Min(d[i + Around / 2], 45); across = Mathf.Min(across, l); along = Mathf.Max(along, l); } float narrow = along / Mathf.Max(0.8f, across); int back = (longest + Around / 2) % Around;
            // The character the map gives this place: how it colours what the walls do.
            float want = tail, bright = 5200, deep = 0; switch (character) { case "baths": want = Mathf.Max(tail, 1.8f); bright = 5600; deep = 0.25f; break; case "wet": bright = 5000; deep = 0.35f; break; case "shaft": want = Mathf.Max(tail, 2.6f); bright = 3600; deep = 0.6f; break; case "tunnel": want = Mathf.Max(tail, 1.4f); bright = 2900; deep = 0.9f; break; case "metal": want = Mathf.Max(tail, 0.8f); bright = 6800; deep = 0.5f; break; case "hall": want = Mathf.Max(tail, 1.1f); bright = 4700; deep = 0.2f; break; case "open": want = tail * 0.6f; bright = 4000; break; }
            tail = Mathf.Min(8.5f, Mathf.Lerp(tail, want, 0.65f)); float size = Mathf.InverseLerp(Mathf.Log(25), Mathf.Log(2600), Mathf.Log(volume)), ring = Mathf.Clamp01((tail - 0.25f) / 2.6f), wet = Mathf.Clamp(0.05f + 0.30f * size + 0.26f * ring, 0.04f, 0.62f);
            // An echo you can tell apart needs a hard surface at least seven or eight metres off.
            float hard = 1 - Mathf.Clamp01(soak[longest] * 2.6f), echo = Mathf.Clamp01((far - 7) / 16) * hard * (0.55f + 0.45f * Mathf.Clamp01((narrow - 1.5f) / 3)) * Mathf.Clamp01(tail / 1.4f);
            return new RoomShape { tail = tail, wet = wet, bright = bright, deep = deep, near = near, far = far, high = high, narrow = narrow, echo = echo, volume = volume, farEnd = from + Ways[longest] * Mathf.Min(far - 0.3f, 42), backEnd = from + Ways[back] * Mathf.Min(Mathf.Max(0.5f, d[back] - 0.3f), 42) };
        }
    }

    /// <summary>
    /// Turns one voice into that voice in a room. Runs on the audio thread, on nothing but arrays: four combs and two all-passes make the tail,
    /// one long delay makes the separate echo.
    /// </summary>
    public sealed class RoomFilter
    {
        private static readonly float[] CombTimes = { 0.0297f, 0.0371f, 0.0411f, 0.0437f }, PassTimes = { 0.0050f, 0.0017f };
        private readonly float[][] comb = new float[4][], pass = new float[2][]; private readonly int[] ci = new int[4], pi = new int[2]; private readonly float[] damp = new float[4], feed = new float[4]; private readonly float[] line; private int at, ahead; private readonly int rate; private float low, bassL, wet, echo, tone = 0.4f, echoBack; private float quiet;
        // set from the main thread, read here
        public volatile float Wet, Echo, Tail = 0.5f, EchoTime = 0.12f, Bright = 5000;

        public RoomFilter(int rate) { this.rate = rate; for (int i = 0; i < 4; i++) comb[i] = new float[(int)(CombTimes[i] * rate)]; for (int i = 0; i < 2; i++) pass[i] = new float[(int)(PassTimes[i] * rate)]; line = new float[(int)(0.62f * rate)]; Prepare(); }
        /// <summary>Once per block: take over what the room is like now.</summary>
        public void Prepare()
        {
            for (int i = 0; i < 4; i++) feed[i] = Mathf.Pow(10, -3 * CombTimes[i] / Mathf.Max(0.1f, Tail)); tone = 1 - Mathf.Exp(-6.2832f * Mathf.Clamp(Bright, 900, 9000) / rate); ahead = Mathf.Clamp((int)(EchoTime * rate), 1, line.Length - 2); echoBack = Mathf.Clamp01(Echo) * 0.38f; quiet = 0;
        }
        /// <summary>Nothing is left ringing.</summary>
        public bool Silent => quiet < 1e-5f;
        /// <summary>One sample in, the room's answer out, slightly different for each ear.</summary>
        public void Step(float x, out float left, out float right)
        {
            wet += (Wet - wet) * 0.0004f; echo += (Echo - echo) * 0.0004f; int r = at - ahead; if (r < 0) r += line.Length; float e = line[r]; low += (e - low) * 0.32f; line[at] = x + low * echoBack; if (++at == line.Length) at = 0;
            float sum = 0, side = 0, y = x * 0.5f + low * echo * 0.5f; for (int i = 0; i < 4; i++) { float[] b = comb[i]; int k = ci[i]; float v = b[k]; damp[i] += (v - damp[i]) * tone; b[k] = y + damp[i] * feed[i]; ci[i] = ++k == b.Length ? 0 : k; sum += v; side += (i & 1) == 0 ? v : -v; }
            for (int i = 0; i < 2; i++) { float[] b = pass[i]; int k = pi[i]; float v = b[k], o = v - sum * 0.5f; b[k] = sum + o * 0.5f; pi[i] = ++k == b.Length ? 0 : k; sum = o; }
            float t = low * echo * 1.3f; left = (sum * 0.5f + side * 0.32f) * wet + t; right = (sum * 0.5f - side * 0.32f) * wet + t; float a = left < 0 ? -left : left; if (a > quiet) quiet = a;
        }
    }
}
