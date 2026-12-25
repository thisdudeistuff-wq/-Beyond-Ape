using System;
using System.Collections.Generic;
using UnityEngine;

namespace BeyondApe.Core
{
    /// <summary>What a monster hits somebody with.</summary>
    public enum Blow : byte { Fist, Shove, Blade, Slam, Stab }
    /// <summary>The parts of a body that everything a monster does is sorted into. Apes have no legs, so the two sides of the hips stand in for them.</summary>
    public enum Region : byte { Head, Torso, LeftArm, RightArm, LeftLeg, RightLeg }
    /// <summary>What a monster kills with.</summary>
    public enum Arms : byte { Fists, Blade }

    public static class Regions
    {
        public static Region Of(Grip g) => g switch { Grip.Head => Region.Head, Grip.ArmL => Region.LeftArm, Grip.ArmR => Region.RightArm, Grip.HipL => Region.LeftLeg, Grip.HipR => Region.RightLeg, _ => Region.Torso };
        /// <summary>How much worse a hit is here than on the chest. A blade does not need a second try at a neck.</summary>
        public static float Harm(Region r, Blow k) => r == Region.Head ? k == Blow.Blade ? 2.3f : 1.5f : r == Region.Torso ? 1 : k == Blow.Blade ? 0.9f : r == Region.LeftArm || r == Region.RightArm ? 0.7f : 0.8f;
        /// <summary>What to call it.</summary>
        public static string Name(Region r) => r switch { Region.Head => "head", Region.LeftArm => "left arm", Region.RightArm => "right arm", Region.LeftLeg => "left side", Region.RightLeg => "right side", _ => "body" };
    }

    public sealed partial class GamePlayer
    {
        /// <summary>From 100 to 0. It comes back by itself after a while without being hit.</summary>
        public float health = Game.Whole; internal float hurtAt = -99, struggle, slammedAt = -9, safeUntil, burnt; internal readonly float[] blowAt = new float[6]; internal readonly Vector3[] wriggled = new Vector3[2]; internal float bledAt;
    }

    /// <summary>Everything a monster does with its body: hitting, shoving, slamming, cutting and stabbing. The monster asks, the host checks that it could have, and everybody sees the same.</summary>
    public sealed partial class Game
    {
        public const float Whole = 100, Heals = 6, HealsAfter = 9;
        /// <summary>The slowest hand that still counts as a shove, as a punch, as a cut and as a slam.</summary>
        public const float ShoveFrom = 1.5f, PunchFrom = 2, CutFrom = 1.8f, SlamFrom = 2.6f, StabFrom = 1.3f, Through = 14, Fastest = 16;
        /// <summary>What a second on the end of a blade costs, and how often that is felt.</summary>
        public const float Bleeds = 9, Pulse = 0.7f;
        /// <summary>How long nobody can take hold of somebody who has just slipped away.</summary>
        public const float Slippery = 1.6f;

        /// <summary>A beast with its wits about it that is not finishing somebody right now. One hand may be full.</summary>
        private bool Swinging(int pid, out GamePlayer p) => players.TryGetValue(pid, out p) && p.beast && !p.masked && loose && p.status == PlayerState.Alive && !p.body.Stunned && p.body.state != MonsterState.Maul && p.body.state != MonsterState.Feed;
        private bool Hittable(GamePlayer p, int who, out GamePlayer q) => players.TryGetValue(who, out q) && !q.beast && !q.ghost && q.toss == null && (q.status == PlayerState.Alive || q.status == PlayerState.Held && q.heldBy == p.body);

        /// <summary>How much a hit takes, before anybody asks where it landed.</summary>
        public static float Force(BeastInfo f, Blow k, float speed)
        {
            switch (k)
            {
                case Blow.Fist: return f.punch * Mathf.Lerp(0.65f, 1.35f, Mathf.InverseLerp(PunchFrom, 7, speed)); case Blow.Blade: return f.edge * (Mathf.Lerp(0.6f, 1.3f, Mathf.InverseLerp(CutFrom, 7.5f, speed)) * Mathf.Lerp(0.2f, 1, Mathf.InverseLerp(CutFrom, 3.6f, speed)) + 1.25f * Mathf.InverseLerp(10, Through, speed)); /* a full swing goes right through, less leaves a wound, and steel that only brushes past a scratch */ case Blow.Stab: return f.edge * Mathf.Lerp(1, 1.5f, Mathf.InverseLerp(StabFrom, 5, speed));
                case Blow.Slam: return Mathf.Lerp(24, 62, Mathf.InverseLerp(SlamFrom, 7.5f, speed)) * Mathf.Lerp(1, f.throws, 0.6f); default: return 0;
            }
        }

