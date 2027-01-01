using System;
using System.Collections.Generic;
using UnityEngine;

namespace BeyondApe.Core
{
    /// <summary>
    /// What anybody can call up from the Mods page: a lump of any ore in any size, and any backpack. They are real things that everybody sees, picks up and throws.
    /// Nobody dug them up, though, so the Crusher eats them without paying. All of this runs on the host; everybody else asks.
    /// </summary>
    public sealed class Loot
    {
        /// <summary>The most there can be at once, and the most one player can have out. After that the oldest one is used again.</summary>
        public const int Most = 48, Each = 12;
        private const float Gap = 0.12f, Ahead = 0.85f, Arm = 1.3f;
        private readonly IWorldQuery world; private readonly Action<Item> tell; private readonly List<Item> items = new List<Item>(); private readonly List<int> owners = new List<int>(); private readonly List<float> born = new List<float>(); private readonly HashSet<int> eaten = new HashSet<int>(); private readonly Dictionary<int, float> next = new Dictionary<int, float>(); private int made;
        public IReadOnlyList<Item> Items => items;
        /// <summary>Where the Crusher swallows things, if there is one here, and what to do when it has.</summary>
        public Func<Vector3, Vector3?> mouth; public Action<Item> swallowed;

        public Loot(IWorldQuery world, Action<Item> tell) { this.world = world; this.tell = tell; }

        public static bool Is(ItemKind k) => k == ItemKind.Lump || k == ItemKind.Bag;
        /// <summary>How many different ones there are of a kind.</summary>
        public static int Kinds(ItemKind k) => k == ItemKind.Lump ? Wares.Lumps : k == ItemKind.Bag ? Wares.Packs.Length : 0;
        public int OwnerOf(int id) => owners[id];

        /// <summary>One more, in front of whoever asked. Null when that is not possible.</summary>
        public Item Make(int who, ItemKind kind, int which, Vector3 head, Vector3 fwd, float now)
        {
            if (which < 0 || which >= Kinds(kind) || next.TryGetValue(who, out float t) && now < t) return null; Item i = Free(who, kind, now); if (i == null) return null; next[who] = now + Gap;
            fwd.y = 0; fwd = fwd.sqrMagnitude < 0.01f ? Vector3.forward : fwd.normalized; float r = Toys.Of(kind).girth; Vector3 at = head + fwd * (world.Sweep(head, r, fwd * Ahead, 0.02f, out SweepHit h) ? Mathf.Max(0, h.distance - 0.02f) : Ahead);
            owners[i.id] = who; born[i.id] = now; i.whose = which; i.yaw = Mathf.Atan2(fwd.x, fwd.z);
            made++; float side = made * 0.754878f % 1 * 2 - 1, away = made * 0.569840f % 1; Send(i, at, Vector3.up * 1.4f + Vector3.Cross(Vector3.up, fwd) * (side * 1.7f) + fwd * (away * 1.6f - 0.1f), now); return i; // each to a place of its own, so that they do not lie inside one another
        }
        private Item Free(int who, ItemKind kind, float now)
        {
            int all = 0, own = 0; foreach (Item i in items) if (i.state != ItemState.Used) { all++; if (owners[i.id] == who) own++; }
            if (own >= Each || all >= Most) { int old = Oldest(who); if (old < 0 && own < Each) old = Oldest(0); if (old < 0) return null; Vanish(items[old]); }
            foreach (Item i in items) if (i.state == ItemState.Used && i.kind == kind) return i;
            var n = new Item { id = items.Count, kind = kind, state = ItemState.Used }; items.Add(n); owners.Add(who); born.Add(now); return n;
        }
        /// <summary>The oldest one that nobody holds, of this player or, for 0, of anybody.</summary>
        private int Oldest(int who) { int best = -1; foreach (Item i in items) if (i.state != ItemState.Used && i.state != ItemState.Held && (who == 0 || owners[i.id] == who) && (best < 0 || born[i.id] < born[best])) best = i.id; return best; }
        private void Vanish(Item i) { i.state = ItemState.Used; i.by = 0; i.way = null; eaten.Remove(i.id); tell(i); }

