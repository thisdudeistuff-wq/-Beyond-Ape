using BeyondApe.Core;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>A pickaxe and a backpack for ore, as everybody sees them: on the back while their owner is in the mine, and the pickaxe in a hand while it is used. A backpack from the Mods page is worn all over the lobby and the sandbox.</summary>
    [DefaultExecutionOrder(22)]
    public sealed class Pickaxe : MonoBehaviour
    {
        public ApeBody body; public NetPlayer owner; [Tooltip("The whole tool: its handle along up, its point forward, the hand at zero.")] public Transform tool; [Tooltip("Where it hangs on the back.")] public Transform rest;
        public Renderer head, handle; [Tooltip("Classic, heavy, crystal: one for every two pickaxes.")] public Mesh[] heads = new Mesh[3]; public MeshFilter shape; [Tooltip("The sack, and the frame around the bigger ones.")] public Transform sack; public Renderer cloth; public GameObject frame; public ProbeLit lighting;
        /// <summary>From the middle of the fist to the neck and to the point, for a body the size of an ape.</summary>
        private static readonly Vector3 Neck = new Vector3(0, 0.62f, 0), Point = new Vector3(0, 0.60f, 0.34f); private static readonly Quaternion Lean = new Quaternion(0.15016f, 0, 0, 0.98866f);
        private static readonly int Base = Shader.PropertyToID("_BaseColor"), Glow = Shader.PropertyToID("_EmissionColor"); private static readonly uint[] Cloth = { 0x8a7350, 0x6f7a46, 0x4a6680, 0x7a4650, 0x45484e };
        private int shownPick = -1, shownPaint = -1, shownPack = -1, hand = -1, had; private float held, struck = -9; private bool near, bag; private int lent = -1; private Color heat;

        /// <summary>How the tool lies in a hand. The handle leans a little forward, as it does in a real fist.</summary>
        public static Quaternion Held(Quaternion rot) => rot * Lean;
        public static void Ends(Vector3 hand, Quaternion rot, float size, out Vector3 neck, out Vector3 point) { Quaternion q = Held(rot); neck = hand + q * Neck * size; point = hand + q * Point * size; }

        private void OnEnable() { Commons.Struck += Struck; hand = -1; held = 0; Show(false, false); }
        private void OnDisable() => Commons.Struck -= Struck;
        private void Struck(int vein, Knock what, int seat, Vector3 at) { if (owner && seat == owner.Seat) struck = Time.time; }
        private void Show(bool on, bool worn) { near = on; bag = worn; tool.gameObject.SetActive(on); sack.gameObject.SetActive(worn); body.Laden = worn; }

        private void LateUpdate()
        {
            if (!owner) return; // what only looks like a player has nothing on its back
            PlayerRow r = owner.Row; bool on = body.Shown && Miner.Inside(body.headPos), worn = on || body.Shown && r.Lent > 0 && !r.beast && Mods.Place; if (on != near || worn != bag) Show(on, worn); if (r.Lent != lent) { if (lent >= 0 && r.Lent > 0 && worn) { Sound.Play("pick_out", sack.position, 0.6f, 0.85f, 1.2f, 14); if (owner.Local) App.Say($"{Wares.Packs[r.Bag].name}: {Wares.Packs[r.Bag].holds} lumps fit in", Tone.Good); } lent = r.Lent; } if (!worn) { hand = -1; held = 0; return; }
            if (r.pick != shownPick || r.paint != shownPaint || r.Bag != shownPack) Dress(r); if (!on) { hand = -1; held = 0; return; }
            float dt = PlayerRig.Tick; int h = (body.flags & PoseFlags.ArmL) != 0 ? 0 : (body.flags & PoseFlags.ArmR) != 0 ? 1 : -1; if (h != hand) { if (h >= 0) had = h; if (h >= 0 && !owner.Local) Sound.Play("pick_out", tool.position, 0.45f, 1, 1, 10); hand = h; }
            held = Mathf.MoveTowards(held, h >= 0 ? 1 : 0, dt * 8); float k = held * held * (3 - 2 * held); Vector3 at = rest.position; Quaternion turn = rest.rotation; if (k > 0) { Quaternion q = Held(body.handRots[had]); if ((body.flags & PoseFlags.Desk) != 0) q *= Quaternion.Euler(-Swing(), 0, 0); at = Vector3.Lerp(at, body.hands[had], k); turn = Quaternion.Slerp(turn, q, k); } tool.SetPositionAndRotation(at, turn);
        }
        /// <summary>A keyboard cannot swing an arm, so the pickaxe does it: back up after a blow, and down again for the next.</summary>
        private float Swing() { float t = Time.time - Mathf.Max(struck, owner.Local && Miner.Instance ? Miner.Instance.Chop : -9), gap = Wares.Picks[Mathf.Clamp(shownPick, 0, Wares.Picks.Length - 1)].gap; return t > gap * 1.6f ? 18 : 72 * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / gap)); }

        private void Dress(PlayerRow r)
        {
            shownPick = r.pick; shownPaint = r.paint; shownPack = r.Bag; Pick p = Wares.Picks[Mathf.Clamp(r.pick, 0, Wares.Picks.Length - 1)]; Finish f = r.paint > 0 && r.paint <= Wares.Finishes.Length ? Wares.Finishes[r.paint - 1] : null; Paint(head, handle, p, f); shape.sharedMesh = heads[Mathf.Clamp(r.pick / 2, 0, 2)]; Sew(sack, cloth, frame, shownPack);
        }
        /// <summary>Make a sack look like one of the five backpacks, on a back or lying about.</summary>
        public static void Sew(Transform sack, Renderer cloth, GameObject frame, int pack)
        {
            pack = Mathf.Clamp(pack, 0, Cloth.Length - 1); foreach (Material m in cloth.sharedMaterials) m.SetColor(Base, Palette.Hex(Cloth[pack])); float s = 0.80f + 0.11f * pack; sack.localScale = new Vector3(s, s, 0.85f + 0.08f * pack); frame.SetActive(pack >= 2);
        }
        /// <summary>Colour a pickaxe, here or on a shelf. Every renderer has to have a material of its own by now.</summary>
        public static void Paint(Renderer head, Renderer handle, Pick p, Finish f)
        {
            Color a = Palette.Hex(f?.head ?? p.head), b = Palette.Hex(f?.trim ?? p.trim); a = Color.Lerp(a, Color.white, 0.12f) * 1.25f; a.a = 1; b *= 1.25f; b.a = 1; float g = f?.glow ?? (p.level >= 20 ? 0.8f : p.level >= 14 ? 0.18f : 0); foreach (Material m in head.sharedMaterials) { m.SetColor(Base, a); m.SetColor(Glow, Palette.Hex(f?.head ?? p.head).linear * g); } foreach (Material m in handle.sharedMaterials) m.SetColor(Base, b);
        }
    }
}
