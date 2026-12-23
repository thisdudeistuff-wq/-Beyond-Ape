using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace BeyondApe.EditorTools
{
    /// <summary>
    /// The game is always started by the Boot scene. With this on, pressing Play in any of the game's scenes starts there, whatever is open.
    /// Other scenes, including the ones Unity's Test Runner makes, play as they are.
    /// </summary>
    [InitializeOnLoad]
    internal static class StartFromBoot
    {
        private const string Item = "Beyond Ape/Always Play From The Start", Key = "BeyondApe.StartFromBoot", Folder = "Assets/BeyondApe/Scenes/";

        static StartFromBoot()
        {
            EditorSceneManager.activeSceneChangedInEditMode += (_, _) => Apply(); EditorApplication.playModeStateChanged += s => { if (s == PlayModeStateChange.ExitingEditMode) Apply(); }; EditorApplication.delayCall += Apply;
        }

        private static bool On { get => EditorPrefs.GetBool(Key, true); set => EditorPrefs.SetBool(Key, value); }
        [MenuItem(Item, priority = 0)] private static void Toggle() { On = !On; Apply(); }
        [MenuItem(Item, true)] private static bool Tick() { Menu.SetChecked(Item, On); return true; }

        private const string Flat = "Beyond Ape/Play Without Headset";
        [MenuItem(Flat, priority = 1)] private static void ToggleFlat() => EditorPrefs.SetBool(Headset.SkipKey, !Headset.Skip);
        [MenuItem(Flat, true)] private static bool TickFlat() { Menu.SetChecked(Flat, Headset.Skip); return true; }

        private const string Help = "Beyond Ape/Copy Report For Help";
        /// <summary>For asking for help: what the game thinks is going on, ready to paste into a message.</summary>
        [MenuItem(Help, priority = 20)] private static void Copy() { string s = App.Instance.Report(); EditorGUIUtility.systemCopyBuffer = s; UnityEngine.Debug.Log("Beyond Ape: copied. Paste it wherever you are asking for help.\n" + s); }
        [MenuItem(Help, true)] private static bool Playing() => EditorApplication.isPlaying && App.Instance;

        private static void Apply()
        {
            SceneAsset boot = On && SceneManager.GetActiveScene().path.StartsWith(Folder) ? AssetDatabase.LoadAssetAtPath<SceneAsset>(Folder + "Boot.unity") : null;
            if (EditorSceneManager.playModeStartScene != boot) EditorSceneManager.playModeStartScene = boot;
        }
    }
}
