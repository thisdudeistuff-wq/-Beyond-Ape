using System.Collections.Generic;
using System.Linq;
using BeyondApe.Core;
using NUnit.Framework;
using UnityEngine;

namespace BeyondApe.Tests
{
    /// <summary>Ore and backpacks from the Mods page: anybody can call up any of them, the host keeps count, and none of it turns into amber.</summary>
    public sealed class LootTests
    {
        /// <summary>A floor at zero, and nothing else.</summary>
        private sealed class Floor : IWorldQuery
        {
            public bool Sweep(Vector3 from, float radius, Vector3 move, float skin, out SweepHit hit)
            {
                hit = default; float gap = from.y - radius, far = move.magnitude; if (move.y >= -1e-6f || gap + move.y > skin) return false; hit.distance = Mathf.Clamp(gap / -move.y, 0, 1) * far; hit.normal = Vector3.up; hit.point = from + move.normalized * hit.distance + Vector3.down * radius; return true;
            }
            public bool ClosestClimb(Vector3 at, float reach, out SweepHit hit) { hit = default; return false; }
            public bool Sees(Vector3 a, Vector3 b) => true;
            public bool Overlap(Vector3 at, float radius, out Vector3 dir, out float depth) { dir = Vector3.up; depth = radius - at.y; return depth > 0; }
        }
        private readonly List<string> told = new List<string>(); private Loot loot; private float now;
        private static readonly Vector3 Head = new Vector3(3, 1, 2);
        private void Begin() { told.Clear(); now = 10; loot = new Loot(new Floor(), i => told.Add($"{i.id} {i.state}")); }
        private Item Make(int who, ItemKind k, int which) { now += 0.2f; loot.Tick(now); return loot.Make(who, k, which, Head, Vector3.forward, now); }
        private void Wait(float s) { for (float t = 0; t < s; t += 0.05f) loot.Tick(now += 0.05f); }

