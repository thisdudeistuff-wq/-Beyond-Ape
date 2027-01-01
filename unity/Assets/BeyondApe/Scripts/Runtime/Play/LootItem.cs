using BeyondApe.Core;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>A lump of ore or a backpack that somebody called up from the Mods page. It moves like a toy, and a backpack that is let go of behind the shoulder is put on.</summary>
    [DefaultExecutionOrder(25)]
    public sealed class LootItem : ToyItem
    {
        [Tooltip("Only for ore: what it looks like, with a material for every ore.")] public Renderer ore; public Material[] ores = new Material[0]; [Tooltip("Only for backpacks: the sack, and the frame around the bigger ones.")] public Transform sack; public Renderer cloth; public GameObject frame;
        private static readonly int Glow = Shader.PropertyToID("_EmissionColor");
        private int dressed = -1; private bool fits;

        protected override int Look(ItemNet n) => Mathf.Min(n.whose, looks.Length - 1);
        protected override float Raise => kind != ItemKind.Bag ? looks[Look(Net)].bounds.extents.y - 0.10f : (Net.whose >= 2 ? 0.25f : 0.18f) * (0.80f + 0.11f * Net.whose) - 0.18f;
        protected override bool Playful => Commons.Instance && NetPlayer.Mine && !NetPlayer.Mine.Row.Shows && NetPlayer.Mine.Row.status is Status.Lobby or Status.Ready or Status.Alive;
        public override void AskTake(int hand, int part) { if (Commons.Instance) Commons.Instance.Lift(Net.id, hand); }
        public override void AskDrop(Vector3 at, Vector3 vel) { if (Commons.Instance) Commons.Instance.Toss(Net.id, at, vel); }
        public override void AskShove(Vector3 at, Vector3 vel) { if (Commons.Instance) Commons.Instance.Shove(Net.id, at, vel); }

        public override void Apply(ItemNet n, bool first = false)
        {
            bool pops = n.state == ItemState.Air && (first || Net.state == ItemState.Used); if (pops) transform.position = n.from; if (dressed != n.whose) Dress(n.whose); base.Apply(n, first); if (!pops) return;
            Sound.Play("popin", n.from, 0.6f, kind == ItemKind.Bag ? 0.9f : 1.15f, 1.6f, 20); if (!Effects.Instance) return; Effects.Instance.Smoke(n.from, 6, 0.8f); if (kind == ItemKind.Lump) Effects.Instance.Sparkle(n.from, Palette.Hex(Wares.Ores[Wares.OreOf(n.whose)].tint).linear * 2, 10);
        }
        private void Dress(int which)
        {
            dressed = which; if (kind == ItemKind.Bag) { prompt = Wares.Packs[which].name + (PlayerRig.Instance && PlayerRig.Instance.InHeadset ? "\nLet go behind your shoulder to wear it" : ""); Pickaxe.Sew(sack, cloth, frame, which); return; }
            Ore o = Wares.Ores[Wares.OreOf(which)]; prompt = Wares.LumpName(which); ore.sharedMaterial = ores[Wares.OreOf(which)]; lighting.Take(ore); ore.sharedMaterial.SetColor(Glow, Palette.Hex(o.tint).linear * o.glow);
        }

        protected override void Follow(PlayerRig p, float dt)
        {
            base.Follow(p, dt); bool now = kind == ItemKind.Bag && Mine >= 0 && Behind(p, Mine); if (now && !fits) p.Buzz(Mine, 0.9f, 0.06f); fits = now;
        }
        /// <summary>Is this hand at the shoulder, where a backpack goes?</summary>
        private static bool Behind(PlayerRig p, int hand)
        {
            if (!p.InHeadset) return false; Vector3 d = Quaternion.Inverse(Quaternion.Euler(0, p.Heading * Mathf.Rad2Deg, 0)) * (p.hands[hand] - p.Head) / p.Size; return d.z < 0.02f && d.y > -0.45f && d.magnitude < 0.62f && (p.handVel[hand] - p.Velocity).magnitude < 3.5f;
        }
        public override bool Stow(int hand)
        {
            if (kind != ItemKind.Bag || !Commons.Instance || !Behind(PlayerRig.Instance, hand)) return false; Release(transform.position, Vector3.zero); Commons.Instance.Wear(Net.id); return true;
        }
    }
}
