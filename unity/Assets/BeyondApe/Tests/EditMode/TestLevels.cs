using System.Linq;
using BeyondApe.Core;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace BeyondApe.Tests
{
    /// <summary>Opens the real map scenes, so the rules are tested against the same colliders, markers and rooms players get.</summary>
    public static class TestLevels
    {
        private static MapId open; private static TestLevel level; private static Level owner;

        public static TestLevel Open(MapId map)
        {
            if (owner && open == map) return level;
            Level l = OpenScene(Catalog.Maps[(int)map].scene); open = map; owner = l;
            return level = new TestLevel { nav = new LevelFile(l.grids.bytes).Nav(PhysicsWorld.Instance), world = PhysicsWorld.Instance, markers = l.markerRoot.GetComponentsInChildren<LevelMarker>(true).Select(m => m.Data).ToArray(), zones = l.zones };
        }
        public static Level OpenScene(string scene)
        {
            owner = null; EditorSceneManager.OpenScene($"Assets/BeyondApe/Scenes/{scene}.unity", OpenSceneMode.Single); Physics.SyncTransforms(); return Object.FindAnyObjectByType<Level>();
        }
    }
}
