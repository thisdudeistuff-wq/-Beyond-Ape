using System.Collections.Generic;
using BeyondApe.Core;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>A number with weight: it swings to where it should be, may go a little past it, and settles. Calm however long a frame takes.</summary>
    public struct Spring
    {
        public float x, v;
        public float To(float goal, float hz, float damp, float dt) { float w = hz * 6.2832f, f = 1 + 2 * dt * damp * w, k = dt * w * w, d = 1 / (f + dt * k), n = (f * x + dt * v + dt * k * goal) * d; v = (v + k * (goal - x)) * d; return x = n; }
        public void Put(float at) { x = at; v = 0; }
    }
    /// <summary>The same for a place.</summary>
    public struct Spring3
    {
        public Vector3 x, v;
        public Vector3 To(Vector3 goal, float hz, float damp, float dt) { float w = hz * 6.2832f, f = 1 + 2 * dt * damp * w, k = dt * w * w, d = 1 / (f + dt * k); Vector3 n = (f * x + dt * v + dt * k * goal) * d; v = (v + k * (goal - x)) * d; return x = n; }
        public void Put(Vector3 at) { x = at; v = Vector3.zero; }
    }

    /// <summary>
    /// How a monster moves its body: feet that stay planted and step when left behind, a neck that looks at you, arms that reach.
    /// Nothing is a recorded clip, so every step lands on the real floor and every grab reaches the real player.
    /// </summary>
    [DefaultExecutionOrder(10)]
    public abstract class MonsterBody : MonoBehaviour
    {
        protected sealed class Foot { public Vector3 pos, from, to, rest; public float t = 1, turn, turned, pitch, floor; public int group; /// <summary>How high it is in the air, 0 to 1.</summary>
            public float Up => t < 1 ? Mathf.Sin(t * Mathf.PI) : 0; }
        /// <summary>An arm that hangs from a body that moves: the hand arrives late, goes a little too far and comes back, and the wrist and the fingers come after it.</summary>
        protected sealed class Arm { public Limb limb; public Transform hand, fore; public Vector3 axis, along; public int side; public readonly Transform[] finger = new Transform[8]; public readonly float[] curl = new float[4]; public Spring3 at, lag; public float S => side == 1 ? 1 : -1; }

        [Tooltip("The bone every other bone hangs from.")] public Transform hips; public Transform skeleton;
        /// <summary>Its number in the rules.</summary>
        [System.NonSerialized] public int id;
        public Renderer eyes; public ProbeLit lighting; public Transform contactShadow; public float headHeight = 2.2f;

        protected readonly Dictionary<string, Transform> bone = new Dictionary<string, Transform>(); protected readonly Dictionary<string, Vector3> at = new Dictionary<string, Vector3>(); protected readonly List<Foot> feet = new List<Foot>();
        protected Vector3 pos, look, vel; protected float yaw, speed, since, clock; protected MonsterState state = MonsterState.Roam; protected int target, pose; protected bool fresh = true; protected Quaternion Q; protected Material glow; private Vector3 last; private bool hidden; private Renderer[] all; private static readonly int Emission = Shader.PropertyToID("_EmissionColor");
        protected abstract MonsterKind Kind { get; }

        protected virtual void Awake()
        {
            clock = Random.value * 20; Collect(skeleton); all = GetComponentsInChildren<Renderer>(true); if (eyes) { lighting.Take(eyes); glow = eyes.sharedMaterial; } // its own copy, shared by every level of detail
            look = transform.position + transform.forward * 3 + Vector3.up;
        }
        private void Collect(Transform t) { bone[t.name] = t; at[t.name] = transform.InverseTransformPoint(t.position); foreach (Transform c in t) Collect(c); }
        protected Limb MakeLimb(string up, string lo, string end, Vector3 pole) => new Limb(bone[up], bone[lo], bone[end], pole);
        protected void AddFoot(string b, int group) => feet.Add(new Foot { rest = at[b], group = group });
        /// <summary>What burns in it is the last thing the fog swallows: from far away there is nothing to see of it but that.</summary>
        protected void Glow(float r, float g, float b) { if (!glow) return; float k = 1; if (Level.Current && PlayerRig.Instance) k = Mathf.Min(7, Mathf.Exp(0.7f * 2.3f * (pos - PlayerRig.Instance.Head).magnitude / Level.Current.Reach)); glow.SetColor(Emission, new Color(r * k, g * k, b * k)); }

        public virtual void Set(MonsterState s, Vector3 p, float y, Vector3 lookAt, float v, int who, int attitude, bool hide)
        {
            if (s != state) { state = s; since = 0; } pos = p; yaw = y; speed = v; target = who; pose = attitude; look = fresh || (look - lookAt).sqrMagnitude > 36 ? lookAt : Vector3.Lerp(look, lookAt, Turn.Ease(Time.deltaTime, 14));
            if (hide != hidden) { hidden = hide; foreach (Renderer r in all) r.enabled = !hide; fresh = true; }
        }

        /// <summary>How the whole of it is carried: leaning into a start and back against a stop, over to the inside of a turn, and down a little whenever a foot lands.</summary>
        protected Spring push, bank, drop, step; /// <summary>1 while the left foot is in the air, -1 for the right one.</summary>
        protected float gait, breath, tired, hipYaw, turned, twist; /// <summary>Where the hips point. They come round last: first the eyes, then the shoulders.</summary>
        protected Quaternion Qh; private Vector3 was; private float yawWas, puff, rate, dartAt; private Vector3 dart, dartTo; private Spring3 eye;
        /// <summary>What it is looking at, and it never looks at anything without the small jumps that eyes make.</summary>
        protected Vector3 gaze;
        private void Carry(float dt)
        {
            if (fresh) { was = vel; yawWas = hipYaw = yaw; push.Put(0); bank.Put(0); drop.Put(0); step.Put(0); eye.Put(look); rate = 0; }
            turned = Wrap(yaw - yawWas); yawWas = yaw; rate += (Mathf.Clamp(turned / dt, -6, 6) - rate) * Mathf.Min(1, dt * 8); Vector3 a = Quaternion.Inverse(Q) * (vel - was) / dt; was = vel; float far = vel.magnitude, run = Mathf.Min(1, far / 5);
            push.To(Mathf.Clamp(a.z * 0.035f, -0.34f, 0.30f), 1.9f, 0.42f, dt); bank.To(Mathf.Clamp(-rate * (0.03f + far * 0.028f), -0.30f, 0.30f), 1.7f, 0.5f, dt); drop.To(0, 3.2f, 0.34f, dt);
            hipYaw += Wrap(yaw - hipYaw) * Turn.Ease(dt, Holds ? 16 : 5 + run * 7); twist = Mathf.Clamp(Wrap(yaw - hipYaw), -0.9f, 0.9f); hipYaw = yaw - twist; Qh = Quaternion.Euler(0, hipYaw * Mathf.Rad2Deg, 0);
            bool work = state is MonsterState.Chase or MonsterState.Maul or MonsterState.Grab; tired += ((work ? 1 : 0.12f) - tired) * Mathf.Min(1, dt * (work ? 0.55f : 0.11f)); puff += dt * (1.3f + tired * 5.2f); breath = Mathf.Sin(puff) + 0.25f * Mathf.Sin(puff * 2 + 0.6f);
            gait = feet.Count == 2 ? step.To(feet[0].Up - feet[1].Up, 4.2f, 0.62f, dt) : 0;
            if ((dartAt -= dt) < 0) { dartAt = 0.25f + Random.value * (work ? 0.5f : 1.9f); dartTo = Random.value < 0.4f ? Vector3.zero : Random.insideUnitSphere * ((look - pos).magnitude * 0.06f); } dart = Vector3.Lerp(dart, state == MonsterState.Stalk || Holds ? Vector3.zero : dartTo, Mathf.Min(1, dt * 26)); gaze = eye.To(look, Holds ? 9 : 3.4f, 0.6f, dt) + dart;
        }

        protected virtual void LateUpdate()
        {
            float dt = Time.deltaTime; if (hidden || dt <= 0) return; clock += dt; since += dt; if (fresh) last = pos; Vector3 v = (pos - last) / dt; v.y = 0; vel = fresh ? Vector3.zero : Vector3.Lerp(vel, Vector3.ClampMagnitude(v, 9), Mathf.Min(1, dt * 12)); last = pos; Q = Quaternion.Euler(0, yaw * Mathf.Rad2Deg, 0); Carry(dt);
            Animate(dt); if (Holds && !Settings.Data.softScares && bone.TryGetValue("head", out Transform skull)) skull.localRotation *= Quaternion.Euler(Rattle(1) * 5, Rattle(2) * 6, Rattle(3) * 9); Chew(dt); Stained(dt); fresh = false; lighting.At(pos + Vector3.up * 1.3f); contactShadow.SetPositionAndRotation(pos + Vector3.up * 0.012f, Quaternion.identity);
        }
        protected abstract void Animate(float dt);
        /// <summary>Too fast to follow, and never twice the same: what a head does when it is this close and this angry.</summary>
        private float Rattle(int k) => Mathf.PerlinNoise(Mathf.Floor(Time.time * 24) * 0.71f + id, k * 3.7f) * 2 - 1;
        /// <summary>
        /// How far its face is from yours while it has you, in metres. t: seconds since there was no way back, or less than nothing before that.
        /// It pulls you in, and with the last heave it is suddenly much closer.
        /// </summary>
        public virtual float Near(float t) => t < 0 ? 0.50f : Mathf.Lerp(0.50f, 0.36f, t / Takedowns.Strain) - Killing.Heave(t) * 0.04f - Bite(t) * 0.14f;
        /// <summary>The snap at the very end, from 0 to 1.</summary>
        protected static float Bite(float t) => Mathf.Clamp01((t - Takedowns.Strain + 0.15f) / 0.13f);
        /// <summary>Where its mouth is and which way it points.</summary>
        public virtual void Jaws(out Vector3 p, out Vector3 way) { Transform h = bone.TryGetValue("head", out Transform b) ? b : skeleton; Vector3 v = Q * Vector3.forward; way = v; p = h.position + v * 0.12f; }
        /// <summary>The bone that something it has torn off stays in: 0 left, 1 right.</summary>
        public virtual Transform Grasp(int i) => bone.TryGetValue(i == 1 ? "handR" : "handL", out Transform b) ? b : skeleton;
        private Vector4 gore, shown; private float coat; private static readonly int GoreAt = Shader.PropertyToID("_GoreAt");
        /// <summary>Blood on its hands, its mouth, its chest, everywhere.</summary>
        public virtual void Stain(Vector4 g) => gore = Vector4.Min(Vector4.one, gore + g);
        private void Stained(float dt)
        {
            if (gore != Vector4.zero) gore = Vector4.MoveTowards(gore, Vector4.zero, dt * (WaterVolume.Any && WaterVolume.HeightAt(pos + Vector3.up * 0.2f) > pos.y + 0.5f ? 0.3f : 0.008f)); if (Mathf.Approximately(coat, Gore.Coat) && (gore - shown).sqrMagnitude < 0.0002f && !(gore == Vector4.zero && shown != Vector4.zero)) return; shown = gore; coat = Gore.Coat; Vector4 g = gore * coat; foreach (Renderer r in all) foreach (Material m in r.sharedMaterials) if (m && m.HasProperty(GoreAt)) m.SetVector(GoreAt, g);
        }
        /// <summary>In the middle of killing somebody: how hard it is striking right now, 0 to 1.</summary>
        protected float Blow => state == MonsterState.Maul ? Killing.Heave(since) : 0;
        /// <summary>Holding somebody, whether or not there is still hope for them.</summary>
        protected bool Holds => state == MonsterState.Grab || state == MonsterState.Maul;
        private float chewAt;
        /// <summary>The sound of it eating.</summary>
        protected void Chew(float dt) { if (state != MonsterState.Feed || (chewAt -= dt) > 0) return; chewAt = 0.35f + Random.value * 0.5f; Sound.Play("chew" + Random.Range(0, 3), look, 0.75f, 0.9f + Random.value * 0.2f, 1.6f, 16); if (Blood.Instance && Random.value < 0.6f && !Gore.Whole) Blood.Instance.Burst(look + Vector3.up * 0.15f, Vector3.up * 0.8f, 4, 0.5f); }

        // ---- shared moves
        protected static Vector3? Victim(int seat) { NetPlayer p = seat > 0 ? NetPlayer.BySeat(seat) : null; return p && p.Seen ? p.Shown.head : (Vector3?)null; }
        protected Vector3 World(Vector3 local) => pos + Q * local;
        private float Ground(Vector3 p) { if (!Level.Current) return pos.y; float y = Level.Current.Nav.Height(p.x, p.z); return float.IsNaN(y) || Mathf.Abs(y - pos.y) > 0.7f ? pos.y : y; }
        /// <summary>A foot lifts when it trails its home by a stride and no foot of the other group is in the air. It goes toes last and comes down heel first, and while it stands it does not move.</summary>
        protected void Walk(float dt, float stride, float lift, float time, float heavy)
        {
            Vector3 ahead = Angle.Forward(yaw); foreach (Foot f in feet)
            {
                Vector3 under = World(new Vector3(f.rest.x, 0, f.rest.z)), home = under + vel * (time * 0.56f + 0.02f); home.y = Ground(home); // it lands as far in front of the body as it will be behind it when it lifts again
                 if (fresh) { f.pos = home; f.floor = home.y; f.t = 1; f.turn = yaw; f.pitch = 0; continue; }
                if (f.t < 1)
                {
                    f.t = Mathf.Min(1, f.t + dt / time); f.to = Vector3.Lerp(f.to, home, Mathf.Min(1, dt * 14)); float u = f.t * f.t * (3 - 2 * f.t); f.pos = Vector3.Lerp(f.from, f.to, u); f.floor = f.pos.y; f.pos.y += Mathf.Sin(Mathf.Pow(f.t, 0.74f) * Mathf.PI) * lift; f.turn = f.turned + Wrap(yaw - f.turned) * u;
                    f.pitch = Mathf.MoveTowards(f.pitch, f.t < 0.5f ? 0.72f - f.t * 0.9f : f.t < 0.88f ? -0.30f : 0, dt * (f.t < 0.5f ? 9 : 7)); if (f.t >= 1) { Step(f.pos, heavy); drop.v -= (0.22f + heavy * 0.55f) * Mathf.Min(1, lift * 6); } continue;
                }
                float off = Angle.Flat(under, f.pos), round = Mathf.Abs(Wrap(yaw - f.turn)), trail = Vector3.Dot(pos - f.pos, ahead) + f.rest.z; bool past = (under.x - f.pos.x) * vel.x + (under.z - f.pos.z) * vel.z > -0.01f; f.floor = f.pos.y; f.pitch = Mathf.MoveTowards(f.pitch, Mathf.Clamp((trail - stride * 0.25f) / (stride + 0.1f), 0, 1) * 0.62f, dt * 6);
                bool free = true; foreach (Foot o in feet) if (o.t < 0.72f && o.group != f.group) free = false; if (!((off > stride * (past ? 0.52f : 1.7f) || round > 0.5f) && free || off > stride * 2.6f)) continue; f.from = f.pos; f.turned = f.turn; f.to = home; f.t = off > 3 ? 1 : 0; if (off > 3) { f.pos = home; f.turn = yaw; }
            }
        }
        /// <summary>Where the ankle is when the foot is where it is, and how the foot lies: the heel comes up while the toes still stand.</summary>
        protected Vector3 Ankle(Foot f, float high, float toe, out Quaternion lie) { Quaternion q = Quaternion.Euler(0, f.turn * Mathf.Rad2Deg, 0); lie = q * Turn.X(-f.pitch); float p = Mathf.Max(0, f.pitch); return f.pos + Vector3.up * (high * Mathf.Cos(f.pitch) + Mathf.Sin(p) * toe) + q * Vector3.forward * (toe * (1 - Mathf.Cos(p)) + high * Mathf.Sin(f.pitch)); }
        /// <summary>The hips of something on two legs are over the foot that carries it, highest as it passes over that foot, and they give when the other one lands.</summary>
        protected Vector3 Hips(float high, float back, float shift, float vault)
        {
            Foot a = feet[0], b = feet[1]; Vector3 m = (a.pos + b.pos) / 2; return new Vector3(Mathf.Lerp(pos.x, m.x, 0.3f), (a.floor + b.floor) / 2, Mathf.Lerp(pos.z, m.z, 0.3f)) + Q * new Vector3(gait * shift, high + drop.x + Mathf.Abs(gait) * vault, back);
        }

        protected Arm MakeArm(int side, Vector3 pole)
        {
            string n = side == 1 ? "R" : "L"; Arm a = new Arm { side = side, limb = MakeLimb("up" + n, "fore" + n, "hand" + n, pole), hand = bone["hand" + n], fore = bone["fore" + n] }; a.along = (bone.ContainsKey("middle1" + n) ? at["middle1" + n] - at["hand" + n] : at["hand" + n] - at["fore" + n]).normalized; if (!bone.ContainsKey("middle1" + n)) return a;
            a.axis = CurlAxis(side); for (int j = 0; j < 4; j++) { if (bone.TryGetValue(FingerNames[j] + "1" + n, out Transform t)) a.finger[j * 2] = t; if (bone.TryGetValue(FingerNames[j] + "2" + n, out t)) a.finger[j * 2 + 1] = t; } return a;
        }
        /// <summary>Move a hand towards a point in the world. hz: how strong the arm is. damp: how loosely it hangs, lower is looser. pole: which way the elbow points.</summary>
        protected void Swing(Arm a, Vector3 to, Vector3 pole, float hz, float damp, float dt, float loose = 1)
        {
            Vector3 g = Quaternion.Inverse(Q) * (to - pos); if (fresh) { a.at.Put(g); a.lag.Put(Vector3.zero); } else { a.at.x = Quaternion.Euler(0, -turned * Mathf.Rad2Deg * 0.5f, 0) * a.at.x; a.at.To(g, hz, damp, dt); }
            a.limb.Reach(World(a.at.x), Q * pole); Vector3 back = Quaternion.Inverse(a.fore.rotation) * (Q * -a.at.v); back -= a.along * Vector3.Dot(back, a.along); Vector3 l = a.lag.To(Vector3.ClampMagnitude(back * (0.16f * loose), 0.85f), 3.6f, 0.42f, dt); float m = Mathf.Min(l.magnitude, 1); a.hand.localRotation = m > 1e-3f ? Quaternion.AngleAxis(m * Mathf.Rad2Deg, Vector3.Cross(a.along, l / l.magnitude)) : Quaternion.identity;
        }
        /// <summary>Close or open a hand, one finger after the other.</summary>
        protected void Fingers(Arm a, float curl, float wave, float dt)
        {
            for (int j = 0; j < 4; j++) { float c = curl + Mathf.Sin(clock * (2.2f + wave * 9) - j * 0.9f + a.side * 2) * (0.04f + wave * 0.2f); a.curl[j] = fresh ? c : Mathf.Lerp(a.curl[j], c, Turn.Ease(dt, 19 - j * 3.6f)); if (a.finger[j * 2]) a.finger[j * 2].localRotation = Turn.Axis(a.axis, a.curl[j]); if (a.finger[j * 2 + 1]) a.finger[j * 2 + 1].localRotation = Turn.Axis(a.axis, a.curl[j] * 1.15f); }
        }
        private void Step(Vector3 p, float heavy)
        {
            Sound.Play(Kind == MonsterKind.Lank ? "lank_step" : Kind == MonsterKind.Hark ? "hark_step" : Kind == MonsterKind.Husk ? "husk_step" : "bather_step", p, 0.3f + heavy * 0.7f, 1, 1.8f, 30); PlayerRig me = PlayerRig.Instance; if (!me) return; float d = Vector3.Distance(p, me.Head);
            if (heavy > 0.7f && d < 6) me.Buzz((1 - d / 6) * 0.35f, 0.04f); if (heavy > 0.5f && d < 12 && Effects.Instance) Effects.Instance.Dust(p, Vector3.up, 1.5f, Effects.DustOf(Footfall.Under(p + Vector3.up * 0.3f, p)));
        }
        /// <summary>Bend a chain of bones so the last one faces a point, sharing the turn out and respecting a limit.</summary>
        protected void Aim(string[] names, Vector3 to, Quaternion basis, float limit, float roll = 0)
        {
            Vector3 d = (Quaternion.Inverse(basis) * (to - bone[names[names.Length - 1]].position)).normalized; float y = Mathf.Clamp(Mathf.Atan2(d.x, d.z), -limit, limit), p = Mathf.Clamp(Mathf.Asin(Mathf.Clamp(d.y, -1, 1)), -1.1f, 1.1f);
            for (int i = 0; i < names.Length; i++) { float k = (i + 1f) / names.Length; bone[names[i]].rotation = basis * Turn.YXZ(p * k, -y * k, roll * k); }
        }
        protected static readonly string[] FingerNames = { "index", "middle", "ring", "pinky" };
        /// <summary>The axis a hand's fingers curl around, worked out from its bind pose.</summary>
        protected Vector3 CurlAxis(int side) { string n = side == 1 ? "R" : "L"; Vector3 f = (at["middle1" + n] - at["hand" + n]).normalized; return Vector3.Cross(f, new Vector3(side == 1 ? -1 : 1, -0.4f, 0).normalized).normalized; }
        protected static float Wrap(float a) => Angle.Wrap(a);
    }
}
