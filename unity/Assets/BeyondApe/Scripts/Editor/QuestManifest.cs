using System.IO;
using System.Xml;
using UnityEditor.Android;

namespace BeyondApe.EditorTools
{
    /// <summary>Asks Android for what the game needs: the internet, the microphone, and finding other headsets on the same Wi-Fi.</summary>
    internal sealed class QuestManifest : IPostGenerateGradleAndroidProject
    {
        private const string Android = "http://schemas.android.com/apk/res/android", Tools = "http://schemas.android.com/tools";
        private static readonly string[] Needs = { "INTERNET", "ACCESS_NETWORK_STATE", "ACCESS_WIFI_STATE", "CHANGE_WIFI_MULTICAST_STATE", "RECORD_AUDIO", "MODIFY_AUDIO_SETTINGS" };

        public int callbackOrder => 100;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            string file = Path.Combine(path, "src", "main", "AndroidManifest.xml"); var x = new XmlDocument(); x.Load(file); XmlElement root = x.DocumentElement;
            foreach (string n in Needs)
            {
                string name = "android.permission." + n; bool have = false; foreach (XmlNode e in root.SelectNodes("uses-permission")) have |= e is XmlElement q && q.GetAttribute("name", Android) == name;
                if (have) continue; XmlElement p = x.CreateElement("uses-permission"); p.SetAttribute("name", Android, name); root.AppendChild(p);
            }
            x.Save(file); if (OnlinePlay.HasFiles) Epic(path);
        }

        /// <summary>What Epic's library needs in the build: three of Android's own libraries, its names left alone, and no backup, because its sign-in key only works on the headset that made it.</summary>
        private static void Epic(string path)
        {
            string java = Path.Combine(path, "src", "main", "java", "com", "beyondape"); Directory.CreateDirectory(java);
            File.WriteAllText(Path.Combine(java, "EpicLoader.java"), "package com.beyondape;\n\n/** Lets Android load Epic's library, the way Epic asks for. */\npublic final class EpicLoader {\n    private EpicLoader() { }\n    public static void load() { System.loadLibrary(\"EOSSDK\"); }\n}\n");
            string gradle = Path.Combine(path, "build.gradle"); if (File.Exists(gradle) && !File.ReadAllText(gradle).Contains("androidx.security")) File.AppendAllText(gradle, "\ndependencies {\n    implementation 'androidx.security:security-crypto:1.0.0'\n    implementation 'androidx.browser:browser:1.4.0'\n    implementation 'androidx.appcompat:appcompat:1.5.1'\n}\n");
            string props = Path.Combine(path, "..", "gradle.properties"); if (File.Exists(props) && !File.ReadAllText(props).Contains("android.useAndroidX")) File.AppendAllText(props, "\nandroid.useAndroidX=true\n");
            string keep = Path.Combine(path, "proguard-unity.txt"); if (File.Exists(keep) && !File.ReadAllText(keep).Contains("eossdk")) File.AppendAllText(keep, "\n-keep class com.epicgames.mobile.eossdk** {public *; native <methods>;}\n-keep class com.beyondape.** {*;}\n");
            string file = Path.Combine(path, "..", "launcher", "src", "main", "AndroidManifest.xml"); if (!File.Exists(file)) return; var x = new XmlDocument(); x.Load(file); if (x.DocumentElement.SelectSingleNode("application") is not XmlElement app) return;
            app.SetAttribute("allowBackup", Android, "false"); string more = app.GetAttribute("replace", Tools); if (!more.Contains("android:allowBackup"))
            {
                if (x.DocumentElement.GetPrefixOfNamespace(Tools).Length == 0) x.DocumentElement.SetAttribute("xmlns:tools", Tools); XmlAttribute r = x.CreateAttribute("tools", "replace", Tools); r.Value = more.Length > 0 ? more + ",android:allowBackup" : "android:allowBackup"; app.SetAttributeNode(r);
            }
            x.Save(file);
        }
    }
}
