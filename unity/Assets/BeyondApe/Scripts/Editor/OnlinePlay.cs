using System;
using System.IO;
using System.Threading.Tasks;
using BeyondApe.Core;
using UnityEditor;
using UnityEngine;
using UnityEngine.Networking;

namespace BeyondApe.EditorTools
{
    /// <summary>
    /// Beyond Ape > Online Play: everything it takes to play with friends who are not on the same Wi-Fi. Epic's files come from Epic's official add-on, and the five keys from Epic's developer site.
    /// This computer remembers both, so that the next version of the game has them right away.
    /// </summary>
    public sealed class OnlinePlay : EditorWindow
    {
        private const string Portal = "https://dev.epicgames.com/portal", KeysPref = "BeyondApe.OnlineKeys", AskedPref = "BeyondApe.OnlineAsked", Line = "beyond-ape-keys:";
        private static string Resource => "Assets/BeyondApe/Resources/" + OnlineKeys.File + ".json";
        /// <summary>Outside of any project, for the next copy of the game.</summary>
        private static string Kept => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BeyondApe", "Epic-" + EpicFiles.Version);

        public static bool HasFiles => EpicFiles.In(EpicFiles.Folder);
        public static bool HasKeys => Saved().Complete;

        private static bool imported; // one try each time Unity loads the scripts, because the window asks on every redraw
        /// <summary>What still stands between this project and playing from anywhere, or null when nothing does. A finished build doesn't have the Wi-Fi switch.</summary>
        public static string Problem(bool forBuild)
        {
            if (!HasFiles) return "Epic's files aren't in this copy of the game yet (step 1)."; if (!HasKeys) return "The five keys aren't filled in yet (step 2).";
            if (OnlineService.Maker == null) return EditorApplication.isCompiling || EditorApplication.isUpdating ? "Unity is still getting Epic's files ready. Wait a moment." : "Unity couldn't get Epic's files ready. The red lines in the Console window say why.";
            if (OnlineKeys.Load() == null) { if (!imported) { imported = true; AssetDatabase.ImportAsset(Path.GetDirectoryName(Resource).Replace('\\', '/'), ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate); } if (OnlineKeys.Load() == null) return "Unity doesn't see the saved keys. Press Save Keys again (step 2)."; }
            return !forBuild && OnlineService.Off ? "\"Play On This Wi-Fi Only\" is ticked, so the game doesn't use the internet." : null;
        }

        [MenuItem("Beyond Ape/Online Play", priority = 2)] public static void Open() { OnlinePlay w = GetWindow<OnlinePlay>(true, "Online Play"); w.minSize = new Vector2(500, 610); w.Show(); }

        [InitializeOnLoadMethod]
        private static void Begin() { if (!Application.isBatchMode && !SessionState.GetBool("BeyondApe.OnlineLooked", false)) EditorApplication.delayCall += Restore; }
        /// <summary>A new version of the game was unpacked: give it what this computer already has. The first time ever, show where to start.</summary>
        private static void Restore()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return; SessionState.SetBool("BeyondApe.OnlineLooked", true); FromThisComputer();
            string asked = AskedPref + Application.dataPath; if ((!HasFiles || !HasKeys) && !EditorPrefs.GetBool(asked, false)) { EditorPrefs.SetBool(asked, true); Open(); } // once in every new copy of the game
        }
        /// <summary>Put back whatever this computer remembers and this copy of the game lacks.</summary>
        public static void FromThisComputer()
        {
            if (!HasKeys && Parse(EditorPrefs.GetString(KeysPref, "")) is OnlineKeys k && k.Complete) { Save(k); Debug.Log("Beyond Ape: the online keys of this computer are in place."); }
            if (!HasFiles && EpicFiles.In(Kept)) { try { Copy(Kept, EpicFiles.Folder); Debug.Log("Beyond Ape: Epic's files of this computer are in place."); UnityEditor.PackageManager.Client.Resolve(); } catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { Debug.LogWarning("Epic's files could not be copied: " + e.Message); } }
        }

        // ================================================================================================ keys
        private static OnlineKeys Parse(string json) { if (string.IsNullOrWhiteSpace(json)) return null; try { return JsonUtility.FromJson<OnlineKeys>(json); } catch (ArgumentException) { return null; } }
        private static OnlineKeys Saved() => File.Exists(Resource) ? Parse(File.ReadAllText(Resource)) ?? new OnlineKeys() : new OnlineKeys();
        private static void Save(OnlineKeys k)
        {
            k.product = k.product.Trim(); k.sandbox = k.sandbox.Trim(); k.deployment = k.deployment.Trim(); k.client = k.client.Trim(); k.secret = k.secret.Trim(); string json = JsonUtility.ToJson(k, true);
            Directory.CreateDirectory(Path.GetDirectoryName(Resource)); File.WriteAllText(Resource, json); AssetDatabase.ImportAsset(Resource); EditorPrefs.SetString(KeysPref, JsonUtility.ToJson(k));
        }

