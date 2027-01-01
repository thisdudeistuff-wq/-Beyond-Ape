using System.Collections.Generic;
using BeyondApe.Core;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>A machine of the mine: one at its mouth and one down in the Great Cavern. Pull the lever, and what is in your backpack goes in at the top and comes out as amber.</summary>
    public sealed class Crusher : MonoBehaviour
    {
        private static readonly List<Crusher> all = new List<Crusher>();
        /// <summary>The one nearest to a place, or null where there is none.</summary>
        public static Crusher By(Vector3 p) { Crusher c = null; float best = float.MaxValue; foreach (Crusher o in all) { float d = (o.transform.position - p).sqrMagnitude; if (d < best) { best = d; c = o; } } return c; }
        /// <summary>The one nearest to me.</summary>
        public static Crusher Instance => all.Count == 0 ? null : By(PlayerRig.Instance ? PlayerRig.Instance.Head : all[0].transform.position);
        public HandSpot spot; public Transform lever; [Tooltip("Two toothed rolls that turn against each other.")] public Transform[] rolls = new Transform[2]; public Transform body, mouth, tray; public Renderer window; public Light glow; [Tooltip("Lumps that ride up and fall in: each ore small, medium and large, and a material for every ore.")] public Mesh[] lumps = new Mesh[0]; public Material[] ores = new Material[0]; [Tooltip("The heap that grows in the tray.")] public Transform heap;
        private const float Takes = 4.6f; private float until, pulled, mineAt = -1, spin, fed, puff, piled; private int[] mine; private bool poor; private Loop hum; private Vector3 home; private Quaternion up; private Material lit; private static readonly int Emit = Shader.PropertyToID("_EmissionColor"); private Color hot;
        public bool Working => Time.time < until;
        /// <summary>How far my own load is, from 0 to 1, or -1 when none of mine is in it.</summary>
        public float Mine => mineAt < 0 ? -1 : Mathf.Clamp01(1 - (mineAt - Time.time) / Takes);

        private void Awake() { all.Add(this); lit = window.material; home = body.localPosition; up = lever.localRotation; spot.Gripped = Pull; spot.Prompt = () => mine != null ? "" : Bank.Account.Load == 0 ? "Bring ore from the mine" : $"Pull to crush {Bank.Account.Load} lumps"; hot = lit.GetColor(Emit); heap.localScale = Vector3.zero; }
        private void OnEnable() => Commons.Crushing += Fed;
        private void OnDisable() { Commons.Crushing -= Fed; hum?.Stop(); hum = null; }
        private void OnDestroy() { all.Remove(this); if (lit) Destroy(lit); }

        private void Pull(int h)
        {
            pulled = Time.time; PlayerRig.Instance.Buzz(h, 0.8f, 0.07f); Sound.Play("lever", spot.At, 0.9f, 0.9f, 1.8f, 24); Account a = Bank.Account; if (mine != null) return; if (a.Load == 0) { App.Say("Your backpack is empty. Break some ore first.", Tone.Dim); return; }
            mine = (int[])a.ore.Clone(); mineAt = Time.time + Takes; Fed(-1, a.Load); if (Commons.Instance) Commons.Instance.Crush(a.Load);
        }
        /// <summary>Somebody pulled a lever. Everybody hears about it, and the machine they stand at starts. My own has already started.</summary>
        private void Fed(int seat, int lumps)
        {
            if (seat >= 0) { NetPlayer n = NetPlayer.BySeat(seat); if (!n || n == NetPlayer.Mine || By(n.Latest.head) != this) return; }
            until = Mathf.Max(until, Time.time + Takes); fed = Time.time; poor = false; puff = 0; Sound.Play("crush_start", mouth.position, 0.9f, 1, 2.5f, 36); for (int i = 0; i < Mathf.Min(6, lumps); i++) { int k = Kind(i); Splinters.Throw(this.lumps[k], ores[Wares.OreOf(k)], mouth.position + Vector3.up * (0.15f + 0.12f * i), Vector3.right * 0.25f, Vector3.forward * 0.15f, Vector3.down * 0.5f, 1); }
        }
        /// <summary>Something that was called up from the Mods page fell in. It is crushed like anything else, but no amber comes out.</summary>
        public void Swallow(ItemKind kind, int which)
        {
            if (!Working) { until = Time.time + 1.8f; poor = true; } puff = 0; Sound.Play("crush_start", mouth.position, 0.8f, 1.1f, 2.5f, 32); if (kind == ItemKind.Bag) { if (Effects.Instance) Effects.Instance.Dust(mouth.position, Vector3.up, 8, Effects.DustOf(Surface.Concrete)); return; }
            which = Mathf.Clamp(which, 0, lumps.Length - 1); Splinters.Throw(lumps[Wares.Lump(Wares.OreOf(which), 0)], ores[Wares.OreOf(which)], mouth.position + Vector3.up * 0.1f, Vector3.right * 0.2f, Vector3.forward * 0.12f, Vector3.up * 1.6f, 3 + 2 * Wares.SizeOf(which)); if (Effects.Instance) Effects.Instance.Sparkle(mouth.position + Vector3.up * 0.2f, Palette.Hex(Wares.Ores[Wares.OreOf(which)].tint).linear * 2, 12);
        }
        private int Kind(int i) { if (mine != null) for (int k = 0, n = 0; k < mine.Length; k++) if ((n += mine[k]) > i) return Mathf.Min(k, lumps.Length - 1); return Wares.Lump(i % 3, 0); }

        private void Update()
        {
            float dt = Time.deltaTime, t = Time.time; bool on = Working; spin = Mathf.MoveTowards(spin, on ? 1 : 0, dt * (on ? 2.2f : 0.7f)); if (spin > 0) { rolls[0].Rotate(Vector3.right, spin * 260 * dt, Space.Self); rolls[1].Rotate(Vector3.right, -spin * 260 * dt, Space.Self); body.localPosition = home + new Vector3(Mathf.Sin(t * 67), Mathf.Sin(t * 91), 0) * (0.0045f * spin); }
            float q = t - pulled; lever.localRotation = up * Quaternion.Euler(-62 * (q < 0.18f ? q / 0.18f : Mathf.Clamp01(1 - (q - 0.35f) * 1.8f)), 0, 0); lit.SetColor(Emit, hot * (0.25f + spin * (1.5f + 0.5f * Mathf.Sin(t * 23)))); if (glow) glow.intensity = 0.6f + spin * 3.2f;
            if (spin > 0.02f) { hum ??= Sound.Loop("crush_loop", rolls[0].position, 0, 2.2f, 30, 0.5f); if (hum != null) { hum.gain = spin * 0.85f; hum.rate = 0.75f + 0.25f * spin; } } else if (hum != null) { hum.Stop(); hum = null; }
            if (on && Effects.Instance && (puff -= dt) < 0) { puff = 0.16f; Effects.Instance.Sparks(rolls[0].position + Vector3.right * Random.Range(-0.4f, 0.4f), 2); Effects.Instance.Dust(mouth.position, Vector3.up, 2.4f, Effects.DustOf(Surface.Concrete)); }
            piled = Mathf.MoveTowards(piled, poor ? 0 : on ? Mathf.Clamp01((t - fed) / Takes) : Mathf.Max(0, 1 - (t - until - 2) * 0.5f) * Mathf.Min(1, piled), dt * 0.9f); heap.localScale = Vector3.one * piled; if (mineAt > 0 && t >= mineAt) Paid();
        }
        private void Paid()
        {
            int[] ore = mine; mine = null; mineAt = -1; Ledger.Worth(ore, out int amber, out int xp); int was = Bank.Account.Level; if (!Bank.Ask(Ask.Sell, out string why, null, 0, ore)) { App.Say(why, Tone.Bad); return; }
            Sound.Play("crush_done", tray.position, 1, 1, 2, 30); Sound.Ui("amber_pour", 0.8f); App.Cheer($"+{amber} amber   +{xp} XP", tray.position + Vector3.up * 0.55f, Tone.Good); if (Effects.Instance) Effects.Instance.Sparkle(tray.position + Vector3.up * 0.1f, new Color(1.6f, 0.8f, 0.2f), 26); int now = Bank.Account.Level; if (now <= was) return; App.Title("Level " + now, Profile.Unlocked() is string s ? s + " unlocked" : News(was, now)); Sound.Ui("level_up");
        }
        /// <summary>What a new level lets somebody buy.</summary>
        private static string News(int was, int now)
        {
            foreach (Gallery g in Wares.Galleries) if (g.level > was && g.level <= now) return $"You can open {g.name} now"; foreach (Pick p in Wares.Picks) if (p.level > was && p.level <= now) return $"The Outfitter will sell you the {p.name}"; foreach (Pack p in Wares.Packs) if (p.level > was && p.level <= now) return $"The Outfitter will sell you the {p.name}"; return Profile.NextBeast();
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Clear() => all.Clear();
    }
}
