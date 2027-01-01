using BeyondApe.Core;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>One of the six pickaxes on the wall of the Outfitter. Touch it to see it on the screen.</summary>
    public sealed class PickStand : MonoBehaviour
    {
        public int slot; public Transform tool; public Renderer head, handle; public MeshFilter shape; public Mesh[] heads = new Mesh[6]; public HandSpot spot; public ProbeLit lighting; public GameObject chain; private bool begun, shown; private Vector3 home;
        private void Awake() { home = tool.localPosition; shape.sharedMesh = heads[Mathf.Clamp(slot, 0, heads.Length - 1)]; spot.Touched = (h, _) => { PlayerRig.Instance.Buzz(h, 0.5f, 0.04f); Sound.Ui("ui_click", 0.6f); if (OutfitScreen.Instance) OutfitScreen.Instance.Turn(0, slot); }; spot.Prompt = () => { Pick p = Wares.Picks[slot]; Account a = Bank.Account; return a.pick == slot ? $"{p.name}: yours" : a.pick > slot ? p.name : a.Level < p.level ? $"{p.name}: level {p.level}" : $"{p.name}: {p.price} amber"; }; }
        private void OnEnable() { Bank.Changed += Look; if (begun) Look(); }
        private void OnDisable() => Bank.Changed -= Look;
        private void Start() { begun = true; Look(); }
        private void Look() { Account a = Bank.Account; Pickaxe.Paint(head, handle, Wares.Picks[slot], slot == a.pick ? Wares.FindFinish(a.finish) : null); bool shut = slot > a.pick; if (!shut && chain.activeSelf && shown) { Sound.Play("gate_up", transform.position, 0.45f, 1.5f, 1.2f, 14); if (Effects.Instance) Effects.Instance.Sparks(transform.position - transform.forward * 0.15f, 12); } chain.SetActive(shut); shown = true; }
        /// <summary>What the lock asks for.</summary>
        public string Needs(out bool can) { Pick p = Wares.Picks[slot]; Account a = Bank.Account; can = a.pick == slot - 1 && a.Level >= p.level && a.amber >= p.price; return a.Level < p.level ? $"Level {p.level} and {p.price} amber" : a.pick < slot - 1 ? "Get the one before it first" : can ? $"Yours for {p.price} amber" : $"{p.price} amber"; }
        private void Update() { if (!PlayerRig.Instance) return; bool mine = Bank.Account.pick == slot; tool.localPosition = home + Vector3.back * (mine ? 0.05f + 0.012f * Mathf.Sin(Time.time * 1.6f) : 0); }
    }
}