        [Test] public void AnybodyGetsAnyOreAndAnyBackpack()
        {
            Begin(); foreach (ItemKind k in new[] { ItemKind.Lump, ItemKind.Bag }) { Assert.AreEqual(k == ItemKind.Lump ? Wares.Lumps : Wares.Packs.Length, Loot.Kinds(k)); for (int n = 0; n < Loot.Kinds(k); n++) { Item i = Make(4, k, n); Assert.IsNotNull(i, $"{k} {n}"); Assert.AreEqual(n, i.whose); Assert.AreEqual(ItemState.Air, i.state); Wait(3); Assert.AreEqual(ItemState.Rest, i.state); Assert.AreEqual(0, i.pos.y, 0.03f, "it does not lie on the floor"); Assert.Less((i.pos - Head).magnitude, 3.6f); foreach (Item q in loot.Items) if (q != i && q.state == ItemState.Rest) Assert.Greater((q.pos - i.pos).magnitude, 0.18f, "one lies inside another"); } }
            Assert.AreEqual(Loot.Each, loot.Items.Count(i => i.state != ItemState.Used)); foreach (int bad in new[] { -1, Wares.Lumps, 99 }) Assert.IsNull(Make(4, ItemKind.Lump, bad)); Assert.IsNull(Make(4, ItemKind.Bag, 5)); Assert.IsNull(Make(4, ItemKind.Fuse, 0)); Assert.IsNull(Make(4, ItemKind.Body, 0));
        }
        [Test] public void ThereIsNeverMoreThanTheHeadsetsCanTake()
        {
            Begin(); for (int n = 0; n < 60; n++) { Assert.IsNotNull(Make(1, ItemKind.Lump, n % 7)); Assert.LessOrEqual(loot.Items.Count(i => i.state != ItemState.Used), Loot.Each); }
            for (int who = 2; who <= 12; who++) for (int n = 0; n < 20; n++) { Make(who, n % 3 == 0 ? ItemKind.Bag : ItemKind.Lump, n % 5); Assert.LessOrEqual(loot.Items.Count(i => i.state != ItemState.Used), Loot.Most); } Assert.LessOrEqual(loot.Items.Count, Loot.Most * 2, "the list keeps growing");
            now += 1; loot.Tick(now); Assert.IsNotNull(loot.Make(1, ItemKind.Lump, 0, Head, Vector3.forward, now)); Assert.IsNull(loot.Make(1, ItemKind.Lump, 0, Head, Vector3.forward, now + 0.01f), "as fast as somebody can send");
        }
        [Test] public void OnlyOneHandHasItAndOnlyThatHandLetsGo()
        {
            Begin(); Item i = Make(1, ItemKind.Lump, 4); Wait(3); Assert.IsFalse(loot.Take(2, i.id, 0, i.pos + Vector3.right * 3, now), "from across the room"); Assert.IsFalse(loot.Take(2, 99, 0, i.pos, now)); Assert.IsTrue(loot.Take(2, i.id, 0, i.pos, now)); Assert.IsFalse(loot.Take(1, i.id, 0, i.pos, now), "out of somebody's hand"); Assert.IsFalse(loot.Drop(1, i.id, i.pos, Head, i.pos, Vector3.zero, now)); Item j = Make(1, ItemKind.Lump, 2); Wait(3); Assert.IsFalse(loot.Take(2, j.id, 0, j.pos, now), "two in one hand"); Assert.IsTrue(loot.Take(2, j.id, 1, j.pos, now));
            Vector3 palm = Head + new Vector3(0.3f, 0, 0.4f); Assert.IsTrue(loot.Drop(2, i.id, palm, Head, palm + Vector3.forward * 30, Vector3.forward * 900, now)); Assert.Less((i.from - palm).magnitude, 0.5f, "it left the hand somewhere else"); Assert.LessOrEqual(i.vel.magnitude, 15.01f); Wait(8); Assert.AreEqual(ItemState.Rest, i.state); Assert.Greater(i.pos.z, Head.z + 4);
        }
        [Test] public void ABackpackIsPutOnOutOfTheHand()
        {
            Begin(); Item b = Make(1, ItemKind.Bag, 3), l = Make(1, ItemKind.Lump, 3); Wait(3); Assert.AreEqual(-1, loot.Wear(1, b.id), "from the floor"); Assert.IsTrue(loot.Take(1, b.id, 0, b.pos, now)); Assert.IsTrue(loot.Take(1, l.id, 1, l.pos, now)); Assert.AreEqual(-1, loot.Wear(2, b.id)); Assert.AreEqual(-1, loot.Wear(1, l.id), "ore on the back"); Assert.AreEqual(3, loot.Wear(1, b.id)); Assert.AreEqual(ItemState.Used, b.state); Assert.AreEqual(-1, loot.Wear(1, b.id), "one backpack twice");
        }
        [Test] public void EverythingGoesWhenItsOwnerDoes()
        {
            Begin(); Item a = Make(1, ItemKind.Lump, 0), b = Make(1, ItemKind.Lump, 1), c = Make(2, ItemKind.Lump, 2); Wait(3); Assert.IsTrue(loot.Take(2, b.id, 0, b.pos, now)); loot.Clear(1); Assert.AreEqual(ItemState.Used, a.state); Assert.AreEqual(ItemState.Held, b.state, "out of a friend's hand"); Assert.AreEqual(ItemState.Rest, c.state); loot.Clear(1, true); Assert.AreEqual(ItemState.Used, b.state); Assert.AreEqual(ItemState.Rest, c.state);
        }
        [Test] public void TheMachineEatsWhatFallsIn()
        {
            Begin(); Vector3 mouth = Head + new Vector3(0, 0.4f, 2.5f); var ate = new List<Item>(); loot.mouth = _ => mouth; loot.swallowed = ate.Add; Item i = Make(1, ItemKind.Lump, 6); Wait(3); Assert.AreEqual(0, ate.Count); Assert.IsTrue(loot.Take(1, i.id, 0, i.pos, now)); Assert.IsTrue(loot.Drop(1, i.id, Head, Head, Head, new Vector3(0, 3, 5), now)); Wait(2); Assert.AreEqual(1, ate.Count); Assert.AreEqual(6, ate[0].whose); Assert.AreEqual(ItemState.Used, i.state); Assert.AreEqual($"{i.id} Used", told.Last());
        }
    }
}
