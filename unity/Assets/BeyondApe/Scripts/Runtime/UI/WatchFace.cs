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
            Transform w = NetPlayer.Mine.body.watch; transform.SetPositionAndRotation(w.position + w.forward * 0.0012f, w.rotation); if ((next -= Time.deltaTime) > 0) return; next = 0.5f; GoalNet o = g.Goal; goal.text = o.title.ToString(); float left = g.Limit - g.Elapsed; clock.text = Palette.Clock(left); clock.color = left < 120 ? Palette.Bad : Palette.Accent; for (int i = 0; i < steps.Length; i++) { steps[i].gameObject.SetActive(i < o.total); steps[i].color = i < o.done ? Palette.Accent : Palette.Off; }
            bool pad = g.Map == MapId.Yellow && o.stage == 1; code.gameObject.SetActive(pad); small.gameObject.SetActive(!pad); if (pad) { string s = ""; foreach (int v in Expedition.Digits) s += (v < 0 ? "_" : v.ToString()) + " "; code.text = s; return; } int alive = 0, caged = 0; RoomState r = RoomState.Instance; for (int i = 0; i < r.Count; i++) { Status s = r.Row(i).status; if (s == Status.Alive) alive++; else if (s == Status.Caught) caged++; } small.text = caged > 0 ? "Someone is caged" : $"{alive} exploring";
        }
    }
}
