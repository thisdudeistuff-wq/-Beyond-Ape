using BeyondApe.Core;
using TMPro;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>The big red button in the lobby that opens the sandbox, and the screen above it. One press starts a short countdown, a second one calls it off.</summary>
    public sealed class SandGate : Panel
    {
        public UiButton enter, join; public TMP_Text line, note; [Tooltip("The button itself, for hands.")] public HandSpot spot; public Transform cap; public Light glow; [Tooltip("The two warning lamps on top. They beat while the countdown runs.")] public Transform[] beacons = new Transform[0];
        private float at; private bool going, down; private int told = -1; private string code = "", whose = ""; private float look, sunk, bright; private Vector3 rest; private const float Wait = 3;
        private void Awake() { enter.Clicked += Press; join.Clicked += () => { if (code.Length > 0) Session.Instance.Hunt(code, false); }; spot.Gripped = Push; spot.Prompt = () => going ? "Press again to stay" : "Press for the sandbox"; rest = cap.localPosition; bright = glow ? glow.intensity : 0; }
        private void Push(int h) { if (Time.time - sunk < 0.7f) return; sunk = Time.time; PlayerRig.Instance.Buzz(h, 1, 0.08f); Sound.Play("lever", spot.At, 0.8f, 1.15f, 2, 24); Press(); }
        private void Press()
        {
            Session s = Session.Instance; if (!s || s.Busy) return; if (going) { going = false; App.Say("You are staying here."); Dirty(); return; } RoomState r = Room; if (!r || r.Info.phase == Phase.Countdown) { App.Say("Everyone is about to leave already.", Tone.Bad); return; } going = true; at = Time.time + Wait; told = -1; Dirty();
        }
        /// <summary>A hand on top of it pushes it down, fast or slow. It has to leave before it can push again.</summary>
        private void Feel()
        {
            PlayerRig me = PlayerRig.Instance; bool on = false; if (!me || !me.InHeadset) return;
            for (int h = 0; h < 2; h++) { Vector3 d = me.hands[h] - spot.At; if (d.y > 0.06f || d.y < -0.2f || d.x * d.x + d.z * d.z > 0.19f * 0.19f) continue; on = true; if (!down) Push(h); break; }
            down = on;
        }
        private void Update()
        {
            Feel();
            float t = Time.time - sunk; cap.localPosition = rest + Vector3.down * (0.045f * (t < 0.12f ? t / 0.12f : Mathf.Clamp01(1 - (t - 0.12f) * 4))); float beat = going ? Mathf.Repeat(Time.time * 2.5f, 1) < 0.5f ? 1.6f : 0.25f : 0.75f + 0.25f * Mathf.Sin(Time.time * 2.2f); if (glow) glow.intensity = bright * beat; foreach (Transform b in beacons) b.localScale = Vector3.one * (going ? 1 + 0.35f * Mathf.Abs(Mathf.Sin(Time.time * 7.85f)) : 1);
            if (!going) return; RoomState r = Room; if (!r || r.Info.phase == Phase.Countdown || !App.Instance.There) { going = false; Dirty(); return; } int left = Mathf.CeilToInt(at - Time.time); if (left != told && left > 0) { told = left; Sound.Play(left == 1 ? "count_last" : "count", spot.At, 0.8f, 1, 3, 20); Dirty(); } if (Time.time < at) return;
            going = false; Session.Instance.Hunt(new HuntPlan { mode = GameMode.Sandbox, map = MapId.Sandbox, difficulty = 1 }, true); Dirty();
        }
        protected override float Every => 1;
        protected override void Draw()
        {
            Session s = Session.Instance; RoomState r = Room; if (!s || !r) return; if (!s.Busy && Time.time > look) { look = Time.time + 16; s.Look(); }
            code = ""; if (r.Hunt.HasValue && r.Hunt.Value.mode == GameMode.Sandbox && Time.realtimeSinceStartup < r.Hunt.Value.until) { code = r.Hunt.Value.code; whose = r.Hunt.Value.who; } else foreach (OpenLobby l in s.Lobbies) if (l.mode == GameMode.Sandbox && l.count < Catalog.MaxPlayers) { code = l.code; whose = ""; break; }
            bool others = s.Together && r.Count > 1; enter.Usable = !s.Busy; enter.Text = s.Busy ? "On the way" : going ? $"Leaving in {Mathf.Max(1, Mathf.CeilToInt(at - Time.time))}. Press to stay" : "Open the sandbox"; Put(line, "Bring in apes and monsters. Be any monster. Throw things. Nothing in there counts."); Put(note, others ? "Everyone in this lobby comes along." : s.Together ? "Friends can join you there with the same code." : "You go first. Anyone here can follow."); join.gameObject.SetActive(code.Length > 0 && !s.Busy && !going); join.Text = whose.Length > 0 ? $"Join {whose}" : "Join an open one";
        }
    }
}
