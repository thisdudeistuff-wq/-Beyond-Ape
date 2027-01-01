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
        public PlayerRig rig; [Tooltip("Shows the weak spot of a rock.")] public Material glow;
        /// <summary>The slowest a point may move and still count, in metres per second, and how near it must come to a rock.</summary>
        private const float Fast = 2.3f, Bite = 0.10f, DeskReach = 2.3f;
        private int drawn = -1; private Vector3 tip; private bool fresh, armed; private float next, clank, told = -99, chop; private bool full; private int row; private float rowAt = -99; private static bool told2; private readonly Flying[] flying = new Flying[8]; private int nextFlying;
        private Transform spot; private MeshRenderer spotLook; private Mesh spotMesh; private OreNode spotOn; private int spotOre = -1; private float spotUp; private sealed class Flying { public Transform at; public MeshFilter shape; public MeshRenderer look; public Vector3 from; public float born = -9; }
        /// <summary>Which hand has the pickaxe, or -1.</summary>
        public int Drawn => drawn;
        public static bool Holds(int hand) => Instance && Instance.drawn == hand;
        /// <summary>Is this hand at work on a clump? Then it slides along whatever it brushes, because a blow that lands low would otherwise push the player metres away. The other hand moves them as always.</summary>
        public static bool Working(int hand) => Holds(hand) && Instance.close; private bool close;
        /// <summary>When the last blow of a keyboard player fell: their pickaxe swings by itself.</summary>
        public float Chop => chop;

        private void Awake() => Instance = this;
        private void OnEnable() => Commons.Rushed += Rush;
        private void OnDisable() => Commons.Rushed -= Rush;
        private void OnDestroy() { if (Instance == this) Instance = null; if (spotMesh) Destroy(spotMesh); if (spot) Destroy(spot.gameObject); foreach (Flying f in flying) if (f != null && f.at) Destroy(f.at.gameObject); }
        public static bool Inside(Vector3 p) => OreNode.All.Count > 0 && Level.Current && Level.Current.lobby && Level.Current.AmbienceAt(p) == "mine";

        private void LateUpdate()
        {
            NetPlayer me = NetPlayer.Mine; bool can = me && rig.Placed && !rig.held && rig.dazed <= 0 && Inside(rig.Head) && HandsOn.Instance; Fly(); Aim(can && drawn >= 0); if (!can) { drawn = -1; close = false; return; } bool desk = !rig.InHeadset; if (drawn >= 0 && !rig.controls[drawn].Holding && !(desk && Time.time - chop < 0.5f)) { drawn = -1; Sound.Play("pick_away", rig.hands[1], 0.35f, 1, 1, 10); }
            if (drawn < 0) for (int h = 0; h < 2; h++) { HandControls c = rig.controls[h]; if (!c.gripDown || desk && (h == 0 || !Ahead(out _)) || rig.Solver.hands[h].latched || HandPointer.Over(h == 1) || !HandsOn.Instance.Free(h)) continue; drawn = h; fresh = true; armed = true; Sound.Play("pick_out", rig.hands[h], 0.5f, 1, 1, 12); rig.Buzz(h, 0.5f, 0.05f); break; }
            if (drawn < 0) { close = false; return; } rig.carrying[drawn] = true; if (desk) Chopping(); else Swinging();
        }

        // ---- with real hands
        private void Swinging()
        {
            float dt = PlayerRig.Tick; int h = drawn; Pickaxe.Ends(rig.hands[h], rig.handRots[h], rig.Size, out Vector3 neck, out Vector3 now); Vector3 way = now - tip; float v = dt > 0 ? way.magnitude / dt : 0; if (fresh || v > 45) { fresh = false; tip = now; return; } Vector3 was = tip; tip = now;
            OreNode best = null; float bd = 1e9f; Vector3 on = now, goal = now; foreach (OreNode n in OreNode.All) { if (n.Left == 0 || (n.transform.position - now).sqrMagnitude > 9) continue; float d = n.Near(was, now, out Vector3 p, out Vector3 to); if (d < bd) { bd = d; best = n; on = p; goal = to; } } close = best && bd < 0.7f;
            if (!armed) { if (!best || bd > Bite + 0.10f || v < 1.1f || Vector3.Dot(way, goal - now) < 0) armed = true; else return; }
            if (best && bd < Bite && v > Fast && Vector3.Dot(way, goal - was) > 0) 
            {
                if (Time.time < next) return; Vector3 weak = best.WeakSpot, pass = OreNode.On(was, was + way.normalized * 0.9f, weak); bool clean = (pass - weak).magnitude < Digging.Sweet; Strike(best, clean ? pass : Vector3.Lerp(on, goal, 0.25f), h, Mathf.InverseLerp(Fast, 9, v), clean); return;
            }
            if (v < 3 || Time.time < clank || best && bd < 0.35f || !PhysicsWorld.Instance.Sweep(was, 0.02f, way, 0.02f, out SweepHit w)) return; clank = Time.time + 0.22f; armed = false; rig.Buzz(h, 0.5f, 0.03f); Sound.Play("pick_rock", w.point, Mathf.Clamp(v * 0.07f, 0.2f, 0.7f), 0.95f + UnityEngine.Random.value * 0.1f, 1.2f, 20); if (Effects.Instance) { Effects.Instance.Sparks(w.point, 3); Effects.Instance.Dust(w.point, w.normal, 1.5f, Effects.DustOf(w.surface)); }
        }

        // ---- with a mouse: hold the button while looking at a rock
        private bool Ahead(out OreNode best)
        {
            best = null; float most = 0.80f; foreach (OreNode n in OreNode.All) { Vector3 d = n.Heart(rig.Head + rig.Forward * 1.2f) - rig.Head; float m = d.magnitude; if (n.Left == 0 || m > DeskReach) continue; float k = Vector3.Dot(d / m, rig.Forward); if (k > most) { most = k; best = n; } } return best;
        }
        private void Chopping() { if (Time.time < next || !rig.controls[1].Holding || !Ahead(out OreNode n)) return; Vector3 d = (rig.Head - n.Middle).normalized; Vector3 weak = n.WeakSpot, pass = OreNode.On(rig.Head, rig.Head + rig.Forward * 3, weak); bool clean = (pass - weak).magnitude < Digging.Sweet * 0.8f; Strike(n, clean ? pass : n.Middle + d * (n.reach * n.transform.lossyScale.x * 0.7f), 1, 0.5f, clean); chop = Time.time; }

        // ---- a blow
        private void Strike(OreNode n, Vector3 p, int h, float k, bool clean)
        {
            Account a = Bank.Account; Pick pick = Wares.Picks[a.pick]; Ore o = Wares.Ores[n.Ore]; next = Time.time + pick.gap; armed = false; bool open = a.gallery >= n.area, room = Bank.Room > 0, hard = o.power > pick.power + 0.001f; rig.Buzz(h, hard ? 1 : 0.65f + 0.35f * k, hard ? 0.09f : 0.05f);
            if (hard || !open || !room) { n.Refuse(p); string why = hard ? $"{o.name} needs the {Needs(o.power)}" : !open ? $"Unlock {Wares.Galleries[n.area].name} first" : "Your backpack is full. Take it to the Crusher"; if (Time.time - told > 4 || full != !room) { told = Time.time; full = !room; App.Say(why, Tone.Bad); } return; }
            int weak = clean ? n.Weak : -1; row = !clean ? 0 : Time.time - rowAt < Digging.Patience ? row + 1 : 1; rowAt = Time.time; n.Chip(p, pick.power, k, row); if (Commons.Instance) Commons.Instance.Hit(n.index, p, weak); if (!clean) return; told2 = true; rig.Buzz(h, 1, 0.07f); if (row == 3 || row == Digging.Row || row > Digging.Row && row % 5 == 0) App.Cheer($"{row} in a row", p + Vector3.up * 0.2f, Tone.Good);
        }
        private static string Needs(float power) { foreach (Pick p in Wares.Picks) if (p.power + 0.001f >= power) return p.name; return Wares.Picks[Wares.Picks.Length - 1].name; }
        /// <summary>The host says a lump is mine, and it is in the backpack.</summary>
        /// <param name="lump">Its ore and its size in one number, and the same for a second one in an ore rush, or -1.</param>
        public void Got(int lump, int second, int vein)
        {
            Account a = Bank.Account; int holds = Bank.Holds, room = Bank.Room, best = second >= 0 && Wares.SizeOf(second) > Wares.SizeOf(lump) ? second : lump, size = Wares.SizeOf(best); OreNode n = OreNode.Of(vein); Vector3 p = n ? n.Middle : rig.Head + rig.Forward; Send(n, lump, p); if (second >= 0) Send(n, second, p + Vector3.up * 0.12f);
            string got = second < 0 ? "+1 " + Wares.LumpName(lump).ToLowerInvariant() : second == lump ? "+2 " + Wares.LumpName(lump).ToLowerInvariant() : $"+2 {Wares.Ores[Wares.OreOf(lump)].name.ToLowerInvariant()}, one {Wares.SizeNames[size].ToLowerInvariant()}"; App.Cheer($"{got}  {a.Load}/{holds}", p + Vector3.up * 0.25f, room > 0 ? Tone.Good : Tone.Bad); Sound.Play("lump", p, 0.7f, 1.1f - 0.12f * size + 0.03f * Wares.OreOf(lump), 1.5f, 14);
            if (size == Wares.Sizes - 1) { Sound.Play("pick_clean", p, 0.5f, 0.75f, 1.3f, 16); for (int h = 0; h < 2; h++) rig.Buzz(h, 0.7f, 0.12f); if (Effects.Instance) Effects.Instance.Sparkle(p, Palette.Hex(Wares.Ores[Wares.OreOf(lump)].tint).linear * 2.4f, 18); }
            if (room > 0) return; full = true; told = Time.time; App.Say("Your backpack is full. Take it to the Crusher", Tone.Dim, "pack_full");
        }

        // ---- an ore rush
        private void Rush()
        {
            if (!Inside(rig.Head)) { if (Level.Current && Level.Current.lobby) App.Say("An ore rush has begun in the mine. Every lump counts double", Tone.Good); return; }
            App.Title("Ore rush", $"Every lump counts double for {Digging.RushFor:0} seconds"); Sound.Play("ore_rush", rig.Head, 0.9f, 1, 30, 60); for (int h = 0; h < 2; h++) rig.Buzz(h, 0.8f, 0.5f); if (!Effects.Instance) return; for (int i = 0; i < 7; i++) { Vector3 p = rig.Head + Quaternion.Euler(0, i * 51, 0) * Vector3.forward * (1.4f + i * 0.3f) + Vector3.up * 1.6f; Effects.Instance.Dust(p, Vector3.down, 5, Effects.DustOf(Surface.Concrete)); }
        }

        // ---- the weak spot of the rock in front of you: one mark for the whole mine, seen by nobody else
        private void Aim(bool on)
        {
            OreNode best = null; float bd = 2.8f; if (on) foreach (OreNode n in OreNode.All) { if (n.Left == 0 || Wares.Ores[n.Ore].power > Wares.Picks[Bank.Account.pick].power + 0.001f || n.area > Bank.Account.gallery) continue; float d = (n.Middle - rig.Head).magnitude - 0.9f * Vector3.Dot((n.Middle - rig.Head).normalized, rig.Forward); if (d < bd) { bd = d; best = n; } }
            if (!best) { if (spotLook && spotLook.enabled) spotLook.enabled = false; spotOn = null; return; } if (!spot) Mark(); if (!told2) { told2 = true; App.Say("Hit the glowing spot. It breaks much faster there", Tone.Good); }
            best.Face(rig.Head); if (spotOn != best || spotUp != best.Weak) { spotOn = best; spotUp = best.Weak; spotBorn = Time.time; } if (spotOre != best.Ore) { spotOre = best.Ore; Color c = Color.Lerp(Palette.Hex(Wares.Ores[spotOre].tint).linear * 1.6f, new Color(1, 0.85f, 0.45f), 0.45f); c.a = 1; var all = new Color[spotMesh.vertexCount]; for (int i = 0; i < all.Length; i++) { all[i] = c * (i < 4 ? 0.9f : 1.5f); all[i].a = i < 4 ? 0.55f : 0.95f; } spotMesh.colors = all; }
            float age = Time.time - spotBorn, k = Mathf.Min(1, age * 7); k = 1 + 1.4f * (1 - k) * (1 - k) + 0.10f * Mathf.Sin(Time.time * 6.5f); spot.SetPositionAndRotation(best.WeakSpot, Quaternion.LookRotation(best.WeakSpot - rig.Head) * Quaternion.Euler(0, 0, spotUp * 40 + Time.time * 22)); spot.localScale = Vector3.one * k; spotLook.enabled = true;
        }
        private float spotBorn;
        private void Mark()
        {
            var g = new GameObject("Weak Spot", typeof(MeshFilter), typeof(MeshRenderer)); spot = g.transform; spotLook = g.GetComponent<MeshRenderer>(); spotLook.sharedMaterial = glow; spotLook.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; spotLook.receiveShadows = false; spotMesh = new Mesh { name = "Weak Spot" }; var v = new System.Collections.Generic.List<Vector3>(); var u = new System.Collections.Generic.List<Vector2>(); var t = new System.Collections.Generic.List<int>();
            for (int i = 0; i < 4; i++) { float x = i % 2, y = i / 2; v.Add(new Vector3(x - 0.5f, y - 0.5f, 0) * 0.26f); u.Add(new Vector2(x, y)); } t.AddRange(new[] { 0, 2, 1, 1, 2, 3 });
            for (int i = 0; i < 9; i++)
            {
                float a = i * 0.698f + 0.13f * (i % 3), l = 0.050f + 0.026f * (i * 5 % 4), w = 0.0065f; Vector3 d = new Vector3(Mathf.Cos(a), Mathf.Sin(a)), s = new Vector3(-d.y, d.x) * w; int o = v.Count; v.Add(d * 0.012f - s); v.Add(d * 0.012f + s); v.Add(d * l * 0.6f + s * 1.3f + s * (i % 2 * 2 - 1)); v.Add(d * l + s * (i % 2 * 2 - 1) * 2); for (int j = 0; j < 4; j++) u.Add(new Vector2(0.5f, 0.5f)); t.AddRange(new[] { o, o + 1, o + 2, o, o + 2, o + 3 });
            }
            spotMesh.SetVertices(v); spotMesh.SetUVs(0, u); spotMesh.SetTriangles(t, 0); spotMesh.RecalculateBounds(); g.GetComponent<MeshFilter>().sharedMesh = spotMesh; spotOre = -1;
        }

        // ---- a lump flies from the rock into the backpack
        private void Send(OreNode n, int lump, Vector3 p)
        {
            if (!n) return; Flying f = flying[nextFlying] ??= new Flying(); nextFlying = (nextFlying + 1) % flying.Length; if (!f.at) { var g = new GameObject("Flying Lump", typeof(MeshFilter), typeof(MeshRenderer)); f.at = g.transform; f.shape = g.GetComponent<MeshFilter>(); f.look = g.GetComponent<MeshRenderer>(); f.look.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
            f.shape.sharedMesh = n.lumps[lump]; f.look.sharedMaterial = n.look.sharedMaterial; f.from = p; f.born = Time.time; f.look.enabled = true; f.at.position = p;
        }
        private void Fly()
        {
            foreach (Flying f in flying)
            {
                if (f == null || f.born < 0) continue; float k = (Time.time - f.born) / 0.42f; if (k >= 1) { f.born = -9; f.look.enabled = false; continue; } Vector3 to = rig.Head + Vector3.down * 0.25f - rig.Forward * 0.10f; float e = k * k * (3 - 2 * k); f.at.SetPositionAndRotation(Vector3.Lerp(f.from, to, e) + Vector3.up * (0.35f * Mathf.Sin(k * Mathf.PI)), Quaternion.Euler(k * 520, k * 310, 0)); f.at.localScale = Vector3.one * (1.15f - 0.65f * k);
            }
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Clear() { Instance = null; told2 = false; }
    }
}
