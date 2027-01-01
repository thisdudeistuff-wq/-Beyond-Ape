using System.Collections.Generic;
using BeyondApe.Core;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>
    /// How a monster moves its body: feet that stay planted and step when left behind, a neck that looks at you, arms that reach.
    /// Nothing is a recorded clip, so every step lands on the real floor and every grab reaches the real player.
    /// </summary>
    [DefaultExecutionOrder(10)]
    public abstract class MonsterBody : MonoBehaviour
    {
        protected sealed class Foot { public Vector3 pos, from, to, rest; public float t = 1; public int group; }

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

        protected virtual void LateUpdate()
        {
            float dt = Time.deltaTime; if (hidden || dt <= 0) return; clock += dt; since += dt; if (fresh) last = pos; Vector3 v = (pos - last) / dt; v.y = 0; vel = Vector3.Lerp(vel, Vector3.ClampMagnitude(v, 9), Mathf.Min(1, dt * 12)); last = pos; Q = Quaternion.Euler(0, yaw * Mathf.Rad2Deg, 0);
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
        /// <summary>A foot lifts when it trails its home by a stride and no foot of the other group is in the air.</summary>
        protected void Walk(float dt, float stride, float lift, float time, float heavy)
        {
            foreach (Foot f in feet)
            {
                Vector3 home = World(new Vector3(f.rest.x, 0, f.rest.z)) + vel * (time * 0.9f + 0.04f); home.y = Ground(home); if (fresh) { f.pos = home; f.t = 1; continue; }
                if (f.t < 1) { f.t = Mathf.Min(1, f.t + dt / time); f.to = Vector3.Lerp(f.to, home, Mathf.Min(1, dt * 14)); float u = f.t * f.t * (3 - 2 * f.t); f.pos = Vector3.Lerp(f.from, f.to, u); f.pos.y += Mathf.Sin(u * Mathf.PI) * lift; if (f.t >= 1) Step(f.pos, heavy); continue; }
                float off = Angle.Flat(home, f.pos); bool free = true; foreach (Foot o in feet) if (o.t < 0.72f && o.group != f.group) free = false; if (!(off > stride && free || off > stride * 2.6f)) continue; f.from = f.pos; f.to = home; f.t = off > 3 ? 1 : 0; if (off > 3) f.pos = home;
            }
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
