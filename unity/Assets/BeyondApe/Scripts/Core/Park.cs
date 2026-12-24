using System.Collections.Generic;
using UnityEngine;

namespace BeyondApe.Core
{
    /// <summary>How a doorway of the Sanctuary stands. What it has been through is kept apart from this, as a number from 0 to 1.</summary>
    public static class Gates
    {
        public const int Open = 0, Shut = 1, Gone = 2;
        /// <summary>A door that people can open and shut, or boards somebody nailed across. Under the boards there is just room for an ape.</summary>
        public const int Door = 0, Boards = 1;
        /// <summary>How high the lowest board is. A monster does not fit under it.</summary>
        public const float Gap = 0.74f;
        /// <summary>How long it takes to put a torn-out fuse box right again, at best.</summary>
        public const float Repair = 3.2f;
        /// <summary>What is left of the light where the power is off.</summary>
        public const float Dark = 0.05f;
        /// <summary>Too heavy for an ape, and light enough for a monster.</summary>
        public static bool Heavy(ItemKind k) => k == ItemKind.Barrel || k == ItemKind.Crate;
        /// <summary>How thick something heavy is when it flies.</summary>
        public const float Girth = 0.27f;
        /// <summary>A point seen from a doorway: x along it, z through it.</summary>
        public static Vector3 From(in Vector3 pos, float yaw, Vector3 p) { p -= pos; float s = Mathf.Sin(yaw), c = Mathf.Cos(yaw); return new Vector3(p.x * c - p.z * s, p.y, p.x * s + p.z * c); }
    }

    /// <summary>
    /// What there is to do in the Sanctuary besides running: doors that can be slammed and smashed, fuse boxes that can be torn out and mended,
    /// and things only a monster can pick up. The monster and everybody else ask; only the host does it.
    /// </summary>
    public sealed partial class Game
    {
        private readonly Dictionary<int, float> worked = new Dictionary<int, float>(); private float heardAt;
        private List<Marker> Some(string kind) => markers.TryGetValue(kind, out var l) ? l : new List<Marker>();

        private void StartPark()
        {
            Nav.Clear();
            foreach (Marker m in Some("gate")) { bool boards = m.id == "boards"; Entity e = Put(EntityKind.Gate, m, boards || Rand.Next() < 0.4f ? Gates.Shut : Gates.Open, boards ? Gates.Boards : Gates.Door); Weigh(e); }
            foreach (Marker m in Some("fuse")) if (int.TryParse(m.id, out int zone)) Put(EntityKind.Fusebox, m, 0, zone);
            foreach (Marker m in Some("heavy")) { var i = new Item { id = items.Count, kind = m.id == "crate" ? ItemKind.Crate : ItemKind.Barrel, pos = m.pos, home = m.pos, yaw = m.yaw }; items.Add(i); Nav.Bar(i.pos, 0, 0.7f, 0.7f, 30); }
        }
        /// <summary>Tell the walk grid what stands in the way there. Nobody is stopped by it, but there may be a quicker way round.</summary>
        private void Weigh(Entity e) => Nav.Bar(e.pos, e.yaw, e.size.x, 0.5f, e.state != Gates.Shut ? 0 : e.value == Gates.Boards ? 14 : 5);

