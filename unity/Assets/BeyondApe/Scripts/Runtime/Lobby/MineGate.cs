using BeyondApe.Core;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>Iron bars in front of a deeper part of the mine. They only stand in the way of players who have not paid for what lies behind.</summary>
    public sealed class MineGate : MonoBehaviour
    {
        public int area = 1; public Transform bars; public BoxCollider solid; public HandSpot spot; public Renderer lamp; public Material red, green; public float rise = 2.35f; private float up; private bool open, sure; private float sureAt; private bool begun;
        private void Awake() { spot.Prompt = Words; spot.Open = () => !open; spot.Gripped = Pay; }
        private void OnEnable() { Bank.Changed += Look; begun = false; Look(); }
        private void OnDisable() => Bank.Changed -= Look;
        private Gallery What => Wares.Galleries[Mathf.Clamp(area, 0, Wares.Galleries.Length - 1)];
        private void Look() { bool now = Bank.Account.gallery >= area; if (now && !open && begun) { Sound.Play("gate_up", spot.At, 0.9f, 1, 2, 30); if (Effects.Instance) Effects.Instance.Dust(transform.position + Vector3.up * 2, Vector3.down, 6, Effects.DustOf(Surface.Concrete)); } open = now; if (!begun) up = open ? 1 : 0; begun = true; solid.enabled = !open; lamp.sharedMaterial = open ? green : red; }
        private string Words() { Gallery g = What; Account a = Bank.Account; if (a.gallery < area - 1) return $"Unlock {Wares.Galleries[area - 1].name} first"; if (a.Level < g.level) return $"{g.name}: reach level {g.level}"; if (a.amber < g.price) return $"{g.name}: {g.price} amber ({g.price - a.amber} more)"; return sure && Time.time - sureAt < 5 ? $"Grip again to pay {g.price} amber" : $"Grip to open {g.name}: {g.price} amber"; }
        /// <summary>It costs a lot, so it takes two grips.</summary>
        private void Pay(int h)
        {
            PlayerRig.Instance.Buzz(h, 0.6f, 0.05f); Gallery g = What; Account a = Bank.Account; if (a.gallery < area - 1 || a.Level < g.level || a.amber < g.price) { Sound.Play("gate_locked", spot.At, 0.8f, 1, 1.5f, 16); App.Say(Words(), Tone.Bad); return; } if (!sure || Time.time - sureAt > 5) { sure = true; sureAt = Time.time; Sound.Ui("ui_info", 0.7f); return; }
            sure = false; if (Bank.Ask(Ask.Gallery, out string why, null, area)) { Sound.Ui("buy"); App.Say($"{g.name} is open. {g.line}", Tone.Good); } else App.Say(why, Tone.Bad);
        }
        private void Update() { float to = open ? 1 : 0; if (up == to) return; up = Mathf.MoveTowards(up, to, Time.deltaTime * 0.6f); bars.localPosition = Vector3.up * (rise * up * up * (3 - 2 * up)); }
    }
}
