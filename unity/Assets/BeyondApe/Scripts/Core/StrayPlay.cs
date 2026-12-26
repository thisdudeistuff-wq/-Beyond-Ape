using UnityEngine;

namespace BeyondApe.Core
{
    /// <summary>How an ape nobody is controlling plays the party games: it listens, takes a moment to react, and gets it wrong now and then. It is told nothing a player is not.</summary>
    public sealed partial class Stray
    {
        private float heard = -1, react, skill = -1, blend, hopped = -1, spun; private bool fooled, willing; private Order gesture, shown; private Vector3? perch; private Vector3 leapFrom, leapTo, reach; private float leapt = 1, leapFor = 1; private bool high, reaching;

        private float Contest(GamePlayer me, float dt)
        {
            if (skill < 0) skill = 0.35f + rand.Next() * 0.6f; gesture = Order.None; reaching = false; if (flew) { perch = null; high = false; leapt = 1; Vector3 g = Ground(head); if (head.y - 0.66f < g.y + 0.5f) return 0; flew = false; pos = head + Vector3.down * 0.66f; Leap(g); return Climb(dt); }
            if (heard != game.ActAt) { heard = game.ActAt; spun = 0; hopped = -1; react = 0.35f + (1 - skill) * 0.9f * rand.Next() + rand.Next() * 0.35f; fooled = rand.Next() < 0.05f + 0.3f * (1 - skill); willing = rand.Next() > 0.06f * (1.4f - skill); spot = null; } react -= dt;
            if (game.Doing == Act.Crown) { if (me.chances > 0) { gesture = Order.HandsUp; if (hopped < 0 || clock - hopped > 1.1f) hopped = clock; } return high ? Climb(dt) : 0; }
            switch (game.mode) { case GameMode.SimonSays: return Obey(me, dt); case GameMode.RedLight: return Sneak(me); case GameMode.Lava: return Scramble(me, dt); default: return Tag(me); }
        }
        private Vector3? Inside(Vector3 near, float lo, float hi, System.Func<Vector3, bool> ok = null) => nav.Spot(rand, near, lo, hi, p => Arena.Inside(game.mode, p + Vector3.up) && p.y < 0.4f && (ok == null || ok(p)));

        private float Obey(GamePlayer me, float dt)
        {
            if (game.Chief != null && game.Doing != Act.Order) { float by = Angle.Wrap(Angle.Towards(pos, game.Chief.home) - yaw); yaw = Angle.Wrap(yaw + Mathf.Clamp(by, -3 * dt, 3 * dt)); return 0; }
            if (game.Doing != Act.Order || react > 0) return 0; Order o = game.Asked; if (!(game.Said ? willing : fooled)) return 0;
            switch (o)
            {
                case Order.Freeze: return 0;
                case Order.Jump: if (hopped < 0) hopped = clock; return 0;
                case Order.Turn: if (spun < Mathf.PI) { float by = 5 * dt; spun += by; yaw = Angle.Wrap(yaw + by); } return 0;
                case Order.Ring: case Order.OutOfRing: if (!spot.HasValue) spot = o == Order.Ring ? Inside(Arena.Middle, 0.6f, 3) : Inside(pos, 0.5f, 7, p => Angle.Flat(p, Arena.Middle) > Arena.Ring + 0.8f); if (!spot.HasValue || Near(spot.Value, 0.5f)) return 0; goal = spot.Value; return 3.4f;
                default: gesture = o; return 0;
            }
        }
        private float Sneak(GamePlayer me)
        {
            if (me.finished) { if (!spot.HasValue) spot = Inside(pos, 0.5f, 3); if (!spot.HasValue || Near(spot.Value, 0.5f)) { gesture = Order.HandsUp; return 0; } goal = spot.Value; return 1.2f; }
            if (game.Doing == Act.Red) return game.Time - game.ActAt < 0.75f && (!willing || fooled && pid % 2 == 0) ? 2 : 0; /* could not stop in time */ if (game.Doing == Act.Turning) return react > 0 && !fooled ? 0 : willing && game.ActEnds - game.Time < 0.35f ? 0 : 2.4f; if (game.Doing != Act.Green || react > 0.6f) return 0;
            goal = new Vector3(me.turned ? Arena.Start - 1.5f : Arena.Finish + 0.7f, 0, Arena.Lane(pid)); return 2.4f + skill * 1.6f;
        }

