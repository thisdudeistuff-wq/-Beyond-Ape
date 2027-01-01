using System.Collections.Generic;
using BeyondApe.Core;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>
    /// Somebody in a monster's hands. The host only says who, by what, where they were gripped, and when they come apart; every device then plays the same
    /// moments. A player who is the monster really holds them: the body hangs from their hands, and pulling those hands apart is what does it.
    /// Everything else, from the monsters of the maps to strays, has its hands moved from here.
    /// </summary>
    public static class Killing
    {
        private sealed class Scene
        {
            public int seat, monster, beast, beat; public float at, held, tornAt, endedAt, grip, pull, told, noise, fast; public bool killing, torn, ended, scripted, asked, placed, face; public Grip l, r; public Takedown how; public Vector3 last, spot, swing; public float yaw;
            /// <summary>In the air, thrown by somebody. After they have landed the network takes over again, a little at a time.</summary>
            public Toss toss; public float tossAt, landedAt; public int by; public bool thud, wait, hoped; public float slammedAt = -9; public Vector3 raw; public float rush, slide = 0.86f; public Quaternion spin = Quaternion.identity;
            public readonly List<TornPiece> pieces = new List<TornPiece>(); public readonly Vector3[] hand = new Vector3[2], was = new Vector3[2]; public readonly Quaternion[] turn = { Quaternion.identity, Quaternion.identity }; public Vector3 headAt; public Quaternion headTurn = Quaternion.identity, chest = Quaternion.identity;
        }
        private static readonly List<Scene> scenes = new List<Scene>();
        /// <summary>When it strains, when it gives, and when the monster bites into what it has, in seconds after it begins.</summary>
        public static readonly float[] Beats = { 0.30f, 0.72f, Takedowns.Strain, 1.95f };

        /// <summary>How hard it is pulling at this moment: up fast before each jerk, and slowly down after it.</summary>
        public static float Heave(float t) { float v = 0; for (int i = 0; i < 4; i++) { float u = t - Beats[i]; if (u > -0.13f && u < 0.7f) v = Mathf.Max(v, (u < 0 ? 1 + u / 0.13f : Mathf.Exp(-u * 6)) * (i < 2 ? 0.6f : 1)); } return v; }

        private static Scene Of(int seat) { foreach (Scene s in scenes) if (s.seat == seat) return s; return null; }
        private static bool Mine(int seat) => RoomState.Instance && RoomState.Instance.MySeat == seat; private static bool Soft => Settings.Data.softScares;

        // ================================================================================================ what the host says
        /// <summary>Something has hold of somebody, and there is still time to do something about it. A second hand closing on them says so again.</summary>
        public static void Hold(int seat, int monster, int beast, Grip l, Grip r)
        {
            Scene s = Of(seat); if (s != null && !s.torn && (s.monster == monster || s.hoped && s.beast == beast) && !s.ended && s.toss == null) { s.monster = monster; if (s.hoped) { s.hoped = false; s.held = Time.time; } bool more = l != Grip.None && s.l == Grip.None || r != Grip.None && s.r == Grip.None; s.l = l; s.r = r; s.how = Takedowns.From(l, r); if (l != Grip.None != (r != Grip.None)) s.pull = 0; if (more) Sound.Play(Grab(l != Grip.None ? l : r), At(s), Soft ? 0.4f : 0.9f, 1, 1.6f, 26); return; }
            Let(seat); s = new Scene { seat = seat, monster = monster, beast = beast, held = Time.time, l = l, r = r, how = Takedowns.From(l, r) }; scenes.Add(s); Sound.Play(Grab(r != Grip.None ? r : l), At(s), Soft ? 0.4f : 0.9f, 1, 1.6f, 26); if (Mine(seat)) { Turned(s); if (beast == 0 && !Soft) { PlayerRig p = PlayerRig.Instance; p.fade = p.fadeTo = 1; s.face = true; Sound.Hush(0.5f); } }
        }
        /// <summary>
        /// The monsters of the maps do not simply take hold of you. Everything goes black and silent for a moment too short to think in, and when you can see again its face is
        /// all there is, lit from below and already screaming.
        /// </summary>
        private static void Face(Scene s, PlayerRig rig)
        {
            s.face = false; rig.fadeTo = 0; rig.fadeRate = 11; if (!Jaws(s, out Vector3 at, out _, out _)) return; Sound.Hush(0); MonsterBody b = Body(s); int i = b is HarkBody ? 2 : b is BatherBody ? 1 : 0; Sound.Play("scream_close" + i, at, 1, b is DoubleBody ? 1.18f : 1, 4, 60, 0.15f); Sound.Ui("sting", 1.2f); rig.Buzz(1, 0.55f); rig.hurt = 1; rig.Jolt((rig.Head - at).normalized * 0.9f); ScareLight.On(at);
        }
        private static MonsterBody Body(Scene s) { if (s.beast == 0) foreach (MonsterActor m in MonsterActor.All) if (m.State.id == s.monster) return m.Body; return null; }
        /// <summary>How long it stays black before the face.</summary>
        private const float Blink = 0.17f;
        /// <summary>
        /// This player has just closed a hand on somebody. They are held from this moment, on this device, without waiting for the host to agree: otherwise they would run on
        /// for as long as the message takes. When the host does not agree, or does not answer, they are let go of again.
        /// </summary>
        public static void Hope(int seat, int beast, Grip l, Grip r) { if (Of(seat) != null) return; Hold(seat, 0, beast, l, r); Of(seat).hoped = true; }
        /// <summary>In something's hands, in the air, or past saving. Where they are is not up to them.</summary>
        public static bool Bound(int seat) { Scene s = Of(seat); return s != null && !s.hoped && !s.ended; }
        private static string Grab(Grip g) => Takedowns.Steel(g) ? "squish1" : g == Grip.Head ? "grab_head" : g == Grip.ArmL || g == Grip.ArmR || g == Grip.HipL || g == Grip.HipR ? "grab_arm" : "grab_body";
        /// <summary>They got away, or they are back.</summary>
        public static void Let(int seat) { for (int i = scenes.Count - 1; i >= 0; i--) if (scenes[i].seat == seat) { foreach (TornPiece p in scenes[i].pieces) if (p) p.Give(); scenes.RemoveAt(i); } }
        public static void Clear() { scenes.Clear(); TornPiece.Clear(); }

        /// <summary>
        /// Somebody has been thrown. Everybody works out the same flight from the same start, so nothing more has to be sent until they hit something.
        /// Whoever threw them says so here without waiting for the host.
        /// </summary>
        public static void Fling(int seat, int by, Vector3 from, Vector3 vel)
        {
            Scene s = Of(seat); if (s != null && (s.torn || s.ended)) return; if (s == null) { s = new Scene { seat = seat, held = Time.time, beast = by, headAt = from, r = Grip.Chest }; scenes.Add(s); } if (s.toss != null && s.landedAt == 0 && (s.toss.from - from).sqrMagnitude < 0.01f && (s.toss.vel - vel).sqrMagnitude < 0.01f) return;
            bool again = s.toss != null; s.toss = new Toss(PhysicsWorld.Instance, from, vel); s.tossAt = Time.time; s.by = by; s.landedAt = 0; s.thud = false; if (again) return; Vector3 axis = Vector3.Cross(Vector3.up, vel); s.spin = axis.sqrMagnitude > 0.01f ? Quaternion.AngleAxis(Mathf.Clamp(vel.magnitude * 42, 60, 460), axis.normalized) : Quaternion.identity; bool hard = vel.magnitude > 4;
            Sound.Play(hard ? "hurl" : "throw", from, Soft ? 0.4f : 0.9f, 1, 1.8f, 34); if (hard && !Soft) Sound.Play("scream" + seat % 3, from, 0.9f, 1.05f, 2.4f, 60); if (Mine(seat)) { PlayerRig.Instance.held = true; PlayerRig.Instance.Buzz(1, 0.25f); PlayerRig.Instance.hurt = 0.6f; } else if (Mine(by)) PlayerRig.Instance.Buzz(hard ? 1 : 0.4f, 0.12f);
        }
        /// <summary>They hit something, and they are still alive.</summary>
        public static void Land(int seat, float speed) { Scene s = Of(seat); if (s == null || s.toss == null || s.landedAt > 0) return; Thud(s); s.landedAt = Time.time; if (Mine(seat)) { Vector3 after = s.toss.after; Let(seat); PlayerRig r = PlayerRig.Instance; r.held = false; r.Throw(after); r.dazed = 0.5f + Mathf.Clamp01(speed / Toss.Deadly) * 0.7f; } }
        /// <summary>The moment of the impact, which nobody needs to be told about.</summary>
        private static void Thud(Scene s)
        {
            if (s.thud) return; s.thud = true; Toss t = s.toss; float hard = Mathf.Clamp01((t.speed - 1.5f) / 8); Sound.Play(hard > 0.3f ? "slam_body" : "flop1", t.at, (Soft ? 0.35f : 0.5f) + 0.5f * hard, 0.96f + Random.value * 0.08f, 2, 24 + 30 * hard); PlayerRig rig = PlayerRig.Instance;
            if (hard > 0.25f && Effects.Instance) Effects.Instance.Impact(t.at - t.normal * 0.18f, t.normal, t.surface, 0.4f + 0.6f * hard); if (!Soft && Blood.Instance && t.speed > Toss.Hurts) Blood.Instance.Splash(t.at, -t.normal, 3 + (int)(6 * hard), 0.7f + 0.6f * hard); if (Mine(s.seat)) { rig.hurt = 0.4f + 0.6f * hard; rig.Buzz(1, 0.3f); if (!Soft) rig.Jolt(-t.normal); } else if ((rig.Head - t.at).sqrMagnitude < 25) rig.Buzz(0.2f + 0.5f * hard, 0.08f);
        }
        /// <summary>Is this player flying through the air right now?</summary>
        public static bool Flying(int seat) { Scene s = Of(seat); return s != null && s.toss != null && !s.torn && s.landedAt == 0; }
        /// <summary>Who this beast has in its hands, and where their head is.</summary>
        public static bool Victim(int beast, out int seat, out Vector3 head) { foreach (Scene s in scenes) if (s.beast == beast && beast > 0 && !s.ended && !s.torn && s.toss == null) { seat = s.seat; head = s.placed ? s.headAt : At(s); return true; } seat = 0; head = default; return false; }

        /// <summary>Nobody came in time.</summary>
        public static void Begin(int seat, int monster, int beast)
        {
            Scene s = Of(seat); if (s == null) { s = new Scene { seat = seat, held = Time.time, r = Grip.Chest }; scenes.Add(s); } s.monster = monster; s.beast = beast; s.killing = true; s.at = Time.time; s.beat = 0; Vector3 at = At(s);
            string who = beast > 0 ? "beast" : Expedition.Who(monster); Sound.Play("maul_" + who, at, Soft ? 0.4f : 1, beast > 0 && NetPlayer.BySeat(beast)?.Form is BeastInfo f ? f.voice : 1, 2.5f, 48); Sound.Play("scream" + seat % 3, at, Soft ? 0.25f : 0.9f, 0.94f + seat % 5 * 0.03f, 2, 55);
        }

        /// <summary>For this long everything about a body stands still when it gives. That is short enough not to be seen as a pause, and it is what makes it land.</summary>
        public static float Stop => Soft ? 0 : 0.065f;
        /// <summary>And then it all lets go at once.</summary>
        private static void Give(Scene s)
        {
            if (!s.wait) return; s.wait = false; if (Soft) return; bool thrown = s.toss != null; Burst(s, s.how); if (thrown) Splat(s); Chunks c = Chunks.Instance; if (!c) return; Vector3 way = thrown ? s.toss.normal * 2.4f : Vector3.up * 1.2f;
            if (s.how == Takedown.Slam) { c.Throw(thrown ? s.toss.at + s.toss.normal * 0.1f : s.spot + Vector3.up * 0.2f, way + Vector3.up * 1.5f, thrown ? 8 : 9, 2.6f); return; } foreach (TornPiece p in s.pieces) foreach (Transform q in p.cuts) c.Throw(q.position, q.forward * 2.2f + way * 0.5f, s.how == Takedown.Open ? 9 : s.how == Takedown.Waist || s.how == Takedown.Split ? 4 : s.how == Takedown.Through ? 1 : s.how == Takedown.Cut ? 3 : 2, 1.4f);
        }

        /// <summary>The body gives. From here on it is pieces.</summary>
        public static void Tear(int seat, Vector3 at, float yaw, Takedown what, ulong cut = 0, Vector3 swing = default)
        {
            Fragment big = null, bit = null; if (what == Takedown.Cut && !Slicing.Halves(cut, out big, out bit)) what = Takedown.Waist; Scene s = Of(seat); bool free = s == null; if (free) { s = new Scene { seat = seat, held = Time.time, killing = true, at = Time.time, r = Grip.Chest }; scenes.Add(s); } if (s.torn) return; bool soft = Soft, mine = Mine(seat); s.torn = true; s.tornAt = Time.time; s.spot = at; s.yaw = yaw; Vector3 centre = At(s); NetPlayer v = NetPlayer.BySeat(seat); s.how = what; s.swing = swing; Takedown how = soft ? Takedown.Slam : what; bool steel = how == Takedown.Cut; bool thrown = s.toss != null; Vector3 going = thrown ? s.toss.Speed(s.toss.time) : Blows.Recent(seat, out Vector3 hit) ? Vector3.ClampMagnitude(hit * (what == Takedown.Slam ? -0.4f : 0.7f), 4) : default; if (thrown) Thud(s); s.landedAt = 0;
            ApeBody body = v ? v.ape : null; if (body && (v.Seen || mine))
            {
                if (steel) for (int n = 0; n < 2; n++)
                {
                    // The heavier half drops where they stood. The other one goes with the blade, unless a hand still has it.
                    Fragment f = n == 0 ? big : bit; TornPiece p = TornPiece.Take(Piece.Sliced, f); if (!p) continue; p.Dress(body.Look, false); p.Copy(body, going); s.pieces.Add(p); p.Wait = () => Whole(s); int h = thrown || free ? -1 : Slicing.Hand(f, s.l, s.r); Transform g = h < 0 ? null : Grasp(s, h);
                    if (g) p.Hold(g, -1, InPalm(s, h)); else if (n == 0) p.Throw(at, thrown ? 0.6f : 0.3f); else { Vector3 w = Vector3.ClampMagnitude(swing, 7); w.y *= 0.3f; p.Loose(w * (0.34f + 0.26f * (1 - f.Weight)) + Vector3.up * (1.3f + 0.9f * (1 - f.Weight)) + (thrown ? s.toss.normal * 2 : Vector3.zero)); }
                }
                else foreach (Piece k in Takedowns.Pieces(how))
                {
                    TornPiece p = TornPiece.Take(k); if (!p) continue; p.Dress(body.Look, soft); p.Copy(body, going); s.pieces.Add(p); int h = thrown ? -1 : Takedowns.Hand(how, k, s.l, s.r); Transform g = h < 0 ? null : Grasp(s, h);
                    if (g && k == Piece.Pierced && NetPlayer.BySeat(s.beast) is NetPlayer w && OnBlade(p, w, h, (h == 0 ? s.l : s.r) == Grip.SteelBack)) { } else if (g) p.Hold(g, -1, InPalm(s, h)); else if (Takedowns.Main(k)) p.Throw(at, thrown ? 0.6f : how == Takedown.Slam && !soft ? -7.5f : 0.3f); else p.Loose((thrown ? s.toss.normal : Vector3.up) * 2.6f + Random.insideUnitSphere * 1.6f);
                }
                s.wait = !soft;
            }
            string sound = how switch { Takedown.Slam => thrown ? "crunch1" : "slam_body", Takedown.Head => "tear_head", Takedown.Waist => "tear_waist", Takedown.Split => "tear_split", Takedown.Open => "tear_open", Takedown.Through => "stab", Takedown.Cut => "cut_off" + Random.Range(0, 3), _ => "tear_arm" }; Sound.Play(sound, centre, soft ? 0.4f : 1, 0.97f + Random.value * 0.06f, 2.4f, 64); if (Effects.Instance && how == Takedown.Slam) Effects.Instance.Impact(at + Vector3.up * 0.02f, Vector3.up, Footfall.Under(at + Vector3.up * 0.5f, at), 1); if (!soft && how != Takedown.Slam && how != Takedown.Through && !steel) Sound.Play("crunch" + Random.Range(0, 3), centre, 0.9f, 0.95f + Random.value * 0.1f, 1.8f, 40);
            Marked(s, centre); PlayerRig rig = PlayerRig.Instance; if (!rig) return; if (mine) { rig.hurt = 1; rig.Buzz(1, 0.4f); if (Gore.OnView) rig.spatter = 1; if (!soft) { rig.Jolt(rig.Forward * -1.2f + Vector3.down * 0.6f); } rig.fadeRate = soft || s.beast > 0 ? 2.6f : 14; rig.fadeTo = 1; ScareLight.Off(); Sound.Ui("dying", soft ? 0.4f : 1); return; }
            float d = (rig.Head - centre).magnitude; if (s.beast > 0 && Mine(s.beast)) rig.Buzz(1, 0.22f); else if (d < 6) rig.Buzz((1 - d / 6) * 0.4f, 0.08f);
        }
        /// <summary>Every part of them can be seen at once, or it has taken too long. Until then the body itself is still there.</summary>
        private static bool Whole(Scene s) { if (Time.time - s.tornAt > 0.35f) return true; foreach (TornPiece p in s.pieces) if (p && !p.Ready) return false; return true; }
        /// <summary>It is over. What is left becomes part of the round in a moment, and until then nothing changes hands.</summary>
        public static void End(int seat, Vector3 at) { Scene s = Of(seat); if (s == null) return; Give(s); s.ended = true; s.endedAt = Time.time; }
        /// <summary>One piece of somebody, for the thing that will look after it from now on. Null when this device never saw it happen.</summary>
        public static TornPiece Claim(int seat, Piece k, ulong[] code = null) { Scene s = Of(seat); if (s == null || !s.torn) return null; for (int i = 0; i < s.pieces.Count; i++) if (s.pieces[i] && s.pieces[i].piece == k && (k != Piece.Sliced || Slicing.Same(s.pieces[i].Form.code, code))) { TornPiece p = s.pieces[i]; s.pieces.RemoveAt(i); return p; } return null; }

        // ================================================================================================ what others want to know
        /// <summary>Is this player beyond help, and for how long?</summary>
        public static bool Limp(int seat, out float t) { Scene s = Of(seat); t = s != null && s.killing ? Time.time - s.at : 0; return s != null && s.killing; }
        /// <summary>There is no living body to draw any more.</summary>
        public static bool Gone(int seat) { Scene s = Of(seat); return s != null && s.torn && Whole(s); }
        /// <summary>Is this beast busy with somebody? Where, and for how long?</summary>
        public static bool By(int beast, out Vector3 victim, out float t) { foreach (Scene s in scenes) if (s.beast == beast && beast > 0 && !s.ended && s.toss == null) { victim = At(s); t = s.killing ? Time.time - s.at : -1; return true; } victim = default; t = 0; return false; }
        /// <summary>Where one hand of a monster of the map should be while it has somebody.</summary>
        public static bool Hands(int monster, int i, out Vector3 at) { foreach (Scene s in scenes) if (s.beast == 0 && s.monster == monster && s.placed && !s.ended && s.toss == null) { at = s.hand[i]; return true; } at = default; return false; }
        /// <summary>Put a body on the blade this arm ends in. False when it is an ordinary arm, or when this is not somebody a blade went through.</summary>
        public static bool OnBlade(TornPiece p, NetPlayer b, int h, bool behind)
        {
            if (p.piece != Piece.Pierced || h != Blade.Arm || !b || !b.body || !b.Bladed) return false; ApeBody y = b.body; Blade.Ends(y.hands[h], y.handRots[h], y.size, out Vector3 g, out Vector3 e); Transform t = y.arms[h * 3 + 2]; Quaternion q = Quaternion.Inverse(t.rotation); p.Spear(t, q * (Vector3.Lerp(g, e, 0.40f) - t.position), q * (e - g).normalized, behind); return true;
        }
        // ---- which part of a body something touches: everything from the head to the end of the arms, in simple rounded shapes
        private struct Part { public Grip g; public float r; public Vector3 a, b; } private const int Middle = 5; private static readonly Part[] parts = new Part[Middle + 6];
        private static void Shape(ApeBody b)
        {
            Quaternion q = b.chest.rotation; Vector3 c = b.chest.position; int n = 0; void Add(Grip g, float r, Vector3 x, Vector3 y) => parts[n++] = new Part { g = g, r = r, a = x, b = y }; Vector3 P(float x, float y, float z) => b.Point(new Vector3(x, y, z), c, q); Vector3 skull = b.headPos + b.headRot * Skull; Add(Grip.Head, 0.155f, skull, skull); Add(Grip.Chest, 0.115f, P(-0.13f, -0.185f, -0.06f), P(0.13f, -0.185f, -0.06f)); Add(Grip.Chest, 0.165f, P(0, -0.18f, -0.06f), P(0, -0.30f, -0.06f)); Add(Grip.Waist, 0.15f, P(-0.05f, -0.42f, -0.05f), P(0.05f, -0.42f, -0.05f)); Add(Grip.Waist, 0.13f, P(0, -0.40f, -0.05f), P(0, -0.52f, -0.05f));
            for (int i = 0; i < 2; i++) { Grip k = i == 0 ? Grip.ArmL : Grip.ArmR; Vector3 u = b.arms[i * 3].position, e = b.arms[i * 3 + 1].position, h = b.arms[i * 3 + 2].position; Add(k, 0.075f, Vector3.Lerp(u, e, 0.3f), e); Add(k, 0.065f, e, h); Add(k, 0.06f, h, h + b.handRots[i] * Vector3.forward * 0.09f); }
        }
        /// <summary>Front or back, left or right: the big middle parts are told apart by where on them it is.</summary>
        private static Grip Side(ApeBody b, Grip g, Vector3 at)
        {
            if (g != Grip.Chest && g != Grip.Waist) return g; Vector3 p = Quaternion.Inverse(b.chest.rotation) * (at - b.Point(g == Grip.Chest ? Heart : Hips, b.chest.position, b.chest.rotation)); if (g == Grip.Chest) return p.z < -0.05f && -p.z > Mathf.Abs(p.x) * 0.8f ? Grip.Back : Grip.Chest; return p.x < -0.055f ? Grip.HipL : p.x > 0.055f ? Grip.HipR : Grip.Waist;
        }
        /// <summary>The part of a body nearest to a hand, and how far the hand is from the surface of it. Less than nothing means inside.</summary>
        public static Grip Nearest(ApeBody b, Vector3 hand, out float d) => Meets(b, hand, hand, out d, out _);
        /// <summary>The same for something long: which part it comes closest to, and where along it. Without the arms, only the head and the body count.</summary>
        public static Grip Meets(ApeBody b, Vector3 from, Vector3 to, out float d, out float along, bool arms = true)
        {
            Shape(b); d = 99; along = 0; int best = 0; for (int i = 0; i < (arms ? parts.Length : Middle); i++) { Part p = parts[i]; Closest(from, to, p.a, p.b, out float u, out float v); float x = (Vector3.Lerp(from, to, u) - Vector3.Lerp(p.a, p.b, v)).magnitude - p.r; if (x < d) { d = x; best = i; along = u; } } return Side(b, parts[best].g, Vector3.Lerp(from, to, along));
        }
        /// <summary>Where two lines come closest to each other, as a part of each.</summary>
        private static void Closest(Vector3 a, Vector3 b, Vector3 c, Vector3 d, out float s, out float t)
        {
            Vector3 u = b - a, v = d - c, w = a - c; float A = u.sqrMagnitude, E = v.sqrMagnitude, f = Vector3.Dot(v, w); if (A < 1e-8f) { s = 0; t = E < 1e-8f ? 0 : Mathf.Clamp01(f / E); return; } float g = Vector3.Dot(u, w); if (E < 1e-8f) { t = 0; s = Mathf.Clamp01(-g / A); return; } float B = Vector3.Dot(u, v), q = A * E - B * B; s = q > 1e-8f ? Mathf.Clamp01((B * f - g * E) / q) : 0; t = (B * s + f) / E; if (t < 0) { t = 0; s = Mathf.Clamp01(-g / A); } else if (t > 1) { t = 1; s = Mathf.Clamp01((B - g) / A); }
        }
        private static readonly Vector3 Skull = new Vector3(0, 0.05f, -0.05f), Heart = new Vector3(0, -0.23f, -0.05f), Hips = new Vector3(0, -0.43f, -0.05f);

        private static Vector3 At(Scene s) { if (s.torn) return s.last; if (s.toss != null && s.landedAt == 0) return s.last = s.toss.Eyes(Time.time - s.tossAt); NetPlayer p = NetPlayer.BySeat(s.seat); if (p) s.last = p.Local ? PlayerRig.Instance.Head : s.placed ? s.headAt : p.Seen ? p.Shown.head : s.last; return s.last; }
        /// <summary>The face of whatever is doing it, and the way it looks.</summary>
        private static bool Jaws(Scene s, out Vector3 at, out Vector3 way, out float size)
        {
            size = 1; if (s.beast > 0) { NetPlayer b = NetPlayer.BySeat(s.beast); if (b) size = b.Size; if (b && b.Seen) { at = b.Shown.head; way = b.Shown.headRot * Vector3.forward; return true; } }
            else foreach (MonsterActor m in MonsterActor.All) if (m.State.id == s.monster) { m.Body.Jaws(out at, out way); return true; }
            at = way = Vector3.zero; return false;
        }
        /// <summary>The hand something is held in, as it is drawn.</summary>
        private static Transform Grasp(Scene s, int i)
        {
            if (s.beast > 0) { NetPlayer b = NetPlayer.BySeat(s.beast); return b && b.Seen ? b.body.arms[i * 3 + 2] : null; } foreach (MonsterActor m in MonsterActor.All) if (m.State.id == s.monster) return m.Body.Grasp(i); return null;
        }
        /// <summary>One quick turn towards it, the way snap turning works, instead of spinning somebody's view around.</summary>
        private static void Turned(Scene s) { if (Jaws(s, out Vector3 a, out _, out _)) PlayerRig.Instance.FaceTo(a); }

        // ================================================================================================ every frame: feel and sound
        public static void Tick(float dt)
        {
            for (int i = scenes.Count - 1; i >= 0; i--)
            {
                Scene s = scenes[i]; if (s.hoped && Time.time - s.held > 0.75f) { Let(s.seat); continue; } bool mine = Mine(s.seat); PlayerRig rig = PlayerRig.Instance; float now = Time.time; if (s.wait && now - s.tornAt >= Stop) Give(s);
                if (s.ended ? now - s.endedAt > 1.2f && s.pieces.Count == 0 || now - s.endedAt > 5 : now - (s.torn ? s.tornAt : s.killing ? s.at : s.held) > (s.torn || s.killing ? 9 : 14)) { Let(s.seat); continue; } if (s.ended) continue;
                if (s.toss != null && !s.torn)
                {
                    float t = now - s.tossAt; if (s.landedAt > 0) { if (now - s.landedAt > 0.35f) Let(s.seat); continue; } if (mine) { rig.Ride(s.toss.Eyes(t), dt); rig.hurt = Mathf.Max(rig.hurt, 0.35f); if (Random.value < dt * 12) rig.Buzz(Random.Range(0, 2), 0.4f, 0.04f); } if (t >= s.toss.time) Thud(s); if (t > s.toss.time + 2.5f) { if (mine) rig.held = false; Let(s.seat); } continue;
                }
                if (mine && !s.torn && s.placed && !s.scripted && s.beast > 0 && !s.killing) rig.Drag(s.headAt, Jaws(s, out Vector3 it, out _, out _) ? it : s.headAt, dt); else if (mine && !s.torn && Jaws(s, out Vector3 a, out Vector3 way, out float size)) { way.y *= 0.4f; float blow = s.killing ? Heave(now - s.at) : 0; MonsterBody b = Body(s); rig.Drag(a + way.normalized * (Soft ? 0.95f * size : b ? b.Near(s.killing ? now - s.at : -1) : (0.62f - blow * 0.10f) * size) + Vector3.down * (b ? 0.02f : 0.05f), a, dt); if (s.face && now - s.held > Blink) Face(s, rig); if (b && !Soft) ScareLight.At(a + way.normalized * 0.22f + Vector3.down * 0.30f, s.killing ? 1 : 0.75f); }
                if (mine && !s.torn) { float k = s.killing ? 0.7f : 0.45f; rig.hurt = Mathf.Max(rig.hurt, k + 0.25f * Mathf.Sin(now * 7)); if (Random.value < dt * 9) rig.Buzz(Random.Range(0, 2), 0.5f, 0.05f); }
                if (!s.killing) continue; while (s.beat < Beats.Length && now - s.at >= Beats[s.beat]) Beat(s, s.beat++, mine);
            }
        }
        /// <summary>Straining twice, and at the end one bite. The moment it gives is the host's to call.</summary>
        private static void Beat(Scene s, int beat, bool mine)
        {
            if (beat == 2) return; Vector3 at = At(s) + Vector3.down * 0.15f; if (beat < 2)
            {
                if (s.torn) return; Sound.Play("strain" + beat, at, Soft ? 0.3f : 0.9f, 0.95f + Random.value * 0.1f, 1.6f, 28); if (Blood.Instance && !Soft && beat == 1) Blood.Instance.Burst(Wound(s), Vector3.up * 0.5f + Random.insideUnitSphere * 0.6f, 7, 0.5f); if (mine) { PlayerRig.Instance.Buzz(0.8f, 0.12f); if (!Soft) PlayerRig.Instance.Jolt(new Vector3(Random.value - 0.5f, -0.3f, Random.value - 0.5f)); } return;
            }
            if (!s.scripted || !Jaws(s, out Vector3 face, out Vector3 way, out _)) return; Sound.Play("bite", face, Soft ? 0.3f : 0.9f, 0.95f + Random.value * 0.1f, 1.6f, 30); if (Blood.Instance && !Soft) Blood.Instance.Burst(face + way * 0.1f, way * 1.4f, 12, 0.7f);
        }
        /// <summary>The place that is about to give.</summary>
        private static Vector3 Wound(Scene s)
        {
            NetPlayer v = NetPlayer.BySeat(s.seat); if (!v || !v.ape) return At(s); ApeBody b = v.ape; return s.how switch { Takedown.Head => b.neck.position, Takedown.ArmL => b.arms[0].position, Takedown.ArmR => b.arms[3].position, Takedown.Waist => b.belly.position, _ => b.chest.position };
        }
        private static void Burst(Scene s, Takedown how)
        {
            Blood b = Blood.Instance; if (!b) return; Jaws(s, out Vector3 from, out _, out _); if (how == Takedown.Slam) { if (s.toss == null) b.Smash(s.spot + Vector3.up * 0.2f, Vector3.up, 1); b.Burst(s.spot + Vector3.up * 0.15f, Vector3.up * 2.2f, 26, 2.6f); b.Splash(s.spot + Vector3.up * 0.3f, Vector3.down, 6, 1.2f); return; }
            foreach (TornPiece p in s.pieces) foreach (Transform c in p.cuts) { b.Burst(c.position, c.forward * (2.4f * Gore.Force) + Vector3.up * 0.5f, 13, 1.3f); b.Splash(c.position, c.forward + Vector3.down * 0.5f, 2, 1); }
            if (how == Takedown.Cut) { if (s.pieces.Count > 1 && s.pieces[1].cuts.Length > 0) { Transform c = s.pieces[1].cuts[0]; Vector3 d = s.swing.sqrMagnitude > 0.01f ? s.swing.normalized : c.forward; float wide = Mathf.Lerp(0.8f, 1.4f, s.pieces[1].weight); b.Burst(c.position, d * (3.4f * Gore.Force) + Vector3.up * 0.6f, 22, 0.8f); TornPiece.Fan(c.position, d, c.forward, wide); TornPiece.Fan(c.position, d + Vector3.down * 0.45f, c.forward, wide * 0.8f); } }
            // A few strands hold on for a moment longer, between the two sides of every cut.
            if (how == Takedown.Open && s.pieces.Count > 0 && s.pieces[0].flaps.Length > 1) { TornPiece o = s.pieces[0]; b.Strands(o.flaps[0], o.flaps[1], 7); foreach (Transform w in o.flaps) b.Burst(w.position, w.forward * 1.6f + Vector3.up * 0.8f, 12, 1.5f); }
            for (int i = 1; i < s.pieces.Count; i++) if (s.pieces[i].cuts.Length > 0) { Transform c = s.pieces[i].cuts[0], o = null; float best = 0.3f; foreach (Transform q in s.pieces[0].cuts) { float d = (q.position - c.position).magnitude; if (d < best) { best = d; o = q; } } if (o) b.Strands(c, o, 4); }
        }
        /// <summary>Blood on whoever did it, and on everybody who stood too close.</summary>
        private static void Marked(Scene s, Vector3 at)
        {
            if (s.beast == 0) foreach (MonsterActor m in MonsterActor.All) if (m.State.id == s.monster) m.Body.Stain(new Vector4(1, 0.6f, 0.45f, 0.12f)); foreach (NetPlayer p in NetPlayer.All)
            {
                if (p.Seat == s.seat || !p.Seen) continue; bool did = p.Seat == s.beast && s.beast > 0; float d = (p.Shown.head - at).magnitude; if (!did && d > 2.6f) continue; Vector4 g = did ? new Vector4(1, 0.45f, 0.75f, 0.2f) : new Vector4(0.3f, 0.35f, 0.7f, 0.25f) * (1 - d / 2.6f); p.body.gore = Vector4.Min(Vector4.one, p.body.gore + g); if (did) p.body.ink[0] = p.body.ink[1] = 1; if (p.Local && Gore.OnView) PlayerRig.Instance.spatter = Mathf.Max(PlayerRig.Instance.spatter, did ? 0.55f : 0.8f * (1 - d / 2.6f));
            }
        }

        // ================================================================================================ every frame: who is where
        /// <summary>After every player and monster has been put where the network says, and before their bodies are drawn.</summary>
        public static void Pose(float dt)
        {
            foreach (Scene s in scenes)
            {
                if (s.ended) continue; if (s.toss != null) { if (!s.torn) Flown(s, dt); continue; } NetPlayer v = NetPlayer.BySeat(s.seat), b = s.beast > 0 ? NetPlayer.BySeat(s.beast) : null; if (!v || !v.HasShown && !s.torn || s.beast > 0 && (!b || !b.Seen) || !Jaws(s, out Vector3 face, out Vector3 way, out float size)) continue; s.grip = Mathf.MoveTowards(s.grip, 1, dt * 5); way.y = 0; way = way.sqrMagnitude > 1e-4f ? way.normalized : Vector3.forward;
                s.scripted = !b || b.IsStray || (b.Shown.flags & PoseFlags.Desk) != 0; if (!s.placed) { s.headAt = v.Local ? PlayerRig.Instance.Head : v.Shown.head; s.headTurn = v.Shown.headRot; s.chest = Quaternion.LookRotation(-way); for (int i = 0; i < 2; i++) s.hand[i] = s.was[i] = b ? i == 0 ? b.Shown.left : b.Shown.right : s.headAt; s.placed = true; }
                if (s.scripted) Played(s, v, b, face, way, size, dt); else Held(s, v, b, face, way, dt);
            }
        }
        /// <summary>What a grip on a body means: where on it, and which way it is pulled. Seen from the monster, whose right is to the side of "side".</summary>
        private static Vector3 Spot(ApeBody b, Grip g, Vector3 chestPos, Quaternion chestQ, Vector3 head, Quaternion skull) => Takedowns.Part(g) switch { Grip.Head => head + skull * Skull, Grip.ArmL => b.Point(new Vector3(-0.27f, -0.24f, -0.06f), chestPos, chestQ), Grip.ArmR => b.Point(new Vector3(0.27f, -0.24f, -0.06f), chestPos, chestQ), Grip.Waist => b.Point(Hips, chestPos, chestQ), _ => b.Point(Heart, chestPos, chestQ) };
        /// <summary>A hand laid on something: palm towards it, fingers a certain way.</summary>
        private static Quaternion Palm(int i, Vector3 palm, Vector3 fingers) { palm = palm.sqrMagnitude > 1e-5f ? palm.normalized : Vector3.forward; Vector3 f = fingers - palm * Vector3.Dot(fingers, palm); f = f.sqrMagnitude > 1e-4f ? f.normalized : Vector3.Cross(palm, Vector3.right).normalized; return Quaternion.LookRotation(f, Vector3.Cross(f, palm) * (i == 0 ? 1 : -1)); }

        /// <summary>Nobody is moving these hands, so they are moved here: take hold, pull, tear, and show what is left.</summary>
        private static void Played(Scene s, NetPlayer v, NetPlayer b, Vector3 face, Vector3 way, float size, float dt)
        {
            ApeBody a = v.ape; float now = Time.time, t = s.killing ? now - s.at : -1, wait = Mathf.Clamp01((now - s.held) * 2), blow = t < 0 ? 0 : Heave(t); Vector3 side = Vector3.Cross(Vector3.up, way); bool slam = s.how == Takedown.Slam || Soft;
            if (!s.torn)
            {
                float left = Takedowns.Strain - t, lift = t < 0 ? 0.04f : 0.12f, down = 0; if (t >= 0 && slam) { lift += 0.34f * Mathf.SmoothStep(0, 1, (0.5f - left) / 0.32f); down = Mathf.Clamp01((0.15f - left) / 0.15f); }
                Vector3 to = face + way * (0.62f * size - blow * 0.05f) + Vector3.up * (lift - 0.05f); if (down > 0) { Vector3 f = Floor(to) + Vector3.up * 0.42f; f.x += way.x * 0.15f; f.z += way.z * 0.15f; to = Vector3.Lerp(to, f, down * down); } float shake = t < 0 ? 0.030f : 0.012f + blow * 0.02f; to += new Vector3(Mathf.Sin(now * 23), Mathf.Sin(now * 19 + 1), Mathf.Sin(now * 27 + 2)) * shake;
                s.headAt = Vector3.Lerp(s.headAt, to, Turn.Ease(dt, down > 0 ? 60 : 13)); Quaternion lean = Quaternion.LookRotation(-way) * Quaternion.Euler(-6 + 60 * down, 0, Mathf.Sin(now * 3.1f) * (t < 0 ? 7 : 3)); s.chest = Quaternion.Slerp(s.chest, lean, Turn.Ease(dt, 14)); float gone = Mathf.Clamp01(t * 1.6f); s.headTurn = Quaternion.Slerp(s.headTurn, s.chest * Quaternion.Euler(22 * gone - blow * 30 + Mathf.Sin(now * 9) * 4, Mathf.Sin(now * 4.4f) * 16 * (1 - gone * 0.6f), 14 * gone), Turn.Ease(dt, 16));
                Body(s, v, blow);
            }
            Vector3 chestPos = a.chest.position; if (!s.torn) chestPos = s.headAt - (a.HeadFor(Vector3.zero, s.chest, s.headTurn)); float since = s.torn ? now - s.tornAt : 0;
            for (int i = 0; i < 2; i++)
            {
                float q = i == 1 ? 1 : -1; Grip g = i == 0 ? s.l : s.r, other = i == 0 ? s.r : s.l; Vector3 T, palm, along = Vector3.up * 0.7f + way; if (!s.torn)
                {
                    Grip on = g == Grip.None ? Grip.Chest : Takedowns.Part(g); Vector3 at = Spot(a, on, chestPos, s.chest, s.headAt, s.headTurn); bool brace = on == Grip.Chest && !(Takedowns.Part(s.l) == Grip.Chest && Takedowns.Part(s.r) == Grip.Chest);
                    Vector3 pull = on == Grip.Head ? Vector3.up * 0.9f + side * (q * 0.5f) : on == Grip.Waist ? Vector3.down * 0.9f + side * (q * 0.4f) : on == Grip.Chest ? brace ? side * q * 0.5f + Vector3.up * 0.2f : side * q : side * q + Vector3.up * 0.25f; float force = t < 0 ? 0 : Mathf.Clamp01(t / Takedowns.Strain) * 0.05f + blow * 0.09f;
                    Vector3 grip = at + side * (q * (on == Grip.Chest ? 0.13f : on == Grip.Waist ? 0.12f : on == Grip.Head ? 0.11f : 0.02f)) - way * 0.02f; T = grip + pull.normalized * (brace || slam ? 0 : force * size); palm = at - grip; if (palm.sqrMagnitude < 0.002f) palm = way;
                }
                else
                {
                    // Flung apart first; then whatever it kept is brought up to the face.
                    float open = 1 - Mathf.Clamp01((since - 0.35f) / 0.5f); bool both = s.pieces.Count > 2 || s.how == Takedown.Split || s.how == Takedown.Open; bool full = false; Transform me = Grasp(s, i); foreach (TornPiece p in s.pieces) full |= p && p.Holding && me && (p.At - me.position).sqrMagnitude < 0.36f; float wide = Mathf.Lerp(both ? 0.40f : full ? 0.16f : 0.42f, 0.62f, open);
                    T = slam ? Vector3.Lerp(s.spot + side * (q * 0.22f) + Vector3.up * 0.16f, face + way * (0.35f * size) + side * (q * 0.4f * size) + Vector3.down * (0.35f * size), Mathf.Clamp01((since - 0.35f) / 0.6f)) : face + way * (0.42f * size) + side * (q * wide * size) + Vector3.up * ((full ? both ? 0.02f : 0.08f : -0.28f) * size + 0.02f * Mathf.Sin(now * 5 + i)); palm = side * -q + way * 0.2f; along = Vector3.up + way * 0.4f; if (slam && since < 0.5f) { palm = Vector3.down; along = way; }
                }
                Quaternion turn = Palm(i, palm, along); if (i == Blade.Arm && g == Grip.None && !s.torn && b && b.Bladed) { T = face + way * (0.10f * size) + side * (0.46f * size) + Vector3.up * (0.10f * size); turn = Blade.Along((Vector3.up * 0.8f + way * 0.5f + side * 0.25f).normalized, side); } // it cannot help holding, so it hangs over them
                if (Takedowns.Steel(g) && b)
                {
                    // This hand has the blade, and the blade has them: it is an arm's length and most of a blade away from what it holds.
                    float far = Mathf.Lerp(Blade.Guard, Blade.Point, 0.42f) * size; Vector3 out_ = (way + Vector3.up * (s.torn ? 0.35f : 0.12f)).normalized; if (!s.torn) T = Spot(a, Grip.Chest, chestPos, s.chest, s.headAt, s.headTurn) - out_ * far; else T = face + way * (0.25f * size) + side * (q * 0.22f * size) + Vector3.down * (0.18f * size); turn = Blade.Along(out_, side * q);
                }
                s.hand[i] = Vector3.Lerp(s.hand[i], T, Turn.Ease(dt, s.torn && since < 0.3f ? 26 : 17)); s.turn[i] = Quaternion.Slerp(s.turn[i], turn, Turn.Ease(dt, 14));
            }
            if (!b) return; BodyPose m = b.Shown; if (b.IsStray) { Vector3 look = (s.torn ? (s.hand[0] + s.hand[1]) / 2 : s.headAt) - m.head; if (look.sqrMagnitude > 0.01f) m.headRot = Quaternion.Slerp(m.headRot, Quaternion.LookRotation(look), 0.85f * wait); if (s.torn && since > Beats[3] - Beats[2] - 0.1f) m.head += way * (0.10f * Heave(now - s.at)); }
            m.left = s.hand[0]; m.right = s.hand[1]; m.leftRot = s.turn[0]; m.rightRot = s.turn[1]; m.c0 = m.c1 = m.c2 = m.c3 = 0.62f; m.flags &= ~(PoseFlags.TouchL | PoseFlags.TouchR | PoseFlags.LatchL | PoseFlags.LatchR); b.Repose(m); b.body.snarl = 1;
        }

        /// <summary>The body follows the hands that have it: a player is doing this.</summary>
        private static void Held(Scene s, NetPlayer v, NetPlayer b, Vector3 face, Vector3 way, float dt)
        {
            b.body.snarl = Mathf.Max(b.body.snarl, s.killing ? 1 : 0.6f); if (s.torn) return; ApeBody a = v.ape; BodyPose m = b.Shown; float now = Time.time, t = s.killing ? now - s.at : -1; Vector3 h0 = m.left, h1 = m.right, side = Vector3.Cross(Vector3.up, way);
            if (dt > 0) { float v0 = s.l != Grip.None ? (h0 - s.was[0]).magnitude / dt : 0, v1 = s.r != Grip.None ? (h1 - s.was[1]).magnitude / dt : 0; s.fast = Mathf.Lerp(s.fast, Mathf.Max(v0, v1), 0.4f); } s.was[0] = h0; s.was[1] = h1;
            // Where the middle of what each hand has must be: against its palm.
            Vector3 steel = Vector3.zero; if (Takedowns.Steel(s.l) || Takedowns.Steel(s.r)) { Blade.Ends(Takedowns.Steel(s.l) ? h0 : h1, Takedowns.Steel(s.l) ? m.leftRot : m.rightRot, b.Size, out Vector3 e0, out Vector3 e1); steel = (e1 - e0).normalized; s.slide = Mathf.MoveTowards(s.slide, Mathf.Lerp(0.50f, 0.32f, steel.y * 0.5f + 0.5f), dt * 2.6f); }
            Vector3 C(int i) { Quaternion r = i == 0 ? m.leftRot : m.rightRot; Grip g = i == 0 ? s.l : s.r; if (Takedowns.Steel(g)) { Blade.Ends(i == 0 ? h0 : h1, r, b.Size, out Vector3 e0, out Vector3 e1); return Vector3.Lerp(e0, e1, s.slide); } g = Takedowns.Part(g); float deep = g == Grip.Head ? 0.13f : g == Grip.Chest ? 0.13f : g == Grip.Waist ? 0.12f : 0.02f; return (i == 0 ? h0 : h1) + r * (i == 0 ? Vector3.right : Vector3.left) * deep + r * Vector3.forward * 0.05f; }
            bool behind = s.l is Grip.Back or Grip.SteelBack || s.r is Grip.Back or Grip.SteelBack; Quaternion q0 = Quaternion.LookRotation(behind ? way : -way) * Quaternion.Euler(-8, 0, Mathf.Sin(now * 3.3f + s.seat) * (t < 0 ? 6 : 2.5f)); if (steel != Vector3.zero) { Vector3 f = behind ? steel : -steel, u = Mathf.Abs(f.y) < 0.96f ? Vector3.up : way * (f.y > 0 ? -1 : 1) * (behind ? -1 : 1); q0 = Quaternion.LookRotation(f, u) * Quaternion.Euler(0, 0, Mathf.Sin(now * 5 + s.seat) * (t < 0 ? 5 : 1)); } bool two = s.l != Grip.None && s.r != Grip.None; Vector3 chestPos; Quaternion want; float stretch = 0; Vector3 M(Grip g, int i) { Vector3 x = g == Grip.HipL || g == Grip.HipR ? Hips + new Vector3(g == Grip.HipL ? -0.10f : 0.10f, 0, 0) : g == Grip.Head ? new Vector3(0, 0.05f, -0.05f) : g == Grip.ArmL ? new Vector3(-0.33f, -0.24f, -0.06f) : g == Grip.ArmR ? new Vector3(0.33f, -0.24f, -0.06f) : g == Grip.Waist ? Hips : Heart; if (Takedowns.Part(s.l) == Takedowns.Part(s.r)) x.x += i == 0 ? 0.11f : -0.11f; return x; }
            if (two)
            {
                Vector3 c0 = C(0), c1 = C(1), g0 = M(s.l, 0), g1 = M(s.r, 1), axis = q0 * (g1 - g0), apart = c1 - c0; float rest = (g1 - g0).magnitude; Quaternion bend = axis.sqrMagnitude > 1e-4f && apart.sqrMagnitude > 1e-4f ? Quaternion.RotateTowards(Quaternion.identity, Quaternion.FromToRotation(axis, apart), 80) : Quaternion.identity; want = bend * q0; stretch = Mathf.Max(0, apart.magnitude - rest); chestPos = (c0 + c1) / 2 - want * ((g0 + g1) / 2 - ChestAt(a));
            }
            else { int i = s.r != Grip.None ? 1 : 0; Grip g = i == 1 ? s.r : s.l; Vector3 c = C(i), hang = Vector3.zero; if (dt > 0) hang = m.velocity * -0.06f; want = steel != Vector3.zero ? q0 : Quaternion.FromToRotation(Vector3.up, (Vector3.up - hang).normalized) * q0; if (g == Grip.ArmL || g == Grip.ArmR) want = Quaternion.AngleAxis((g == Grip.ArmL ? -1 : 1) * 24, want * Vector3.forward) * want; else if (g == Grip.HipL || g == Grip.HipR) want = Quaternion.AngleAxis((g == Grip.HipL ? 1 : -1) * 142 * s.grip, want * Vector3.forward) * want; chestPos = c - want * (M(g, i) - ChestAt(a)); }
            s.pull = Mathf.Lerp(s.pull, (two ? Mathf.Clamp01((stretch - 0.04f) / 0.34f) : 0) * s.grip, 0.35f);
            // Never through a wall or into the floor, however far the arms go.
            Vector3 out_ = chestPos - m.head, raw = chestPos, wall = Vector3.zero, met = Vector3.zero; float len = out_.magnitude; if (len > 0.05f && PhysicsWorld.Instance.Sweep(m.head, 0.12f, out_, 0, out SweepHit hit)) { chestPos = m.head + out_ * (hit.distance / len); wall = hit.normal; met = hit.point; } if (PhysicsWorld.Instance.Sweep(chestPos + Vector3.up * 0.1f, 0, Vector3.down * 0.45f, 0, out hit) && hit.point.y + 0.34f > chestPos.y) { chestPos.y = hit.point.y + 0.34f; wall = Vector3.up; met = hit.point; }
            // Driven into the floor or a wall, by an arm that means it: that is a slam.
            if (dt > 0 && s.grip > 0.95f && b.Local && !s.killing) { float rush = Vector3.Dot((raw - s.raw) / dt - m.velocity * 0.4f, -wall); s.rush = Mathf.Max(rush, s.rush * Mathf.Exp(-dt * 14)); if (wall != Vector3.zero && s.rush > Game.SlamFrom * Mathf.Max(1, b.Size * 0.8f) && now - s.slammedAt > 0.5f && now - s.held > 0.3f) { s.slammedAt = now; float hard = Mathf.Min(9, s.rush / Mathf.Max(1, b.Size * 0.8f)); s.rush = 0; Blows.Mine(s.seat, Core.Blow.Slam, s.r != Grip.None ? s.r : s.l, met, wall * hard); PlayerRig.Instance.Buzz(1, 0.18f); GameDirector.Instance.SlamRpc(hard, met, wall); } } s.raw = raw;
            float ease = Turn.Ease(dt, 6 + 40 * s.grip * s.grip); s.chest = Quaternion.Slerp(s.chest, want, ease); float gone = Mathf.Clamp01(t * 1.6f); Quaternion skull = s.chest * Quaternion.Euler(24 * gone + Mathf.Sin(now * 9) * 5, Mathf.Sin(now * 4.4f) * 14 * (1 - gone), 16 * gone); if (s.l == Grip.Head || s.r == Grip.Head) skull = s.chest * Quaternion.Euler(-6, Mathf.Sin(now * 13) * 5, 10 * (s.r == Grip.Head ? 1 : -1)); s.headTurn = Quaternion.Slerp(s.headTurn, skull, Turn.Ease(dt, 16)); s.headAt = Vector3.Lerp(s.headAt, a.HeadFor(chestPos, s.chest, s.headTurn), ease);
            Body(s, v, s.pull); if (b.Local) Pulling(s, dt);
        }
        private static Vector3 ChestAt(ApeBody a) => a.Point(Vector3.zero, Vector3.zero, Quaternion.identity) * -1;
        /// <summary>This player is the one pulling: let them feel it, and tell the host when it gives.</summary>
        private static void Pulling(Scene s, float dt)
        {
            PlayerRig rig = PlayerRig.Instance; float now = Time.time, k = s.pull; for (int i = 0; i < 2; i++) if ((i == 0 ? s.l : s.r) != Grip.None) rig.Buzz(i, 0.12f + 0.75f * k, 0.03f); if (k > 0.35f && now - s.noise > 0.55f) { s.noise = now; Sound.Play("strain" + Random.Range(0, 3), s.headAt, 0.35f + 0.5f * k, 1, 1.2f, 20); }
            bool two = s.l != Grip.None && s.r != Grip.None, desk = !rig.InHeadset; if (!s.asked) App.Hint(desk ? "Click to throw them, R to slam them down" : !two && (Takedowns.Steel(s.l) || Takedowns.Steel(s.r)) ? "Flick the blade to fling them off, or grab them and pull" : two ? Takedowns.Steel(s.r) ? "Pull your arms apart" : "Pull your hands apart, or let go to throw" : Hunter.Instance && Hunter.Instance.Edged(Blade.Arm) ? "Cut them or run them through. Swing and let go to throw" : "Swing and let go to throw. Hit the floor or a wall with them to slam", s.headAt + Vector3.up * 0.35f);
            float held = now - (s.killing ? s.at : s.held), soonest = s.killing ? Takedowns.Soonest : Game.Early; s.told = k > 0.9f ? s.told + dt : 0; if (s.asked) { if (now - s.noise > 0.4f) s.asked = false; return; } if (held < soonest + 0.05f || s.told < 0.05f) return; s.asked = true; s.noise = now; GameDirector.Instance.PullRpc();
        }
        /// <summary>Have all the hands that had somebody opened?</summary>
        public static bool Opened(int beast, PlayerRig rig)
        {
            foreach (Scene s in scenes)
            {
                if (s.beast != beast || s.ended || s.torn || s.toss != null) continue; bool closed = false; for (int i = 0; i < 2; i++) if ((i == 0 ? s.l : s.r) != Grip.None) { closed |= rig.controls[i].Holding || Takedowns.Steel(i == 0 ? s.l : s.r); } return !closed && s.grip > 0.6f;
            }
            return false;
        }

        /// <summary>Head over heels through the air, with arms that go everywhere. The one it happens to sees it from the inside.</summary>
        private static void Flown(Scene s, float dt)
        {
            NetPlayer v = NetPlayer.BySeat(s.seat); if (!v || v.Local || !v.HasShown) return; ApeBody a = v.ape; BodyPose p = v.Shown; float t = Time.time - s.tossAt, back = s.landedAt > 0 ? Mathf.Clamp01((Time.time - s.landedAt) / 0.35f) : 0, k = 1 - back * back * (3 - 2 * back); if (!s.placed) { s.placed = true; s.headAt = p.head; s.headTurn = p.headRot; s.chest = Quaternion.LookRotation(Vector3.ProjectOnPlane(p.headRot * Vector3.forward, Vector3.up).normalized + Vector3.forward * 1e-3f); }
            if (t < s.toss.time) s.chest = Quaternion.SlerpUnclamped(Quaternion.identity, s.spin, dt) * s.chest; Vector3 mid = s.toss.At(t); if (t < 0.15f) mid = Vector3.Lerp(s.headAt + s.chest * Heart, mid, t / 0.15f); Vector3 chestPos = mid - s.chest * (Heart - ChestAt(a)); Quaternion skull = s.chest * Quaternion.Euler(Mathf.Sin(t * 17) * 22, Mathf.Sin(t * 13) * 26, 0); Vector3 head = a.HeadFor(chestPos, s.chest, skull);
            Vector3 shift = head - p.head; p.head = Vector3.Lerp(p.head, head, k); p.headRot = Quaternion.Slerp(p.headRot, skull, k); for (int i = 0; i < 2; i++)
            {
                float q = i == 1 ? 1 : -1, w = t * 15 + i * 2.1f; Vector3 root = a.Point(new Vector3(q * 0.19f, -0.19f, -0.07f), chestPos, s.chest), way = s.chest * new Vector3(q * (0.8f + 0.3f * Mathf.Sin(w * 0.7f)), Mathf.Sin(w), 0.7f * Mathf.Cos(w)); Vector3 at = root + way.normalized * 0.56f; Quaternion turn = Palm(i, s.chest * Vector3.down, way); if (i == 0) { p.left = Vector3.Lerp(p.left, at, k); p.leftRot = Quaternion.Slerp(p.leftRot, turn, k); } else { p.right = Vector3.Lerp(p.right, at, k); p.rightRot = Quaternion.Slerp(p.rightRot, turn, k); }
            }
            p.flags &= ~(PoseFlags.TouchL | PoseFlags.TouchR | PoseFlags.LatchL | PoseFlags.LatchR); p.c0 = p.c1 = p.c2 = p.c3 = 0.2f; v.Repose(p); a.hang = k; a.hung = s.chest; a.tremble = Mathf.Max(a.tremble, 0.6f * k); a.snarl = Mathf.Max(a.snarl, 0.9f * k);
        }
        /// <summary>What a body leaves on the surface that stopped it.</summary>
        private static void Splat(Scene s)
        {
            Blood b = Blood.Instance; Toss t = s.toss; if (!b) return; float hard = Mathf.Clamp01((t.speed - 4) / 8); b.Smash(t.at, t.normal, 0.75f + 0.65f * hard); b.Splash(t.at, -t.normal, 6 + (int)(16 * hard), 1.2f + 0.7f * hard); b.Burst(t.at - t.normal * 0.1f, (t.normal * 1.4f + Vector3.up * 0.8f) * (1 + hard), 16 + (int)(26 * hard), 2.6f + 1.6f * hard); Vector3 slide = Vector3.down - t.normal * Vector3.Dot(Vector3.down, t.normal); for (int i = 0; i < 5; i++) b.Splash(t.at + slide * (i * 0.16f), -t.normal, 1, 1.2f - i * 0.12f); Sound.Play("splat_big", t.at, 1, 0.94f + Random.value * 0.12f, 2.6f, 60);
        }
        /// <summary>The middle of a palm, seen from the hand that is drawn.</summary>
        private static Vector3 InPalm(Scene s, int i) => s.beast > 0 && NetPlayer.BySeat(s.beast) is NetPlayer b ? b.Palm(i) : Vector3.zero;

        /// <summary>Put the body where it was worked out to be, with the part that is being pulled a little further out than the rest.</summary>
        private static void Body(Scene s, NetPlayer v, float force)
        {
            if (v.Local) return; ApeBody a = v.ape; BodyPose p = v.Shown; Vector3 real = p.head; p.head = Vector3.Lerp(p.head, s.headAt, s.grip); p.headRot = Quaternion.Slerp(p.headRot, s.headTurn, s.grip); Vector3 chestPos = p.head - a.HeadFor(Vector3.zero, s.chest, p.headRot), shift = p.head - real; float t = s.killing ? Time.time - s.at : 0, limp = Mathf.Clamp01(t * 1.8f), now = Time.time;
            for (int i = 0; i < 2; i++)
            {
                float q = i == 1 ? 1 : -1; Grip mine = i == 0 ? Grip.ArmL : Grip.ArmR; Vector3 own = (i == 0 ? p.left : p.right) + shift, root = a.Point(new Vector3(q * 0.19f, -0.19f, -0.07f), chestPos, s.chest); Vector3 hang = root + s.chest * new Vector3(q * 0.10f, -0.52f, 0.06f + 0.05f * Mathf.Sin(now * 21 + i)), at = Vector3.Lerp(own, hang, limp); Quaternion turn = Quaternion.Slerp(i == 0 ? p.leftRot : p.rightRot, Palm(i, s.chest * Vector3.right * -q, Vector3.down), limp);
                bool l = s.l == mine, r = s.r == mine; if (l || r) { Vector3 h = s.scripted ? s.hand[l ? 0 : 1] : l ? s.was[0] : s.was[1], d = h - root; d = d.sqrMagnitude > 1e-4f ? d.normalized : s.chest * Vector3.right * q; at = root + d * (0.60f + 0.05f * force); turn = Palm(i, s.chest * Vector3.back, d); }
                if (i == 0) { p.left = Vector3.Lerp(p.left, at, s.grip); p.leftRot = turn; } else { p.right = Vector3.Lerp(p.right, at, s.grip); p.rightRot = turn; }
            }
            p.velocity = Vector3.zero; p.flags &= ~(PoseFlags.TouchL | PoseFlags.TouchR | PoseFlags.LatchL | PoseFlags.LatchR); if (limp > 0.5f) p.c0 = p.c1 = p.c2 = p.c3 = 0.45f; v.Repose(p); a.hang = s.grip; a.hung = s.chest; a.tremble = Mathf.Max(a.tremble, 0.25f + 0.6f * force * (s.killing ? 1 : 0.4f)); a.snarl = Mathf.Max(a.snarl, 0.5f + 0.4f * force);
            if (!s.killing || Soft) return; Vector3 up = s.chest * Vector3.up; if (s.how == Takedown.Head) a.headPull = up * (0.045f * force); else if (s.how == Takedown.Waist) a.waistPull = up * (-0.05f * force); else if (s.how == Takedown.Split) a.wide = 0.13f * force; else if (s.how == Takedown.Open) { a.wide = 0.10f * force; a.gore.z = Mathf.Max(a.gore.z, force); }
        }
        private static Vector3 Floor(Vector3 p) => PhysicsWorld.Instance.Sweep(p, 0, Vector3.down * 4, 0, out SweepHit h) ? h.point : p + Vector3.down;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Fresh() => scenes.Clear();
    }
}
