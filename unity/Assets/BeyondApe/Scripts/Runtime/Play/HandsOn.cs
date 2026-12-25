using System.Collections.Generic;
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
        private readonly HandSpot[] active = new HandSpot[2], near = new HandSpot[2]; private readonly Carryable[] held = new Carryable[2]; private readonly List<Carryable> things = new List<Carryable>(); private readonly float[] grabUntil = new float[2], pending = new float[2], since = new float[2], opened = { -9, -9 }; private readonly Vector3[] openly = new Vector3[2]; private readonly bool[] clings = new bool[2];

        private void Awake() => Instance = this;
        private void OnDestroy() { if (Instance == this) Instance = null; }

        /// <summary>Stop working whatever this hand is on.</summary>
        public void LetGo(int hand) => active[hand] = null;
        public Carryable Held(int hand) => held[hand];
        /// <summary>Nothing in this hand, and nothing right next to it that it could work.</summary>
        public bool Free(int hand) => !held[hand] && !active[hand] && !(near[hand] && near[hand].Gripped != null);

        private void LateUpdate()
        {
            RoomState room = RoomState.Instance; if (!room || !rig.Placed || !room.Me(out PlayerRow me)) { active[0] = active[1] = null; held[0] = held[1] = null; return; }
            PropSet props = Expedition.Props; things.Clear(); if (props) things.AddRange(props.Items); if (Commons.Instance) things.AddRange(Commons.Instance.Loose); bool any = things.Count > 0; float t = Time.time, dt = Time.deltaTime; bool xr = rig.InHeadset, beast = me.Shows, able = me.status == Status.Alive && !rig.held || me.status == Status.Lobby || me.status == Status.Ready;
            if (!able) { active[0] = active[1] = null; if (any) for (int h = 0; h < 2; h++) if (held[h]) Release(h, false); Carrying(); return; }

            if (any) Given(t, xr); HandSpot hint = null; float hintAt = 1.15f;
            for (int h = 0; h < 2; h++)
            {
                HandControls c = rig.controls[h]; Vector3 p = rig.hands[h], tip = rig.tips[h]; float reach = xr ? 1 : 1.75f; if (c.gripDown || c.triggerDown && !beast || c.triggerDown && !xr) grabUntil[h] = t + (!xr ? 0.7f : beast ? 0.16f : 0.35f);
                if (xr && c.gripUp) { opened[h] = t; openly[h] = rig.swing[h].Release(Time.unscaledTimeAsDouble); }
                if (held[h] && any) { Carry(h, c, p, props, t, xr, beast); continue; } held[h] = null; if (beast) { active[h] = near[h] = null; if (any && t < grabUntil[h] && c.grip > 0.5f && !Killing.By(me.seat, out _, out _) && !(Hunter.Instance && Hunter.Instance.Wants(h))) Pick(h, p, tip, t, xr, true); continue; } // a monster's hands are no good for anything but this
                if (active[h]) { HandSpot a = active[h]; if (a.isActiveAndEnabled && c.grip > 0.4f && (p - a.At).magnitude < a.radius * reach + 0.35f && a.Ready) { a.Held?.Invoke(h, dt); continue; } a.Freed?.Invoke(h); active[h] = null; }
                if (any && t < grabUntil[h] && c.grip > 0.5f && Pick(h, p, tip, t, xr, false)) continue;

                HandSpot best = null; float bd = 1e9f; foreach (HandSpot s in HandSpot.All) { float e = (p - s.At).magnitude, d = Mathf.Min(e, (tip - s.At).magnitude); if (d < s.radius * reach && d < bd && s.Ready) { bd = d; best = s; } if (e < hintAt && s.Ready && s.Text.Length > 0) { hintAt = e; hint = s; } }
                if (best) { if (near[h] != best || best.repeats) best.Touched?.Invoke(h, rig.handVel[h].magnitude); if (t < grabUntil[h] && c.grip > 0.5f && best.Gripped != null) { grabUntil[h] = 0; if (best.Held != null) active[h] = best; best.Gripped(h); } }
                near[h] = best;
            }
            Carrying(); if (hint) { App.Hint(hint.Text, hint.At + Vector3.up * 0.2f); return; } if (!any || beast && Killing.By(me.seat, out _, out _)) return;
            Carryable close = null; float cd = 0.62f; foreach (Carryable i in things) if (i.Net.state == ItemState.Rest && i.Mine < 0 && (beast ? i.kind == ItemKind.Body || Gates.Heavy(i.kind) : !Gates.Heavy(i.kind))) { float d = i.Distance(rig.hands[0], rig.hands[1], out _) + (i.kind == ItemKind.Body ? 0.3f : 0); if (d < cd) { cd = d; close = i; } } if (close && !held[0] && !held[1]) App.Hint(close.prompt, close.At + Vector3.up * 0.2f);
        }
        private static bool Spike(int h) => Hunter.Instance && Hunter.Instance.Edged(h);
        private void Carrying() { for (int h = 0; h < 2; h++) rig.carrying[h] = held[h] || active[h]; }

        /// <summary>The host says something is in our hand that we never picked up: what a monster tore off is simply there. It sticks until the hand has closed and opened again.</summary>
        private void Given(float t, bool xr)
        {
            foreach (Carryable i in things)
            {
                if (i.Net.state != ItemState.Held || i.Net.by != RoomState.Instance.MySeat || i.Dropped || i.Mine < 0) continue; int h = i.Net.hand; if (held[h] == i || held[1 - h] == i) continue; if (held[h]) { i.AskDrop(i.At, Vector3.zero); i.Release(i.At, Vector3.zero); continue; } held[h] = i; pending[h] = 0; since[h] = t; clings[h] = !rig.controls[h].Holding && !Spike(h);
                if (xr && clings[h] && t - opened[h] < 0.45f) Release(h, true, openly[h]); // they had already let go
            }
        }
        private bool Pick(int h, Vector3 p, Vector3 tip, float t, bool xr, bool beast)
        {
            Carryable best = null; float bd = xr ? 0.24f : 0.36f; int part = Item.Anywhere;
            foreach (Carryable i in things) { bool body = i.kind == ItemKind.Body, heavy = Gates.Heavy(i.kind); if (!i.Free || i.Mine >= 0 || (beast ? !body && !heavy : heavy)) continue; float d = i.Distance(p, tip, out int at) + (body || heavy ? xr ? 0.10f - 0.04f * rig.Size : -0.25f : 0); if (d < bd) { bd = d; best = i; part = at; } } if (!best) return false; // for a body it is its nearest point that counts, and things that matter come first
            held[h] = best; clings[h] = false; best.Grab(h, part); pending[h] = t + 0.9f; since[h] = t; grabUntil[h] = 0; best.AskTake(h, part); Sound.Play(best.kind == ItemKind.Body ? "squish" + Random.Range(0, 3) : Gates.Heavy(best.kind) ? "heave" : "grab", p, 0.8f); rig.Buzz(h, 0.6f, 0.05f); return true;
        }
        private void Carry(int h, HandControls c, Vector3 p, PropSet props, float t, bool xr, bool beast)
        {
            Carryable i = held[h]; if (i.Mine != h) { held[h] = null; return; } if (i.Net.state == ItemState.Held && i.Net.by == RoomState.Instance.MySeat) pending[h] = 0; else if (pending[h] > 0 && t > pending[h]) { pending[h] = 0; held[h] = null; i.Undo(); return; }
            if (xr && Spike(h)) { if (c.triggerDown) Release(h, true); return; } // whoever is on the blade stays on it until they are flicked off, or slid off with the trigger
            if (clings[h]) { if (xr ? c.Holding || c.grip > 0.6f : t - since[h] > 0.25f) clings[h] = false; else if (xr && t - since[h] > 2.6f) Release(h, true); return; }
            if (props && i.kind != ItemKind.Bottle && i.kind != ItemKind.Body && !Gates.Heavy(i.kind) && pending[h] == 0 && props.SlotFor(i.kind, p, xr ? 0.24f : 0.7f)) { rig.Buzz(h, 1, 0.09f); Release(h, false); return; }
            if (xr ? c.gripUp || c.grip < 0.2f && !c.Holding : c.triggerDown && t - since[h] > 0.3f && pending[h] == 0) Release(h, true);
        }
        /// <summary>Open a hand. A moving hand throws.</summary>
        public void Release(int h, bool toss, Vector3? with = null)
        {
            Carryable i = held[h]; held[h] = null; rig.carrying[h] = false; pending[h] = 0; if (!i || i.Stow(h)) return; bool beast = Hunter.Shows, body = i.kind == ItemKind.Body || Gates.Heavy(i.kind); float k = beast && rig.form != null ? rig.form.throws : 1; Vector3 at = body ? i.At : rig.hands[h], v = rig.InHeadset ? (with ?? rig.swing[h].Release(Time.unscaledTimeAsDouble)) * (1.15f * k) : toss ? (rig.HeadRot * Vector3.forward * 8.5f + Vector3.up * 1.6f) * k + rig.Velocity : Vector3.zero;
            v = Vector3.ClampMagnitude(v, i.Fastest(beast)); if (v.magnitude > 2.5f) Sound.Play("throw", at, 0.5f); i.Release(at, v); i.AskDrop(at, v);
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Clear() => Instance = null;
    }
}
