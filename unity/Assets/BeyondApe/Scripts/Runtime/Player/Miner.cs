using System;
using BeyondApe.Core;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>
    /// The player's own pickaxe. In the mine, a hand that grips nothing else takes it from the back and holds it for as long as it grips.
    /// What counts is how the point moves: a real swing into a rock is a blow. The host decides what the blow did.
    /// </summary>
    [DefaultExecutionOrder(6)]
    public sealed class Miner : MonoBehaviour
    {
        public static Miner Instance { get; private set; }
        public PlayerRig rig;
        /// <summary>The slowest a point may move and still count, in metres per second, and how near it must come to a rock.</summary>
        private const float Fast = 2.3f, Bite = 0.10f, DeskReach = 2.3f;
        private int drawn = -1; private Vector3 tip; private bool fresh, armed; private float next, clank, told = -99, chop; private OreNode at; private bool full;
        /// <summary>Which hand has the pickaxe, or -1.</summary>
        public int Drawn => drawn;
        public static bool Holds(int hand) => Instance && Instance.drawn == hand;
        /// <summary>When the last blow of a keyboard player fell: their pickaxe swings by itself.</summary>
        public float Chop => chop;

        private void Awake() => Instance = this;
        private void OnDestroy() { if (Instance == this) Instance = null; }
        public static bool Inside(Vector3 p) => OreNode.All.Count > 0 && Level.Current && Level.Current.lobby && Level.Current.AmbienceAt(p) == "mine";

        private void LateUpdate()
        {
            NetPlayer me = NetPlayer.Mine; bool can = me && rig.Placed && !rig.held && rig.dazed <= 0 && Inside(rig.Head) && HandsOn.Instance; if (!can) { drawn = -1; return; } bool desk = !rig.InHeadset; if (drawn >= 0 && !rig.controls[drawn].Holding && !(desk && Time.time - chop < 0.5f)) { drawn = -1; Sound.Play("pick_away", rig.hands[1], 0.35f, 1, 1, 10); }
            if (drawn < 0) for (int h = 0; h < 2; h++) { HandControls c = rig.controls[h]; if (!c.gripDown || desk && (h == 0 || !Ahead(out _)) || rig.Solver.hands[h].latched || HandPointer.Over(h == 1) || !HandsOn.Instance.Free(h)) continue; drawn = h; fresh = true; armed = true; Sound.Play("pick_out", rig.hands[h], 0.5f, 1, 1, 12); rig.Buzz(h, 0.5f, 0.05f); break; }
            if (drawn < 0) return; rig.carrying[drawn] = true; if (desk) Chopping(); else Swinging();
        }

        // ---- with real hands
        private void Swinging()
        {
            float dt = PlayerRig.Tick; int h = drawn; Pickaxe.Ends(rig.hands[h], rig.handRots[h], rig.Size, out Vector3 neck, out Vector3 now); Vector3 way = now - tip; float v = dt > 0 ? way.magnitude / dt : 0; if (fresh || v > 45) { fresh = false; tip = now; return; } Vector3 was = tip; tip = now;
            OreNode best = null; float bd = 1e9f; Vector3 on = now; foreach (OreNode n in OreNode.All) { if (n.Left == 0 || (n.Middle - now).sqrMagnitude > 4) continue; Vector3 p = Nearest(was, now, n.Middle); float d = (p - n.Middle).magnitude - n.reach; if (d < bd) { bd = d; best = n; on = p; } }
            if (!armed) { if (!best || bd > Bite + 0.10f || v < 1.1f || Vector3.Dot(way, best.Middle - now) < 0) armed = true; else return; }
            if (best && bd < Bite && v > Fast && Vector3.Dot(way, best.Middle - was) > 0) { if (Time.time >= next) Strike(best, Vector3.Lerp(on, best.Middle, 0.25f), h, Mathf.InverseLerp(Fast, 9, v)); return; }
            if (v < 3 || Time.time < clank || best && bd < 0.35f || !PhysicsWorld.Instance.Sweep(was, 0.02f, way, 0.02f, out SweepHit w)) return; clank = Time.time + 0.22f; armed = false; rig.Buzz(h, 0.5f, 0.03f); Sound.Play("pick_rock", w.point, Mathf.Clamp(v * 0.07f, 0.2f, 0.7f), 0.95f + UnityEngine.Random.value * 0.1f, 1.2f, 20); if (Effects.Instance) { Effects.Instance.Sparks(w.point, 3); Effects.Instance.Dust(w.point, w.normal, 1.5f, Effects.DustOf(w.surface)); }
        }
        private static Vector3 Nearest(Vector3 a, Vector3 b, Vector3 p) { Vector3 d = b - a; float m = d.sqrMagnitude; return m < 1e-8f ? a : a + d * Mathf.Clamp01(Vector3.Dot(p - a, d) / m); }

        // ---- with a mouse: hold the button while looking at a rock
        private bool Ahead(out OreNode best)
        {
            best = null; float most = 0.80f; foreach (OreNode n in OreNode.All) { Vector3 d = n.Middle - rig.Head; float m = d.magnitude; if (n.Left == 0 || m > DeskReach) continue; float k = Vector3.Dot(d / m, rig.Forward); if (k > most) { most = k; best = n; } } return best;
        }
        private void Chopping() { if (Time.time < next || !rig.controls[1].Holding || !Ahead(out OreNode n)) return; Vector3 d = (rig.Head - n.Middle).normalized; Strike(n, n.Middle + d * n.reach * 0.7f, 1, 0.5f); chop = Time.time; }

        // ---- a blow
        private void Strike(OreNode n, Vector3 p, int h, float k)
        {
            Account a = Bank.Account; Pick pick = Wares.Picks[a.pick]; Ore o = Wares.Ores[n.Ore]; next = Time.time + pick.gap; armed = false; bool open = a.gallery >= n.area, room = Bank.Room > 0, hard = o.power > pick.power + 0.001f; rig.Buzz(h, hard ? 1 : 0.65f + 0.35f * k, hard ? 0.09f : 0.05f);
            if (hard || !open || !room) { n.Refuse(p); string why = hard ? $"{o.name} needs the {Needs(o.power)}" : !open ? $"Unlock {Wares.Galleries[n.area].name} first" : "Your backpack is full. Take it to the Crusher"; if (Time.time - told > 4 || full != !room) { told = Time.time; full = !room; App.Say(why, Tone.Bad); } return; }
            at = n; n.Chip(p, pick.power, k); if (Commons.Instance) Commons.Instance.Hit(n.index, p);
        }
        private static string Needs(float power) { foreach (Pick p in Wares.Picks) if (p.power + 0.001f >= power) return p.name; return Wares.Picks[Wares.Picks.Length - 1].name; }
        /// <summary>The host says a lump is mine, and it is in the backpack.</summary>
        public void Got(int ore, int vein)
        {
            Account a = Bank.Account; Ore o = Wares.Ores[ore]; int holds = Bank.Holds, room = Bank.Room; OreNode n = OreNode.Of(vein); Vector3 p = n ? n.Middle : rig.Head + rig.Forward; App.Cheer($"+1 {o.name}  {a.Load}/{holds}", p + Vector3.up * 0.25f, room > 0 ? Tone.Good : Tone.Bad); Sound.Play("lump", p, 0.7f, 1 + 0.04f * ore, 1.5f, 14); if (room > 0) return; full = true; told = Time.time; App.Say("Your backpack is full. Take it to the Crusher", Tone.Dim, "pack_full");
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Clear() => Instance = null;
    }
}
