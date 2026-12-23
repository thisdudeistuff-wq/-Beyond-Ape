using System.Collections.Generic;
using BeyondApe.Core;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>
    /// The last seconds of somebody a monster has caught. The host only says who, by what, and when; every device then plays the same moments,
    /// so everyone who can see it sees and hears the same thing. The victim is pulled up to the face of whatever has them.
    /// </summary>
    public static class Killing
    {
        private sealed class Scene { public int seat, monster, beast, beat; public float at, held; public bool killing; public Vector3 last; }
        private static readonly List<Scene> scenes = new List<Scene>();
        /// <summary>When each blow lands, in seconds after it begins. The last one is the bite.</summary>
        public static readonly float[] Beats = { 0.18f, 0.82f, 1.42f, 2.08f };

        /// <summary>How hard it is striking at this moment: up fast before each blow, and slowly down after it.</summary>
        public static float Blow(float t) { float v = 0; foreach (float b in Beats) { float u = t - b; if (u > -0.13f && u < 0.7f) v = Mathf.Max(v, u < 0 ? 1 + u / 0.13f : Mathf.Exp(-u * 6)); } return v; }

        private static Scene Of(int seat) { foreach (Scene s in scenes) if (s.seat == seat) return s; return null; }
        /// <summary>Something has hold of somebody, and there is still time to do something about it.</summary>
        public static void Hold(int seat, int monster, int beast, Vector3 at) { Let(seat); scenes.Add(new Scene { seat = seat, monster = monster, beast = beast, held = Time.time, last = at }); if (Mine(seat)) Turned(seat); }
        public static void Let(int seat) => scenes.RemoveAll(s => s.seat == seat);
        public static void Clear() => scenes.Clear();
        private static bool Mine(int seat) => RoomState.Instance && RoomState.Instance.MySeat == seat;
        private static bool Soft => Settings.Data.softScares;

        /// <summary>Nobody came in time.</summary>
        public static void Begin(int seat, int monster, int beast)
        {
            Scene s = Of(seat); if (s == null) { s = new Scene { seat = seat }; scenes.Add(s); } s.monster = monster; s.beast = beast; s.killing = true; s.at = Time.time; s.beat = 0; Vector3 at = At(s);
            string who = beast > 0 ? "beast" : ((MonsterKind)(int)(GameDirector.Instance ? GameDirector.Instance.Map : 0)).ToString().ToLowerInvariant(); Sound.Play("maul_" + who, at, Soft ? 0.4f : 1, 1, 2.5f, 48); Sound.Play("scream" + seat % 3, at, Soft ? 0.25f : 0.9f, 0.94f + seat % 5 * 0.03f, 2, 55);
        }

        /// <summary>Is this player beyond help, and for how long? Their body hangs limp.</summary>
        public static bool Limp(int seat, out float t) { Scene s = Of(seat); t = s != null && s.killing ? Time.time - s.at : 0; return s != null && s.killing; }
        /// <summary>Is this beast tearing into somebody? Where, and how hard right now?</summary>
        public static bool By(int beast, out Vector3 victim, out float t) { foreach (Scene s in scenes) if (s.beast == beast) { victim = At(s); t = s.killing ? Time.time - s.at : -1; return true; } victim = default; t = 0; return false; }

        private static Vector3 At(Scene s) { NetPlayer p = NetPlayer.BySeat(s.seat); if (p) s.last = p.Local ? PlayerRig.Instance.Head : p.Seen ? p.Shown.head : s.last; return s.last; }
        /// <summary>The face of whatever is doing it, and the way it looks.</summary>
        private static bool Jaws(Scene s, out Vector3 at, out Vector3 way, out float size)
        {
            size = 1; if (s.beast > 0) { NetPlayer b = NetPlayer.BySeat(s.beast); size = Beast.Size; if (b && b.Seen) { at = b.Shown.head; way = b.Shown.headRot * Vector3.forward; return true; } }
            else foreach (MonsterActor m in MonsterActor.All) if (m.State.id == s.monster) { m.Body.Jaws(out at, out way); return true; }
            at = way = Vector3.zero; return false;
        }
        /// <summary>One quick turn towards it, the way snap turning works, instead of spinning somebody's view around.</summary>
        private static void Turned(int seat) { Scene s = Of(seat); if (s != null && Jaws(s, out Vector3 a, out _, out _)) PlayerRig.Instance.FaceTo(a); }

        public static void Tick(float dt)
        {
            for (int i = scenes.Count - 1; i >= 0; i--)
            {
                Scene s = scenes[i]; bool mine = Mine(s.seat); PlayerRig rig = PlayerRig.Instance; if (Time.time - (s.killing ? s.at : s.held) > 9) { scenes.RemoveAt(i); continue; }
                if (mine && Jaws(s, out Vector3 a, out Vector3 way, out float size)) { way.y *= 0.4f; float blow = s.killing ? Blow(Time.time - s.at) : 0; rig.Drag(a + way.normalized * ((Soft ? 0.95f : 0.62f - blow * 0.16f) * size) + Vector3.down * 0.05f, a, dt); }
                if (!s.killing) { if (mine) { rig.hurt = Mathf.Max(rig.hurt, 0.45f + 0.25f * Mathf.Sin(Time.time * 7)); if (Random.value < dt * 9) rig.Buzz(Random.Range(0, 2), 0.5f, 0.05f); } continue; }
                while (s.beat < Beats.Length && Time.time - s.at >= Beats[s.beat]) Strike(s, s.beat++, mine);
            }
        }

        private static void Strike(Scene s, int beat, bool mine)
        {
            Vector3 at = At(s) + Vector3.down * 0.22f; bool last = beat == Beats.Length - 1; Jaws(s, out Vector3 from, out _, out _); Vector3 away = at - from; away.y = 0; away = away.sqrMagnitude > 0.001f ? away.normalized : Vector3.forward;
            Sound.Play(last ? "bite" : "flesh" + beat % 3, at, Soft ? 0.4f : 1, 0.95f + Random.value * 0.1f, 1.6f, 32); if (beat == 2) Sound.Play("bones", at, Soft ? 0.3f : 0.9f, 1, 1.6f, 30);
            Effects fx = Effects.Instance; if (fx) { fx.Blood(at, (away + new Vector3(Random.value - 0.5f, 0.35f, Random.value - 0.5f)) * (last ? 3 : 2.1f), Soft ? 5 : last ? 34 : 16); if (!Soft) for (int k = 0; k < (last ? 4 : 2); k++) Splash(at, away); }
            if (!mine) { float d = (PlayerRig.Instance.Head - at).magnitude; if (d < 5) PlayerRig.Instance.Buzz((1 - d / 5) * 0.3f, 0.06f); return; }
            PlayerRig rig = PlayerRig.Instance; rig.hurt = 1; rig.Buzz(1, last ? 0.35f : 0.16f); if (!Soft) rig.Jolt((new Vector3(Random.value - 0.5f, -0.4f, 0) + rig.Forward * -0.6f) * (last ? 1.6f : 1)); if (last) { rig.fadeRate = 7; rig.fadeTo = 1; Sound.Ui("dying", Soft ? 0.4f : 1); }
        }
        /// <summary>A splash on whatever is behind or below.</summary>
        private static void Splash(Vector3 at, Vector3 away)
        {
            Vector3 way = (away * (0.3f + Random.value) + new Vector3(Random.value - 0.5f, -0.2f - Random.value * 1.3f, Random.value - 0.5f)).normalized; if (PhysicsWorld.Instance.Sweep(at, 0, way * 2.6f, 0, out SweepHit h)) Effects.Instance.Splat(h.point, h.normal, 0.25f + Random.value * 0.55f);
        }
        /// <summary>It is over: what is left falls.</summary>
        public static void End(int seat, Vector3 at)
        {
            Let(seat); Sound.Play("remains", at + Vector3.up * 0.2f, Soft ? 0.5f : 1, 1, 1.8f, 30); Effects fx = Effects.Instance; if (!fx) return; fx.Blood(at + Vector3.up * 0.4f, Vector3.up * 1.8f, Soft ? 6 : 26); if (Soft) return;
            for (int k = 0; k < 7; k++) { float a = Random.value * 6.28f; Vector3 way = new Vector3(Mathf.Cos(a), -0.35f - Random.value, Mathf.Sin(a)); if (PhysicsWorld.Instance.Sweep(at + Vector3.up * 0.5f, 0, way.normalized * 2.4f, 0, out SweepHit h)) fx.Splat(h.point, h.normal, 0.3f + Random.value * 0.5f); }
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Reset() => scenes.Clear();
    }
}
