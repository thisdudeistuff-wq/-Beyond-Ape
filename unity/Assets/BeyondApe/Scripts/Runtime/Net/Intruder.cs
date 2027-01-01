using System;
using System.IO;
using BeyondApe.Core;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>
    /// Looks for a mod loader that somebody put into their own copy of the game. It only looks inside the game itself: the libraries the game has loaded and the game's own folder.
    /// Nothing else on the headset or the computer is read, and nothing is sent anywhere.
    /// </summary>
    public static class Intruder
    {
        /// <summary>The name of what was found, or null. Never in the Editor, where tools of this kind have every right to be.</summary>
        public static string Find()
        {
            if (Application.isEditor) return null; string found = null;
            try { foreach (System.Reflection.Assembly a in AppDomain.CurrentDomain.GetAssemblies()) if ((found = Guard.Loader(a.GetName().Name)) != null) return found; } catch (Exception e) { Debug.Log("The loaded libraries could not be listed: " + e.Message); }
            try
            {
                if (Application.platform == RuntimePlatform.Android) { using var r = new StreamReader("/proc/self/maps"); for (string l; (l = r.ReadLine()) != null;) { int at = l.LastIndexOf('/'); if (at >= 0 && (found = Guard.Loader(l.Substring(at))) != null) return found; } }
                else if (Application.platform == RuntimePlatform.WindowsPlayer) { string home = Path.GetDirectoryName(Application.dataPath); foreach (string d in Directory.GetDirectories(home)) if ((found = Guard.Loader(Path.GetFileName(d))) != null && Directory.GetFiles(d, "*.dll", SearchOption.AllDirectories).Length > 0) return found; }
            }
            catch (Exception e) { Debug.Log("The game's own files could not be listed: " + e.Message); }
            return null;
        }
    }
}
