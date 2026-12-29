using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace BeyondApe.EditorTools
{
    /// <summary>Builds the game for a headset or a PC, from the menu or from the command line.</summary>
    public static class Builds
    {
        public const string QuestPath = "Builds/Quest/BeyondApe.apk", PcPath = "Builds/PC/BeyondApe.exe"; private const string CodeKey = "BeyondApe.QuestBuildNumber";

        [MenuItem("Beyond Ape/Build For Quest", priority = 20)] private static void Quest() => FromMenu(BuildTarget.Android, QuestPath, BuildOptions.None);
        [MenuItem("Beyond Ape/Build And Run On Connected Quest", priority = 21)] private static void QuestRun() => FromMenu(BuildTarget.Android, QuestPath, BuildOptions.AutoRunPlayer);
        [MenuItem("Beyond Ape/Build For PC VR (Windows)", priority = 22)] private static void Pc() => FromMenu(BuildTarget.StandaloneWindows64, PcPath, BuildOptions.None);

        /// <summary>Builds for Quest and hands the build to Meta's own upload tool, which gives a private link for friends. It never goes to the store.</summary>
        [MenuItem("Beyond Ape/Share Quest Build With Friends", priority = 23)] private static void Share()
        {
            if (Application.platform != RuntimePlatform.WindowsEditor) { EditorUtility.DisplayDialog("Beyond Ape", "Sharing works from Unity on Windows.", "OK"); return; }
            var last = new FileInfo(QuestPath); int go = last.Exists && EditorPrefs.HasKey(CodeKey) ? EditorUtility.DisplayDialogComplex("Beyond Ape", $"Upload the Quest build from {last.LastWriteTime:g} ({last.Length / 1048576} MB), or make a new one first?", "Make A New One", "Cancel", "Upload That One") : 0; if (go == 1) return;
            if (go == 0 && !FromMenu(BuildTarget.Android, QuestPath, BuildOptions.None, false)) return; int code = EditorPrefs.GetInt(CodeKey, 0);
            Process.Start(new ProcessStartInfo("powershell.exe", $"-NoProfile -ExecutionPolicy Bypass -File \"{Path.GetFullPath("Tools/ShareQuest.ps1")}\" -Apk \"{Path.GetFullPath(QuestPath)}\" -Code {code}") { UseShellExecute = true });
        }

        private static bool FromMenu(BuildTarget target, string path, BuildOptions options, bool show = true)
        {
            string wrong = Missing(target); if (wrong != null) { EditorUtility.DisplayDialog("Beyond Ape", wrong, "OK"); return false; }
            if (target == BuildTarget.Android && !ShortPath.Fine()) return false;
            OnlinePlay.FromThisComputer(); bool online = true; if (OnlinePlay.Problem(true) is string lacks) { int go = EditorUtility.DisplayDialogComplex("Beyond Ape", "Online play isn't ready, so in this build codes would only work on one Wi-Fi.\n\n" + lacks, "Set It Up", "Cancel", "Build Anyway"); if (go == 0) OnlinePlay.Open(); if (go != 2) return false; online = false; }
            if (target == BuildTarget.Android && MoneyShop.Wanted && MoneyShop.Problem() is string shop) { int go = EditorUtility.DisplayDialogComplex("Beyond Ape", "Coins for real money aren't ready, so in this build nothing can be bought.\n\n" + shop, "Set It Up", "Cancel", "Build Anyway"); if (go == 0) MoneyShop.Open(); if (go != 2) return false; }
            if (!UnityEditor.SceneManagement.EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return false;
            if (EditorUserBuildSettings.development) options |= BuildOptions.Development;
            BuildReport r = Make(target, path, options);
            bool made = r.summary.result == BuildResult.Succeeded; if (made && online) { if (HasEpic(target, path)) Debug.Log("Beyond Ape: online play is in this build."); else EditorUtility.DisplayDialog("Beyond Ape", "The build is done, but Epic's library is not in it, so codes will only work on one Wi-Fi.\n\nOpen Beyond Ape > Online Play, press Test, and build again.", "OK"); }
            if (made && show && (options & BuildOptions.AutoRunPlayer) == 0) EditorUtility.RevealInFinder(path);
            else if (r.summary.result == BuildResult.Failed) EditorUtility.DisplayDialog("Beyond Ape", "The build failed. The Console window says why.", "OK"); return made;
        }

        /// <summary>
        /// For build machines: -executeMethod BeyondApe.EditorTools.Builds.CommandLine -buildTarget Android (or StandaloneWindows64), with an optional -customBuildPath.
        /// </summary>
        public static void CommandLine()
        {
            string[] a = Environment.GetCommandLineArgs(); string Arg(string n) { int i = Array.IndexOf(a, n); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
            BuildTarget target = EditorUserBuildSettings.activeBuildTarget; string wrong = Missing(target); if (wrong != null) { Debug.LogError(wrong); EditorApplication.Exit(1); return; }
            BuildOptions options = a.Contains("-development") ? BuildOptions.Development : BuildOptions.None;
            BuildReport r = Make(target, Arg("-customBuildPath") ?? (target == BuildTarget.Android ? QuestPath : PcPath), options); EditorApplication.Exit(r.summary.result == BuildResult.Succeeded ? 0 : 1);
        }

        /// <summary>Looks inside the finished build for Epic's library.</summary>
        private static bool HasEpic(BuildTarget t, string path)
        {
            try
            {
                if (t != BuildTarget.Android) return Directory.GetFiles(Path.GetDirectoryName(Path.GetFullPath(path)), "EOSSDK-Win64-Shipping.dll", SearchOption.AllDirectories).Length > 0;
                using System.IO.Compression.ZipArchive z = System.IO.Compression.ZipFile.OpenRead(path); return z.GetEntry("lib/arm64-v8a/libEOSSDK.so") != null;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is InvalidDataException) { Debug.LogWarning("The build could not be looked into: " + e.Message); return true; }
        }

        private static string Missing(BuildTarget t)
        {
            if (t != BuildTarget.Android && t != BuildTarget.StandaloneWindows64) return $"Beyond Ape builds for Quest (Android) and Windows, not {t}.";
            if (BuildPipeline.IsBuildTargetSupported(BuildPipeline.GetBuildTargetGroup(t), t)) return null;
            return t == BuildTarget.Android ? $"This Unity {Application.unityVersion} has no Android Build Support. In Unity Hub open Installs, press the gear next to {Application.unityVersion}, choose Add modules, and add Android Build Support with OpenJDK and Android SDK & NDK Tools."
                : $"This Unity {Application.unityVersion} can't build for Windows. In Unity Hub open Installs, press the gear next to {Application.unityVersion}, choose Add modules, and add Windows Build Support.";
        }

        private static BuildReport Make(BuildTarget target, string path, BuildOptions options)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))); BuildTargetGroup group = BuildPipeline.GetBuildTargetGroup(target);
            if (EditorUserBuildSettings.activeBuildTarget != target) EditorUserBuildSettings.SwitchActiveBuildTarget(group, target);
            if (target == BuildTarget.Android) { EditorUserBuildSettings.buildAppBundle = false; EditorUserBuildSettings.exportAsGoogleAndroidProject = false; }
            // Meta takes a build only when its number is higher than the last one's. Minutes since 2025 always are, also in a fresh copy of the project.
            int number = PlayerSettings.Android.bundleVersionCode, next = Math.Max(number, (int)(DateTime.UtcNow - new DateTime(2025, 1, 1)).TotalMinutes); BuildReport r;
            try
            {
                if (target == BuildTarget.Android) PlayerSettings.Android.bundleVersionCode = next;
                r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(), locationPathName = path, target = target, targetGroup = group, options = options });
            }
            finally { if (target == BuildTarget.Android) PlayerSettings.Android.bundleVersionCode = number; }
            if (target == BuildTarget.Android && r.summary.result == BuildResult.Succeeded) EditorPrefs.SetInt(CodeKey, next);
            BuildSummary m = r.summary; string line = $"{m.result}: {path}, {m.totalSize / 1048576f:0} MB in {m.totalTime.TotalMinutes:0.0} minutes, {m.totalErrors} errors, {m.totalWarnings} warnings.";
            if (m.result == BuildResult.Succeeded) Debug.Log(line); else Debug.LogError(line); return r;
        }
    }
}
