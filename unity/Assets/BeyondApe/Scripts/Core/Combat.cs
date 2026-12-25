using System;
using System.Collections.Generic;
using UnityEngine;

namespace BeyondApe.Core
{
    /// <summary>What a monster hits somebody with.</summary>
    public enum Blow : byte { Fist, Shove, Blade, Slam, Hook, Stab }
    /// <summary>The parts of a body that everything a monster does is sorted into. Apes have no legs, so the two sides of the hips stand in for them.</summary>
    public enum Region : byte { Head, Torso, LeftArm, RightArm, LeftLeg, RightLeg }
    /// <summary>What a monster has besides its hands.</summary>
    public enum Arms : byte { Fists, Blade, Chain }

    public static class Regions
    {
        public static Region Of(Grip g) => g switch { Grip.Head => Region.Head, Grip.ArmL => Region.LeftArm, Grip.ArmR => Region.RightArm, Grip.HipL => Region.LeftLeg, Grip.HipR => Region.RightLeg, _ => Region.Torso };
        /// <summary>How much worse a hit is here than on the chest. A blade does not need a second try at a neck.</summary>
        public static float Harm(Region r, Blow k) => r == Region.Head ? k == Blow.Blade ? 2.3f : 1.5f : r == Region.Torso ? 1 : k == Blow.Blade ? 0.9f : r == Region.LeftArm || r == Region.RightArm ? 0.7f : 0.8f;
        /// <summary>What to call it.</summary>
        public static string Name(Region r) => r switch { Region.Head => "head", Region.LeftArm => "left arm", Region.RightArm => "right arm", Region.LeftLeg => "left side", Region.RightLeg => "right side", _ => "body" };
    }

    /// <summary>
    /// The hook at the end of the Goliath's chain, from its hand until it stops. Everybody works out the same flight from the same start;
    /// only the host decides whether somebody was in the way.
    /// </summary>
    public sealed class HookFlight
    {
        public const float Speed = 21, Reach = 13.5f, Catches = 0.42f; private const float Step = 1f / 60, Girth = 0.06f, Falls = 3.2f;
        public readonly Vector3 from, vel; public readonly float time; public readonly Vector3 at, normal; public readonly bool stuck; public readonly Surface surface; private readonly List<Vector3> way = new List<Vector3>();
        public HookFlight(IWorldQuery w, Vector3 from, Vector3 dir)
        {
            this.from = from; vel = (dir.sqrMagnitude > 1e-4f ? dir.normalized : Vector3.forward) * Speed; Vector3 p = from, v = vel; way.Add(p); float far = 0; normal = Vector3.up;
            while (far < Reach && way.Count < 200) { v.y -= Falls * Step; Vector3 m = v * Step; if (w.Sweep(p, Girth, m, 0.002f, out SweepHit h)) { p += m.normalized * Mathf.Max(0, h.distance - 0.002f); way.Add(p); stuck = true; normal = h.normal; surface = h.surface; break; } p += m; far += m.magnitude; way.Add(p); }
            time = Mathf.Max(1, way.Count - 1) * Step; at = p;
        }
        public Vector3 At(float t) { float k = Mathf.Clamp(t / Step, 0, way.Count - 1); int i = Mathf.Min((int)k, way.Count - 1), j = Mathf.Min(i + 1, way.Count - 1); return Vector3.Lerp(way[i], way[j], k - i); }
    }

    public sealed partial class GamePlayer
    {
        /// <summary>From 100 to 0. It comes back by itself after a while without being hit.</summary>
        public float health = Game.Whole; internal float hurtAt = -99, struggle, slammedAt = -9, safeUntil, burnt; internal readonly float[] blowAt = new float[6]; internal readonly Vector3[] wriggled = new Vector3[2];
        /// <summary>The Goliath's hook while it is out, whoever hangs on it, and when it can be thrown again.</summary>
        public HookFlight hook; internal float hookAt, hookReady, tautAt, hidden, bledAt; public GamePlayer hooked;
    }

