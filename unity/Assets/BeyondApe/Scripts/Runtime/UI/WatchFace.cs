using BeyondApe.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BeyondApe
{
    /// <summary>The mission on your wrist: what to do, how far along, how long is left.</summary>
    [DefaultExecutionOrder(50)]
    public sealed class WatchFace : MonoBehaviour
    {
        public Canvas canvas; public TMP_Text goal, clock, small, code; public Image[] steps = new Image[8]; private float next;
        private void LateUpdate()
        {
            GameDirector g = GameDirector.Instance; PlayerRig p = PlayerRig.Instance; bool on = g && g.IsSpawned && p && p.InHeadset && p.Placed && p.controls[0].tracked && NetPlayer.Mine; if (canvas.enabled != on) canvas.enabled = on; if (!on) return;
            Transform w = NetPlayer.Mine.body.watch; if (!w) { canvas.enabled = false; return; } transform.SetPositionAndRotation(w.position + w.forward * 0.0012f, w.rotation); if ((next -= Time.deltaTime) > 0) return; next = 0.5f; GoalNet o = g.Goal; goal.text = o.title.ToString(); float left = g.Sandbox ? 999 : g.Limit - g.Elapsed; clock.text = Palette.Clock(g.Sandbox ? g.Elapsed : left); clock.color = left < 120 ? Palette.Bad : Palette.Accent; if (g.Party) { goal.text = ContestStage.Line(out string c, out bool hot); clock.text = c.Length > 0 ? c : "\u00b7"; clock.color = hot ? Palette.Bad : Palette.Accent; } for (int i = 0; i < steps.Length; i++) { steps[i].gameObject.SetActive(i < o.total); steps[i].color = i < o.done ? Palette.Accent : Palette.Off; }
            bool pad = g.Mode == GameMode.Expedition && g.Map == MapId.Yellow && o.stage == 1; code.gameObject.SetActive(pad); small.gameObject.SetActive(!pad); if (pad) { string s = ""; foreach (int v in Expedition.Digits) s += (v < 0 ? "_" : v.ToString()) + " "; code.text = s; return; } int alive = 0, dead = 0, beasts = 0; RoomState r = RoomState.Instance; for (int i = 0; i < r.Count; i++) { PlayerRow q = r.Row(i); if (q.beast) beasts++; else if (q.status == Status.Alive) alive++; else if (q.status == Status.Dead) dead++; } small.text = g.Party ? $"{alive} still in" : g.Sandbox ? Proving.Crowd() : g.Mode != GameMode.Expedition ? $"{alive + dead} alive" : dead > 0 ? "Someone is dead" : $"{alive} exploring";
        }
    }
}