        public bool Take(int who, int id, int hand, Vector3 palm, float now)
        {
            if (id < 0 || id >= items.Count || hand < 0 || hand > 1) return false; Item i = items[id]; if (i.state != ItemState.Rest && i.state != ItemState.Air || (palm - Where(i, now)).magnitude > Arm) return false; foreach (Item q in items) if (q.state == ItemState.Held && q.by == who && q.hand == hand) return false;
            i.state = ItemState.Held; i.by = who; i.hand = hand; i.way = null; eaten.Remove(id); tell(i); return true;
        }
        public bool Drop(int who, int id, Vector3 palm, Vector3 head, Vector3 at, Vector3 vel, float now)
        {
            if (!Holds(who, id, out Item i)) return false; if ((at - palm).magnitude > 1.2f) at = palm; float r = Toys.Of(i.kind).girth; Vector3 d = at - head; float far = d.magnitude; if (far > 0.05f && world.Sweep(head, 0, d, 0.02f, out SweepHit h)) at = head + d / far * Mathf.Max(0, h.distance - r - 0.01f);
            for (int k = 0; k < 3 && world.Overlap(at, r, out Vector3 off, out float deep); k++) at += off * (deep + 0.004f); Send(i, at, Vector3.ClampMagnitude(vel, Toys.Of(i.kind).reach), now); return true;
        }
        /// <summary>What lay on something that is gone now falls down.</summary>
        public void Wake(Vector3 at, float far, float now) { foreach (Item i in items) if (i.state == ItemState.Rest && (i.pos - at).sqrMagnitude < far * far) Send(i, i.pos + Vector3.up * (Toys.Of(i.kind).girth + 0.02f), Vector3.up * 0.3f, now); }
        /// <summary>An open hand knocked it away.</summary>
        public bool Shove(int who, int id, Vector3 left, Vector3 right, Vector3 at, Vector3 vel, float now)
        {
            if (id < 0 || id >= items.Count) return false; Item i = items[id]; if (i.state != ItemState.Rest && i.state != ItemState.Air) return false; Vector3 here = Where(i, now); if ((at - here).magnitude > 1.7f || Mathf.Min((left - here).magnitude, (right - here).magnitude) > 2.4f) return false; Send(i, at, Vector3.ClampMagnitude(vel, 8), now); return true;
        }
        /// <summary>Put a backpack on that is in one's hand. Says which one it was, or -1.</summary>
        public int Wear(int who, int id) { if (!Holds(who, id, out Item i) || i.kind != ItemKind.Bag) return -1; int which = i.whose; Vanish(i); return which; }
        private bool Holds(int who, int id, out Item i) { i = id >= 0 && id < items.Count ? items[id] : null; return i != null && i.state == ItemState.Held && i.by == who; }

        /// <summary>Take back everything this player called up. What somebody else is holding stays with them, unless its owner has left.</summary>
        public void Clear(int who, bool left = false)
        {
            foreach (Item i in items) { if (i.state == ItemState.Used) continue; if (owners[i.id] == who && (left || i.state != ItemState.Held || i.by == who)) Vanish(i); else if (left && i.state == ItemState.Held && i.by == who) Vanish(i); } if (left) next.Remove(who);
        }

        /// <summary>Things land, and what fell into the machine is gone.</summary>
        public void Tick(float now)
        {
            foreach (Item i in items)
            {
                if (i.state != ItemState.Air || now < i.lands) continue; bool gone = eaten.Contains(i.id); if (gone) { Vanish(i); swallowed?.Invoke(i); continue; } if (i.flight >= 7.9f) { Vanish(i); continue; } // it never came down, so it has left the world
                i.state = ItemState.Rest; i.way = null; tell(i);
            }
        }
        private static Vector3 Where(Item i, float now) => i.state != ItemState.Air || i.way == null || i.way.Count == 0 ? i.pos : i.way[Mathf.Clamp(Mathf.RoundToInt((now - (i.lands - i.flight)) * 60), 0, i.way.Count - 1)];
        private void Send(Item i, Vector3 at, Vector3 vel, float now)
        {
            var way = new List<Vector3>(); Vector3 land = Toys.Path(i.kind, world, at, vel, out float t, out _, way) + Vector3.down * Toys.Of(i.kind).girth; eaten.Remove(i.id); Vector3? m = mouth?.Invoke(at);
            if (m.HasValue) for (int k = 0; k < way.Count; k++) { Vector3 d = way[k] - m.Value; if (Mathf.Abs(d.y) > 0.45f || d.x * d.x + d.z * d.z > 0.55f) continue; t = k / 60f; land = way[k]; eaten.Add(i.id); break; }
            i.state = ItemState.Air; i.by = 0; i.from = at; i.vel = vel; i.pos = land; i.way = way; i.flight = t; i.lands = now + t; tell(i);
        }
    }
}