        // ---- doors ------------------------------------------------------------------------------------------------------------
        /// <summary>The first shut door between two points, close to each other and on the same floor.</summary>
        public Entity Barred(Vector3 a, Vector3 b)
        {
            foreach (Entity e in entities)
            {
                if (e.kind != EntityKind.Gate || e.state != Gates.Shut || Mathf.Abs(e.pos.y - a.y) > 1.6f || !Near(e.pos, a, 3.2f)) continue; Vector3 p = Gates.From(e.pos, e.yaw, a), q = Gates.From(e.pos, e.yaw, b); if (p.z > 0 == q.z > 0) continue;
                float x = Mathf.Lerp(p.x, q.x, p.z / (p.z - q.z)); if (Mathf.Abs(x) < e.size.x / 2 + 0.1f) return e;
            }
            return null;
        }
        /// <summary>An ape opens or shuts a door. Never onto somebody who is standing in it.</summary>
        private void Swing(int pid, Entity e)
        {
            if (e.value != Gates.Door || e.state == Gates.Gone || worked.TryGetValue(e.id, out float t) && Time - t < 0.45f) return;
            if (e.state == Gates.Open) foreach (GamePlayer q in players.Values) if (q.status <= PlayerState.Dying && !q.ghost) { Vector3 p = Gates.From(e.pos, e.yaw, q.prey.head); if (Mathf.Abs(p.x) < e.size.x / 2 + 0.15f && Mathf.Abs(p.z) < 0.34f * (q.body != null && !q.masked ? q.body.Size : 1) && p.y > -0.5f && p.y < e.size.y + 0.6f) { host.Cue(Fx.Latch, e.pos, 2, 0, 0, pid); return; } }
            worked[e.id] = Time; Changed(e, e.state == Gates.Open ? Gates.Shut : Gates.Open); Weigh(e); host.Cue(Fx.Latch, e.pos, e.state); MakeNoise(e.pos + Vector3.up, 0.55f, pid, NoiseKind.Machine);
        }
        /// <summary>A monster hits something that is in its way, or that keeps the lights on.</summary>
        public bool Batter(int pid, int id, Blow k, float speed, Vector3 at)
        {
            if (id < 0 || id >= entities.Count || k != Blow.Fist && k != Blow.Blade || !Swinging(pid, out GamePlayer p)) return false; Entity e = entities[id]; BeastInfo f = p.body.Info; if (k == Blow.Blade && f.arms != Arms.Blade || speed < (k == Blow.Fist ? PunchFrom : CutFrom) * 0.95f || Time < p.blowAt[(int)k]) return false;
            Vector3 c = Closest(e, p.prey.head); float reach = f.size * (k == Blow.Blade ? 1.35f : 0.85f) + 0.75f; if (!Near(c, p.prey.head, reach)) return false; if (!Near(at, c, 1.2f)) at = c;
            if (e.kind == EntityKind.Gate && e.state == Gates.Shut) { p.blowAt[(int)k] = Time + f.recover * 0.9f; Wear(e, (k == Blow.Blade ? 0.34f : speed > 5 ? 0.5f : 0.36f) * f.smash, at, p); return true; }
            if (e.kind == EntityKind.Fusebox && e.state == 0) { p.blowAt[(int)k] = Time + f.recover; Rip(e, p); return true; } return false;
        }
        /// <summary>The nearest point of a doorway or a box on a wall.</summary>
        private static Vector3 Closest(Entity e, Vector3 to)
        {
            if (e.kind != EntityKind.Gate) return e.pos; Vector3 p = Gates.From(e.pos, e.yaw, to); float x = Mathf.Clamp(p.x, -e.size.x / 2, e.size.x / 2), s = Mathf.Sin(e.yaw), c = Mathf.Cos(e.yaw); return e.pos + new Vector3(x * c, Mathf.Clamp(p.y, 0.1f, e.size.y), -x * s);
        }
        /// <summary>A door takes a blow. After a few there is no door.</summary>
        private void Wear(Entity e, float by, Vector3 at, GamePlayer who)
        {
            if (e.kind != EntityKind.Gate || e.state != Gates.Shut) return; e.turn = Mathf.Min(1, e.turn + by); MakeNoise(at, 1.1f, 0, NoiseKind.Machine); worked[e.id] = Time; if (e.turn < 0.95f) { host.EntityChanged(e); host.Cue(Fx.Batter, at, Mathf.RoundToInt(e.turn * 100), 0, who?.pid ?? 0); return; }
            e.turn = 1; Changed(e, Gates.Gone); Weigh(e); host.Cue(Fx.Splinter, e.pos + Vector3.up * (e.size.y * 0.45f), e.value, 0, who?.pid ?? 0); if (who != null) who.style += 4;
            // Whoever was leaning against it on the other side gets it in the face.
            float side = who != null ? Mathf.Sign(Gates.From(e.pos, e.yaw, who.prey.head).z) : 0; foreach (GamePlayer q in new List<GamePlayer>(players.Values))
            {
                if (q.beast || q.ghost || q.status != PlayerState.Alive || q.toss != null) continue; Vector3 p = Gates.From(e.pos, e.yaw, q.prey.head); if (Mathf.Abs(p.x) > e.size.x / 2 + 0.3f || Mathf.Abs(p.z) > 1.3f || Mathf.Abs(p.y) > 2.4f || Mathf.Sign(p.z) == side) continue; Vector3 way = new Vector3(Mathf.Sin(e.yaw), 0.25f, Mathf.Cos(e.yaw)); if (p.z < 0) { way.x = -way.x; way.z = -way.z; } Hurt(q, who, Blow.Slam, Grip.Chest, 12, q.prey.head + Vector3.down * 0.25f, way * 4);
            }
        }
        /// <summary>Something big has come down hard. A door that was in the way feels it.</summary>
        private void Rams(Vector3 at, float by, GamePlayer who) { foreach (Entity e in entities) if (e.kind == EntityKind.Gate && e.state == Gates.Shut && Near(Closest(e, at), at, 0.62f)) { Wear(e, by, at, who); return; } }