        // ================================================================================================ the window
        private OnlineKeys keys; private bool unsaved, show; private string say = "", problem; private MessageType tone; private Vector2 scroll; private UnityWebRequest web; private bool busy;
        private void OnEnable() { keys = Saved(); EditorApplication.update += Watch; }
        private void OnDisable() { EditorApplication.update -= Watch; if (web != null) { web.Abort(); web.Dispose(); web = null; } if (trial != null) { trial.Close(); trial = null; } }
        private void Say(string s, MessageType t) { say = s; tone = t; Repaint(); }

        private void OnGUI()
        {
            var big = new GUIStyle(EditorStyles.boldLabel) { fontSize = 14 }; var text = new GUIStyle(EditorStyles.wordWrappedLabel); scroll = EditorGUILayout.BeginScrollView(scroll); EditorGUILayout.Space(6);
            EditorGUILayout.LabelField("Play with friends from anywhere, for free, through Epic Online Services. You set this up once. Without it, codes only work on one Wi-Fi.", text); EditorGUILayout.Space(6);
            if (Event.current.type == EventType.Layout) problem = Problem(false); EditorGUILayout.HelpBox(problem == null ? "Ready. Codes work from anywhere when you press Play. For your headset and your friends, make a new build now: a build only has what was here when it was made." : "Not ready yet. " + problem, problem == null ? MessageType.Info : MessageType.Warning);
            if (OnlineService.Off && GUILayout.Button("Turn Online Play Back On", GUILayout.Height(28))) EditorPrefs.DeleteKey(OnlineService.OffKey); EditorGUILayout.Space(10);

            EditorGUILayout.LabelField("1.  Epic's files", big); bool have = HasFiles;
            if (have) EditorGUILayout.LabelField("They are in the project.  \u2713", text);
            else
            {
                EditorGUILayout.LabelField($"The game may not bring them along itself, so Unity gets them from Epic's official Unity add-on on GitHub ({EpicFiles.Size / 1000000} MB). Epic's terms apply to them.", text);
                if (web != null) { Rect r = EditorGUILayout.GetControlRect(false, 22); EditorGUI.ProgressBar(r, Mathf.Clamp01(web.downloadedBytes / (float)EpicFiles.Size), $"{web.downloadedBytes / 1000000} of {EpicFiles.Size / 1000000} MB"); if (GUILayout.Button("Stop")) web.Abort(); }
                else using (new EditorGUI.DisabledScope(busy || EditorApplication.isPlaying)) if (GUILayout.Button(busy ? "Unpacking..." : "Get Epic's Files", GUILayout.Height(28))) Download();
            }
            EditorGUILayout.Space(12);

            EditorGUILayout.LabelField("2.  Your five keys", big); EditorGUILayout.LabelField("They are on Epic's developer site: your product, then Product Settings. They tell Epic which game this is. You and your friends all need the same five.", text);
            if (GUILayout.Button("Open Epic's Developer Site")) Application.OpenURL(Portal);
            EditorGUI.BeginChangeCheck(); keys.product = EditorGUILayout.TextField("Product ID", keys.product); keys.sandbox = EditorGUILayout.TextField("Sandbox ID", keys.sandbox); keys.deployment = EditorGUILayout.TextField("Deployment ID", keys.deployment); keys.client = EditorGUILayout.TextField("Client ID", keys.client);
            using (new EditorGUILayout.HorizontalScope()) { keys.secret = show ? EditorGUILayout.TextField("Client Secret", keys.secret) : EditorGUILayout.PasswordField("Client Secret", keys.secret); if (EditorGUI.EndChangeCheck()) unsaved = true; show = GUILayout.Toggle(show, "Show", GUILayout.Width(56)); }
            using (new EditorGUI.DisabledScope(!keys.Complete || !unsaved)) if (GUILayout.Button(unsaved ? "Save Keys" : keys.Complete ? "Saved  \u2713" : "Save Keys", GUILayout.Height(28))) { GUI.FocusControl(null); Save(keys); unsaved = false; Say("Saved. This computer remembers them for the next version of the game.", MessageType.Info); }
            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUI.DisabledScope(!keys.Complete)) if (GUILayout.Button("Copy For A Friend")) { EditorGUIUtility.systemCopyBuffer = Line + Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(JsonUtility.ToJson(keys))); Say("Copied. Send it to your friend in a private message, not somewhere public. In this window they press Paste From A Friend.", MessageType.Info); }
                if (GUILayout.Button("Paste From A Friend")) Paste();
            }
            EditorGUILayout.Space(12);

            EditorGUILayout.LabelField("3.  Try it", big);
            if (EditorApplication.isPlaying) EditorGUILayout.LabelField("Stop the game first.", text);
            else using (new EditorGUI.DisabledScope(!have || !keys.Complete || unsaved || trial != null || OnlineService.Maker == null || EditorApplication.isCompiling)) if (GUILayout.Button(trial != null ? "Asking Epic..." : "Test", GUILayout.Height(28))) Test();
            if (have && OnlineService.Maker == null) EditorGUILayout.LabelField("Unity is still getting Epic's files ready.", text);
            EditorGUILayout.Space(8); if (say.Length > 0) EditorGUILayout.HelpBox(say, tone); EditorGUILayout.EndScrollView();
        }
        private void Paste()
        {
            string s = (EditorGUIUtility.systemCopyBuffer ?? "").Trim(); OnlineKeys k = null; int at = s.IndexOf(Line, StringComparison.Ordinal);
            if (at >= 0) try { k = Parse(System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(s.Substring(at + Line.Length).Trim()))); } catch (FormatException) { }
            if (k == null || !k.Complete) { Say("There are no keys on the clipboard. Your friend presses Copy For A Friend and sends you what that copies. Copy the whole message, then press this again.", MessageType.Warning); return; }
            GUI.FocusControl(null); keys = k; Save(keys); unsaved = false; Say("Your friend's keys are saved.", MessageType.Info);
        }
        private void Watch() { if (web != null) Repaint(); if (trial != null) trial.Tick(); }

        // ================================================================================================ Epic's files
        private async void Download()
        {
            string file = Path.GetFullPath("Temp/epic-" + EpicFiles.Version + ".tgz"), to = Path.GetFullPath(EpicFiles.Folder), kept = Kept; bool ok; string why; say = "";
            using (web = new UnityWebRequest(EpicFiles.Url, UnityWebRequest.kHttpVerbGET) { downloadHandler = new DownloadHandlerFile(file) { removeFileOnAbort = true } })
            {
                var done = new TaskCompletionSource<bool>(); web.SendWebRequest().completed += _ => done.TrySetResult(true); await done.Task; if (web == null) return; ok = web.result == UnityWebRequest.Result.Success; why = web.error;
            }
            web = null; if (!ok) { Say("The download didn't work: " + why, MessageType.Error); return; } busy = true; Repaint();
            string wrong = await Task.Run(() =>
            {
                try
                {
                    if (!EpicFiles.Genuine(file)) return "What arrived is not the file it should be. Nothing was changed. Try again."; EpicFiles.Unpack(file, to); File.Delete(file);
                    try { Copy(to, kept); } catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { } // only for next time
                    return null;
                }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is InvalidDataException) { return "Epic's files could not be unpacked: " + e.Message; }
            });
            busy = false; if (wrong != null) { Say(wrong, MessageType.Error); return; }
            Say("Epic's files are in the project. Unity needs a moment to get them ready.", MessageType.Info); UnityEditor.PackageManager.Client.Resolve();
        }
        private static void Copy(string from, string to)
        {
            from = Path.GetFullPath(from); to = Path.GetFullPath(to); if (EpicFiles.In(to)) return; string at = to + "~new"; if (Directory.Exists(at)) Directory.Delete(at, true); Directory.CreateDirectory(at);
            foreach (string f in Directory.GetFiles(from, "*", SearchOption.AllDirectories)) { string p = Path.Combine(at, f.Substring(from.Length + 1)); Directory.CreateDirectory(Path.GetDirectoryName(p)); File.Copy(f, p, true); }
            if (Directory.Exists(to)) Directory.Delete(to, true); Directory.Move(at, to);
        }

        // ================================================================================================ trying it out
        private OnlineService trial;
        /// <summary>Does what the game does: sign in, put a lobby on the list, find it again and take it off.</summary>
        private async void Test()
        {
            Say("Asking Epic...", MessageType.None); trial = OnlineService.Maker(keys); string wrong;
            try
            {
                wrong = await trial.SignIn("Test"); string key = Words.Key("TEST" + Guid.NewGuid().ToString("N"));
                if (wrong == null && trial != null) wrong = await trial.Show(new Listing { door = "test", key = key, code = "", open = false, shown = false, count = 1 });
                bool found = false; for (int i = 0; wrong == null && !found && i < 6 && trial != null; i++) { await Task.Delay(1500); if (trial != null) found = (await trial.Find(key, null)).Count > 0; }
                if (wrong == null && !found) wrong = "Epic took the lobby, but it couldn't be found again. Try once more in a minute."; if (trial != null) await trial.Hide();
            }
            catch (OnlineException e) { wrong = e.Message; }
            if (trial == null) return; trial.Close(); trial = null;
            if (wrong == null && Problem(false) is string p) Say("Epic says yes, but the game can't use it yet. " + p, MessageType.Warning); else if (wrong == null) Say("It works. Signing in, opening a lobby and finding it all went well. Press Play, and your code works from anywhere. Then make a new build for your headset and your friends.", MessageType.Info); else Say(wrong + (wrong.Contains("accept") ? " Compare all five with Epic's site. The client has to belong to the same product, and the deployment to the same sandbox." : wrong.Contains("may not") ? " On Epic's site the client needs a policy of the type Peer2Peer." : "") + " The Console window has the details.", MessageType.Error);
        }
    }
}