        // ---- climbing --------------------------------------------------------------------------------------------------------
        private float Scramble(GamePlayer me, float dt)
        {
            if (leapt < 1) return Climb(dt); if (game.Doing == Act.Ready || react > 0 || fooled && game.Doing == Act.Warn && game.ActEnds - game.Time > 0.8f + skill * 2) return 0; float up = game.LavaNext;
            if (game.Doing == Act.Calm) { if (high && game.LavaAt < 0) { Vector3 way = pos - Arena.Middle; way.y = 0; Leap(Ground(Arena.Middle + Vector3.ClampMagnitude(way, 4.4f))); high = false; return Climb(dt); } if (high || me.did) return 0; if (!spot.HasValue) spot = Inside(Arena.Middle, 0.4f, 2.8f); if (spot.HasValue) goal = spot.Value; return 3.8f; }
            if (game.Doing == Act.Rest) return 0; if (high && pos.y > up + 0.05f) return 0;
            if (!perch.HasValue || perch.Value.y < up + 0.05f || Taken(perch.Value)) { perch = null; float best = 1e9f; foreach (Vector3 p in game.Perches) { if (p.y < up + 0.05f || Taken(p)) continue; float d = Angle.Flat(p, pos) + Mathf.Abs(p.y - up - 0.6f) * 1.5f + rand.Next() * 2; if (d < best) { best = d; perch = p; } } if (!perch.HasValue) return 0; }
            Vector3 to = perch.Value; if (to.y > pos.y + 2.2f || high && Angle.Flat(to, pos) > 3.2f) { float best = 1e9f; Vector3 end = to; foreach (Vector3 p in game.Perches) { float rise = p.y - pos.y, far = Angle.Flat(p, pos); if (rise < (high ? 0.1f : 0.7f) || rise > 2.2f || high && far > 3.2f || Taken(p)) continue; float d = Angle.Flat(p, end) + (high ? 0 : far) - rise * 1.5f; if (d < best) { best = d; to = p; } } }
            if (high) { Leap(to); return Climb(dt); } int c = nav.Nearest(to.x, to.z, 3.5f); if (c < 0) { perch = null; return 0; } goal = nav.CellPos(c); if (Angle.Flat(pos, to) < 2.6f || Near(goal, 0.4f)) { Leap(to); return Climb(dt); } return 4.2f;
        }
        private Vector3 Ground(Vector3 p) { int c = nav.Nearest(p.x, p.z, 4); return c >= 0 ? nav.CellPos(c) : new Vector3(p.x, 0, p.z); }
        private bool Taken(Vector3 p) { foreach (GamePlayer q in game.players.Values) if (q.pid != pid && q.status == PlayerState.Alive && Angle.Flat(q.prey.head, p) < 0.55f && Mathf.Abs(q.prey.head.y - 0.65f - p.y) < 0.6f) return true; return false; }
        private void Leap(Vector3 to) { leapFrom = pos; leapTo = to; leapt = 0; leapFor = 0.45f + (to - pos).magnitude * 0.09f; path.Clear(); high = to.y > 0.3f; }
        /// <summary>In the air between two places, or hanging on where it landed. Returns less than 0: the feet have no say in this.</summary>
        private float Climb(float dt)
        {
            if (leapt >= 1) return -1; leapt = Mathf.Min(1, leapt + dt / leapFor); Vector3 p = Vector3.Lerp(leapFrom, leapTo, leapt); p.y += Mathf.Sin(leapt * Mathf.PI) * (0.35f + Mathf.Abs(leapTo.y - leapFrom.y) * 0.25f); Vector3 d = leapTo - leapFrom; if (d.x * d.x + d.z * d.z > 0.05f) yaw = Mathf.Atan2(d.x, d.z); pos = leapt >= 1 ? leapTo : p;
            for (int i = 0; i < 2; i++) { lift[i] = 0; from[i] = hands[i]; } return -1;
        }

