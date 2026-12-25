using BeyondApe.Core;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>
    /// What a hit looks, sounds and feels like. The host says who was hit, where, and how much is left of them; whoever did the hitting sees it at once.
    /// Where it lands makes a difference: a head snaps back and rings, an arm goes numb, a hit at the hips spins somebody round.
    /// </summary>
    public static class Blows
    {
        private const int Seats = Catalog.MaxPlayers + 2; private static readonly float[] left = new float[Seats], hurtAt = new float[Seats], mineAt = new float[Seats], hitAt = new float[Seats]; private static readonly Vector3[] ways = new Vector3[Seats]; private static bool Soft => Settings.Data.softScares;
        private static bool In(int seat) => seat > 0 && seat < Seats; private static bool Me(int seat) => RoomState.Instance && RoomState.Instance.MySeat == seat;

        /// <summary>From 0 to 1. The host only says so when it changes for the worse; getting better follows the same rule everywhere.</summary>
        public static float Health(int seat) => In(seat) ? Mathf.Min(Game.Whole, left[seat] + Mathf.Max(0, Time.time - hurtAt[seat] - Game.HealsAfter) * Game.Heals) / Game.Whole : 1;
        public static void Set(int seat, int health) { if (!In(seat)) return; if (health < Health(seat) * Game.Whole - 0.6f) hurtAt[seat] = Time.time; else hurtAt[seat] = Mathf.Max(hurtAt[seat], Time.time - Game.HealsAfter); left[seat] = health; }
        public static void Clear() { for (int i = 0; i < Seats; i++) { left[i] = Game.Whole; hurtAt[i] = mineAt[i] = hitAt[i] = -99; } }
        /// <summary>Which way the last hit was going, if it was only just now.</summary>
        public static bool Recent(int seat, out Vector3 way) { way = In(seat) ? ways[seat] : default; return In(seat) && Time.time - hitAt[seat] < 0.35f; }

        /// <summary>This player hit somebody. Nobody waits for the host to feel their own fist.</summary>
        public static void Mine(int seat, Blow k, Grip g, Vector3 at, Vector3 way) { if (In(seat)) mineAt[seat] = Time.time; Show(seat, k, g, at, way, true); }
        /// <summary>The host says it happened.</summary>
        public static void Struck(int by, int seat, Blow k, Grip g, Vector3 at, Vector3 way, int health)
        {
            bool lost = In(seat) && health < Mathf.CeilToInt(Health(seat) * Game.Whole); Set(seat, health); if (In(seat)) { ways[seat] = way; hitAt[seat] = Time.time; } bool done = Me(by) && In(seat) && Time.time - mineAt[seat] < 0.8f; if (!done) Show(seat, k, g, at, way, false); if (by > 0) NetPlayer.BySeat(by)?.Work(k == Blow.Shove ? 0.4f : 1);
            if ((k == Blow.Blade || k == Blow.Stab) && NetPlayer.BySeat(by) is NetPlayer b && b.Big && b.body.TryGetComponent(out Blade steel) && !Soft) steel.Wet(k == Blow.Stab ? 0.7f : 0.45f); if (Me(seat)) Felt(k, g, way, health, lost);
        }

        private static void Show(int seat, Blow k, Grip g, Vector3 at, Vector3 way, bool mine)
        {
            Region r = Regions.Of(g); float hard = Mathf.Clamp01(way.magnitude / 7); Vector3 dir = way.sqrMagnitude > 0.01f ? way.normalized : Vector3.forward; NetPlayer v = NetPlayer.BySeat(seat); Effects fx = Effects.Instance; Blood b = Soft ? null : Blood.Instance; float gain = Soft ? 0.5f : 1, rate = 0.95f + Random.value * 0.1f; bool head = r == Region.Head;
            if (v && v.ape && v.Seen) v.ape.Flinch(r, dir * (k == Blow.Shove ? 0.5f : k == Blow.Blade ? 0.75f : 0.6f + 0.6f * hard)); if (v && !Soft && k != Blow.Shove) v.ape.gore = Vector4.Min(Vector4.one, v.ape.gore + (head ? new Vector4(0, 0.55f, 0.12f, 0.05f) : r is Region.LeftArm or Region.RightArm ? new Vector4(0.45f, 0, 0.08f, 0.06f) : new Vector4(0.05f, 0, 0.5f, 0.10f)) * (k == Blow.Blade ? 1 : 0.5f)); switch (k)
            {
                case Blow.Fist: Sound.Play(head ? "punch_head" : "punch" + Random.Range(0, 2), at, (0.7f + 0.3f * hard) * gain, rate, 2, 40); fx?.Flesh(at, dir, 0.5f + 0.5f * hard); if (b) { b.Burst(at, dir * (1 + hard) + Vector3.up * 0.4f, head ? 12 : 6, 0.9f + 0.6f * hard); b.Splash(at, dir, head ? 3 : 1, 0.6f + 0.4f * hard); } break;
                case Blow.Shove: Sound.Play("shove", at, 0.75f * gain, rate, 1.6f, 24); fx?.Flesh(at, dir, 0.25f); break;
                case Blow.Blade:
                    Sound.Play("cut" + Random.Range(0, 2), at, gain, rate, 2, 38); fx?.Flesh(at, dir, 0.6f); if (b) { b.Burst(at, dir * 1.8f + Vector3.up * 0.5f, 16, 1.3f); Vector3 side = Vector3.Cross(dir, Vector3.up); for (int i = -2; i <= 2; i++) b.Splash(at, dir + side * (i * 0.12f) + Vector3.up * (0.12f * (2 - Mathf.Abs(i))), 1, 0.8f); }
                    break;
                case Blow.Slam: Sound.Play("slam_body", at, gain, rate, 2.4f, 48); Vector3 n = way.sqrMagnitude > 0.01f ? dir : Vector3.up; fx?.Impact(at, n, Footfall.Under(at + n * 0.3f, at - n * 0.1f), 0.6f + 0.4f * hard); if (b) { b.Splash(at + n * 0.2f, -n, 3 + (int)(5 * hard), 0.8f + 0.6f * hard); b.Burst(at + n * 0.1f, n * 1.3f, 10, 1.6f); } break;
                case Blow.Hook: if (b) { b.Burst(at, -dir * 1.2f + Vector3.up * 0.3f, 10, 0.8f); b.Splash(at, dir, 2, 0.7f); } break;
                case Blow.Stab:
                {
                    // In at one side, and out at the other. Every later beat on the blade only pushes a little more out of both.
                    ApeBody y = v ? v.ape : null; Vector3 i0 = at - dir * 0.09f, o0 = at + dir * 0.16f; bool first = !Takedowns.Steel(g); if (!first && y) { Vector3 f = y.chest.rotation * Vector3.forward; o0 = y.Point(new Vector3(0, -0.24f, 0.05f), y.chest.position, y.chest.rotation); i0 = y.Point(new Vector3(0, -0.24f, -0.19f), y.chest.position, y.chest.rotation); dir = f; }
                    if (!first) { Sound.Play("squish" + Random.Range(0, 3), at, 0.55f * gain, 0.8f + Random.value * 0.15f, 1, 14); if (b) { b.Burst(o0, dir * (0.9f * Gore.Force), 5, 0.5f); b.Burst(i0, dir * (-0.7f * Gore.Force), 4, 0.5f); } break; }
                    Sound.Play("stab", at, gain, rate, 2, 40); fx?.Flesh(at, dir, 0.7f); if (y && !Soft) { y.Run(y.chest.rotation * Vector3.forward); y.gore = Vector4.Min(Vector4.one, y.gore + new Vector4(0, 0, 0.35f, 0)); } if (b) { b.Burst(o0, dir * (3.1f * Gore.Force) + Vector3.up * 0.5f, 20, 0.7f); b.Burst(i0, dir * -1.1f, 7, 0.8f); b.Splash(o0, dir + Vector3.down * 0.2f, 4, 0.9f); } break;
                }
            }
            if (k == Blow.Blade && v && v.ape && v.Seen && !Soft) v.ape.Gash(at, -dir, dir, 0.9f + 0.7f * hard);
            if (!mine && (PlayerRig.Instance.Head - at).sqrMagnitude < 9 && !Me(seat)) PlayerRig.Instance.Buzz(0.3f * hard + 0.1f, 0.05f);
        }

        /// <summary>It was this player who was hit.</summary>
        private static void Felt(Blow k, Grip g, Vector3 way, int health, bool lost)
        {
            PlayerRig rig = PlayerRig.Instance; Region r = Regions.Of(g); bool free = !rig.held; float hard = Mathf.Clamp01(way.magnitude / 7); rig.hurt = Mathf.Max(rig.hurt, k == Blow.Shove ? 0.25f : r == Region.Head ? 1 : 0.7f); if (!Soft && k != Blow.Shove) { rig.Jolt(way.normalized * (r == Region.Head ? 1.6f : 1)); if (Gore.OnView) rig.spatter = Mathf.Max(rig.spatter, r == Region.Head || k == Blow.Slam ? 0.6f : 0.25f); }
            // Two hands feel a blow to the body. A blow to an arm is felt in that arm, and that hand is no use for a moment.
            if (r == Region.LeftArm || r == Region.RightArm) { int i = r == Region.LeftArm ? 0 : 1; rig.Buzz(i, 1, 0.35f); if (free && k != Blow.Shove) rig.numb[i] = 0.7f; } else rig.Buzz(1, r == Region.Head ? 0.3f : 0.18f);
            if (r == Region.Head && k != Blow.Shove) { rig.ringing = Mathf.Max(rig.ringing, 0.6f + 0.6f * hard); Sound.Ui("ringing", Soft ? 0.2f : 0.55f); } if (free && k != Blow.Hook && k != Blow.Stab) { Vector3 v = way + Vector3.up * (k == Blow.Shove ? 1.2f : 1.5f + (r is Region.LeftLeg or Region.RightLeg ? 1.1f : 0)); rig.Throw(v); rig.dazed = Mathf.Max(rig.dazed, k == Blow.Shove ? 0.12f : r == Region.Head ? 0.5f : 0.28f); }
            if (lost && health > 0 && health <= 35 && Time.time > lowAt) { lowAt = Time.time + 12; App.Say("You are badly hurt. Stay out of sight until it passes.", Tone.Bad); }
        }
        private static float lowAt;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Fresh() { Clear(); lowAt = 0; }
    }
}
