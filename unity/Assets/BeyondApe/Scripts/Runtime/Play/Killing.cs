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
            public int seat, monster, beast, beat; public float at, held, tornAt, endedAt, grip, pull, told, noise, fast; public bool killing, torn, ended, scripted, asked, placed; public Grip l, r; public Takedown how; public Vector3 last, spot; public float yaw;
            public readonly List<TornPiece> pieces = new List<TornPiece>(); public readonly Vector3[] hand = new Vector3[2], was = new Vector3[2]; public readonly Quaternion[] turn = { Quaternion.identity, Quaternion.identity }; public Vector3 headAt; public Quaternion headTurn = Quaternion.identity, chest = Quaternion.identity;
        }
        private static readonly List<Scene> scenes = new List<Scene>();
        /// <summary>When it strains, when it gives, and when the monster bites into what it has, in seconds after it begins.</summary>
        public static readonly float[] Beats = { 0.30f, 0.72f, Takedowns.Strain, 1.95f };

        /// <summary>How hard it is pulling at this moment: up fast before each jerk, and slowly down after it.</summary>
        public static float Blow(float t) { float v = 0; for (int i = 0; i < 4; i++) { float u = t - Beats[i]; if (u > -0.13f && u < 0.7f) v = Mathf.Max(v, (u < 0 ? 1 + u / 0.13f : Mathf.Exp(-u * 6)) * (i < 2 ? 0.6f : 1)); } return v; }

        private static Scene Of(int seat) { foreach (Scene s in scenes) if (s.seat == seat) return s; return null; }
        private static bool Mine(int seat) => RoomState.Instance && RoomState.Instance.MySeat == seat; private static bool Soft => Settings.Data.softScares;

        // ================================================================================================ what the host says
        /// <summary>Something has hold of somebody, and there is still time to do something about it. A second hand closing on them says so again.</summary>
        public static void Hold(int seat, int monster, int beast, Grip l, Grip r)
        {
            Scene s = Of(seat); if (s != null && !s.torn && s.monster == monster && !s.ended) { bool more = l != s.l || r != s.r; s.l = l; s.r = r; s.how = Takedowns.From(l, r); if (more) Sound.Play(Grab(l != Grip.None ? l : r), At(s), Soft ? 0.4f : 0.9f, 1, 1.6f, 26); return; }
            Let(seat); s = new Scene { seat = seat, monster = monster, beast = beast, held = Time.time, l = l, r = r, how = Takedowns.From(l, r) }; scenes.Add(s); Sound.Play(Grab(r != Grip.None ? r : l), At(s), Soft ? 0.4f : 0.9f, 1, 1.6f, 26); if (Mine(seat)) Turned(s);
        }
        private static string Grab(Grip g) => g == Grip.Head ? "grab_head" : g == Grip.ArmL || g == Grip.ArmR ? "grab_arm" : "grab_body";
        /// <summary>They got away, or they are back.</summary>
        public static void Let(int seat) { for (int i = scenes.Count - 1; i >= 0; i--) if (scenes[i].seat == seat) { foreach (TornPiece p in scenes[i].pieces) if (p) p.Give(); scenes.RemoveAt(i); } }
        public static void Clear() { scenes.Clear(); TornPiece.Clear(); }

        /// <summary>Nobody came in time.</summary>
        public static void Begin(int seat, int monster, int beast)
        {
            Scene s = Of(seat); if (s == null) { s = new Scene { seat = seat, held = Time.time, r = Grip.Chest }; scenes.Add(s); } s.monster = monster; s.beast = beast; s.killing = true; s.at = Time.time; s.beat = 0; Vector3 at = At(s);
            string who = beast > 0 ? "beast" : ((MonsterKind)(int)(GameDirector.Instance ? GameDirector.Instance.Map : 0)).ToString().ToLowerInvariant(); Sound.Play("maul_" + who, at, Soft ? 0.4f : 1, beast > 0 && NetPlayer.BySeat(beast)?.Form is BeastInfo f ? f.voice : 1, 2.5f, 48); Sound.Play("scream" + seat % 3, at, Soft ? 0.25f : 0.9f, 0.94f + seat % 5 * 0.03f, 2, 55);
        }

        /// <summary>The body gives. From here on it is pieces.</summary>
        public static void Tear(int seat, Vector3 at, float yaw)
        {
            Scene s = Of(seat); if (s == null) { s = new Scene { seat = seat, held = Time.time, killing = true, at = Time.time, r = Grip.Chest }; scenes.Add(s); } if (s.torn) return; bool soft = Soft, mine = Mine(seat); s.torn = true; s.tornAt = Time.time; s.spot = at; s.yaw = yaw; Vector3 centre = At(s); NetPlayer v = NetPlayer.BySeat(seat); Takedown how = soft ? Takedown.Slam : s.how;
            ApeBody body = v ? v.ape : null; if (body && (v.Seen || mine))
            {
                foreach (Piece k in Takedowns.Pieces(how))
                {
                    TornPiece p = TornPiece.Take(k); if (!p) continue; p.Dress(body.Look, soft); p.Copy(body); s.pieces.Add(p); int h = Takedowns.Hand(how, k, s.l, s.r); Transform g = h < 0 ? null : Grasp(s, h);
                    if (g) p.Hold(g); else p.Throw(at, yaw, how == Takedown.Slam && !soft ? -7.5f : 0.3f, 0);
                }
                if (!soft) Burst(s, how);
            }
            string sound = how switch { Takedown.Slam => "slam_body", Takedown.Head => "tear_head", Takedown.Waist => "tear_waist", Takedown.Split => "tear_split", _ => "tear_arm" }; Sound.Play(sound, centre, soft ? 0.4f : 1, 0.97f + Random.value * 0.06f, 2.4f, 64); if (Effects.Instance && how == Takedown.Slam) Effects.Instance.Impact(at + Vector3.up * 0.02f, Vector3.up, Footfall.Under(at + Vector3.up * 0.5f, at), 1);
            Marked(s, centre); PlayerRig rig = PlayerRig.Instance; if (!rig) return; if (mine) { rig.hurt = 1; rig.Buzz(1, 0.4f); if (Gore.OnView) rig.spatter = 1; if (!soft) { rig.Jolt(rig.Forward * -1.2f + Vector3.down * 0.6f); } rig.fadeRate = 2.6f; rig.fadeTo = 1; Sound.Ui("dying", soft ? 0.4f : 1); return; }
            float d = (rig.Head - centre).magnitude; if (s.beast > 0 && Mine(s.beast)) rig.Buzz(1, 0.22f); else if (d < 6) rig.Buzz((1 - d / 6) * 0.4f, 0.08f);
        }
        /// <summary>It is over. What is left becomes part of the round in a moment, and until then nothing changes hands.</summary>
        public static void End(int seat, Vector3 at) { Scene s = Of(seat); if (s == null) return; s.ended = true; s.endedAt = Time.time; }
        /// <summary>The pieces of somebody, for the thing that will look after them from now on. Null when this device never saw it happen.</summary>
        public static List<TornPiece> Claim(int seat) { Scene s = Of(seat); if (s == null || !s.torn || s.pieces.Count == 0) return null; var l = new List<TornPiece>(s.pieces); s.pieces.Clear(); return l; }

        // ================================================================================================ what others want to know
        /// <summary>Is this player beyond help, and for how long?</summary>
        public static bool Limp(int seat, out float t) { Scene s = Of(seat); t = s != null && s.killing ? Time.time - s.at : 0; return s != null && s.killing; }
        /// <summary>There is no living body to draw any more.</summary>
        public static bool Gone(int seat) { Scene s = Of(seat); return s != null && s.torn; }
        /// <summary>Is this beast busy with somebody? Where, and for how long?</summary>
        public static bool By(int beast, out Vector3 victim, out float t) { foreach (Scene s in scenes) if (s.beast == beast && beast > 0 && !s.ended) { victim = At(s); t = s.killing ? Time.time - s.at : -1; return true; } victim = default; t = 0; return false; }
        /// <summary>Where one hand of a monster of the map should be while it has somebody.</summary>
        public static bool Hands(int monster, int i, out Vector3 at) { foreach (Scene s in scenes) if (s.beast == 0 && s.monster == monster && s.placed && !s.ended) { at = s.hand[i]; return true; } at = default; return false; }
        /// <summary>The part of a body nearest to a hand.</summary>
        public static Grip Nearest(ApeBody b, Vector3 hand, out float d)
        {
            Grip g = Grip.Chest; float d0 = 99; void Try(Grip k, float r, Vector3 a, Vector3 c) { Vector3 w = c - a; float u = w.sqrMagnitude > 1e-6f ? Mathf.Clamp01(Vector3.Dot(hand - a, w) / w.sqrMagnitude) : 0, q = (hand - a - w * u).magnitude - r; if (q < d0) { d0 = q; g = k; } }
            Quaternion q0 = b.chest.rotation; Vector3 c0 = b.chest.position; Try(Grip.Head, 0.15f, b.headPos + b.headRot * Skull, b.headPos + b.headRot * Skull); Try(Grip.Chest, 0.15f, b.Point(new Vector3(0, -0.17f, -0.06f), c0, q0), b.Point(new Vector3(0, -0.27f, -0.06f), c0, q0)); Try(Grip.Waist, 0.13f, b.Point(new Vector3(0, -0.40f, -0.05f), c0, q0), b.Point(new Vector3(0, -0.50f, -0.05f), c0, q0));
            for (int i = 0; i < 2; i++) { Grip k = i == 0 ? Grip.ArmL : Grip.ArmR; Vector3 a = b.arms[i * 3].position, e = b.arms[i * 3 + 1].position, h = b.arms[i * 3 + 2].position; Try(k, 0.07f, Vector3.Lerp(a, e, 0.35f), e); Try(k, 0.06f, e, h); } d = d0; return g;
        }
        private static readonly Vector3 Skull = new Vector3(0, 0.05f, -0.05f), Heart = new Vector3(0, -0.23f, -0.05f), Hips = new Vector3(0, -0.43f, -0.05f);

        private static Vector3 At(Scene s) { if (s.torn) return s.last; NetPlayer p = NetPlayer.BySeat(s.seat); if (p) s.last = p.Local ? PlayerRig.Instance.Head : s.placed ? s.headAt : p.Seen ? p.Shown.head : s.last; return s.last; }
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
                Scene s = scenes[i]; bool mine = Mine(s.seat); PlayerRig rig = PlayerRig.Instance; float now = Time.time;
                if (s.ended ? now - s.endedAt > 1.2f && s.pieces.Count == 0 || now - s.endedAt > 5 : now - (s.torn ? s.tornAt : s.killing ? s.at : s.held) > 9) { Let(s.seat); continue; } if (s.ended) continue;
                if (mine && !s.torn && Jaws(s, out Vector3 a, out Vector3 way, out float size)) { way.y *= 0.4f; float blow = s.killing ? Blow(now - s.at) : 0; rig.Drag(a + way.normalized * ((Soft ? 0.95f : 0.62f - blow * 0.10f) * size) + Vector3.down * 0.05f, a, dt); }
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
            Blood b = Blood.Instance; if (!b) return; Jaws(s, out Vector3 from, out _, out _); if (how == Takedown.Slam) { b.Burst(s.spot + Vector3.up * 0.15f, Vector3.up * 2.2f, 26, 2.6f); b.Splash(s.spot + Vector3.up * 0.3f, Vector3.down, 6, 1.2f); return; }
            foreach (TornPiece p in s.pieces) foreach (Transform c in p.cuts) { b.Burst(c.position, c.forward * (2.4f * Gore.Force) + Vector3.up * 0.5f, 13, 1.3f); b.Splash(c.position, c.forward + Vector3.down * 0.5f, 2, 1); }
            // A few strands hold on for a moment longer, between the two sides of every cut.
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
                if (s.ended) continue; NetPlayer v = NetPlayer.BySeat(s.seat), b = s.beast > 0 ? NetPlayer.BySeat(s.beast) : null; if (!v || !v.HasShown && !s.torn || s.beast > 0 && (!b || !b.Seen) || !Jaws(s, out Vector3 face, out Vector3 way, out float size)) continue; s.grip = Mathf.MoveTowards(s.grip, 1, dt * 5); way.y = 0; way = way.sqrMagnitude > 1e-4f ? way.normalized : Vector3.forward;
                s.scripted = !b || b.IsStray || (b.Shown.flags & PoseFlags.Desk) != 0; if (!s.placed) { s.headAt = v.Local ? PlayerRig.Instance.Head : v.Shown.head; s.headTurn = v.Shown.headRot; s.chest = Quaternion.LookRotation(-way); for (int i = 0; i < 2; i++) s.hand[i] = s.was[i] = b ? i == 0 ? b.Shown.left : b.Shown.right : s.headAt; s.placed = true; }
                if (s.scripted) Played(s, v, b, face, way, size, dt); else Held(s, v, b, face, way, dt);
            }
        }
        /// <summary>What a grip on a body means: where on it, and which way it is pulled. Seen from the monster, whose right is to the side of "side".</summary>
        private static Vector3 Spot(ApeBody b, Grip g, Vector3 chestPos, Quaternion chestQ, Vector3 head, Quaternion skull) => g switch { Grip.Head => head + skull * Skull, Grip.ArmL => b.Point(new Vector3(-0.27f, -0.24f, -0.06f), chestPos, chestQ), Grip.ArmR => b.Point(new Vector3(0.27f, -0.24f, -0.06f), chestPos, chestQ), Grip.Waist => b.Point(Hips, chestPos, chestQ), _ => b.Point(Heart, chestPos, chestQ) };
        /// <summary>A hand laid on something: palm towards it, fingers a certain way.</summary>
        private static Quaternion Palm(int i, Vector3 palm, Vector3 fingers) { palm = palm.sqrMagnitude > 1e-5f ? palm.normalized : Vector3.forward; Vector3 f = fingers - palm * Vector3.Dot(fingers, palm); f = f.sqrMagnitude > 1e-4f ? f.normalized : Vector3.Cross(palm, Vector3.right).normalized; return Quaternion.LookRotation(f, Vector3.Cross(f, palm) * (i == 0 ? 1 : -1)); }

        /// <summary>Nobody is moving these hands, so they are moved here: take hold, pull, tear, and show what is left.</summary>
        private static void Played(Scene s, NetPlayer v, NetPlayer b, Vector3 face, Vector3 way, float size, float dt)
        {
            ApeBody a = v.ape; float now = Time.time, t = s.killing ? now - s.at : -1, wait = Mathf.Clamp01((now - s.held) * 2), blow = t < 0 ? 0 : Blow(t); Vector3 side = Vector3.Cross(Vector3.up, way); bool slam = s.how == Takedown.Slam || Soft;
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
                    Grip on = g == Grip.None ? Grip.Chest : g; Vector3 at = Spot(a, on, chestPos, s.chest, s.headAt, s.headTurn); bool brace = on == Grip.Chest && !(s.l == Grip.Chest && s.r == Grip.Chest);
                    Vector3 pull = on == Grip.Head ? Vector3.up * 0.9f + side * (q * 0.5f) : on == Grip.Waist ? Vector3.down * 0.9f + side * (q * 0.4f) : on == Grip.Chest ? brace ? side * q * 0.5f + Vector3.up * 0.2f : side * q : side * q + Vector3.up * 0.25f; float force = t < 0 ? 0 : Mathf.Clamp01(t / Takedowns.Strain) * 0.05f + blow * 0.09f;
                    Vector3 grip = at + side * (q * (on == Grip.Chest ? 0.13f : on == Grip.Waist ? 0.12f : on == Grip.Head ? 0.11f : 0.02f)) - way * 0.02f; T = grip + pull.normalized * (brace || slam ? 0 : force * size); palm = at - grip; if (palm.sqrMagnitude < 0.002f) palm = way;
                }
                else
                {
                    // Flung apart first; then whatever it kept is brought up to the face.
                    float open = 1 - Mathf.Clamp01((since - 0.35f) / 0.5f); bool both = s.pieces.Count > 2 || s.how == Takedown.Split; bool full = false; Transform me = Grasp(s, i); foreach (TornPiece p in s.pieces) full |= p && p.Holding && me && (p.At - me.position).sqrMagnitude < 0.36f; float wide = Mathf.Lerp(both ? 0.40f : full ? 0.16f : 0.42f, 0.62f, open);
                    T = slam ? Vector3.Lerp(s.spot + side * (q * 0.22f) + Vector3.up * 0.16f, face + way * (0.35f * size) + side * (q * 0.4f * size) + Vector3.down * (0.35f * size), Mathf.Clamp01((since - 0.35f) / 0.6f)) : face + way * (0.42f * size) + side * (q * wide * size) + Vector3.up * ((full ? both ? 0.02f : 0.08f : -0.28f) * size + 0.02f * Mathf.Sin(now * 5 + i)); palm = side * -q + way * 0.2f; along = Vector3.up + way * 0.4f; if (slam && since < 0.5f) { palm = Vector3.down; along = way; }
                }
                s.hand[i] = Vector3.Lerp(s.hand[i], T, Turn.Ease(dt, s.torn && since < 0.3f ? 26 : 17)); s.turn[i] = Quaternion.Slerp(s.turn[i], Palm(i, palm, along), Turn.Ease(dt, 14));
            }
            if (!b) return; BodyPose m = b.Shown; if (b.IsStray) { Vector3 look = (s.torn ? (s.hand[0] + s.hand[1]) / 2 : s.headAt) - m.head; if (look.sqrMagnitude > 0.01f) m.headRot = Quaternion.Slerp(m.headRot, Quaternion.LookRotation(look), 0.85f * wait); if (s.torn && since > Beats[3] - Beats[2] - 0.1f) m.head += way * (0.10f * Blow(now - s.at)); }
            m.left = s.hand[0]; m.right = s.hand[1]; m.leftRot = s.turn[0]; m.rightRot = s.turn[1]; m.c0 = m.c1 = m.c2 = m.c3 = 0.62f; m.flags &= ~(PoseFlags.TouchL | PoseFlags.TouchR | PoseFlags.LatchL | PoseFlags.LatchR); b.Repose(m); b.body.snarl = 1;
        }

        /// <summary>The body follows the hands that have it: a player is doing this.</summary>
        private static void Held(Scene s, NetPlayer v, NetPlayer b, Vector3 face, Vector3 way, float dt)
        {
            b.body.snarl = Mathf.Max(b.body.snarl, s.killing ? 1 : 0.6f); if (s.torn) return; ApeBody a = v.ape; BodyPose m = b.Shown; float now = Time.time, t = s.killing ? now - s.at : -1; Vector3 h0 = m.left, h1 = m.right, side = Vector3.Cross(Vector3.up, way);
            if (dt > 0) { float v0 = s.l != Grip.None ? (h0 - s.was[0]).magnitude / dt : 0, v1 = s.r != Grip.None ? (h1 - s.was[1]).magnitude / dt : 0; s.fast = Mathf.Lerp(s.fast, Mathf.Max(v0, v1), 0.4f); } s.was[0] = h0; s.was[1] = h1;
            // Where the middle of what each hand has must be: against its palm.
            Vector3 C(int i) { Quaternion r = i == 0 ? m.leftRot : m.rightRot; Grip g = i == 0 ? s.l : s.r; float deep = g == Grip.Head ? 0.13f : g == Grip.Chest ? 0.13f : g == Grip.Waist ? 0.12f : 0.02f; return (i == 0 ? h0 : h1) + r * (i == 0 ? Vector3.right : Vector3.left) * deep + r * Vector3.forward * 0.05f; }
            Quaternion q0 = Quaternion.LookRotation(-way) * Quaternion.Euler(-8, 0, Mathf.Sin(now * 3.3f + s.seat) * (t < 0 ? 6 : 2.5f)); bool two = s.l != Grip.None && s.r != Grip.None; Vector3 chestPos; Quaternion want; float stretch = 0; Vector3 M(Grip g, int i) { Vector3 x = g == Grip.Head ? new Vector3(0, 0.05f, -0.05f) : g == Grip.ArmL ? new Vector3(-0.33f, -0.24f, -0.06f) : g == Grip.ArmR ? new Vector3(0.33f, -0.24f, -0.06f) : g == Grip.Waist ? Hips : Heart; if (s.l == s.r) x.x += i == 0 ? 0.11f : -0.11f; return x; }
            if (two)
            {
                Vector3 c0 = C(0), c1 = C(1), g0 = M(s.l, 0), g1 = M(s.r, 1), axis = q0 * (g1 - g0), apart = c1 - c0; float rest = (g1 - g0).magnitude; Quaternion bend = axis.sqrMagnitude > 1e-4f && apart.sqrMagnitude > 1e-4f ? Quaternion.RotateTowards(Quaternion.identity, Quaternion.FromToRotation(axis, apart), 80) : Quaternion.identity; want = bend * q0; stretch = Mathf.Max(0, apart.magnitude - rest); chestPos = (c0 + c1) / 2 - want * ((g0 + g1) / 2 - ChestAt(a));
            }
            else { int i = s.r != Grip.None ? 1 : 0; Grip g = i == 1 ? s.r : s.l; Vector3 c = C(i), hang = Vector3.zero; if (dt > 0) hang = m.velocity * -0.06f; want = Quaternion.FromToRotation(Vector3.up, (Vector3.up - hang).normalized) * q0; if (g == Grip.ArmL || g == Grip.ArmR) want = Quaternion.AngleAxis((g == Grip.ArmL ? -1 : 1) * 24, want * Vector3.forward) * want; chestPos = c - want * (M(g, i) - ChestAt(a)); }
            s.pull = Mathf.Lerp(s.pull, Mathf.Max(two ? Mathf.Clamp01((stretch - 0.04f) / 0.34f) : 0, Mathf.Clamp01((s.fast - (two ? 1.8f : 1.1f)) / 1.9f)) * s.grip, 0.35f);
            // Never through a wall or into the floor, however far the arms go.
            Vector3 out_ = chestPos - m.head; float len = out_.magnitude; if (len > 0.05f && PhysicsWorld.Instance.Sweep(m.head, 0.12f, out_, 0, out SweepHit hit)) chestPos = m.head + out_ * (hit.distance / len); if (PhysicsWorld.Instance.Sweep(chestPos + Vector3.up * 0.1f, 0, Vector3.down * 0.45f, 0, out hit)) chestPos.y = Mathf.Max(chestPos.y, hit.point.y + 0.34f);
            float ease = Turn.Ease(dt, 6 + 40 * s.grip * s.grip); s.chest = Quaternion.Slerp(s.chest, want, ease); float gone = Mathf.Clamp01(t * 1.6f); Quaternion skull = s.chest * Quaternion.Euler(24 * gone + Mathf.Sin(now * 9) * 5, Mathf.Sin(now * 4.4f) * 14 * (1 - gone), 16 * gone); if (s.l == Grip.Head || s.r == Grip.Head) skull = s.chest * Quaternion.Euler(-6, Mathf.Sin(now * 13) * 5, 10 * (s.r == Grip.Head ? 1 : -1)); s.headTurn = Quaternion.Slerp(s.headTurn, skull, Turn.Ease(dt, 16)); s.headAt = Vector3.Lerp(s.headAt, a.HeadFor(chestPos, s.chest, s.headTurn), ease);
            Body(s, v, s.pull); if (b.Local) Pulling(s, dt);
        }
        private static Vector3 ChestAt(ApeBody a) => a.Point(Vector3.zero, Vector3.zero, Quaternion.identity) * -1;
        /// <summary>This player is the one pulling: let them feel it, and tell the host when it gives.</summary>
        private static void Pulling(Scene s, float dt)
        {
            PlayerRig rig = PlayerRig.Instance; float now = Time.time, k = s.pull; for (int i = 0; i < 2; i++) if ((i == 0 ? s.l : s.r) != Grip.None) rig.Buzz(i, 0.12f + 0.75f * k, 0.03f); if (k > 0.35f && now - s.noise > 0.55f) { s.noise = now; Sound.Play("strain" + Random.Range(0, 3), s.headAt, 0.35f + 0.5f * k, 1, 1.2f, 20); }
            if (!s.killing) { App.Hint("Hold on", s.headAt + Vector3.up * 0.35f); return; } if (!s.asked) App.Hint(s.how == Takedown.Slam ? "Throw them down" : s.l != Grip.None && s.r != Grip.None ? "Pull your hands apart" : "Rip it off", s.headAt + Vector3.up * 0.35f); s.told = k > 0.9f ? s.told + dt : 0; if (!s.asked && s.told > 0.05f && now - s.at > Takedowns.Soonest + 0.05f) { s.asked = true; GameDirector.Instance.PullRpc(); }
        }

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
            if (!s.killing || Soft) return; Vector3 up = s.chest * Vector3.up; if (s.how == Takedown.Head) a.headPull = up * (0.045f * force); else if (s.how == Takedown.Waist) a.waistPull = up * (-0.05f * force); else if (s.how == Takedown.Split) a.wide = 0.13f * force;
        }
        private static Vector3 Floor(Vector3 p) => PhysicsWorld.Instance.Sweep(p, 0, Vector3.down * 4, 0, out SweepHit h) ? h.point : p + Vector3.down;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Fresh() => scenes.Clear();
    }
}
