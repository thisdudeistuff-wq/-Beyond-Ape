using System.Collections.Generic;
using BeyondApe.Core;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>One wing of a door, or all the boards over a doorway.</summary>
    [System.Serializable] public sealed class GateLeaf { [Tooltip("It turns about this.")] public Transform hinge; public MeshFilter shape; public Collider solid; public HandSpot spot; [Tooltip("Which way it turns: 1 or -1. 0 never turns.")] public float side; [Tooltip("As new, damaged, and nearly through.")] public Mesh[] looks = new Mesh[3]; }

    /// <summary>
    /// A doorway of the Sanctuary. Apes can open and shut a door; boards stay up, but an ape fits underneath. A monster does neither: it has to break them,
    /// and everybody can see and hear how far along it is.
    /// </summary>
    public sealed class GatePart : PuzzlePart
    {
        public static readonly List<GatePart> All = new List<GatePart>();
        public GateLeaf[] leaves = new GateLeaf[0]; [Tooltip("What stays on the frame once it is broken.")] public GameObject stump; [Tooltip("Closes the gap under the boards for a monster.")] public Collider low; public Mesh plank; public Material wood; public Vector2 size = new Vector2(1.3f, 2.25f); public HandSpot under;
        private float turn, want, way = 1, shake; private Vector3 shakes; private bool still = true;

        private void OnEnable() => All.Add(this);
        private void OnDisable() => All.Remove(this);
        protected override void Begin()
        {
            // It opens towards the side with more room. Everybody has the same walls, so everybody agrees.
            float Room(float s) { float r = 0; PhysicsWorld w = PhysicsWorld.Instance; foreach (GateLeaf l in leaves) if (l.side != 0) { Vector3 a = l.hinge.position + transform.up * 0.9f + transform.forward * (0.3f * s); r += w.Sweep(a, 0.05f, transform.forward * (size.x * 0.6f * s), 0, out SweepHit h) ? h.distance : size.x; } return r; }
            way = Room(1) >= Room(-1) - 0.05f ? 1 : -1; foreach (GateLeaf l in leaves) if (l.spot) { l.spot.Open = () => E.value == Gates.Door && E.state != Gates.Gone && still; l.spot.Prompt = () => E.state == Gates.Open ? "Grip to shut the door" : "Grip to open the door"; l.spot.Gripped = h => { P.Buzz(h, 0.5f, 0.05f); Use(); }; } if (under) under.Open = () => E.state == Gates.Shut;
        }
        protected override void Changed(EntityNet was, bool first)
        {
            want = E.state == Gates.Open ? 1 : 0; if (first) turn = want; bool gone = E.state == Gates.Gone; if (stump) stump.SetActive(gone); int look = E.turn < 0.3f ? 0 : E.turn < 0.62f ? 1 : 2; foreach (GateLeaf l in leaves) { l.hinge.gameObject.SetActive(!gone); if (l.looks.Length > look && l.looks[look]) l.shape.sharedMesh = l.looks[look]; }
            if (!first && E.turn > was.turn + 0.01f) { shake = 1; Vector3 mid = Middle, to = Away(mid); Splinters.Throw(plank, wood, mid, transform.right * (size.x * 0.35f), transform.up * (size.y * 0.25f), to * (gone ? 4.2f : 2.2f), gone ? E.value == Gates.Boards ? 9 : 14 : 2); } Put();
        }
        private Vector3 Middle => transform.position + transform.up * (size.y * 0.5f);
        /// <summary>Away from the nearest monster: that is where a blow came from.</summary>
        private Vector3 Away(Vector3 mid) { float best = 1e9f, side = 1; foreach (NetPlayer q in NetPlayer.All) if (q.Seen && q.Row.beast) { Vector3 d = q.Shown.head - mid; if (d.sqrMagnitude < best) { best = d.sqrMagnitude; side = Vector3.Dot(d, transform.forward) > 0 ? -1 : 1; } } return transform.forward * side + Vector3.up * 0.15f; }

        private void Update()
        {
            float dt = Time.deltaTime; if (low) { bool shut = E.state == Gates.Shut && Hunter.Is; if (low.enabled != shut) low.enabled = shut; } if (Mathf.Abs(want - turn) < 1e-4f && shake <= 0) { if (!still) { still = true; Put(); } return; }
            still = false; turn = Mathf.MoveTowards(turn, want, dt / (want > turn ? 0.42f : 0.24f)); shake = Mathf.Max(0, shake - dt * 3.2f); shakes = Random.insideUnitSphere * (shake * shake * 0.018f); Put();
        }
        private void Put()
        {
            float a = Mathf.SmoothStep(0, 1, turn) * 98; foreach (GateLeaf l in leaves) { l.hinge.localRotation = Quaternion.Euler(shakes.x * 60, l.side * way * a + shakes.y * 60, 0); if (l.solid) l.solid.enabled = E.state != Gates.Gone && Mathf.Abs(want - turn) < 0.02f; }
        }

        /// <summary>The door or boards a hand has just run into, if there are any there that can be broken.</summary>
        public static GatePart Hit(Vector3 at, float reach) { foreach (GatePart g in All) { if (g.E.state != Gates.Shut) continue; Vector3 p = g.transform.InverseTransformPoint(at); if (Mathf.Abs(p.x) < g.size.x / 2 + 0.1f && p.y > -0.1f && p.y < g.size.y + 0.1f && Mathf.Abs(p.z) < reach) return g; } return null; }
        /// <summary>On a flat screen: the one that is looked at from close by.</summary>
        public static GatePart Ahead(Vector3 eye, Vector3 f, float reach, out Vector3 at) { at = eye; foreach (GatePart g in All) { if (g.E.state != Gates.Shut) continue; Vector3 o = g.transform.InverseTransformPoint(eye), d = g.transform.InverseTransformDirection(f); if (Mathf.Abs(d.z) < 0.15f) continue; float t = -o.z / d.z; Vector3 p = o + d * t; if (t < 0 || t > reach || Mathf.Abs(p.x) > g.size.x / 2 + 0.2f || p.y < -0.2f || p.y > g.size.y + 0.3f) continue; at = g.transform.TransformPoint(p); return g; } return null; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Clear() => All.Clear();
    }
}
