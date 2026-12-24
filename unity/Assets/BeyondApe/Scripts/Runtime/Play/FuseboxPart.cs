using System.Collections.Generic;
using BeyondApe.Core;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>
    /// The fuse box of one building. A monster can tear it out, and then it is dark in there until somebody stands at the box and pumps its handle,
    /// which takes a few seconds and can be heard.
    /// </summary>
    public sealed class FuseboxPart : PuzzlePart
    {
        public static readonly List<FuseboxPart> All = new List<FuseboxPart>();
        public Transform door, handle; public GameObject whole, torn; public HandSpot spot; public Renderer light_; public Material on, off, mending; public Transform sparks;
        private const float Whole = 2.6f; private readonly float[] last = new float[2]; private float sent, mine, mineAt = -9, arm, tick, spark, hang; private bool up;

        private void OnEnable() => All.Add(this);
        private void OnDisable() => All.Remove(this);
        protected override void Begin() { spot.Open = () => E.state == 1; spot.Prompt = () => $"Grip the handle and pump it: {Mathf.RoundToInt(Mathf.Max(E.turn, Time.time - mineAt < 0.6f ? mine : 0) * 100)}%"; spot.Gripped = h => { last[h] = Height(h); mine = E.turn; Sound.Play("grab", spot.At, 0.6f); }; spot.Held = Work; }
        protected override void Changed(EntityNet was, bool first)
        {
            bool bad = E.state == 1; if (whole) whole.SetActive(!bad); if (torn) torn.SetActive(bad); if (light_) light_.sharedMaterial = !bad ? on : E.turn > 0.02f ? mending : off; if (first) hang = bad ? 1 : 0; if (E.turn < mine - 0.3f) mine = E.turn; if (door) door.localRotation = Quaternion.Euler(0, bad ? 118 : 0, bad ? 9 : 0);
        }
        private float Height(int h) => transform.InverseTransformPoint(P.hands[h]).y;
        private void Work(int h, float dt)
        {
            float y = Height(h), moved = P.InHeadset ? Mathf.Abs(y - last[h]) : dt * 0.72f; last[h] = y; if (moved > 0.4f) moved = 0; arm = P.InHeadset ? Mathf.Clamp((y - spot.transform.localPosition.y) * 260, -46, 46) : Mathf.Sin(Time.time * 7) * 40; mine = Mathf.Min(1, mine + moved / Whole); mineAt = Time.time; sent += moved / Whole; tick -= moved;
            if (tick < 0) { tick = 0.21f; Sound.Play("ratchet" + Random.Range(0, 3), spot.At, 0.7f, 0.95f + Random.value * 0.1f); P.Buzz(h, 0.35f, 0.03f); } if (sent < 0.05f) return; float s = Mathf.Min(0.12f, sent); sent = Mathf.Max(0, sent - 0.12f); Use(s);
        }
        private void Update()
        {
            float dt = Time.deltaTime; if (Time.time - mineAt > 0.3f) arm = E.state == 1 && E.turn > 0 ? Mathf.Sin(Time.time * 6) * 20 : Mathf.MoveTowards(arm, E.state == 1 ? -46 : 0, dt * 160); if (handle) handle.localRotation = Quaternion.Euler(arm, 0, 0); if (E.state != 1 || !P) return;
            if ((P.Head - transform.position).sqrMagnitude > 15 * 15 || (spark -= dt) > 0) return; spark = 0.25f + Random.value * 1.8f; Effects.Instance?.Sparks(sparks ? sparks.position : transform.position, 2 + Random.Range(0, 5), false); Sound.Play("fuse_buzz" + Random.Range(0, 2), transform.position, 0.5f, 0.9f + Random.value * 0.3f, 1.2f, 14);
        }
        /// <summary>The box a hand has just hit, if it still works.</summary>
        public static FuseboxPart Hit(Vector3 at, float reach) { foreach (FuseboxPart f in All) if (f.E.state == 0 && (f.transform.position - at).sqrMagnitude < reach * reach) return f; return null; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Clear() => All.Clear();
    }
}
