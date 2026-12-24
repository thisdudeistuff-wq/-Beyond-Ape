using BeyondApe.Core;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>A barrel or a crate. Solid while it stands somewhere, so an ape can climb on it or hide behind it; only a monster can lift it.</summary>
    [DefaultExecutionOrder(25)]
    public sealed class HeavyItem : Carryable
    {
        public Collider solid; public Mesh plank; public Material wood; [Tooltip("Half its height, standing.")] public float half = 0.36f; [Tooltip("Half its width: how high it is when it lies on its side.")] public float round = 0.27f;
        private Quaternion from, to; private float settle = 1; private Vector3 low;
        /// <summary>It lies on its side once it has been thrown.</summary>
        private bool Lies => kind == ItemKind.Barrel && Net.state == ItemState.Rest && (Net.pos - Net.from).sqrMagnitude > 0.5f && Net.vel.sqrMagnitude > 4;

        public override float Distance(Vector3 palm, Vector3 tip, out int part) { part = Item.Anywhere; Vector3 a = transform.InverseTransformPoint(palm), b = transform.InverseTransformPoint(tip); return Mathf.Min(Box(a), Box(b)); }
        private float Box(Vector3 p) => new Vector3(Mathf.Max(0, Mathf.Abs(p.x) - round), Mathf.Max(0, Mathf.Abs(p.y) - half), Mathf.Max(0, Mathf.Abs(p.z) - round)).magnitude;
        protected override void Settle(Vector3 at)
        {
            bool lies = Lies; float yaw = lies ? Mathf.Atan2(Net.vel.x, Net.vel.z) : Net.yaw; from = transform.rotation; to = Quaternion.Euler(0, yaw * Mathf.Rad2Deg, 0) * (lies ? Turn.Z(Mathf.PI / 2) : Quaternion.identity); low = at + Vector3.up * (lies ? round : half); settle = (transform.position - low).sqrMagnitude < 0.5f ? 0 : 1; transform.position = low; if (settle >= 1) transform.rotation = to;
        }
        protected override void Follow(PlayerRig p, float dt)
        {
            base.Follow(p, dt); bool rests = Net.state == ItemState.Rest && Mine < 0 && !flying; if (rests && settle < 1) { settle = Mathf.Min(1, settle + dt * 6); transform.rotation = Quaternion.Slerp(from, to, settle); } if (solid.enabled != (rests && settle >= 1)) solid.enabled = rests && settle >= 1;
        }
        /// <summary>It hit something hard enough to come apart.</summary>
        public void Smash(Vector3 at) => Splinters.Throw(plank, wood, at + Vector3.up * round, Vector3.right * round, Vector3.up * round, Vector3.up * 2.4f, 12);
    }
}