    /// <summary>Everything a monster does with its body: hitting, shoving, slamming, cutting and hooking. The monster asks, the host checks that it could have, and everybody sees the same.</summary>
    public sealed partial class Game
    {
        public const float Whole = 100, Heals = 6, HealsAfter = 9;
        /// <summary>The slowest hand that still counts as a shove, as a punch, as a cut and as a slam.</summary>
        public const float ShoveFrom = 1.5f, PunchFrom = 2, CutFrom = 1.8f, SlamFrom = 2.6f, StabFrom = 1.3f;
        /// <summary>What a second on the end of a blade costs, and how often that is felt.</summary>
        public const float Bleeds = 9, Pulse = 0.7f;
        /// <summary>How long a hook holds before the chain is wound back in, and the farthest it lets somebody go.</summary>
        public const float HookHolds = 3, HookLength = 15.5f, HookWait = 3.2f, HookMiss = 1.5f;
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
                case Blow.Fist: return f.punch * Mathf.Lerp(0.65f, 1.35f, Mathf.InverseLerp(PunchFrom, 7, speed)); case Blow.Blade: return f.edge * Mathf.Lerp(0.6f, 1.3f, Mathf.InverseLerp(CutFrom, 7.5f, speed)); case Blow.Stab: return f.edge * Mathf.Lerp(1, 1.5f, Mathf.InverseLerp(StabFrom, 5, speed));
                case Blow.Slam: return Mathf.Lerp(24, 62, Mathf.InverseLerp(SlamFrom, 7.5f, speed)) * Mathf.Lerp(1, f.throws, 0.6f); case Blow.Hook: return 14; default: return 0;
            }
        }

        /// <summary>A fist, an open hand or a blade met somebody.</summary>
        /// <param name="g">Where on them.</param><param name="way">Which way the hand was going, and how fast.</param>
        public bool Strike(int pid, int who, Blow k, Grip g, Vector3 way, Vector3 at, int hand = 1)
        {
            bool stab = k == Blow.Stab; if (k > Blow.Blade && !stab || g == Grip.None || g > Grip.HipR || !Swinging(pid, out GamePlayer p) || !Hittable(p, who, out GamePlayer q)) return false; BeastInfo f = p.body.Info; bool steel = stab || k == Blow.Blade; if (steel && f.arms != Arms.Blade || stab && (Takedowns.Steel(q.gripL) || Takedowns.Steel(q.gripR))) return false;
            float speed = Mathf.Min(way.magnitude, 9); if (speed < (k == Blow.Fist ? PunchFrom : k == Blow.Blade ? CutFrom : stab ? StabFrom : ShoveFrom) * 0.95f || Time < p.blowAt[(int)k]) return false;
            Vector3 a = p.prey.head, b = q.prey.head; float reach = f.size * (steel ? 1.35f : 0.85f) + 0.95f; if ((a - b).sqrMagnitude > reach * reach || !Nav.Sees(a, b)) return false; if (!Near(at, b, 1.6f)) at = b + Vector3.down * 0.3f;
            p.blowAt[(int)k] = Time + (k == Blow.Fist ? f.recover : k == Blow.Blade ? 0.32f : stab ? 0.6f : 0.55f) * (Has(SandFlag.Quick) ? 0.5f : 1); Region r = Regions.Of(g); Vector3 push = way.normalized; push.y = Mathf.Clamp(push.y, -0.3f, 0.45f);
            push = push.normalized * (f.knock * (k == Blow.Fist ? 1 : k == Blow.Shove ? 0.85f : 0.45f) * Mathf.Lerp(0.6f, 1.25f, Mathf.InverseLerp(ShoveFrom, 7, speed)) * (r == Region.Torso ? 1.15f : 1)); Hurt(q, p, k, g, Force(f, k, speed) * (k == Blow.Shove ? 0 : Regions.Harm(r, k)), at, stab ? way.normalized * speed : push, hand == 0 ? 0 : 1); if (stab) Skewer(p, q, g, hand == 0 ? 0 : 1); return true;
        }
        /// <summary>The blade went in and they are still alive: now they hang on it, until they are flung off, pulled off, or have bled out.</summary>
        private void Skewer(GamePlayer p, GamePlayer q, Grip g, int hand)
        {
            Grip s = g == Grip.Back ? Grip.SteelBack : Grip.Steel; if (q.status == PlayerState.Held && q.heldBy == p.body) { if (hand == 0) q.gripL = s; else q.gripR = s; q.end = Takedowns.From(q.gripL, q.gripR); host.Held(q.pid, p.body.id, q.gripL, q.gripR); return; }
            if (q.status != PlayerState.Alive || !p.body.Able || Time < q.safeUntil) return; foreach (GamePlayer o in players.Values) if (o.heldBy == p.body && o.status is PlayerState.Held or PlayerState.Dying) return; // its hands are full
            q.gripL = hand == 0 ? s : Grip.None; q.gripR = hand == 0 ? Grip.None : s; q.struggle = 0; q.bledAt = Time; for (int i = 0; i < 2; i++) q.wriggled[i] = q.hands[i] - q.prey.head; Unhook(q); p.body.Take(q.prey);
        }

        /// <summary>Whoever it is holding was driven into the floor or a wall.</summary>
        public bool Slam(int pid, float speed, Vector3 at, Vector3 normal)
        {
            if (!players.TryGetValue(pid, out GamePlayer p) || !p.beast || p.body == null || speed < SlamFrom || Time < p.slammedAt + 0.45f) return false; GamePlayer q = null; foreach (GamePlayer v in players.Values) if (v.heldBy == p.body && v.status == PlayerState.Held) q = v; if (q == null || Time - q.heldAt < 0.25f) return false;
            normal = normal.sqrMagnitude > 0.5f ? normal.normalized : Vector3.up; if (!Near(at, p.prey.head, 1.5f * p.body.Size + 0.9f) || !Nav.world.Sweep(at + normal * 0.45f, 0.1f, normal * -1.1f, 0, out _)) return false; // there has to be something there
            p.slammedAt = Time; MakeNoise(at, 1, 0, NoiseKind.Machine); Rams(at, 0.36f, p); Hurt(q, p, Blow.Slam, q.gripR != Grip.None ? q.gripR : q.gripL, Force(p.body.Info, Blow.Slam, Mathf.Min(speed, 9)), at, normal * Mathf.Min(speed, 9)); return true;
        }

        /// <summary>The one place anybody in a hunt loses health, and the one place it kills them.</summary>
        private void Hurt(GamePlayer q, GamePlayer by, Blow k, Grip g, float amount, Vector3 at, Vector3 way, int hand = 1)
        {
            q.health = Mathf.Max(0, q.health - amount); if (amount > 0) q.hurtAt = Time; Region r = Regions.Of(g); if (k != Blow.Hook && q.status == PlayerState.Alive) q.shakenUntil = Mathf.Max(q.shakenUntil, Time + (k == Blow.Shove ? 0.35f : r == Region.Head ? 1.1f : 0.6f)); MakeNoise(at, 0.7f, 0, NoiseKind.Machine);
            host.Struck(by?.pid ?? 0, q.pid, k, g, at, way, Mathf.CeilToInt(q.health)); if (q.health > 0) return; Praise(by, k == Blow.Blade || k == Blow.Stab ? Feat.Cut : k == Blow.Fist ? Feat.Punch : Feat.Splat, k == Blow.Slam ? 13 : 1, at, 15); Unhook(q);
            if (k == Blow.Stab && by != null)
            {
                // They end up on the blade, whole, and whoever holds it has them.
                bool had = q.status == PlayerState.Held && q.heldBy == by.body; if (!had) { LetGo(q.pid); q.heldBy = by.body; q.heldAt = Time; } if (!Takedowns.Steel(q.gripL) && !Takedowns.Steel(q.gripR)) { Grip s = g == Grip.Back ? Grip.SteelBack : Grip.Steel; q.gripL = hand == 0 ? s : Grip.None; q.gripR = hand == 0 ? Grip.None : s; } else if (Takedowns.Steel(q.gripL)) q.gripR = Grip.None; else q.gripL = Grip.None;
                q.end = Takedown.Through; Doom(q); Tear(q); return;
            }
            if (q.status == PlayerState.Held && q.heldBy != null) { if (k == Blow.Blade) { q.end = Cut(g); q.gripL = q.gripR = Grip.None; } else q.end = Takedowns.Steel(q.gripL) || Takedowns.Steel(q.gripR) ? Takedown.Through : Takedown.Slam; Doom(q); Tear(q); return; }
            LetGo(q.pid); q.gripL = q.gripR = Grip.None; q.thrower = by?.body; q.status = PlayerState.Dying; q.tornAt = 0; q.heldAt = Time; if (k == Blow.Blade) { q.end = Cut(g); Tear(q); return; }
            // A last punch carries them across the room.
            q.end = Takedown.Slam; Vector3 v = way.normalized * Mathf.Clamp(way.magnitude * 1.7f, 4, 10) + Vector3.up * 2.4f; q.toss = new Toss(Nav.world, q.prey.head, v); q.tossAt = Time; q.hits.Clear(); q.bowled = 0; host.Flung(q.pid, by?.pid ?? 0, q.prey.head, v);
        }
        /// <summary>What comes away when a blade ends it there.</summary>
        public static Takedown Cut(Grip g) => g switch { Grip.Head => Takedown.Head, Grip.ArmL => Takedown.ArmL, Grip.ArmR => Takedown.ArmR, Grip.Chest => Takedown.Split, Grip.Back => Takedown.Split, _ => Takedown.Waist };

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

        // ---- the hook -------------------------------------------------------------------------------------------------------
        /// <summary>The Goliath throws its hook.</summary>
        public bool Cast(int pid, int hand, Vector3 from, Vector3 dir)
        {
            if (!Hunter(pid, out GamePlayer p) || p.masked || p.body.Info.arms != Arms.Chain || p.hook != null || Time < p.hookReady || hand < 0 || hand > 1 || dir.sqrMagnitude < 0.01f) return false; if (!Near(from, p.hands[hand], 1.3f)) from = p.hands[hand]; if (!Nav.Sees(p.prey.head, from)) from = p.prey.head;
            p.hook = new HookFlight(Nav.world, from, dir); p.hookAt = Time; p.hooked = null; p.hidden = 0; host.Hooked(pid, hand, from, dir.normalized); MakeNoise(from, 0.8f, 0, NoiseKind.Machine); return true;
        }
        /// <summary>It pulled. Whoever is on the hook comes to it, through the air.</summary>
        public bool Yank(int pid)
        {
            if (!players.TryGetValue(pid, out GamePlayer p) || p.hook == null || p.hooked == null || Time - p.tautAt < 0.12f) return false; GamePlayer q = p.hooked; if (q.status != PlayerState.Alive || q.toss != null || p.status != PlayerState.Alive) { Reel(p, HookMiss); return false; }
            Vector3 a = q.prey.head, b = p.prey.head + p.prey.fwd * (0.9f * p.body.Size); b.y = p.body.pos.y + 0.9f; Vector3 d = b - a; float far = d.magnitude; if (far < 1.6f) { Reel(p, HookWait * 0.5f); return true; } float t = Mathf.Clamp(far / 10.5f, 0.35f, 1.1f); Vector3 v = d / t + Vector3.up * (Weight.Pull / 2 * t);
            Reel(p, HookWait); q.dragged = true; q.thrower = p.body; q.sender = 0; q.toss = new Toss(Nav.world, a, v); q.tossAt = Time; q.hits.Clear(); q.bowled = 0; LetGo(q.pid); Praise(p, Feat.Hooked, Mathf.RoundToInt(far), a, 5); host.Flung(q.pid, pid, a, v); return true;
        }
        /// <summary>The chain comes back.</summary>
        public void Reel(int pid) { if (players.TryGetValue(pid, out GamePlayer p) && p.hook != null && Time - p.hookAt > 0.1f) Reel(p, HookMiss); }
        private void Reel(GamePlayer p, float wait) { if (p.hook == null) return; p.hook = null; p.hooked = null; if (Has(SandFlag.Quick)) wait = 0.3f; p.hookReady = Time + wait; host.Unhooked(p.pid, wait); }
        private void Unhook(GamePlayer q) { foreach (GamePlayer p in players.Values) if (p.hooked == q) Reel(p, HookWait * 0.6f); }
        private void TickHook(GamePlayer p, float dt)
        {
            if (p.hook == null) return; if (p.status != PlayerState.Alive || p.masked || p.body == null || p.body.Stunned) { Reel(p, HookMiss); return; } float t = Time - p.hookAt; if (p.hooked != null)
            {
                GamePlayer v = p.hooked; bool see = Nav.Sees(p.prey.head, v.prey.head); p.hidden = see ? 0 : p.hidden + dt; if (v.status != PlayerState.Alive || v.toss != null || p.hidden > 0.35f || Time - p.tautAt > HookHolds || !Near(p.prey.head, v.prey.head, HookLength)) { if (v.status == PlayerState.Alive && v.toss == null) host.Cue(Fx.Snapped, v.prey.head, 0, 0, v.pid); Reel(p, HookWait); } return;
            }
            if (t > p.hook.time + (p.hook.stuck ? 2.2f : 0.05f)) { Reel(p, HookMiss); return; } if (t > p.hook.time) return; Vector3 now = p.hook.At(t), was = p.hook.At(Mathf.Max(0, t - dt)); GamePlayer best = null; float near = HookFlight.Catches; foreach (GamePlayer q in players.Values)
            {
                if (q == p || !Hittable(p, q.pid, out _) || q.status != PlayerState.Alive || Time < q.safeUntil) continue; Vector3 c = q.prey.head + Vector3.down * 0.22f, w = now - was; float u = w.sqrMagnitude > 1e-6f ? Mathf.Clamp01(Vector3.Dot(c - was, w) / w.sqrMagnitude) : 0; Vector3 o = was + w * u - c; o.y *= 0.62f; float d = o.magnitude; if (d < near) { near = d; best = q; }
            }
            if (best == null) return; p.hooked = best; p.tautAt = Time; host.Caught(p.pid, best.pid); Hurt(best, p, Blow.Hook, now.y > best.prey.head.y - 0.08f ? Grip.Back : Grip.Chest, Force(p.body.Info, Blow.Hook, 0), best.prey.head + Vector3.down * 0.25f, (now - was).normalized);
        }
    }
}