        // ---- the lights ---------------------------------------------------------------------------------------------------------
        private void Rip(Entity e, GamePlayer who) { e.turn = 0; Changed(e, 1); worked[e.id] = Time; SetPower(e.value, Gates.Dark); host.Cue(Fx.Rip, e.pos, e.value, e.value, who?.pid ?? 0); MakeNoise(e.pos, 1.2f, 0, NoiseKind.Machine); if (who != null) who.style += 5; }
        /// <summary>Pumping the handle of a torn-out box. It cannot be hurried, and it can be heard.</summary>
        private void Mend(int pid, GamePlayer p, Entity e, float v)
        {
            if (e.state != 1) return; worked.TryGetValue(e.id, out float t); worked[e.id] = Time; e.turn = Mathf.Min(1, e.turn + Mathf.Min(Mathf.Clamp(v, 0, 0.12f), Mathf.Min(Time - t, 0.3f) / Gates.Repair)); if (Time - heardAt > 0.12f || e.turn >= 1) { heardAt = Time; host.EntityChanged(e); MakeNoise(e.pos, 0.4f, pid, NoiseKind.Machine); }
            if (e.turn < 1) return; e.turn = 0; Changed(e, 0); SetPower(e.value, 1); host.Cue(Fx.Mended, e.pos, e.value, e.value, pid); p.style += 25;
        }

        // ---- heavy things -------------------------------------------------------------------------------------------------------
        /// <summary>A barrel or a crate on its way through the air, and whoever is in its way.</summary>
        private void Crush(Item i)
        {
            float t = Time - (i.lands - i.flight); if (i.way == null || t < 0.05f) return; int k = Mathf.Min(Mathf.RoundToInt(t * 60), i.way.Count - 1); if (k < 1) return; Vector3 at = i.way[k], v = (at - i.way[k - 1]) * 60; float speed = v.magnitude; if (speed < 3.5f) return; players.TryGetValue(i.last, out GamePlayer by);
            foreach (GamePlayer q in new List<GamePlayer>(players.Values))
            {
                if (q.beast || q.ghost || q.status != PlayerState.Alive || q.toss != null || i.struck == q.pid) continue; Vector3 d = at - (q.prey.head + Vector3.down * 0.25f); if (d.sqrMagnitude > 0.52f * 0.52f) continue; i.struck = q.pid;
                Hurt(q, by, Blow.Slam, d.y > 0.2f ? Grip.Head : d.y < -0.15f ? Grip.Waist : Grip.Chest, Mathf.Lerp(22, 70, Mathf.InverseLerp(3.5f, 12, speed)), at, Vector3.ClampMagnitude(v, 8)); if (by != null && by.beast) Praise(by, Feat.Bowling, 1, q.prey.head, 12); return;
            }
        }
        /// <summary>It has come down. A crate that was thrown hard is matchwood, and another one turns up where it stood.</summary>
        private void Crashed(Item i, Vector3 land, float speed)
        {
            players.TryGetValue(i.last, out GamePlayer by); MakeNoise(land, Mathf.Clamp(speed * 0.13f, 0.3f, 1.3f), 0, NoiseKind.Machine); if (speed > 4) Rams(land + Vector3.up * Gates.Girth, 0.67f, by); bool breaks = i.kind == ItemKind.Crate && speed > 6.5f; host.Cue(Fx.Crash, land, Mathf.RoundToInt(speed * 10) + (breaks ? 1000 : 0), 0, i.id);
            if (!breaks) { i.state = ItemState.Rest; Nav.Bar(land, 0, 0.7f, 0.7f, 30); host.ItemChanged(i); return; } i.state = ItemState.Used; i.lands = -1; host.ItemChanged(i);
            After(40, () => { if (i.state != ItemState.Used) return; foreach (GamePlayer q in players.Values) if (Near(q.prey.head, i.home, 3)) { After(10, () => Restock(i)); return; } Restock(i); });
        }
        private void Restock(Item i) { if (i.state != ItemState.Used) return; i.state = ItemState.Rest; i.pos = i.home; i.by = 0; Nav.Bar(i.pos, 0, 0.7f, 0.7f, 30); host.ItemChanged(i); }
    }
}
