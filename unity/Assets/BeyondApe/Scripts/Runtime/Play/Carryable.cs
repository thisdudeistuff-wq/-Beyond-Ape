using System.Collections.Generic;
using BeyondApe.Core;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>
    /// Something you can pick up, carry and throw. Whoever holds it sees it in their hand at once; the host decides who really has it,
    /// and a throw follows the same path on every device.
    /// </summary>
    [DefaultExecutionOrder(25)]
    public class Carryable : MonoBehaviour
    {
        public ItemKind kind; [Tooltip("How far from the palm its centre sits.")] public float palmGap = 0.035f; [Tooltip("How far below the palm it hangs.")] public float drop = -0.1f;
        [Tooltip("Lies on its side when put down.")] public bool liesDown; [Tooltip("Height of its origin above the floor marker.")] public float restHeight = -0.05f; public string prompt = "Grip to carry"; public ProbeLit lighting; public Renderer[] parts = new Renderer[0];

        public ItemNet Net { get; protected set; }
        /// <summary>The hand of ours it is in, or -1.</summary>
        public int Mine { get; protected set; } = -1;
        /// <summary>We let go of it, and the host has not said anything about that yet.</summary>
        public bool Dropped { get; protected set; }
        public virtual bool Free => Net.state == ItemState.Rest || Net.state == ItemState.Air;
        /// <summary>Where to hang a prompt.</summary>
        public virtual Vector3 At => transform.position;
        private static readonly Vector3[] Palm = { Vector3.right, Vector3.left };
        protected readonly List<Vector3> path = new List<Vector3>(); protected bool flying; protected float t0; private float holdK; private Vector3 from, spin; private bool shown = true;

        private void Awake() => spin = new Vector3(Random.value * 9 - 4, Random.value * 4, Random.value * 9 - 4);

        /// <summary>The host said something about this item.</summary>
        public virtual void Apply(ItemNet n, bool first = false)
        {
            ItemNet was = Net; Net = n; Dropped = false; int me = RoomState.Instance.MySeat;
            if (n.state == ItemState.Held) { flying = false; if (first || was.state != ItemState.Held || was.by != n.by) { holdK = 0; from = transform.position; } if (n.by == me) Mine = n.hand; else Mine = -1; }
            else if (n.state == ItemState.Air) { bool keep = flying && Time.time - t0 < 0.5f && path.Count > 0 && (path[0] - n.from).sqrMagnitude < 0.06f; Mine = -1; Fly(n.from, n.vel, !keep); }
            else { Mine = -1; if (n.state == ItemState.Used) flying = false; else if (!flying || first) Settle(n.pos); }
            Show();
        }
        /// <summary>How far a hand is from it, and which part of it that is.</summary>
        public virtual float Distance(Vector3 palm, Vector3 tip, out int part) { part = Item.Anywhere; Vector3 a = transform.position; float d = Mathf.Min((palm - a).magnitude, (tip - a).magnitude); return kind == ItemKind.Canister ? Mathf.Min(d, (palm - a - Vector3.up * 0.28f).magnitude) : d; }
        /// <summary>Put it in our hand straight away, before the host has answered.</summary>
        public virtual void Grab(int hand, int part) { Mine = hand; flying = Dropped = false; holdK = 0; from = transform.position; Show(); }
        /// <summary>The host never agreed: put it back where it says it is.</summary>
        public virtual void Undo() => Apply(Net, true);
        /// <summary>Let go, or throw.</summary>
        public virtual void Release(Vector3 at, Vector3 vel) { Mine = -1; Dropped = true; Fly(at, vel, true); }
        /// <summary>Tell the host what my hands did with it.</summary>
        public virtual void AskTake(int hand, int part) => GameDirector.Instance.TakeRpc(Net.id, (byte)hand, (byte)part);
        public virtual void AskDrop(Vector3 at, Vector3 vel) { if (GameDirector.Instance) GameDirector.Instance.DropRpc(Net.id, at, vel); }
        public virtual void AskShove(Vector3 at, Vector3 vel) => GameDirector.Instance.ShoveRpc(Net.id, at, vel);
        /// <summary>This hand is letting go of it where it belongs, on one's own back. True when that is all there is to do.</summary>
        public virtual bool Stow(int hand) => false;
        /// <summary>How fast it can be thrown.</summary>
        public float Fastest(bool beast) => Game.Reach(kind, Net.piece, beast, Net.piece == Piece.Sliced ? Net.Shape.share : 1);

        protected void Fly(Vector3 at, Vector3 vel, bool restart) { path.Clear(); path.Add(at); Route(at, vel); flying = true; if (restart) t0 = Time.time; }
        /// <summary>Where a throw takes it, one point for every sixtieth of a second.</summary>
        protected virtual void Route(Vector3 at, Vector3 vel) => Game.ThrowPath(PhysicsWorld.Instance, at, vel, out _, out _, path);
        /// <summary>Come to rest on the floor there.</summary>
        protected virtual void Settle(Vector3 at) { transform.SetPositionAndRotation(at + Vector3.up * restHeight, Quaternion.Euler(0, Net.yaw * Mathf.Rad2Deg, 0) * (liesDown ? Turn.Z(Mathf.PI / 2) : Quaternion.identity)); }
        private void Hold(Vector3 palm, Quaternion q, int hand, float dt)
        {
            holdK = Mathf.Min(1, holdK + dt * 7); Vector3 to = palm + q * (Palm[hand] * palmGap + new Vector3(0, drop, 0.012f)); transform.position = holdK < 1 ? Vector3.Lerp(from, to, holdK * (2 - holdK)) : to; transform.rotation = Quaternion.Slerp(transform.rotation, q, Mathf.Min(1, dt * 18));
        }
        private void Show()
        {
            PlayerRig p = PlayerRig.Instance; bool on = Net.state != ItemState.Used && (Mine >= 0 || !p || (transform.position - p.Head).sqrMagnitude < 34 * 34); if (on == shown) return; shown = on; foreach (Renderer r in parts) r.enabled = on;
        }

        private void LateUpdate() { if (PlayerRig.Instance) Follow(PlayerRig.Instance, Time.deltaTime); }
        /// <summary>Be where it is: in a hand, in the air, or lying down.</summary>
        protected virtual void Follow(PlayerRig p, float dt)
        {
            if (Mine >= 0) Hold(p.hands[Mine], p.handRots[Mine], Mine, dt);
            else if (Net.state == ItemState.Held && !Dropped) { NetPlayer f = NetPlayer.BySeat(Net.by); if (f && f.Seen) Hold(Net.hand == 0 ? f.Shown.left : f.Shown.right, Net.hand == 0 ? f.Shown.leftRot : f.Shown.rightRot, Net.hand, dt); }
            else if (flying)
            {
                float e = (Time.time - t0) * 60; int i = Mathf.FloorToInt(e); if (i >= path.Count - 1) { flying = false; Settle(Net.state == ItemState.Rest ? Net.pos : path[path.Count - 1]); }
                else { Vector3 a = path[i], b = path[i + 1]; transform.position = Vector3.Lerp(a, b, e - i); transform.rotation *= Quaternion.AngleAxis(spin.magnitude * dt * Mathf.Rad2Deg * Mathf.Min(1, (b - a).magnitude * 14), spin.normalized); }
            }
            Show(); if (shown) lighting.At(transform.position + Vector3.up * 0.25f);
        }
    }
}
