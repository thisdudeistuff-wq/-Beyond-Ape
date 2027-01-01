using System.Collections.Generic;
using BeyondApe.Core;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>
    /// The Duplicate. It wears a friend's colour and accessories under a friend's name, walks on its hands like everybody does, and while it stands still it repeats the small
    /// movements this headset has seen that friend make. What it says is the last thing they said. Then it stops pretending.
    /// </summary>
    public sealed class DoubleBody : MonsterBody
    {
        protected override MonsterKind Kind => MonsterKind.Duplicate;
        [Tooltip("An ordinary ape, which is the point.")] public ApeBody ape; public NameTag tag; public GameObject glare;
        private string dressed, name_ = ""; private readonly Vector3[] hand = new Vector3[2], from = new Vector3[2]; private readonly float[] lift = { 1, 1 }; private Vector3 head; private float bob, sayAt = -1, sayTill, tilt, play, scramble, away; private Quaternion gaze = Quaternion.identity; private bool seen, smoked; private readonly char[] noise = new char[14];
        private const string Glyphs = "#%&?!/\\|=+*<>";

        protected override void Awake() { clock = Random.value * 20; ape.Shown = false; if (glare) glare.SetActive(false); sayAt = Time.time + 2.5f + Random.value * 4; }
        public override void Set(MonsterState s, Vector3 p, float y, Vector3 lookAt, float v, int who, int attitude, bool hide)
        {
            if (s != state) { state = s; since = 0; } pos = p; yaw = y; speed = v; target = who; pose = attitude; look = lookAt; if (hide) { seen = false; ape.Shown = false; fresh = true; } else seen = true;
        }
        /// <summary>The friend it is a copy of, for as long as they are in the lobby.</summary>
        private NetPlayer Real => NetPlayer.BySeat(pose);
        public bool Open => state is MonsterState.Loom or MonsterState.Chase or MonsterState.Grab or MonsterState.Maul or MonsterState.Feed or MonsterState.Stunned;

        protected override void LateUpdate()
        {
            float dt = Time.deltaTime; if (!seen || dt <= 0) return; clock += dt; since += dt; Dress(); PlayerRig rig = PlayerRig.Instance; Vector3 me = rig ? rig.Head : pos; if (fresh) { for (int i = 0; i < 2; i++) { hand[i] = from[i] = Home(i, 0); lift[i] = 1; } head = pos + Vector3.up * 0.66f; gaze = Quaternion.Euler(0, yaw * Mathf.Rad2Deg, 0); ape.Snap(); }
            bool open = Open, soft = Settings.Data.softScares; if (state == MonsterState.Retreat) { Fade(dt); return; } away = 0; ape.Shown = true; Q = Quaternion.Euler(0, yaw * Mathf.Rad2Deg, 0); Pace(dt, open);
            NetPlayer real = Real; Mimicry.Frame f = default; bool copy = !open && speed < 0.35f && Mimicry.Of(pose, ref play, dt, out f); Vector3 h = head, l = hand[0], r = hand[1]; Quaternion turn; PoseFlags flags = PoseFlags.None; if (lift[0] >= 1) flags |= PoseFlags.TouchL; if (lift[1] >= 1) flags |= PoseFlags.TouchR;
            Quaternion ql = Flat(0), qr = Flat(1); float curl = 0.06f;
            if (copy) { h = pos + Q * f.head; l = pos + Q * f.left; r = pos + Q * f.right; ql = Q * f.leftRot; qr = Q * f.rightRot; turn = Q * f.headRot; flags = f.flags & (PoseFlags.TouchL | PoseFlags.TouchR); curl = 0.3f; } else turn = Quaternion.LookRotation((Angle.Forward(yaw + Mathf.Sin(clock * 0.8f) * 0.3f * Mathf.Clamp01(1 - speed / 2)) + Vector3.down * 0.06f).normalized);
            if (state == MonsterState.Stalk || open) { Vector3 d = look - h; if (d.sqrMagnitude > 0.01f) { float a = Mathf.Clamp(Angle.Wrap(Mathf.Atan2(d.x, d.z) - yaw), -1.25f, 1.25f); turn = Quaternion.Slerp(turn, Quaternion.LookRotation((Angle.Forward(yaw + a) + Vector3.up * Mathf.Clamp(d.y / Mathf.Max(0.3f, new Vector2(d.x, d.z).magnitude), -0.9f, 0.9f)).normalized), open ? 1 : copy ? 0.35f : 0.8f); } }
            // The neck goes over slowly, much too far, and stays there.
            float want = state == MonsterState.Loom ? 78 * Mathf.SmoothStep(0, 1, since / 1.0f) : open ? 34 + 10 * Mathf.Sin(clock * 9) : 0; tilt += (want - tilt) * Turn.Ease(dt, 9); turn *= Quaternion.Euler(0, 0, tilt); if (open && state != MonsterState.Loom || state == MonsterState.Loom && since > 0.9f) turn *= Quaternion.Euler(Jerk(1) * 9, Jerk(2) * 9, Jerk(3) * 12);
            if (state == MonsterState.Loom) h += Vector3.up * (0.16f * Mathf.SmoothStep(0, 1, since / 1.1f)); // it stands up straighter than an ape can
            bool holds = Holds; for (int i = 0; i < 2; i++) if (holds && Killing.Hands(id, i, out Vector3 T)) { if (i == 0) { l = T; ql = Grip(T, h); flags &= ~PoseFlags.TouchL; } else { r = T; qr = Grip(T, h); flags &= ~PoseFlags.TouchR; } curl = 0.7f; } if (holds) h = pos + Q * new Vector3(0, 0.86f, 0.10f + 0.10f * Blow);
            if (state == MonsterState.Feed) { h = pos + Q * new Vector3(0, 0.44f + 0.05f * Mathf.Sin(clock * 9), 0.18f); Vector3 d = look - h; if (d.sqrMagnitude > 0.01f) turn = Quaternion.LookRotation(d.normalized + Vector3.down * 0.3f); Chew(dt); }
            gaze = Quaternion.Slerp(gaze, turn, Turn.Ease(dt, open ? 22 : 10)); ape.headPos = h; ape.headRot = gaze; ape.hands[0] = l; ape.hands[1] = r; ape.handRots[0] = ql; ape.handRots[1] = qr; for (int i = 0; i < 4; i++) ape.curl[i] = curl; ape.velocity = Angle.Forward(yaw) * speed; ape.aim = (gaze * Vector3.forward + Vector3.down * 0.06f).normalized; ape.lookAt = look; ape.lips = null;
            bool lamp = real && real.HasShown && (real.Shown.flags & PoseFlags.Torch) != 0; if (lamp && !open) flags |= PoseFlags.Torch; ape.flags = flags; ape.beamAllowed = (h - me).sqrMagnitude < 100; ape.who = id; ape.every = 1; ape.snarl = soft ? 0.3f : 0; if (open) ape.snarl = state == MonsterState.Loom ? Mathf.Clamp01(since * 1.1f - 0.3f) * 1.25f : 1.1f; ape.tremble = open ? 0.55f : 0;
            Talk(h, open, soft); bool shine = open && since > (state == MonsterState.Loom ? 0.55f : 0); if (glare) { if (glare.activeSelf != shine) glare.SetActive(shine); if (shine) { glare.transform.SetPositionAndRotation((ape.eyeL.position + ape.eyeR.position) / 2, gaze); glare.transform.localScale = Vector3.one * (1.1f + 0.15f * Mathf.Sin(clock * 21)); } }
            tag.gameObject.SetActive(Settings.Data.names); tag.Follow(h, me, Time.time < sayTill, false); if (open && (scramble -= dt) < 0) { scramble = 0.07f; Garble(); } fresh = false; smoked = false;
        }
        private static float Jerk(int k) { float t = Time.time * 13 + k * 7.3f, n = Mathf.PerlinNoise(Mathf.Floor(t) * 0.73f, k * 3.1f) - 0.5f; return n * 2; }
        private Quaternion Flat(int i) { Vector3 f = Angle.Forward(yaw), side = i == 0 ? Vector3.down : Vector3.up; return lift[i] >= 1 ? Quaternion.LookRotation(f, Vector3.Cross(f, side)) : Quaternion.LookRotation((f + Vector3.down * 0.5f).normalized, Vector3.Cross(f, side)); }
        private static Quaternion Grip(Vector3 at, Vector3 head) { Vector3 f = at - head; return f.sqrMagnitude > 0.001f ? Quaternion.LookRotation(f.normalized + Vector3.up * 0.4f) : Quaternion.identity; }

        // ---- walking on its hands, like everybody here
        private Vector3 Home(int i, float ahead) { Vector3 f = Angle.Forward(yaw), r = new Vector3(f.z, 0, -f.x), p = pos + f * (0.16f + ahead) + r * (i == 1 ? 0.23f : -0.23f); float y = Level.Current ? Level.Current.Nav.Height(p.x, p.z) : pos.y; p.y = (float.IsNaN(y) || Mathf.Abs(y - pos.y) > 0.6f ? pos.y : y) + 0.05f; return p; }
        private void Pace(float dt, bool wild)
        {
            float stride = 0.24f + speed * 0.13f, quick = Mathf.Lerp(0.30f, 0.15f, speed / 5); for (int i = 0; i < 2; i++)
            {
                if (lift[i] < 1) { lift[i] = Mathf.Min(1, lift[i] + dt / quick); Vector3 to = Home(i, stride * 0.8f + speed * 0.05f); float u = lift[i] * lift[i] * (3 - 2 * lift[i]); hand[i] = Vector3.Lerp(from[i], to, u) + Vector3.up * (Mathf.Sin(u * Mathf.PI) * (0.09f + speed * 0.03f)); if (lift[i] >= 1) Footfall.Step(Footfall.Under(hand[i] + Vector3.up * 0.4f, hand[i]), hand[i], 1.2f + speed * 0.4f, speed, null, false); continue; }
                Vector3 off = hand[i] - Home(i, 0); off.y = 0; float back = Vector3.Dot(off, Angle.Forward(yaw)); if (off.magnitude > 2) hand[i] = Home(i, 0); else if ((back < -stride || off.magnitude > stride * 1.9f) && lift[1 - i] >= (speed > 3 ? 0.65f : 1)) { lift[i] = 0; from[i] = hand[i]; }
            }
            float up = lift[0] >= 1 && lift[1] >= 1 ? 0 : 1; bob += (up * Mathf.Min(0.12f, speed * 0.03f) - bob) * Mathf.Min(1, dt * 9); Vector3 at = pos + Vector3.up * (0.66f + bob + Mathf.Sin(clock * 1.6f) * 0.008f) + Angle.Forward(yaw) * 0.05f; head = (head - at).sqrMagnitude < 4 ? Vector3.Lerp(head, at, Mathf.Min(1, dt * 14)) : at;
        }

        // ---- being somebody
        private void Dress()
        {
            if (!RoomState.Instance || !RoomState.Instance.Seat(pose, out PlayerRow r)) return; string l = r.look.ToString(); if (l != dressed) { dressed = l; ape.Dress(Look.Unpack(l)); } if (name_ == r.name.ToString()) return; name_ = r.name.ToString(); r.status = Status.Alive; tag.Set(r);
        }
        private void Garble() { int n = Mathf.Clamp(name_.Length, 3, noise.Length); for (int i = 0; i < n; i++) noise[i] = i < name_.Length && Random.value < 0.45f ? name_[i] : Glyphs[Random.Range(0, Glyphs.Length)]; tag.label.text = new string(noise, 0, n); tag.label.color = Palette.Bad; }
        private void Talk(Vector3 h, bool open, bool soft)
        {
            Vector3 mouth = h + gaze * new Vector3(0, -0.05f, 0.12f); ape.voice = Time.time < sayTill ? 0.25f + 0.3f * Mathf.Abs(Mathf.Sin(clock * 11)) * Mathf.Abs(Mathf.Sin(clock * 4.7f)) : 0; if (Time.time < sayAt) return; sayAt = Time.time + (open ? 2.2f : 7 + Random.value * 8); if (soft) return;
            AudioClip c = Real && Real.mouth ? Real.mouth.Echo() : null; if (!c) { if (!open && Random.value < 0.35f) Sound.Play("near_breath" + Random.Range(0, 2), mouth, 0.5f, 1.1f, 0.8f, 8); return; } float rate = open ? 0.55f : 0.97f; Sound.Again(c, mouth, open ? 1.1f : 0.95f, rate); sayTill = Time.time + c.length / rate; Destroy(c, c.length / rate + 1);
        }
        private void Fade(float dt) { away += dt; if (glare) glare.SetActive(false); tag.gameObject.SetActive(false); if (!smoked && Effects.Instance) { smoked = true; Effects.Instance.Smoke(head + Vector3.down * 0.25f, 26, 1.3f); } ape.Shown = away < 0.12f; }

        protected override void Animate(float dt) { }
        public override void Jaws(out Vector3 p, out Vector3 way) { way = Quaternion.Euler(0, yaw * Mathf.Rad2Deg, 0) * Vector3.forward; p = ape.headPos + way * 0.10f; }
        public override Transform Grasp(int i) => ape.arms[i * 3 + 2];
        public override void Stain(Vector4 g) => ape.gore = Vector4.Min(Vector4.one, ape.gore + g);
        public override float Near(float t) => t < 0 ? 0.44f : Mathf.Lerp(0.44f, 0.30f, t / Takedowns.Strain) - Bite(t) * 0.1f;
    }

    /// <summary>
    /// What the people around you do while they stand still: how they hold their head, what they do with their hands. This headset remembers the last few seconds of each of them,
    /// so that something else can do it again. Nothing is saved, and nothing is sent.
    /// </summary>
    public static class Mimicry
    {
        public struct Frame { public Vector3 head, left, right; public Quaternion headRot, leftRot, rightRot; public PoseFlags flags; }
        private sealed class Reel { public readonly Frame[] f = new Frame[Most]; public int n, at; }
        private const int Most = 180; private const float Step = 1f / 15; private static readonly Dictionary<int, Reel> reels = new Dictionary<int, Reel>(); private static float acc;

        public static void Watch(float dt)
        {
            if ((acc += dt) < Step) return; acc = Mathf.Min(acc - Step, Step); if (!Level.Current) return; foreach (NetPlayer p in NetPlayer.All)
            {
                if (!p.HasShown || p.Big) continue; BodyPose s = p.Shown; if (new Vector2(s.velocity.x, s.velocity.z).sqrMagnitude > 0.5f) continue; float y = Level.Current.Nav.Height(s.head.x, s.head.z); if (float.IsNaN(y) || s.head.y - y > 1.1f || s.head.y < y + 0.3f) continue;
                Vector3 f = s.headRot * Vector3.forward; f.y = 0; if (f.sqrMagnitude < 0.05f) continue; if (!reels.TryGetValue(p.Seat, out Reel r)) reels[p.Seat] = r = new Reel(); Quaternion back = Quaternion.Inverse(Quaternion.LookRotation(f)); Vector3 o = new Vector3(s.head.x, y, s.head.z);
                r.f[r.at] = new Frame { head = back * (s.head - o), left = back * (s.left - o), right = back * (s.right - o), headRot = back * s.headRot, leftRot = back * s.leftRot, rightRot = back * s.rightRot, flags = s.flags }; r.at = (r.at + 1) % Most; r.n = Mathf.Min(Most, r.n + 1);
            }
        }
        /// <summary>The next moment of somebody, forwards and then backwards, so that it never jumps.</summary>
        public static bool Of(int seat, ref float play, float dt, out Frame f)
        {
            f = default; if (!reels.TryGetValue(seat, out Reel r) || r.n < 30) return false; play += dt * 15; int span = r.n - 2; float t = Mathf.PingPong(play, span); int i = (int)t, start = r.n < Most ? 0 : r.at; Frame a = r.f[(start + i) % Most], b = r.f[(start + i + 1) % Most]; float k = t - i;
            f = new Frame { head = Vector3.Lerp(a.head, b.head, k), left = Vector3.Lerp(a.left, b.left, k), right = Vector3.Lerp(a.right, b.right, k), headRot = Quaternion.Slerp(a.headRot, b.headRot, k), leftRot = Quaternion.Slerp(a.leftRot, b.leftRot, k), rightRot = Quaternion.Slerp(a.rightRot, b.rightRot, k), flags = a.flags }; return true;
        }
        public static void Forget() => reels.Clear();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Clear() { reels.Clear(); acc = 0; }
    }
}
