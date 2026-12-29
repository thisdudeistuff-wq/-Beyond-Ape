using System;
using System.IO;
using System.Runtime.InteropServices;
using Epic.OnlineServices;
using UnityEngine;

namespace BeyondApe.Epic
{
    /// <summary>
    /// Gets Epic's library ready to be called. A built game finds it by itself. In the Editor it is loaded by hand, and it stays loaded until Unity closes:
    /// Epic's library can't be started a second time once it was shut down, and pressing Play twice should work.
    /// </summary>
    internal static class EpicLibrary
    {
#if UNITY_EDITOR_WIN
        [DllImport("kernel32", CharSet = CharSet.Unicode, SetLastError = true)] private static extern IntPtr LoadLibraryW(string path);
        [DllImport("kernel32", CharSet = CharSet.Ansi, SetLastError = true)] private static extern IntPtr GetProcAddress(IntPtr library, string name);
        public static string Load()
        {
            string file = Path.GetFullPath("Packages/com.beyondape.epic/Windows/EOSSDK-Win64-Shipping.dll"); if (!File.Exists(file)) return "Epic's Windows file is missing. Get Epic's files again under Beyond Ape > Online Play.";
            IntPtr lib = LoadLibraryW(file); if (lib == IntPtr.Zero) { Debug.LogWarning($"Windows could not load {file} (error {Marshal.GetLastWin32Error()})."); return "Windows couldn't load Epic's file."; }
            Bindings.Hook(lib, Find); WindowsBindings.Hook(lib, Find); return null;
        }
        private static IntPtr Find(IntPtr lib, string name)
        {
            IntPtr f = GetProcAddress(lib, name); if (f == IntPtr.Zero) throw new EntryPointNotFoundException(name); return f;
        }
#elif UNITY_EDITOR
        public static string Load() => "In Unity, internet play works on Windows.";
#elif UNITY_ANDROID
        public static string Load()
        {
            using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"); using AndroidJavaObject activity = player.GetStatic<AndroidJavaObject>("currentActivity"); if (activity == null) return "The headset isn't ready for internet play.";
            // Java has to load the library itself. Epic's Java writes to Epic's log while it starts, that log lives in the library, and without this step the first line of it ends in an UnsatisfiedLinkError. It has to be done from the app's own Java, so the build brings a small piece of it along (see QuestManifest)
            try { using var own = new AndroidJavaClass("com.beyondape.EpicLoader"); own.CallStatic("load"); } catch (AndroidJavaException e) { Debug.LogWarning("Epic's library was not loaded ahead of time: " + e.Message); }
            using var epic = new AndroidJavaClass("com.epicgames.mobile.eossdk.EOSSDK");
            try { epic.CallStatic("init", activity); } catch (AndroidJavaException e) { Debug.LogWarning("Epic's start on Android was cut short: " + e.Message); } // it takes the activity before anything can go wrong. If that wasn't enough, the next step says so
            return null;
        }
#else
        public static string Load() => null;
#endif
    }
}