        /// <summary>A fist, an open hand or a blade met somebody.</summary>
        /// <param name="g">Where on them.</param><param name="way">Which way the hand was going, and how fast.</param><param name="cut">For a blade: where it goes through them, and at which angle.</param>
        public bool Strike(int pid, int who, Blow k, Grip g, Vector3 way, Vector3 at, int hand = 1, ulong cut = 0)
        {
            bool stab = k == Blow.Stab; if (k > Blow.Blade && !stab || g == Grip.None || g > Grip.HipR || !Swinging(pid, out GamePlayer p) || !Hittable(p, who, out GamePlayer q)) return false; BeastInfo f = p.body.Info; bool steel = stab || k == Blow.Blade; if (steel ? f.arms != Arms.Blade || hand == 0 : hand != 0 && f.arms == Arms.Blade) return false; if (stab && (Takedowns.Steel(q.gripL) || Takedowns.Steel(q.gripR))) return false;
            float speed = Mathf.Min(way.magnitude, k == Blow.Blade ? Fastest : 9); if (speed < (k == Blow.Fist ? PunchFrom : k == Blow.Blade ? CutFrom : stab ? StabFrom : ShoveFrom) * 0.95f || Time < p.blowAt[(int)k]) return false;
            Vector3 a = p.prey.head, b = q.prey.head; float reach = f.size * (steel ? 1.35f : 0.85f) + 0.95f; if ((a - b).sqrMagnitude > reach * reach || !Nav.Sees(a, b)) return false; if (!Near(at, b, 1.6f)) at = b + Vector3.down * 0.3f;
            p.blowAt[(int)k] = Time + (k == Blow.Fist ? f.recover : k == Blow.Blade ? 0.32f : stab ? 0.6f : 0.55f) * (Has(SandFlag.Quick) ? 0.5f : 1); Region r = Regions.Of(g); Vector3 push = way.normalized; push.y = Mathf.Clamp(push.y, -0.3f, 0.45f);
            push = push.normalized * (f.knock * (k == Blow.Fist ? 1 : k == Blow.Shove ? 0.85f : 0.45f) * Mathf.Lerp(0.6f, 1.25f, Mathf.InverseLerp(ShoveFrom, 7, speed)) * (r == Region.Torso ? 1.15f : 1)); Hurt(q, p, k, g, Force(f, k, speed) * (k == Blow.Shove ? 0 : Regions.Harm(r, k)), at, stab ? way.normalized * speed : push, hand == 0 ? 0 : 1, k == Blow.Blade ? cut : 0, way.normalized * Mathf.Min(speed, 9)); if (stab) Skewer(p, q, g, hand == 0 ? 0 : 1); return true;
        }
        /// <summary>The blade went in and they are still alive: now they hang on it, until they are flung off, pulled off, or have bled out.</summary>
        private void Skewer(GamePlayer p, GamePlayer q, Grip g, int hand)
        {
            Grip s = g == Grip.Back ? Grip.SteelBack : Grip.Steel; if (q.status == PlayerState.Held && q.heldBy == p.body) { if (hand == 0) q.gripL = s; else q.gripR = s; q.end = Takedowns.From(q.gripL, q.gripR); host.Held(q.pid, p.body.id, q.gripL, q.gripR); return; }
            if (q.status != PlayerState.Alive || !p.body.Able || Time < q.safeUntil) return; foreach (GamePlayer o in players.Values) if (o.heldBy == p.body && o.status is PlayerState.Held or PlayerState.Dying) return; // its hands are full
            q.gripL = hand == 0 ? s : Grip.None; q.gripR = hand == 0 ? Grip.None : s; q.struggle = 0; q.bledAt = Time; for (int i = 0; i < 2; i++) q.wriggled[i] = q.hands[i] - q.prey.head; p.body.Take(q.prey);
        }

        /// <summary>Whoever it is holding was driven into the floor or a wall.</summary>
        public bool Slam(int pid, float speed, Vector3 at, Vector3 normal)
        {
            if (!players.TryGetValue(pid, out GamePlayer p) || !p.beast || p.body == null || speed < SlamFrom || Time < p.slammedAt + 0.45f) return false; GamePlayer q = null; foreach (GamePlayer v in players.Values) if (v.heldBy == p.body && v.status == PlayerState.Held) q = v; if (q == null || Time - q.heldAt < 0.25f) return false;
            normal = normal.sqrMagnitude > 0.5f ? normal.normalized : Vector3.up; if (!Near(at, p.prey.head, 1.5f * p.body.Size + 0.9f) || !Nav.world.Sweep(at + normal * 0.45f, 0.1f, normal * -1.1f, 0, out _)) return false; // there has to be something there
            p.slammedAt = Time; MakeNoise(at, 1, 0, NoiseKind.Machine); Rams(at, 0.36f, p); Hurt(q, p, Blow.Slam, q.gripR != Grip.None ? q.gripR : q.gripL, Force(p.body.Info, Blow.Slam, Mathf.Min(speed, 9)), at, normal * Mathf.Min(speed, 9)); return true;
        }

        /// <summary>The Skulk has one hand. Where the other should be there is a blade, and that takes hold of nothing.</summary>
        private static bool Bladed(GamePlayer p) => p.body != null && p.body.Info.arms == Arms.Blade;