        // ---- the potato ------------------------------------------------------------------------------------------------------------
        private float Tag(GamePlayer me)
        {
            if (game.Doing != Act.Potato) return 0; if (game.Holder == pid)
            {
                GamePlayer best = null; float bd = 1e9f; foreach (GamePlayer q in game.players.Values) { if (q == me || !Game.Playing(q) || !game.CanTake(q)) continue; float d = Angle.Flat(q.prey.head, pos); if (d < bd) { bd = d; best = q; } } if (best == null) return 0;
                goal = Ground(best.prey.head); if (bd < 1.05f) { reaching = true; reach = best.prey.head + Vector3.down * 0.2f; yaw = Angle.Towards(pos, best.prey.head); } return bd > 0.55f ? 3.5f + skill * 0.9f : 0;
            }
            if (!game.players.TryGetValue(game.Holder, out GamePlayer c)) return 0; float near = Angle.Flat(c.prey.head, pos); Vector3 bad = c.prey.head; if (near > 6.5f) { if (!spot.HasValue || Near(spot.Value, 0.6f)) spot = Inside(pos, 2, 7); if (spot.HasValue) goal = spot.Value; return 1.5f; }
            if (react > 0) return 0; if (!spot.HasValue || Near(spot.Value, 0.8f) || think < 0) { think = 0.7f + rand.Next() * 0.5f; Vector3? to = null; float bs = -1e9f; for (int i = 0; i < 7; i++) { Vector3? q = Inside(pos, 3, 11); if (!q.HasValue) continue; Vector3 a = q.Value - pos, b = bad - pos; a.y = b.y = 0; float s = Angle.Flat(q.Value, bad) - Vector3.Dot(a.normalized, b.normalized) * 7; if (s > bs) { bs = s; to = q; } } spot = to; }
            if (spot.HasValue) goal = spot.Value; return 3.1f + skill * 0.8f;
        }

        // ---- hands that do as they are told ----------------------------------------------------------------------------------------------
        /// <summary>How far off the ground it is, in the middle of a jump.</summary>
        private float Hopping() { float t = hopped < 0 ? 9 : clock - hopped; return t < 0.8f ? Mathf.Sin(t / 0.8f * Mathf.PI) * 0.95f : 0; }
        private void Gesture(float dt)
        {
            Order o = reaching ? Order.Clap : gesture; if (o != Order.None) shown = o; float was = blend; blend = Mathf.MoveTowards(blend, o != Order.None ? 1 : 0, dt / 0.22f); if (gesture == Order.LookUp) { fwd = Vector3.Lerp(fwd, (Angle.Forward(yaw) * 0.5f + Vector3.up).normalized, blend).normalized; if (!reaching) return; }
            if (blend <= 0) { if (was > 0) for (int i = 0; i < 2; i++) { from[i] = hands[i]; lift[i] = 0; } return; } if (shown == Order.LookUp) return;
            for (int i = 0; i < 2; i++)
            {
                float s = i == 1 ? 1 : -1; Vector3 h; switch (shown) { case Order.LeftUp: if (i == 1) continue; goto case Order.HandsUp; case Order.RightUp: if (i == 0) continue; goto case Order.HandsUp; case Order.HandsUp: h = new Vector3(s * 0.24f, 0.36f, 0.1f); break; case Order.Wide: h = new Vector3(s * 0.64f, -0.06f, 0.08f); break; case Order.OnHead: h = new Vector3(s * 0.13f, 0.12f, 0.03f); break; default: h = new Vector3(s * (0.06f + 0.1f * (1 + Mathf.Sin(clock * 16))), -0.16f, 0.36f); break; }
                Vector3 to = head + Angle.Turned(yaw, h); if (reaching) { Vector3 d = reach - head; to = head + Vector3.ClampMagnitude(d, 0.72f); if (i == 0) continue; } hands[i] = Vector3.Lerp(hands[i], to, blend * blend * (3 - 2 * blend)); if (blend > 0.2f) down[i] = false;
            }
        }
    }
}
