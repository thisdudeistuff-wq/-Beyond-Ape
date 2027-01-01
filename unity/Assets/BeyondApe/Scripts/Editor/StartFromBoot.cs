using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace BeyondApe.EditorTools
{
    /// <summary>
    /// The game is always started by the Boot scene. With this on, pressing Play in any of the game's scenes starts there, whatever else is open,
    /// even when several of them are open side by side.
    /// Other scenes, including the ones Unity's Test Runner makes, play as they are.
    /// </summary>
    [InitializeOnLoad]
    internal static class StartFromBoot
    {
        private const string Item = "Beyond Ape/Always Play From The Start", Key = "BeyondApe.StartFromBoot", Folder = "Assets/BeyondApe/Scenes/";

        static StartFromBoot()
        {
            EditorSceneManager.activeSceneChangedInEditMode += (_, _) => Apply(); EditorSceneManager.sceneOpened += (_, _) => EditorApplication.delayCall += Apply; EditorApplication.playModeStateChanged += s => { if (s == PlayModeStateChange.ExitingEditMode) Apply(); }; EditorApplication.delayCall += Apply;
        }

        private static bool On { get => EditorPrefs.GetBool(Key, true); set => EditorPrefs.SetBool(Key, value); }
        [MenuItem(Item, priority = 0)] private static void Toggle() { On = !On; Apply(); }
        [MenuItem(Item, true)] private static bool Tick() { Menu.SetChecked(Item, On); return true; }

        private const string Flat = "Beyond Ape/Play Without Headset";
        [MenuItem(Flat, priority = 1)] private static void ToggleFlat() => EditorPrefs.SetBool(Headset.SkipKey, !Headset.Skip);
        [MenuItem(Flat, true)] private static bool TickFlat() { Menu.SetChecked(Flat, Headset.Skip); return true; }

        private const string Wifi = "Beyond Ape/Play On This Wi-Fi Only";
        /// <summary>This switch is for trying things out with two copies on one computer. Left on by mistake it quietly turns internet play off, so it only lasts until Unity is closed.</summary>
        [InitializeOnLoadMethod] private static void Forget()
        {
            if (SessionState.GetBool("BeyondApe.WifiLooked", false) || UnityEngine.Application.dataPath.Replace('\\', '/').Contains("/Library/VP/")) return; // the second player of Multiplayer Play Mode is a Unity of its own, and it has to see the switch
            SessionState.SetBool("BeyondApe.WifiLooked", true); if (!OnlineService.Off) return; EditorPrefs.DeleteKey(OnlineService.OffKey); UnityEngine.Debug.Log("Beyond Ape: \"Play On This Wi-Fi Only\" was still ticked from last time. It is off now, so codes work from anywhere again.");
        }
        [MenuItem(Wifi, priority = 3)] private static void ToggleWifi() => EditorPrefs.SetBool(OnlineService.OffKey, !OnlineService.Off);
        [MenuItem(Wifi, true)] private static bool TickWifi() { Menu.SetChecked(Wifi, OnlineService.Off); return !EditorApplication.isPlaying; }

        private const string Help = "Beyond Ape/Copy Report For Help";
        /// <summary>For asking for help: what the game thinks is going on, ready to paste into a message.</summary>
        [MenuItem(Help, priority = 20)] private static void Copy() { string s = App.Instance.Report(); EditorGUIUtility.systemCopyBuffer = s; UnityEngine.Debug.Log("Beyond Ape: copied. Paste it wherever you are asking for help.\n" + s); }
        private const string Scare = "Beyond Ape/Show The Ban Screen";
        [MenuItem(Scare, priority = 21)] private static void ShowBan() => BanScreen.Show("You did nothing wrong: you only asked to see what somebody sees who brings a mod that isn't ours.");
        [MenuItem(Help, true)] private static bool Playing() => EditorApplication.isPlaying && App.Instance;
        [MenuItem(Scare, true)] private static bool CanScare() => Playing();

        /// <summary>One of the game's scenes that is open right now, Boot if it is among them.</summary>
        private static Scene Ours()
        {
            Scene found = default; for (int i = 0; i < SceneManager.sceneCount; i++) { Scene s = SceneManager.GetSceneAt(i); if (s.isLoaded && s.path.StartsWith(Folder) && (!found.IsValid() || s.name == "Boot")) found = s; } return found;
        }

        private static void Apply()
        {
            // Dragged next to a new, never saved scene, the game's scenes are not the active one. Play would then start all of them at once,
            // and Netcode would ask to add that nameless scene to the build. Saying yes leaves an empty line in the build list.
            if (!EditorApplication.isPlaying && SceneManager.GetActiveScene().path.Length == 0) { Scene s = Ours(); if (s.IsValid()) SceneManager.SetActiveScene(s); }
            if (EditorBuildSettings.scenes.Any(s => string.IsNullOrEmpty(s.path))) EditorBuildSettings.scenes = EditorBuildSettings.scenes.Where(s => !string.IsNullOrEmpty(s.path)).ToArray();
            SceneAsset boot = On && SceneManager.GetActiveScene().path.StartsWith(Folder) ? AssetDatabase.LoadAssetAtPath<SceneAsset>(Folder + "Boot.unity") : null;
            if (EditorSceneManager.playModeStartScene != boot) EditorSceneManager.playModeStartScene = boot;
        }
    }
}
