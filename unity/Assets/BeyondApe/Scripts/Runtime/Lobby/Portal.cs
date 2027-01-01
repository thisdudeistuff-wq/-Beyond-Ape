using BeyondApe.Core;
using TMPro;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>
    /// A doorway in the lobby. Step into one to say you want to go: that calls a vote, with your vote on this door.
    /// During a vote it shows how many picked it and glows brighter the more there are.
    /// </summary>
    public sealed class Portal : MonoBehaviour
    {
        public MapId map; public Renderer surface; [Tooltip("Width and height of the opening.")] public Vector2 size = new Vector2(2.56f, 3.12f); public Color color = Color.white; [Tooltip("The number that hangs in the doorway during a vote.")] public GameObject tally; public TMP_Text number, word;
        private Material m; private float open = 0.18f; private bool inside, shown = true; private int last = -1; private Loop hum; private static readonly int Open = Shader.PropertyToID("_Open");
        private void Start() => m = surface.material;
        private void OnEnable() => hum = Sound.Loop("portal", transform.position, 0.25f, 1.6f, 14);
        private void OnDisable() { hum?.Stop(0.3f); hum = null; }
        private void OnDestroy() { if (m) Destroy(m); }

        private void Update()
        {
            RoomState r = RoomState.Instance; PlayerRig p = PlayerRig.Instance; if (!r || !r.IsSpawned || !p) return; Phase phase = r.Info.phase; int k = Mathf.Max(0, Catalog.TripOf(map)), votes = r.mapVotes[k]; bool voting = phase == Phase.Vote, go = phase == Phase.Countdown && r.Info.map == map, leads = voting && votes > 0 && votes == Mathf.Max(r.mapVotes); float t = Time.time, dt = Time.deltaTime, d = (p.Head - transform.position).magnitude;
            open += ((go ? 1.5f + Mathf.Sin(t * 9) * 0.3f : leads ? 0.85f : votes > 0 ? 0.5f : phase == Phase.Lobby ? 0.4f : 0.18f) - open) * Mathf.Min(1, dt * 3); m.SetFloat(Open, open); if (hum != null) hum.gain = go ? 1 : leads ? 0.6f : 0.3f;
            if (d < 12 && Effects.Instance && Random.value < dt * (go ? 40 : leads ? 8 : 2)) Effects.Instance.Ember(transform.TransformPoint(new Vector3((Random.value - 0.5f) * size.x, (Random.value - 0.5f) * size.y * 0.9f, -0.05f)), -transform.forward * (0.25f + Random.value * 0.5f) + Vector3.up * 0.1f, color * 2.4f);
            bool show = voting || go; if (show != shown) { shown = show; tally.SetActive(show); } int n = go ? r.Info.count : votes; if (show && n != last) { last = n; number.text = n.ToString(); word.text = go ? "until we leave" : n == 1 ? "vote" : "votes"; }
            if (!p.Placed || !App.Instance.There) return; Vector3 at = transform.InverseTransformPoint(p.Head); bool was = inside; inside = Mathf.Abs(at.x) < size.x / 2 && Mathf.Abs(at.z) < (was ? 1.1f : 0.75f); if (inside && !was) Step(r, phase);
            if (!inside && phase == Phase.Lobby && Mathf.Abs(at.x) < size.x / 2 && at.z < 0 && at.z > -3.2f) App.Hint("Step in to vote on where to go", transform.TransformPoint(new Vector3(0, -0.35f, -0.3f)));
        }

        private void Step(RoomState r, Phase phase)
        {
            string name = Catalog.Place(map).title; r.Me(out PlayerRow me); byte vote = (byte)(Catalog.TripOf(map) + 1);
            if (phase == Phase.Vote) { if (me.mapVote == vote) return; r.VoteRpc(vote, 0); App.Say($"You voted for {name}.", Tone.Good, "ui_info"); return; }
            if (phase != Phase.Lobby) return; if (r.Leader) r.StartRpc(); else if (!me.ready) { r.ReadyRpc(true); App.Say("You\u2019re ready. The vote starts when more than half of you are.", Tone.Good, "ui_info"); } r.VoteRpc(vote, 0);
        }
    }
}