        /// <summary>The one place anybody in a hunt loses health, and the one place it kills them.</summary>
        private void Hurt(GamePlayer q, GamePlayer by, Blow k, Grip g, float amount, Vector3 at, Vector3 way, int hand = 1, ulong cut = 0, Vector3 swing = default)
        {
            q.health = Mathf.Max(0, q.health - amount); if (amount > 0) q.hurtAt = Time; Region r = Regions.Of(g); if (q.status == PlayerState.Alive) q.shakenUntil = Mathf.Max(q.shakenUntil, Time + (k == Blow.Shove ? 0.35f : r == Region.Head ? 1.1f : 0.6f)); MakeNoise(at, 0.7f, 0, NoiseKind.Machine);
            host.Struck(by?.pid ?? 0, q.pid, k, g, at, way, Mathf.CeilToInt(q.health)); if (q.health > 0) return; if (k == Blow.Blade) { q.cut = Slicing.Check(cut, g, Rand); q.swing = swing.sqrMagnitude > 0.01f ? swing : way; } Praise(by, k == Blow.Blade || k == Blow.Stab ? Feat.Cut : k == Blow.Fist ? Feat.Punch : Feat.Splat, k == Blow.Slam ? 13 : 1, at, 15);
            if (k == Blow.Stab && by != null)
            {
                // They end up on the blade, whole, and whoever holds it has them.
                bool had = q.status == PlayerState.Held && q.heldBy == by.body; if (!had) { LetGo(q.pid); q.heldBy = by.body; q.heldAt = Time; } if (!Takedowns.Steel(q.gripL) && !Takedowns.Steel(q.gripR)) { Grip s = g == Grip.Back ? Grip.SteelBack : Grip.Steel; q.gripL = hand == 0 ? s : Grip.None; q.gripR = hand == 0 ? Grip.None : s; } else if (Takedowns.Steel(q.gripL)) q.gripR = Grip.None; else q.gripL = Grip.None;
                q.end = Takedown.Through; Doom(q); Tear(q); return;
            }
            if (q.status == PlayerState.Held && q.heldBy != null) { if (k == Blow.Blade) { q.end = Takedown.Cut; if (Takedowns.Steel(q.gripL)) q.gripL = Grip.None; q.gripR = Grip.None; /* what the other hand has stays in it */ } else q.end = Takedowns.Steel(q.gripL) || Takedowns.Steel(q.gripR) ? Takedown.Through : Takedown.Slam; Doom(q); Tear(q); return; }
            LetGo(q.pid); q.gripL = q.gripR = Grip.None; q.thrower = by?.body; q.status = PlayerState.Dying; q.tornAt = 0; q.heldAt = Time; if (k == Blow.Blade) { q.end = Takedown.Cut; Tear(q); return; }
            // A last punch carries them across the room.
            q.end = Takedown.Slam; Vector3 v = way.normalized * Mathf.Clamp(way.magnitude * 1.7f, 4, 10) + Vector3.up * 2.4f; q.toss = new Toss(Nav.world, q.prey.head, v); q.tossAt = Time; q.hits.Clear(); q.bowled = 0; host.Flung(q.pid, by?.pid ?? 0, q.prey.head, v);
        }
        /// <summary>Everything that wears off, and everything that is running out. Once a tick for everybody who is not a monster.</summary>
        private void Recover(GamePlayer p, float dt)
        {
            if (p.status == PlayerState.Alive && p.health < Whole && Time - p.hurtAt > HealsAfter) p.health = Mathf.Min(Whole, p.health + Heals * dt);
            if (p.status == PlayerState.Held && p.heldBy is Beast s && (Takedowns.Steel(p.gripL) || Takedowns.Steel(p.gripR)) && Time - p.bledAt > Pulse) { p.bledAt = Time; Hurt(p, s.me, Blow.Stab, Takedowns.Steel(p.gripL) ? p.gripL : p.gripR, Bleeds * Pulse, p.prey.head + Vector3.down * 0.25f, Vector3.up * 0.2f, Takedowns.Steel(p.gripL) ? 0 : 1); if (p.status != PlayerState.Held) return; }
            if (p.status != PlayerState.Held || !(p.heldBy is Beast b) || b.me.stray) return; float most = 0; for (int i = 0; i < 2; i++) { Vector3 r = p.hands[i] - p.prey.head; if (dt > 0) most = Mathf.Max(most, (r - p.wriggled[i]).magnitude / dt); p.wriggled[i] = r; }
            p.struggle += Mathf.Clamp01((most - 0.8f) / 1.6f) * dt * 0.8f; if (Time - p.heldAt + p.struggle > Keeps) Slip(p);
        }
        /// <summary>Out of its hands, by wriggling or because nobody can hold on for ever. This is getting away, not fighting back: the monster is not hurt and may try again at once, but not on them.</summary>
        private void Slip(GamePlayer p)
        {
            if (!(p.heldBy is Beast b)) return; b.Loose(); Free(p); p.safeUntil = Time + Slippery; host.Saved(p.pid, 0); host.Cue(Fx.Slipped, p.prey.head, 0, 0, p.pid, b.me.pid);
        }
    }
}
