using System.IO;
using System.Xml;
using UnityEditor.Android;

namespace BeyondApe.EditorTools
{
    /// <summary>Asks Android for what the game needs: the internet, the microphone, and finding other headsets on the same Wi-Fi.</summary>
    internal sealed class QuestManifest : IPostGenerateGradleAndroidProject
    {
        private const string Android = "http://schemas.android.com/apk/res/android";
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
            x.Save(file);
        }
    }
}
