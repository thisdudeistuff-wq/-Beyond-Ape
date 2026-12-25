using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace BeyondApe.EditorTools
{
    /// <summary>Builds the game for a headset or a PC, from the menu or from the command line.</summary>
    public static class Builds
    {
        public const string QuestPath = "Builds/Quest/BeyondApe.apk", PcPath = "Builds/PC/BeyondApe.exe";

        [MenuItem("Beyond Ape/Build For Quest", priority = 20)] private static void Quest() => FromMenu(BuildTarget.Android, QuestPath, BuildOptions.None);
        [MenuItem("Beyond Ape/Build And Run On Connected Quest", priority = 21)] private static void QuestRun() => FromMenu(BuildTarget.Android, QuestPath, BuildOptions.AutoRunPlayer);
        [MenuItem("Beyond Ape/Build For PC VR (Windows)", priority = 22)] private static void Pc() => FromMenu(BuildTarget.StandaloneWindows64, PcPath, BuildOptions.None);

        private static void FromMenu(BuildTarget target, string path, BuildOptions options)
        {
            string wrong = Missing(target); if (wrong != null) { EditorUtility.DisplayDialog("Beyond Ape", wrong, "OK"); return; }
            if (!OnlinePlay.HasFiles || !OnlinePlay.HasKeys) { int go = EditorUtility.DisplayDialogComplex("Beyond Ape", "Online play isn't set up yet, so in this build codes only work on one Wi-Fi.", "Set It Up", "Cancel", "Build Anyway"); if (go == 0) OnlinePlay.Open(); if (go != 2) return; }
            if (!UnityEditor.SceneManagement.EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (EditorUserBuildSettings.development) options |= BuildOptions.Development;
            BuildReport r = Make(target, path, options);
            if (r.summary.result == BuildResult.Succeeded && (options & BuildOptions.AutoRunPlayer) == 0) EditorUtility.RevealInFinder(path);
            else if (r.summary.result == BuildResult.Failed) EditorUtility.DisplayDialog("Beyond Ape", "The build failed. The Console window says why.", "OK");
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
            BuildReport r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(), locationPathName = path, target = target, targetGroup = group, options = options });
            BuildSummary m = r.summary; string line = $"{m.result}: {path}, {m.totalSize / 1048576f:0} MB in {m.totalTime.TotalMinutes:0.0} minutes, {m.totalErrors} errors, {m.totalWarnings} warnings.";
            if (m.result == BuildResult.Succeeded) Debug.Log(line); else Debug.LogError(line); return r;
        }
    }
}
