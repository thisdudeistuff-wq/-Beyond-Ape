using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace BeyondApe.EditorTools
{
    /// <summary>
    /// Windows can't start a program whose path is longer than 259 characters, and building for Quest adds more than 130 to wherever the project is.
    /// Unzipped in Downloads it is too deep already. So before such a build this offers to put a copy right on the drive, and opens it there.
    /// </summary>
    public static class ShortPath
    {
        private const int Most = 100; private static readonly string[] Parts = { "Assets", "Packages", "ProjectSettings", "Cloud", "Tools" };

        /// <returns>True when the project is somewhere a Quest build can work.</returns>
        public static bool Fine()
        {
            string here = Path.GetDirectoryName(Application.dataPath); if (Application.platform != RuntimePlatform.WindowsEditor || here.Length <= Most) return true;
            string to = Free(Path.GetPathRoot(Environment.GetFolderPath(Environment.SpecialFolder.System)), PlayerSettings.bundleVersion);
            if (!EditorUtility.DisplayDialog("Beyond Ape", $"The game is in a folder that is too deep for Windows, so a build for Quest would fail:\n\n{here}\n\nUnity can put a copy in {to} and open it there. Your keys come along. Opening it the first time takes a while. Then press the same button again.", "Copy And Open It", "Cancel")) return false;
            if (!UnityEditor.SceneManagement.EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return false; AssetDatabase.SaveAssets();
            try { Copy(here, to, (name, part) => EditorUtility.DisplayProgressBar("Beyond Ape", "Copying " + name, part)); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                EditorUtility.ClearProgressBar(); Debug.LogException(e); try { if (Directory.Exists(to)) Directory.Delete(to, true); } catch (Exception x) when (x is IOException || x is UnauthorizedAccessException) { }
                EditorUtility.DisplayDialog("Beyond Ape", $"The copy didn't work: {e.Message}\n\nClose Unity, move the folder \"unity\" to {Path.GetPathRoot(to)} yourself, and add it in Unity Hub.", "OK"); return false;
            }
            EditorUtility.ClearProgressBar(); Debug.Log($"Beyond Ape: the game is in {to} now. The old copy can be deleted."); EditorApplication.OpenProject(to); return false;
        }

        /// <summary>A folder name that isn't taken, so that nothing is ever overwritten.</summary>
        public static string Free(string drive, string version) { string name = Path.Combine(drive, "BeyondApe-" + version), to = name; for (int i = 2; Directory.Exists(to) || File.Exists(to); i++) to = $"{name}-{i}"; return to; }

        /// <summary>Everything that makes up the project. What Unity makes from it (Library, Temp, builds) it makes again.</summary>
        public static void Copy(string from, string to, Action<string, float> tell)
        {
            string[] files = Parts.Select(p => Path.Combine(from, p)).Where(Directory.Exists).SelectMany(p => Directory.GetFiles(p, "*", SearchOption.AllDirectories)).Concat(Directory.GetFiles(from, "*.md")).ToArray();
            Directory.CreateDirectory(to); for (int i = 0; i < files.Length; i++)
            {
                string name = files[i].Substring(from.Length).TrimStart('/', '\\'), at = Path.Combine(to, name); if (i % 50 == 0) tell(Path.GetFileName(name), (float)i / files.Length);
                Directory.CreateDirectory(Path.GetDirectoryName(at)); File.Copy(files[i], at);
            }
        }
    }
}
