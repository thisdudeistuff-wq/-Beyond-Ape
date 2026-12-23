using System;
using System.IO;
using UnityEngine;

namespace BeyondApe
{
    public enum TurnStyle { Snap, Smooth, Off }
    public enum Detail { Auto, Low, Medium, High }
    /// <summary>From hardly any blood to far too much of it. See Gore.</summary>
    public enum GoreLevel { Tame, Wild, Savage }

    [Serializable]
    public sealed class SettingsData
    {
        public TurnStyle turn = TurnStyle.Snap; public int turnAngle = 45; public int turnSpeed = 110;
        public float vignette = 0.35f, haptics = 0.8f; public bool leftMenu = true;
        public float master = 0.9f, voice = 1, effects = 1, ambience = 0.9f; public bool mic = true, pushToTalk;
        public Detail detail = Detail.Auto; public float brightness = 1; public bool names = true, captions, softScares;
        public GoreLevel gore = GoreLevel.Wild; public float blood = 1; public bool insides = true, bloodyView = true;
        public int lastLoading = -1;
    }

    /// <summary>The player's comfort, sound and picture choices, kept on the device.</summary>
    public static class Settings
    {
        private static SettingsData data;
        public static SettingsData Data => data ??= Load();
        public static event Action Changed;
        private static string Path => System.IO.Path.Combine(Application.persistentDataPath, "settings.json");

        private static SettingsData Load()
        {
            try { if (File.Exists(Path)) return JsonUtility.FromJson<SettingsData>(File.ReadAllText(Path)) ?? new SettingsData(); }
            catch (Exception e) { Debug.LogWarning("Settings could not be read, using the defaults. " + e.Message); }
            return new SettingsData();
        }
        /// <summary>Change something, tell everyone, and remember it.</summary>
        public static void Set(Action<SettingsData> change)
        {
            change(Data); Changed?.Invoke();
            try { File.WriteAllText(Path, JsonUtility.ToJson(Data, true)); } catch (IOException e) { Debug.LogWarning("Settings could not be saved. " + e.Message); }
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Clear() { data = null; Changed = null; }
    }
}
