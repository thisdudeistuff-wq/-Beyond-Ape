using System.Collections.Generic;
using System.Threading.Tasks;
using BeyondApe.Core;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>
    /// Answers the rules, the monsters and the arm movement with Unity's own physics. In every place it also keeps its own copy of the solid
    /// surfaces, checks Unity's answers against it on arrival, and uses the copy instead when they are wrong. Unity's physics can be switched
    /// off for a whole project (Project Settings > Physics > GameObject SDK), and then every floor and wall would be thin air without this.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PhysicsWorld : MonoBehaviour, IWorldQuery
    {
        private static PhysicsWorld instance;
        public static PhysicsWorld Instance
        {
            get
            {
                if (instance) return instance;
                var g = new GameObject("Physics Probe") { hideFlags = HideFlags.DontSave }; if (Application.isPlaying) DontDestroyOnLoad(g);
                return instance = g.AddComponent<PhysicsWorld>();
            }
        }

        // ================================================================================================ our own copy
        private static MeshWorld copy; private static Task<MeshWorld> making;
        /// <summary>The game is using its own copy of this place's floors and walls.</summary>
        public static bool Backup { get; private set; }
        /// <summary>How the last check of Unity's physics went, for the report.</summary>
        public static string Verdict { get; private set; } = "not checked yet"; private static bool sound;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Clear() { copy = null; making = null; Backup = sound = false; Verdict = "not checked yet"; }

        /// <summary>Copy the solid surfaces of a place that has just opened. The slow part happens beside the game.</summary>
        public static void Learn(Component place)
        {
            copy = null; making = null; Backup = sound = false; Verdict = "not checked yet"; var all = new List<SolidMesh>();
            foreach (MeshCollider c in place.GetComponentsInChildren<MeshCollider>()) { Mesh m = c.sharedMesh; if (!m || !m.isReadable || (1 << c.gameObject.layer & Layers.Solid) == 0) continue; SurfaceTag t = c.GetComponent<SurfaceTag>(); all.Add(new SolidMesh { points = m.vertices, triangles = m.triangles, place = c.transform.localToWorldMatrix, surface = t ? t.surface : Surface.Default, opaque = c.gameObject.layer == Layers.World }); }
            if (all.Count > 0) making = Task.Run(() => new MeshWorld(all)); else Verdict = "this place has no solid meshes to check against";
        }
        /// <summary>The copy is made, or there is none to wait for.</summary>
        public static bool Ready
        {
            get
            {
                if (making == null) return true; if (!making.IsCompleted) return false;
                if (making.Status == TaskStatus.RanToCompletion) copy = making.Result; else Debug.LogException(making.Exception); making = null; return true;
            }
        }

        /// <summary>Ask Unity's physics and our own copy the same questions around a few spots. If Unity finds no floor, or often disagrees, the copy takes over.</summary>
        public static void Judge(Vector3 head, LevelNav nav)
        {
            if (!Ready || copy == null || Backup) return; PhysicsWorld w = Instance; var dice = new Rng(7); int asked = 0, wrong = 0; bool floor = true;
            for (int k = 0; k < 12; k++)
            {
                Vector3 p = head; if (k > 0) { Vector3? s = nav.Spot(dice, null, 0, 0); if (!s.HasValue) continue; p = s.Value + Vector3.up * 0.75f; }
                for (int i = 0; i < 6; i++)
                {
                    float r = i == 0 ? 0 : i == 1 ? 0.05f : 0.13f, reach = i < 2 ? 2 : 1.5f; Vector3 d = i < 2 ? Vector3.down : Quaternion.Euler(0, i * 90 + k * 20, 0) * Vector3.forward;
                    if (copy.Overlap(p, r + 0.02f, out _, out _)) continue; bool a = copy.Sweep(p, r, d * reach, 0, out SweepHit mine), b = w.Unity(p, r, d * reach, 0, out SweepHit theirs);
                    asked++; if (a != b ? Mathf.Abs((a ? mine : theirs).distance - reach) > 0.02f : a && Mathf.Abs(mine.distance - theirs.distance) > 0.02f) { wrong++; if (k == 0 && i < 2) floor = false; }
                }
                // A ball pressed into the floor has to be pushed back up.
                if (copy.Sweep(p, 0.05f, Vector3.down * 2, 0, out SweepHit f) && f.normal.y > 0.9f) { asked++; if (!w.UnityOverlap(f.point + Vector3.up * 0.1f, 0.13f, out Vector3 away, out _) || away.y < 0.5f) { wrong++; if (k == 0) floor = false; } }
            }
            Verdict = $"{asked - wrong} of {asked} answers right"; sound = wrong * 20 <= asked; if (!floor || wrong * 4 > asked) TakeOver(floor ? "Unity's physics gave wrong answers here" : "Unity's physics did not find the floor");
        }

        /// <summary>Is the floor under this spot still where our own copy says it is? Asked all the time, so that nobody has to fall first.</summary>
        public static void Watch(Vector3 head)
        {
            if (Backup || !Ready || copy == null || !copy.Sweep(head, 0, Vector3.down * 3, 0, out SweepHit mine)) return;
            if (!Instance.Unity(head, 0, Vector3.down * 3.2f, 0, out SweepHit theirs) || theirs.distance > mine.distance + 0.15f) TakeOver("Unity's physics lost the floor under you");
        }

        /// <summary>Stop asking Unity's physics in this place and use our own copy. False when that is already so, or there is no copy.</summary>
        public static bool TakeOver(string why)
        {
            if (Backup || !Ready || copy == null) return false; Backup = true;
            Debug.LogWarning($"Beyond Ape: {why} ({Verdict}), so the game now uses its own floors and walls. You can keep playing.{(sound ? "" : " To repair it, open Edit > Project Settings > Physics, set GameObject SDK to PhysX, then close Unity and open the project again.")}"); return true;
        }

        // ================================================================================================ the questions
        public bool Sweep(Vector3 from, float radius, Vector3 motion, float extra, out SweepHit hit)
        {
            if (!Backup) return Unity(from, radius, motion, extra, out hit);
            bool on = copy.Sweep(from, radius, motion, extra, out hit); foreach (SolidBox b in SolidBox.All) if (b.Sweep(from, radius, motion, extra, out SweepHit h) && (!on || h.distance < hit.distance)) { hit = h; on = true; } return on;
        }
        public bool Overlap(Vector3 at, float radius, out Vector3 away, out float depth)
        {
            if (!Backup) return UnityOverlap(at, radius, out away, out depth);
            bool on = Closest(at, radius, false, out SweepHit h); away = h.normal; depth = on ? radius - h.distance : 0; return on;
        }
        public bool ClosestClimb(Vector3 at, float reach, out SweepHit hit) => Closest(at, reach, true, out hit);
        /// <summary>Nearest solid thing within reach of a point, whatever it is made of.</summary>
        public bool Closest(Vector3 at, float reach, out SweepHit hit) => Closest(at, reach, false, out hit);
        private bool Closest(Vector3 at, float reach, bool climb, out SweepHit hit)
        {
            if (!Backup) return UnityClosest(at, reach, climb, out hit);
            bool on = copy.Closest(at, reach, climb, out hit); foreach (SolidBox b in SolidBox.All) if (b.Closest(at, on ? hit.distance : reach, climb, out SweepHit h)) { hit = h; on = true; } return on;
        }
        public bool Sees(Vector3 a, Vector3 b)
        {
            if (!Backup) return !Physics.Linecast(a, b, Layers.Opaque, QueryTriggerInteraction.Ignore);
            if (!copy.Sees(a, b)) return false; foreach (SolidBox x in SolidBox.All) if (x.Opaque && x.Sweep(a, 0, b - a, 0, out _)) return false; return true;
        }

        // ================================================================================================ Unity's answers
        private readonly Collider[] near = new Collider[24];
        private SphereCollider ball;

        private SphereCollider Ball(float radius)
        {
            if (!this) return Instance.Ball(radius); // the arm solver keeps hold of the first one for the whole game
            if (!ball)
            {
                // Only ever used to measure overlaps: it sits on its own layer, far away, and never takes part in the simulation.
                ball = gameObject.AddComponent<SphereCollider>(); ball.isTrigger = true; gameObject.layer = Layers.Mirror; transform.position = new Vector3(0, -900, 0);
            }
            ball.radius = radius; return ball;
        }

        private bool Unity(Vector3 from, float radius, Vector3 motion, float extra, out SweepHit hit)
        {
            hit = default; float len = motion.magnitude, max = len + extra;
            if (len < 1e-6f || max <= 0) return false;
            Vector3 dir = motion / len; RaycastHit h;
            if (radius <= 0)
            {
                if (!Physics.Raycast(from, dir, out h, max, Layers.Solid, QueryTriggerInteraction.Ignore)) return false;
                hit = From(h); return true;
            }
            // Unity's sphere cast says nothing useful about things it already touches, so those are measured first.
            Vector3 start = from; int n = Physics.OverlapSphereNonAlloc(from, radius, near, Layers.Solid, QueryTriggerInteraction.Ignore);
            if (n > 0)
            {
                float deepest = 0; SphereCollider b = Ball(radius);
                for (int i = 0; i < n; i++)
                {
                    Collider c = near[i]; Transform t = c.transform;
                    if (!Physics.ComputePenetration(b, from, Quaternion.identity, c, t.position, t.rotation, out Vector3 away, out float depth)) continue;
                    if (Vector3.Dot(away, dir) < -1e-3f)
                    {
                        if (depth <= deepest) continue;
                        deepest = depth; hit.distance = 0; hit.normal = away; hit.point = from - away * (radius - depth); hit.surface = SurfaceTag.Of(c, out hit.body);
                    }
                    else start += away * (depth + 0.0005f);
                }
                if (deepest > 0) return true;
            }
            if (!Physics.SphereCast(start, radius, dir, out h, max, Layers.Solid, QueryTriggerInteraction.Ignore)) return false;
            hit = From(h); return true;
        }

        private static SweepHit From(in RaycastHit h) { var s = new SweepHit { distance = h.distance, point = h.point, normal = h.normal }; s.surface = SurfaceTag.Of(h.collider, out s.body); return s; }

        private bool UnityOverlap(Vector3 at, float radius, out Vector3 away, out float depth)
        {
            away = Vector3.zero; depth = 0; int n = Physics.OverlapSphereNonAlloc(at, radius, near, Layers.Solid, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++) { Transform t = near[i].transform; if (Physics.ComputePenetration(Ball(radius), at, Quaternion.identity, near[i], t.position, t.rotation, out Vector3 a, out float d) && d > depth) { away = a; depth = d; } }
            return depth > 0;
        }

        private bool UnityClosest(Vector3 at, float reach, bool climb, out SweepHit hit)
        {
            hit = default; hit.distance = float.MaxValue; int n = Physics.OverlapSphereNonAlloc(at, reach, near, Layers.Solid, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                Collider c = near[i]; if (climb && !SurfaceTag.Is(c, Surface.Climb)) continue;
                Transform t = c.transform;
                if (!Physics.ComputePenetration(Ball(reach), at, Quaternion.identity, c, t.position, t.rotation, out Vector3 away, out float depth)) continue;
                float d = Mathf.Max(0, reach - depth); if (d >= hit.distance) continue;
                hit.distance = d; hit.normal = away; hit.point = at - away * d; hit.surface = SurfaceTag.Of(c, out hit.body);
            }
            return hit.distance < float.MaxValue;
        }
    }

    /// <summary>A door or a cage, for when the game is using its own floors and walls: a box that is looked up where it stands right now.</summary>
    public sealed class SolidBox
    {
        /// <summary>Every solid box that is switched on. Kept up to date by <see cref="SurfaceTag"/>.</summary>
        public static readonly List<SolidBox> All = new List<SolidBox>();
        private readonly BoxCollider box; private readonly Transform at; private readonly SurfaceTag tag; private MeshWorld shape; private Vector3 scale, home; private float reach;
        public SolidBox(BoxCollider b, SurfaceTag t) { box = b; at = b.transform; tag = t; }
        public bool Is(Collider c) => ReferenceEquals(box, c);
        public bool Opaque => box.gameObject.layer == Layers.World;

        private bool Here(Vector3 p, float far)
        {
            if (shape != null && tag.still && (home - p).sqrMagnitude > (reach + far) * (reach + far)) return false; if (!box || !box.enabled || box.isTrigger || (1 << box.gameObject.layer & Layers.Solid) == 0) return false; Vector3 s = at.lossyScale;
            if (shape == null || s != scale) { scale = s; home = at.position; Vector3 c = Vector3.Scale(box.center, s), e = Vector3.Scale(box.size, s); reach = c.magnitude + e.magnitude / 2; shape = new MeshWorld(new[] { MeshWorld.Box(c, new Vector3(Mathf.Abs(e.x), Mathf.Abs(e.y), Mathf.Abs(e.z)), tag.surface, true) }); }
            return (at.position - p).sqrMagnitude < (reach + far) * (reach + far);
        }
        private SweepHit Out(SweepHit h) { h.point = at.position + at.rotation * h.point; h.normal = at.rotation * h.normal; h.body = tag.moves ? tag.transform : null; return h; }
        public bool Sweep(Vector3 from, float radius, Vector3 motion, float extra, out SweepHit hit)
        {
            hit = default; if (!Here(from, radius + motion.magnitude + Mathf.Max(0, extra))) return false; Quaternion q = Quaternion.Inverse(at.rotation); if (!shape.Sweep(q * (from - at.position), radius, q * motion, extra, out hit)) return false; hit = Out(hit); return true;
        }
        public bool Closest(Vector3 p, float far, bool climb, out SweepHit hit) { hit = default; if (!Here(p, far) || !shape.Closest(Quaternion.Inverse(at.rotation) * (p - at.position), far, climb, out hit)) return false; hit = Out(hit); return true; }
    }
}
