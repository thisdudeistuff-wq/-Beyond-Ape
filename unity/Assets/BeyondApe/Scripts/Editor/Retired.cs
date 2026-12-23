using System.Linq;
using UnityEditor;
using UnityEngine;

namespace BeyondApe.EditorTools
{
    /// <summary>
    /// Pasting an update over an older copy of the project adds and replaces files, but never removes any. This takes out the ones
    /// that the game no longer uses, so they can't show up as missing scripts.
    /// </summary>
    [InitializeOnLoad]
    internal static class Retired
    {
        private static readonly string[] Files = { "Assets/BeyondApe/Prefabs/UI/Mission Console.prefab", "Assets/BeyondApe/Scripts/Runtime/UI/MissionConsole.cs", "Assets/BeyondApe/Prefabs/Props/Cage.prefab", "Assets/BeyondApe/Scripts/Runtime/Play/CagePart.cs" };
        static Retired() => EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return; string[] old = Files.Where(f => AssetDatabase.AssetPathExists(f)).ToArray(); if (old.Length == 0) return;
            foreach (string f in old) AssetDatabase.DeleteAsset(f); Debug.Log("Beyond Ape: removed files from an older version that are no longer used: " + string.Join(", ", old.Select(System.IO.Path.GetFileName)) + ".");
        };
    }
}
