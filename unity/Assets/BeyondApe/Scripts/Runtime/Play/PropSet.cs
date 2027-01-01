using System.Collections.Generic;
using BeyondApe.Core;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>Puts this expedition's puzzle parts and items into the map, and passes the host's news on to them.</summary>
    public sealed class PropSet : MonoBehaviour
    {
        private readonly Dictionary<int, PuzzlePart> parts = new Dictionary<int, PuzzlePart>(); private readonly List<Carryable> items = new List<Carryable>(); private GameDirector d; private LiftDoors lift; private KeypadPart keypad; private readonly TonePad[] pads = new TonePad[8];
        public IReadOnlyList<Carryable> Items => items;
        public bool DoorsOpen => lift && lift.Open;

        public void Build(GameDirector g)
        {
            d = g; lift = FindAnyObjectByType<LiftDoors>();
            for (int i = 0; i < g.EntityCount; i++)
            {
                EntityNet e = g.EntityAt(i); try { Make(e); } catch (System.Exception x) { Debug.LogError($"Beyond Ape: the {e.kind} at {e.pos} could not be put in the map."); Debug.LogException(x); } // one bad part must not cost the troop all the others
            }
            for (int i = 0; i < g.ItemCount; i++) Put(g.ItemAt(i)); g.EntityUpdated += Entity; g.ItemUpdated += Item; g.ItemAdded += Put;
        }
        /// <summary>An item, where the host says it is. Pieces of people have no model of their own: they are whatever came off.</summary>
        private void Put(ItemNet n)
        {
            if (n.id != items.Count) return; Carryable c; if (n.kind != ItemKind.Body) c = Instantiate(Library.Active.Prop(n.kind.ToString().ToLowerInvariant()), n.pos, Quaternion.identity, transform).GetComponent<Carryable>(); else { var o = new GameObject("Body"); o.transform.SetParent(transform, false); c = o.AddComponent<BodyItem>(); c.prompt = "Grip to pick up"; } items.Add(c); c.Apply(n, true);
        }
        /// <summary>Where a part of the round is right now.</summary>
        public bool Find(int id, out Vector3 at) { bool ok = parts.TryGetValue(id, out PuzzlePart p) && p; at = ok ? p.transform.position : default; return ok; }
        private void OnDestroy() { if (d) { d.EntityUpdated -= Entity; d.ItemUpdated -= Item; d.ItemAdded -= Put; } }

        private void Make(EntityNet e)
        {
            if (e.kind == EntityKind.Exit) { if (lift) lift.Set(e.state != 0, true); return; } if (e.kind == EntityKind.Steam) { SteamVent v = SteamVent.Find(e.index); if (v) v.On = e.state == 1; return; }
            string id = e.kind == EntityKind.Gate ? (e.value == Gates.Boards ? "boards" : "door") + (e.size.x > 1.5f ? "_wide" : "") : e.kind == EntityKind.Socket ? d.Map == MapId.Baths ? "socket_idol" : "socket_canister" : e.kind == EntityKind.Lever && d.Map == MapId.Harvest ? "bell_rope" : e.kind.ToString().ToLowerInvariant(); PuzzlePart p = Instantiate(Library.Active.Prop(id), e.pos, Quaternion.Euler(0, e.yaw * Mathf.Rad2Deg, 0), transform).GetComponentInChildren<PuzzlePart>(true); parts[e.id] = p; p.Bind(d, e); if (p is KeypadPart k) keypad = k; else if (p is TonePad t) pads[e.index] = t;
        }
        /// <summary>Something that was not here when the round began.</summary>
        public void Add(EntityNet e) { if (!parts.ContainsKey(e.id)) Make(e); }
        private void Entity(EntityNet e)
        {
            if (e.kind == EntityKind.Exit) { if (lift) lift.Set(e.state != 0, false); return; } if (e.kind == EntityKind.Steam) { SteamVent v = SteamVent.Find(e.index); if (v) v.On = e.state == 1; return; } if (parts.TryGetValue(e.id, out PuzzlePart p)) p.Apply(e);
        }
        private void Item(ItemNet n) { if (n.id < items.Count) items[n.id].Apply(n); }
        public void Keyed(int digit) { if (keypad) keypad.Keyed(digit); }
        public void Tone(int n) { if (n >= 0 && n < pads.Length && pads[n]) pads[n].Glow(); }
        public void DropAll() { if (HandsOn.Instance) for (int h = 0; h < 2; h++) HandsOn.Instance.Release(h, false); }

        /// <summary>Is there an open place for this item here?</summary>
        public bool SlotFor(ItemKind k, Vector3 p, float r)
        {
            int stage = d.Goal.stage; for (int i = 0; i < d.EntityCount; i++)
            {
                EntityNet e = d.EntityAt(i); if (e.kind == EntityKind.Breaker && k == ItemKind.Fuse && stage == 0 && e.value < 3 && (p - e.pos).magnitude < r + 0.14f) return true;
                if (e.kind == EntityKind.Socket && e.state == 0 && (k == ItemKind.Canister && stage == 1 || k == ItemKind.Idol && stage == 0) && (p - e.pos - Vector3.up * 0.15f).magnitude < r + 0.08f) return true;
            }
            return false;
        }
    }

    /// <summary>One part of a puzzle, shown the way the host says it is.</summary>
    public abstract class PuzzlePart : MonoBehaviour
    {
        protected GameDirector d; public EntityNet E { get; private set; }
        protected int Stage => d ? d.Goal.stage : 0; protected static PlayerRig P => PlayerRig.Instance;
        public void Bind(GameDirector g, EntityNet e) { d = g; E = e; Begin(); Changed(e, true); }
        public void Apply(EntityNet e) { EntityNet was = E; E = e; Changed(was, false); }
        protected virtual void Begin() { }
        /// <summary>The host changed something. E is already the new state.</summary>
        protected abstract void Changed(EntityNet was, bool first);
        protected void Use(float v = 0) => d.UseRpc(E.id, v);
        protected Vector3 Near(float x, float y, float z) => transform.TransformPoint(new Vector3(x, y, z));
    }
}
