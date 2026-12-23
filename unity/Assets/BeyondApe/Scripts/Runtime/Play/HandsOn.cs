using BeyondApe.Core;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>Lets both hands work things and carry things. Sits on the player.</summary>
    [DefaultExecutionOrder(5)]
    public sealed class HandsOn : MonoBehaviour
    {
        public static HandsOn Instance { get; private set; }
        public PlayerRig rig;
        private readonly HandSpot[] active = new HandSpot[2], near = new HandSpot[2]; private readonly Carryable[] held = new Carryable[2]; private readonly float[] grabUntil = new float[2], pending = new float[2], since = new float[2];

        private void Awake() => Instance = this;
        private void OnDestroy() { if (Instance == this) Instance = null; }

        /// <summary>Stop working whatever this hand is on.</summary>
        public void LetGo(int hand) => active[hand] = null;
        public Carryable Held(int hand) => held[hand];

        private void LateUpdate()
        {
            RoomState room = RoomState.Instance; if (!room || !rig.Placed || !room.Me(out PlayerRow me)) { active[0] = active[1] = null; held[0] = held[1] = null; return; }
            PropSet props = Expedition.Props; float t = Time.time, dt = Time.deltaTime; bool xr = rig.InHeadset, able = me.status == Status.Alive || me.status == Status.Lobby || me.status == Status.Ready;
            if (!able) { active[0] = active[1] = null; if (me.status == Status.Caught && props) App.Hint("Someone has to open it from outside", props.CageLatch); if (props) for (int h = 0; h < 2; h++) if (held[h]) Release(h, false); Carrying(); return; }

            HandSpot hint = null; float hintAt = 1.15f;
            for (int h = 0; h < 2; h++)
            {
                HandControls c = rig.controls[h]; Vector3 p = rig.hands[h], tip = rig.tips[h]; float reach = xr ? 1 : 1.75f; if (c.gripDown || c.triggerDown) grabUntil[h] = t + (xr ? 0.35f : 0.7f);
                if (held[h] && props) { Carry(h, c, p, props, t, xr); continue; } held[h] = null;
                if (active[h]) { HandSpot a = active[h]; if (a.isActiveAndEnabled && c.grip > 0.4f && (p - a.At).magnitude < a.radius * reach + 0.35f && a.Ready) { a.Held?.Invoke(h, dt); continue; } a.Freed?.Invoke(h); active[h] = null; }
                if (props && t < grabUntil[h] && c.grip > 0.5f && Pick(h, p, tip, props, t, xr)) continue;

                HandSpot best = null; float bd = 1e9f; foreach (HandSpot s in HandSpot.All) { float e = (p - s.At).magnitude, d = Mathf.Min(e, (tip - s.At).magnitude); if (d < s.radius * reach && d < bd && s.Ready) { bd = d; best = s; } if (e < hintAt && s.Ready && s.Text.Length > 0) { hintAt = e; hint = s; } }
                if (best) { if (near[h] != best || best.repeats) best.Touched?.Invoke(h, rig.handVel[h].magnitude); if (t < grabUntil[h] && c.grip > 0.5f && best.Gripped != null) { grabUntil[h] = 0; if (best.Held != null) active[h] = best; best.Gripped(h); } }
                near[h] = best;
            }
            Carrying(); if (hint) { App.Hint(hint.Text, hint.At + Vector3.up * 0.2f); return; } if (!props) return;
            Carryable close = null; float cd = 0.62f; foreach (Carryable i in props.Items) if (i.Net.state == ItemState.Rest && i.Mine < 0) { float d = Mathf.Min((rig.hands[0] - i.transform.position).magnitude, (rig.hands[1] - i.transform.position).magnitude); if (d < cd) { cd = d; close = i; } } if (close) App.Hint(close.prompt, close.transform.position + Vector3.up * 0.16f);
        }
        private void Carrying() { for (int h = 0; h < 2; h++) rig.carrying[h] = held[h] || active[h]; }

        private bool Pick(int h, Vector3 p, Vector3 tip, PropSet props, float t, bool xr)
        {
            Carryable best = null; float bd = xr ? 0.24f : 0.36f;
            foreach (Carryable i in props.Items) { if (!i.Free || i.Mine >= 0) continue; Vector3 a = i.transform.position; float d = Mathf.Min((p - a).magnitude, (tip - a).magnitude); if (i.kind == ItemKind.Canister) d = Mathf.Min(d, (p - a - Vector3.up * 0.28f).magnitude); if (d < bd) { bd = d; best = i; } } if (!best) return false;
            held[h] = best; best.Grab(h); pending[h] = t + 0.9f; since[h] = t; grabUntil[h] = 0; GameDirector.Instance.TakeRpc(best.Net.id, (byte)h); Sound.Play("grab", p, 0.8f); rig.Buzz(h, 0.6f, 0.05f); return true;
        }
        private void Carry(int h, HandControls c, Vector3 p, PropSet props, float t, bool xr)
        {
            Carryable i = held[h]; if (i.Mine != h) { held[h] = null; return; } if (i.Net.state == ItemState.Held && i.Net.by == RoomState.Instance.MySeat) pending[h] = 0; else if (pending[h] > 0 && t > pending[h]) { pending[h] = 0; held[h] = null; i.Undo(); return; }
            if (i.kind != ItemKind.Bottle && pending[h] == 0 && props.SlotFor(i.kind, p, xr ? 0.24f : 0.7f)) { rig.Buzz(h, 1, 0.09f); Release(h, false); return; }
            if (xr ? c.gripUp || c.grip < 0.2f && !c.Holding : c.triggerDown && t - since[h] > 0.3f && pending[h] == 0) Release(h, true);
        }
        /// <summary>Open a hand. A moving hand throws.</summary>
        public void Release(int h, bool toss)
        {
            Carryable i = held[h]; held[h] = null; rig.carrying[h] = false; pending[h] = 0; if (!i) return; Vector3 at = rig.hands[h], v = rig.InHeadset ? rig.swing[h].Release(Time.timeAsDouble) * 1.15f : toss ? rig.Forward * 8.5f + Vector3.up * 1.6f + rig.Velocity : Vector3.zero;
            v = Vector3.ClampMagnitude(v, 14); if (v.magnitude > 2.5f) Sound.Play("throw", at, 0.5f); i.Release(at, v); if (GameDirector.Instance) GameDirector.Instance.DropRpc(i.Net.id, at, v);
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Clear() => Instance = null;
    }
}
