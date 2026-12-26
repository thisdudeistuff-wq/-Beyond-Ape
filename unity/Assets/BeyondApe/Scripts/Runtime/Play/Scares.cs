using System.Collections;
using System.Collections.Generic;
using BeyondApe.Core;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>
    /// Everything that is meant to get on your nerves. The host decides when, where and for whom, and this plays it in the player's own headset.
    /// None of it can hurt anybody, none of it starts while something is really after you, and "Gentler scares" makes all of it softer or leaves it out.
    /// </summary>
    public static class Scares
    {
        private static readonly string[] Names = { "lank", "hark", "bather" };
        private static readonly List<Coroutine> running = new List<Coroutine>(); private static Phantom figure; private static Loop breath, buzz, hum; private static GameDirector d;
        private static float darkUntil, shyAt, alone, buzzWas, aura, whispering; private static Vector3 auraAt; private static bool rolling, lampOut;
        private static PlayerRig P => PlayerRig.Instance; private static Level L => Level.Current; private static bool Soft => Settings.Data.softScares;
        /// <summary>For the tests: what has been shown so far.</summary>
        public static readonly Dictionary<Fx, int> Shown = new Dictionary<Fx, int>();
        public static bool Rolling => rolling; public static Phantom Figure => figure;

        public static void Begin(GameDirector g) { End(); d = g; shyAt = Time.time + 60; Shown.Clear(); }
        public static void End()
        {
            d = null; Calm(); buzz?.Stop(0.1f); buzz = null; aura = alone = whispering = 0; Level.Face(0); Sound.Hush(0); if (L) { L.Dark(Level.Aura, Vector3.zero, 1, 0); L.Mood(1); L.Alarm(false); }
        }
        /// <summary>Stop pretending: something real is happening, or there is nobody left to frighten.</summary>
        public static void Calm()
        {
            foreach (Coroutine c in running) if (c != null && App.Instance) App.Instance.StopCoroutine(c); running.Clear(); if (figure) Object.Destroy(figure.gameObject); figure = null; breath?.Stop(0.05f); breath = null; hum?.Stop(0.3f); hum = null; Lit(); rolling = false; darkUntil = 0; Level.Face(0); Sound.Hush(0); if (L) L.Dark(Level.Tide, Vector3.zero, 1, 0);
        }
        /// <summary>Take the lamp away for a moment, and give it back if it was on.</summary>
        private static void Out() { if (P && P.torch) { lampOut = true; P.torch = false; } }
        private static void Lit() { if (lampOut && P) P.torch = true; lampOut = false; }
        private static void Go(IEnumerator e) { running.RemoveAll(c => c == null); running.Add(App.Instance.StartCoroutine(e)); }
        private static bool Safe => !P || P.spirit > 0 || Hunter.Is;
        private static float Looking(Vector3 at) => Vector3.Dot(P.Forward, (at - P.Head).normalized);
        private static Vector3 Floor(Vector3 p) { float y = L.Nav.Height(p.x, p.z); return new Vector3(p.x, float.IsNaN(y) ? p.y : y, p.z); }
        private static Phantom Make(int kind, Vector3 at, Haunt way) { if (figure) Object.Destroy(figure.gameObject); figure = Object.Instantiate(Library.Active.Prop("phantom_" + Names[Mathf.Clamp(kind, 0, 2)]), at, Quaternion.identity).GetComponent<Phantom>(); figure.way = way; return figure; }

        /// <summary>The host has asked for one.</summary>
        public static bool Play(Fx k, Vector3 p, int n, int zone, int about)
        {
            if (k != Fx.Phantom && (k < Fx.Gloom || k > Fx.Pound)) return false; if (!L || Safe && k is not (Fx.Pound or Fx.Faces or Fx.Gloom)) return true; Shown[k] = Shown.TryGetValue(k, out int c) ? c + 1 : 1;
            switch (k)
            {
                case Fx.Phantom: Make(n, Corner(p), Haunt.Stand); break;
                case Fx.Gloom: if (!rolling) Go(Roll(p, about)); break;
                case Fx.Approach: Go(Approach(n, p)); break;
                case Fx.Cross: Cross(n, p, about); break;
                case Fx.Prints: Go(Prints(p)); break;
                case Fx.Mimic: Mimic(p, about); break;
                case Fx.Faces: Go(Faces(p)); break;
                case Fx.Breath: Go(Behind()); break;
                case Fx.Stare: Go(Stare()); break;
                case Fx.Pound: Go(Pound(p, n, zone)); break;
            }
            return true;
        }

        // ================================================================================================ things to see
        /// <summary>Near a spot, somewhere a corner hides half of a body.</summary>
        private static Vector3 Corner(Vector3 p)
        {
            Vector3 eye = P.Head; bool Sees(Vector3 q) => L.Nav.Sees(eye, q); Rng r = new Rng((int)(Time.time * 1000)); return L.Nav.Spot(r, p, 0, 5, q => { Vector3 side = Vector3.Cross(Vector3.up, (q - eye).normalized) * 0.42f, up = q + Vector3.up * 1.7f; return (q - eye).magnitude > 7 && Sees(up) && Sees(up + side) != Sees(up - side); }, 140) ?? p;
        }
        /// <summary>The lights blink, and every time they come back it stands closer. The last time it is in front of your face.</summary>
        private static IEnumerator Approach(int kind, Vector3 far)
        {
            Phantom f = Make(kind, far, Haunt.Told); Sound.Hush(12); float wait = Time.time + 6; while (f && f.Seen < 0.55f && Time.time < wait) yield return null; if (!f) yield break; if (f.Seen < 0.1f) { Sound.Hush(0); Object.Destroy(f.gameObject); yield break; } // never looked at: it was not there
            for (int k = 0; k < (Soft ? 1 : 4); k++)
            {
                float off = k == 3 ? 0.5f : 0.24f; Blink(18, Soft ? 0.75f : 1, off); if (!Soft) Out(); Sound.Sharp("lamp_die", P.Head + Vector3.up * 1.2f, 0.9f, 1, 2, 20); yield return new WaitForSeconds(off); Lit(); if (!f) yield break;
                Vector3 way = f.transform.position - P.Head; way.y = 0; float now = way.magnitude, next = k == 3 ? 1.35f : now * (k == 0 ? 0.66f : 0.6f); Vector3 to = Floor(new Vector3(P.Head.x, f.transform.position.y, P.Head.z) + way / Mathf.Max(0.1f, now) * next); bool clear = L.Nav.Sees(P.Head, to + Vector3.up * 1.5f);
                if (!clear) break; f.Put(to); if (k == 3) { Lunge(f, kind); yield return new WaitForSeconds(0.42f); break; } yield return new WaitForSeconds(0.85f - 0.2f * k);
            }
            Blink(18, Soft ? 0.75f : 1, 0.3f); if (!Soft) Out(); yield return new WaitForSeconds(0.3f); Lit(); if (f) { Sound.Hush(0); Sound.Play("gone", f.transform.position, Soft ? 0.4f : 0.8f, 1, 3, 30); Object.Destroy(f.gameObject); }
        }
        private static void Lunge(Phantom f, int kind)
        {
            Sound.Hush(0); Vector3 at = f.transform.position + Vector3.up * 1.7f; Sound.Play("sting", at, 1.25f, 1, 6, 60, 0.3f); Sound.Play(Names[Mathf.Clamp(kind, 0, 2)] + "_grab", at, 0.8f, 1.1f, 4); P.Buzz(1, 0.45f); P.hurt = Mathf.Max(P.hurt, 0.35f);
        }
        /// <summary>It runs across the far end of the corridor, out of one doorway and into another.</summary>
        private static void Cross(int kind, Vector3 mid, int about)
        {
            NetPlayer who = NetPlayer.BySeat(about); Vector3 eye = who && who.HasShown ? who.Shown.head : P.Head; var path = new List<Vector3>();
            if (!Crossing.Plan(L.Nav, eye, mid, new Rng(Mathf.RoundToInt(mid.x * 31 + mid.z * 977)), path, out Vector3 from)) { Make(kind, Corner(mid), Haunt.Stand); return; } Make(kind, from, Haunt.Dash).path.AddRange(path);
            Sound.Play("skitter", mid + Vector3.up * 0.3f, Soft ? 0.4f : 1, 1, 4, 45); if (!Soft) P.Buzz(0.25f, 0.2f); L.Flicker(L.Nav.ZoneAt(mid), 0.9f);
        }
        /// <summary>Darkness comes down the corridor like water, goes over everybody and is gone.</summary>
        private static IEnumerator Roll(Vector3 from, int about)
        {
            rolling = true; NetPlayer who = NetPlayer.BySeat(about); Vector3 to = who && who.HasShown ? who.Shown.head : P.Head, way = to - from; way.y = 0; float d = Mathf.Max(1, way.magnitude); way /= d; from.y = to.y; float t = 0, most = Soft ? 0.7f : 0.985f, end = (d + 13) / 4.2f; bool under = false; float back = 0;
            hum = Sound.Loop("gloom", from, Soft ? 0.5f : 1.15f, 5, 60, 0.6f, true); Sound.Play("lamp_die", from, 1, 0.9f, 3, 30);
            while (t < end && L)
            {
                t += Time.deltaTime; Vector3 at = from + way * (t * 4.2f); hum.pos = at; if (Time.time > darkUntil) L.Dark(Level.Tide, at, 8.5f, most * Mathf.Clamp01(t * 1.2f) * Mathf.Clamp01((end - t) * 1.2f)); bool over = (at - P.Head).sqrMagnitude < 16 && !Safe;
                if (over && !under) { under = true; if (!Soft) { P.Buzz(0.35f, 1.2f); whispering = 1; back = Time.time + 2.6f; if (P.torch) Sound.Ui("lamp_die", 0.9f); Out(); } }
                if (back > 0 && lampOut) { if (Time.time < back) P.torch = false; else { back = 0; Lit(); Sound.Ui("torch", 0.7f); } } yield return null;
            }
            hum?.Stop(1.2f); hum = null; Lit(); if (L) L.Dark(Level.Tide, Vector3.zero, 1, 0); rolling = false;
        }
        private static void Blink(float radius, float amount, float seconds) { L.Dark(Level.Tide, P.Head, radius, amount); darkUntil = Time.time + seconds; Go(Unblink(darkUntil)); }
        private static IEnumerator Unblink(float mine) { while (Time.time < mine) yield return null; if (L && darkUntil <= mine && !rolling) L.Dark(Level.Tide, Vector3.zero, 1, 0); }
        /// <summary>Hands that nobody can see, slapping towards you over the floor.</summary>
        private static IEnumerator Prints(Vector3 from)
        {
            var path = new List<Vector3>(); Vector3 at = Floor(from); if (!L.Nav.Path(at.x, at.z, P.Head.x, P.Head.z, path)) yield break; bool left = false; float gap = 0.30f; Sound.Hush(20); yield return new WaitForSeconds(1.1f);
            for (int n = 0; n < 30 && path.Count > 0; n++)
            {
                Vector3 way = path[0] - at; way.y = 0; while (way.magnitude < 0.5f && path.Count > 1) { path.RemoveAt(0); way = path[0] - at; way.y = 0; } if (way.magnitude < 0.5f || Angle.Flat(at, P.Head) < 1.0f) break; way.Normalize(); at = Floor(at + way * 0.52f); left = !left; Vector3 q = at + Vector3.Cross(way, Vector3.up) * (left ? 0.17f : -0.17f);
                Sound.Sharp("printslap", q, Soft ? 0.35f : 0.95f, 1, 2, 30); if (!Blood.Print(q + Vector3.up * 0.01f, Vector3.up, way, left, 1.15f) && Effects.Instance) Effects.Instance.Dust(q, Vector3.up, 1.6f, Effects.DustOf(Footfall.Under(q + Vector3.up * 0.4f, q)));
                yield return new WaitForSeconds(gap); gap = Mathf.Max(0.13f, gap * 0.95f);
            }
            yield return new WaitForSeconds(1.3f); Sound.Hush(0); if (!Soft && !Safe) Go(Behind());
        }
        /// <summary>Somebody looks out of the televisions, but only once you are looking in.</summary>
        private static IEnumerator Faces(Vector3 tv)
        {
            float wait = Time.time + 9; while (Time.time < wait && !(Looking(tv) > 0.72f && L.Nav.Sees(P.Head, tv + (P.Head - tv).normalized * 0.3f))) yield return null; if (Time.time >= wait) yield break; yield return new WaitForSeconds(0.5f); Sound.Play("tv_face", tv, Soft ? 0.35f : 1.1f, 1, 2.4f, 34); float most = Soft ? 0.45f : 1;
            for (float t = 0; t < 2.1f; t += Time.deltaTime) { Level.Face(most * Mathf.Clamp01(t * 9) * Mathf.Clamp01((2.1f - t) * 7)); yield return null; } Level.Face(0);
        }
        /// <summary>Every plaster ape in the room is looking at you.</summary>
        private static IEnumerator Stare()
        {
            var left = new List<Dummy>(); foreach (Dummy q in Dummy.All) if (q && (q.head.position - P.Head).sqrMagnitude < 15 * 15) left.Add(q); float until = Time.time + 12;
            while (left.Count > 0 && Time.time < until) { for (int i = left.Count - 1; i >= 0; i--) { Dummy q = left[i]; if (!q) { left.RemoveAt(i); continue; } if (q.Watched(P.Head, P.Forward)) continue; q.Face(P.Head); left.RemoveAt(i); Sound.Play("bone", q.head.position, Soft ? 0.3f : 0.8f, 0.8f, 1.6f, 18); yield return new WaitForSeconds(0.22f); } yield return null; }
        }

        // ================================================================================================ things to hear
        /// <summary>Somebody is breathing on your neck, until you turn round.</summary>
        private static IEnumerator Behind()
        {
            if (breath != null) yield break; Sound.Hush(1.1f); yield return new WaitForSeconds(0.9f); Sound.Hush(0); Vector3 f = P.Forward; f.y = 0; Vector3 from = P.Head - f.normalized * 0.45f; Loop b = breath = Sound.Loop("near_breath" + Random.Range(0, 2), from, Soft ? 0.35f : 1.25f, 0.8f, 9, 0.1f, true); float t = 0;
            while (t < 2.9f && P) { t += Time.deltaTime; b.pos = P.Head - f.normalized * 0.45f; if (t > 1.45f && t < 1.6f && !Soft) P.Buzz(0.12f, 0.25f); if (Vector3.Dot(P.Forward, f.normalized) < 0.25f) break; yield return null; } b.Stop(t < 2.8f ? 0.03f : 0.1f); if (breath == b) breath = null;
        }
        /// <summary>The last thing a friend said, from somewhere they are not.</summary>
        private static void Mimic(Vector3 p, int about)
        {
            NetPlayer who = NetPlayer.BySeat(about); AudioClip c = who && who.mouth ? who.mouth.Echo() : null; Vector3 at = p + Vector3.up * 1.4f; if (!c) { Sound.Play("whisper", at, Soft ? 0.4f : 0.9f, 1, 2, 34); return; } Sound.Again(c, at, 1, 0.9f); Object.Destroy(c, 8);
        }
        /// <summary>Something wants to come through a door that has been nailed shut.</summary>
        private static IEnumerator Pound(Vector3 p, int n, int zone)
        {
            Vector3 way = Vector3.up; foreach (LevelMarker m in L.Markers("knock")) if ((m.transform.position - p).sqrMagnitude < 1) way = m.transform.forward; Color dust = Effects.DustOf(Surface.Wood);
            for (int i = 0; i < n; i++)
            {
                bool last = i == n - 1; Vector3 q = p + new Vector3(Random.Range(-0.3f, 0.3f), Random.Range(-0.4f, 0.7f), Random.Range(-0.3f, 0.3f)); Sound.Play("pound", p, (Soft ? 0.45f : 0.95f) * (last ? 1.25f : 1), last ? 0.86f : 1, 4, 55); if (Effects.Instance) for (int k = 0; k < 4; k++) Effects.Instance.Dust(q + Random.insideUnitSphere * 0.4f, (way + Vector3.down * 0.6f).normalized, 2.2f, dust);
                float near = (p - P.Head).magnitude; if (near < 7) P.Buzz(0.6f * (1 - near / 9), 0.09f); if (last) L.Flicker(zone, 0.8f); yield return new WaitForSeconds(last ? 1.1f : Random.Range(0.32f, 0.85f));
            }
            Sound.Play("nails", p, 0.6f, 1, 2, 22);
        }

        // ================================================================================================ every frame
        public static void Tick(float dt)
        {
            if (!d || !L || !P) return; if (d.Party) return; /* ContestStage looks after the light there */ bool chased = P.held; float near = 99; Vector3 at = Vector3.zero; bool hunting = false; int me = RoomState.Instance.MySeat;
            foreach (MonsterActor m in MonsterActor.All) { if (m.Hidden) continue; float r = (m.transform.position - P.Head).magnitude; if (m.State.state == MonsterState.Chase && (m.State.target == me || r < 9) || r < 5) chased = true; if (r < near) { near = r; at = m.transform.position; hunting = m.State.state == MonsterState.Chase; } }
            foreach (NetPlayer q in NetPlayer.All) { if (!q.HasShown || !q.Row.Shows || q.Local) continue; float r = (q.Shown.head - P.Head).magnitude; if (r < near) { near = r; at = q.Shown.head + Vector3.down; hunting = true; } }
            if (chased && (running.Count > 0 || figure) && !rolling) Calm();
            // The light does not like it either. It gets darker where a monster stands, so you can see it coming without seeing it.
            aura = Mathf.MoveTowards(aura, near < 30 ? Soft ? 0.25f : hunting ? 0.38f : 0.55f : 0, dt * 0.8f); if (near < 30) auraAt = (auraAt - at).sqrMagnitude > 36 ? at : Vector3.Lerp(auraAt, at, Mathf.Min(1, dt * 8)); L.Dark(Level.Aura, auraAt + Vector3.up * 1.3f, 5.6f, aura);
            // The more the troop gets done, the less light the building has left, and the way out has a price.
            int stage = d.Goal.stage; bool rising = Expedition.LiftCalled && !d.Sandbox; L.Mood(d.Sandbox ? 1 : rising ? 0.7f : 1 - 0.1f * Mathf.Min(3, stage)); L.Alarm(rising); if (rising) Sound.Layer("siren", Soft ? 0.12f : 0.3f);
            Lamp(); Alone(dt, near, chased);
        }
        /// <summary>The nearest dying lamp hums, and clicks when it goes.</summary>
        private static void Lamp()
        {
            bool on = L.Buzzing(P.Head, out Vector3 at, out float dead); if (!on) { buzz?.Stop(0.3f); buzz = null; return; } if (buzz == null || !buzz.Alive) buzz = Sound.Loop("lamp_buzz", at, 0, 0.9f, 10, 0.3f); buzz.pos = at; buzz.gain = 0.55f * (1 - dead); if (dead > 0.7f && buzzWas < 0.3f) Sound.Play("lamp_die", at, 0.45f, 1.1f, 1, 14); if (dead > 0.7f || dead < 0.3f) buzzWas = dead;
        }
        /// <summary>By yourself in the dark for long enough, you start to hear them, and to see them at the edge of your eye.</summary>
        private static void Alone(float dt, float near, bool chased)
        {
            bool fine = Safe || Soft || chased || d.Sandbox || d.Mode != GameMode.Expedition || !NetPlayer.Mine; if (!fine) foreach (NetPlayer q in NetPlayer.All) if (!q.Local && q.HasShown && (q.Shown.head - P.Head).sqrMagnitude < 81) fine = true; bool black = !fine && !P.torch && NetPlayer.Mine.body.lighting.Brightness < 0.05f;
            alone = fine ? 0 : alone + dt; whispering = Mathf.MoveTowards(whispering, black ? 1 : 0, dt * (black ? 0.05f : 0.35f)); if (whispering > 0.02f && !Soft && !Safe) Sound.Layer("whispers", whispering * 0.5f);
            if (fine || alone < 25 || near < 14 || figure || rolling || running.Count > 0 && breath != null || Time.time < shyAt) return; shyAt = Time.time + (black ? 32 : 55) + Random.value * 50; Vector3 head = P.Head, f = P.Forward; Rng r = new Rng((int)(Time.time * 977));
            Vector3? q2 = L.Nav.Spot(r, head, 4.2f, 9, p => { Vector3 v = p + Vector3.up * 1.6f - head; float k = Vector3.Dot(v.normalized, f); return k > 0.05f && k < 0.62f && L.Nav.Sees(head, p + Vector3.up * 1.6f); }, 160); if (q2.HasValue) Make((int)d.Map, q2.Value, Haunt.Shy);
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Clear() { d = null; figure = null; breath = buzz = hum = null; running.Clear(); Shown.Clear(); rolling = lampOut = false; darkUntil = shyAt = alone = buzzWas = aura = whispering = 0; }
    }
}
