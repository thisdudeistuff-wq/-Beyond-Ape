using System.Collections.Generic;
using BeyondApe.Core;
using BeyondApe.EditorTools;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace BeyondApe.Tests
{
    /// <summary>Nothing missing, nothing broken, and maps you can neither fall out of nor get stuck in.</summary>
    public sealed class ProjectTests
    {
        private static void None(List<string> bad) => Assert.IsEmpty(bad, string.Join("\n", bad));

        [Test] public void SettingsAreRightForPc() => None(ProjectCheck.Settings(BuildTargetGroup.Standalone));
        [Test] public void SettingsAreRightForQuest() => None(ProjectCheck.Settings(BuildTargetGroup.Android));
        [Test] public void PrefabsMaterialsAndShadersAreWhole() => None(ProjectCheck.Assets());
        [Test] public void ScenesAreWhole() => None(ProjectCheck.InScenes());

        [Test]
        public void EverySpawnPointIsOnTheGround([Values("Lobby", "YellowHalls", "Pipeworks", "DrownedBaths")] string scene)
        {
            Level l = TestLevels.OpenScene(scene); int n = 0;
            foreach (LevelMarker m in l.markerRoot.GetComponentsInChildren<LevelMarker>(true))
            {
                if (m.kind != "spawn") continue; n++; Vector3 head = m.transform.position + Vector3.up * 0.75f; Assert.IsFalse(Physics.CheckSphere(head, 0.16f, Layers.Solid, QueryTriggerInteraction.Ignore), $"{scene}: spawn {m.index} is inside something");
                Assert.IsTrue(Physics.Raycast(head, Vector3.down, out RaycastHit h, 1.2f, Layers.Solid, QueryTriggerInteraction.Ignore), $"{scene}: nothing under spawn {m.index}"); Assert.Greater(h.normal.y, 0.7f);
            }
            Assert.GreaterOrEqual(n, Catalog.MaxPlayers, $"{scene} has room for {n} players");
        }

        /// <summary>The game's own copy of the floors and walls has to say the same as Unity's physics, or movement would change when it takes over.</summary>
        [Test]
        public void OurOwnFloorsMatchUnitys([Values("Lobby", "YellowHalls", "Pipeworks", "DrownedBaths")] string scene)
        {
            Level l = TestLevels.OpenScene(scene); Physics.SyncTransforms(); PhysicsWorld.Learn(l); Assert.IsTrue(System.Threading.SpinWait.SpinUntil(() => PhysicsWorld.Ready, 20000), "the copy was never made");
            PhysicsWorld.Judge(l.One("spawn").transform.position + Vector3.up * 0.75f, l.Nav); Assert.IsFalse(PhysicsWorld.Backup, PhysicsWorld.Verdict); StringAssert.Contains("answers right", PhysicsWorld.Verdict);
        }
    }
}
