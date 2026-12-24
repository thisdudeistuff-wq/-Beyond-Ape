using System.Collections.Generic;
using BeyondApe.Core;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>Something to play with. Hands can pick it up or just hit it, it bounces the way its kind does, and what is solid can be stacked and climbed.</summary>
    [DefaultExecutionOrder(25)]
    public class ToyItem : Carryable
    {
        [Tooltip("Only for what can be stood on.")] public Collider solid; [Tooltip("What gives a little when it lands.")] public Transform shape; [Tooltip("How much of its height it loses in a hard landing.")] public float soft = 0.3f;
        [Tooltip("If it comes in several looks. Which one follows from its number, so it is the same for everybody.")] public Mesh[] looks = new Mesh[0]; public MeshFilter face;
        [Tooltip("Played when it lands, with a number after it.")] public string knock = "toy_ball"; public int knocks = 3; [Tooltip("Played when it is picked up.")] public string held = "";
        private readonly List<int> at = new List<int>(); private readonly List<float> hard = new List<float>(); private int next; private float squash = 9, force, settle = 1, batted = -9, quiet; private Quaternion from, to;
        private ToyInfo Info => Toys.Of(kind);

        public override float Distance(Vector3 palm, Vector3 tip, out int part)
        {
            part = Item.Anywhere; float g = Info.girth; if (!solid) return Mathf.Max(0, Mathf.Min((palm - transform.position).magnitude, (tip - transform.position).magnitude) - g); return Mathf.Min(Box(transform.InverseTransformPoint(palm), g), Box(transform.InverseTransformPoint(tip), g));
        }
        private static float Box(Vector3 p, float g) => new Vector3(Mathf.Max(0, Mathf.Abs(p.x) - g), Mathf.Max(0, Mathf.Abs(p.y) - g), Mathf.Max(0, Mathf.Abs(p.z) - g)).magnitude;
        /// <summary>It is about to be thrown by the host, and must not be in its own way.</summary>
        public void Loosen() { if (!solid || !solid.enabled) return; solid.enabled = false; Physics.SyncTransforms(); }

        /// <summary>Which of its looks this one has.</summary>
        protected virtual int Look(ItemNet n) => n.id % looks.Length;
        /// <summary>How much higher than its girth its middle lies once it has come to rest.</summary>
        protected virtual float Raise => kind == ItemKind.Tyre ? 0.10f - Info.girth : 0;
        /// <summary>May an open hand of ours knock it about right now?</summary>
        protected virtual bool Playful => GameDirector.Instance && NetPlayer.Mine && NetPlayer.Mine.Row.status == Status.Alive;

        public override void Grab(int hand, int part) { Loosen(); base.Grab(hand, part); Say(0.7f); }
        public override void Apply(ItemNet n, bool first = false)
        {
            if ((first || n.whose != Net.whose) && looks.Length > 0) face.sharedMesh = looks[Look(n)]; bool taken = !first && n.state == ItemState.Held && Net.state != ItemState.Held && n.by != RoomState.Instance.MySeat; if (n.state != ItemState.Rest) Loosen(); base.Apply(n, first); if (taken) Say(0.7f);
        }
        private void Say(float gain) { if (held.Length > 0) Sound.Play(held + Random.Range(0, 3), transform.position, gain, Random.Range(0.94f, 1.08f), 1.2f, 18); }

        protected override void Route(Vector3 start, Vector3 vel)
        {
            Toys.Path(kind, PhysicsWorld.Instance, start, vel, out _, out _, path); at.Clear(); hard.Clear(); next = 0; Vector3 v = vel; for (int k = 1; k < path.Count; k++) { Vector3 w = (path[k] - path[k - 1]) * 60; float d = (w - v).magnitude; if (d > 1.1f && k > 1 && (at.Count == 0 || k - at[at.Count - 1] > 2)) { at.Add(k); hard.Add(d); } v = w; }
        }
        protected override void Settle(Vector3 p)
        {
            Vector3 rest = p + Vector3.up * Info.girth; from = transform.rotation; float yaw = Net.yaw * Mathf.Rad2Deg; to = solid ? Quaternion.Euler(0, yaw, 0) : kind == ItemKind.Tyre ? Quaternion.Euler(0, yaw, 0) : kind == ItemKind.Duck || kind == ItemKind.Bag ? Quaternion.Euler(0, from.eulerAngles.y, 0) : from; settle = (transform.position - rest).sqrMagnitude < 0.5f ? 0 : 1; rest.y += Raise; transform.position = rest; if (settle >= 1) transform.rotation = to;
        }
        protected override void Follow(PlayerRig p, float dt)
        {
            base.Follow(p, dt); if (Mine < 0) Bat(p); float e = (Time.time - t0) * 60;
            while (flying && next < at.Count && e >= at[next]) { float k = Mathf.Clamp01(hard[next] / 9); if (Time.time > quiet) { quiet = Time.time + 0.05f; Sound.Play(knock + Random.Range(0, knocks), transform.position, 0.25f + 0.75f * k, 1.06f - 0.12f * k, 1.5f, 14 + 16 * k); } squash = 0; force = k; next++; }
            bool rests = Net.state == ItemState.Rest && Mine < 0 && !flying; if (rests && settle < 1) { settle = Mathf.Min(1, settle + dt * 6); transform.rotation = Quaternion.Slerp(from, to, settle * settle * (3 - 2 * settle)); }
            if (solid) { bool on = rests && settle >= 1 && !Dropped; if (solid.enabled != on) solid.enabled = on; }
            if (!shape || squash > 1) return; squash += dt; float s = soft * force * Mathf.Exp(-squash * 9) * Mathf.Cos(squash * 34); shape.localScale = squash >= 1 ? Vector3.one : new Vector3(1 + s * 0.5f, 1 - s, 1 + s * 0.5f); if (!solid) shape.rotation = squash >= 1 ? transform.rotation : shape.rotation;
        }
        /// <summary>An open hand that swings through it knocks it away.</summary>
        private void Bat(PlayerRig p)
        {
            if (solid || Dropped || !Free || Time.time - batted < 0.28f || !p.Placed || p.held || !Playful) return; float reach = Info.girth + 0.08f * p.Size;
            for (int h = 0; h < 2; h++)
            {
                if (p.carrying[h] || p.controls[h].Holding) continue; Vector3 d = transform.position - p.hands[h], v = p.handVel[h]; float s = v.magnitude; if (d.sqrMagnitude > reach * reach || s < 1.5f || Vector3.Dot(v, d) <= 0) continue;
                batted = Time.time; Vector3 w = Vector3.ClampMagnitude(v * 0.8f + d.normalized * (s * 0.35f) + Vector3.up * Mathf.Min(1.6f, s * 0.3f), 8), start = transform.position + Vector3.up * 0.02f; Dropped = true; Fly(start, w, true); AskShove(start, w); p.Buzz(h, 0.3f + 0.08f * s, 0.04f); Sound.Play(knock + Random.Range(0, knocks), start, Mathf.Clamp01(0.3f + s * 0.1f), 1, 1.5f, 24); squash = 0; force = Mathf.Clamp01(s / 9); return;
            }
        }
    }
}
