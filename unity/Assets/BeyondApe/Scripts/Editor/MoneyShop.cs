using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using BeyondApe.Core;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEngine;
using UnityEngine.Networking;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

namespace BeyondApe.EditorTools
{
    /// <summary>
    /// Beyond Ape > Real Money Shop: everything it takes to sell Coins in Meta's store. Until all of it is there, the game sells nothing and hands out free test Coins, as before.
    /// This computer remembers the app ID, the wish for a shop and the Unity Cloud project, so that the next version of the game has them right away.
    /// </summary>
    public sealed class MoneyShop : EditorWindow
    {
        private const string Sdk = "com.meta.xr.sdk.platform", SdkAt = Sdk + "@210.0.0", Cloud = "com.unity.services.cloudcode", CloudAt = Cloud + "@2.10.4", Deploy = "com.unity.services.deployment", DeployAt = Deploy + "@1.7.2";
        private const string AppPref = "BeyondApe.MetaApp", WantPref = "BeyondApe.MetaShop", LinkPref = "BeyondApe.UnityCloud", Module = "Accounts";
        private static string Resource => "Assets/BeyondApe/Resources/" + ShopKey.File + ".txt"; private static string Server => "Assets/BeyondApe/Settings/Accounts.ccmr";
        private static readonly string[] Prices = { "1.99", "4.99", "9.99", "19.99" };

        public static string AppId { get { string s = File.Exists(Resource) ? File.ReadAllText(Resource).Trim() : ""; return ShopKey.Fits(s) ? s : ""; } }
        public static bool HasSdk => PackageInfo.FindForPackageName(Sdk) != null;
        private static bool HasTools => PackageInfo.FindForPackageName(Cloud) != null && PackageInfo.FindForPackageName(Deploy) != null;
        private static bool Linked => !string.IsNullOrEmpty(Application.cloudProjectId);
        /// <summary>Somebody has begun to set the shop up on this computer.</summary>
        public static bool Wanted => EditorPrefs.GetBool(WantPref, false);
        /// <summary>What is still missing here, or null. Whether the server is there is what Test finds out.</summary>
        public static string Problem() => AppId.Length == 0 ? "The app ID isn't filled in yet (step 1)." : !HasSdk ? "Meta's shop files aren't in this copy of the game yet (step 2)." : !Linked ? "The project isn't linked to Unity Cloud yet (step 3)." : null;

        [MenuItem("Beyond Ape/Real Money Shop", priority = 4)] public static void Open() { MoneyShop w = GetWindow<MoneyShop>(true, "Real Money Shop"); w.minSize = new Vector2(540, 760); w.Show(); }

        // ================================================================================================ what this computer remembers
        [InitializeOnLoadMethod] private static void Look() { if (!SessionState.GetBool("BeyondApe.ShopLooked", false) && !Application.isBatchMode) EditorApplication.delayCall += Restore; }
        private static void Restore()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || Application.dataPath.Contains("/Library/VP/")) return; SessionState.SetBool("BeyondApe.ShopLooked", true); if (!Wanted) return;
            string app = EditorPrefs.GetString(AppPref, ""); if (AppId.Length == 0 && ShopKey.Fits(app)) { Save(app); Debug.Log("Beyond Ape: the shop's app ID is in place again."); }
            string now = PlayerSettings.bundleVersion, link = EditorPrefs.GetString(LinkPref, ""); if (Linked) Remember(); else if (link.Split('|') is { Length: 4 } l && l[3] != now) Relink(l); // only after an update. Whoever unlinks the project on purpose keeps it that way
            if (!HasSdk && adding == null) Add(SdkAt);
        }
        private static readonly string[] LinkParts = { "cloudProjectId", "organizationId", "projectName" };
        private static SerializedObject Project() { UnityEngine.Object p = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset").FirstOrDefault(); return p ? new SerializedObject(p) : null; }
        private static void Remember() { SerializedObject s = Project(); if (s == null) return; string[] l = LinkParts.Select(n => s.FindProperty(n)?.stringValue ?? "").ToArray(); if (l[0].Length > 0) EditorPrefs.SetString(LinkPref, string.Join("|", l) + "|" + PlayerSettings.bundleVersion); }
        /// <summary>An update of the game brings its own project settings, which know nothing of the Unity Cloud project of this computer.</summary>
        private static void Relink(string[] l)
        {
            SerializedObject s = Project(); if (s == null || LinkParts.Any(n => s.FindProperty(n) == null)) return; for (int i = 0; i < LinkParts.Length; i++) s.FindProperty(LinkParts[i]).stringValue = l[i];
            SerializedProperty on = s.FindProperty("cloudEnabled"); if (on != null) { if (on.propertyType == SerializedPropertyType.Boolean) on.boolValue = true; else on.intValue = 1; }
            s.ApplyModifiedPropertiesWithoutUndo(); AssetDatabase.SaveAssets(); Remember(); Debug.Log($"Beyond Ape: the project is linked to your Unity Cloud project \"{l[2]}\" again.");
        }
        private static void Save(string id) { Directory.CreateDirectory(Path.GetDirectoryName(Resource)); File.WriteAllText(Resource, id); AssetDatabase.ImportAsset(Resource); EditorPrefs.SetString(AppPref, id); EditorPrefs.SetBool(WantPref, true); }

        // ================================================================================================ packages
        private static AddAndRemoveRequest adding;
        private static void Add(params string[] what) { adding = Client.AddAndRemove(what); EditorApplication.update += Added; }
        private static void Added() { if (adding == null) { EditorApplication.update -= Added; return; } if (!adding.IsCompleted) return; EditorApplication.update -= Added; if (adding.Status == StatusCode.Failure) Debug.LogError("Beyond Ape: Unity could not get the files for the shop: " + adding.Error?.message); adding = null; }

        // ================================================================================================ the window
        private string id = "", say = "", problem; private MessageType tone; private Vector2 scroll; private bool busy;
        private void OnEnable() => id = AppId.Length > 0 ? AppId : EditorPrefs.GetString(AppPref, "");
        private void OnInspectorUpdate() => Repaint();
        private void Say(string s, MessageType t) { say = s; tone = t; Repaint(); }
        private static void Step(string s) { EditorGUILayout.Space(10); EditorGUILayout.LabelField(s, EditorStyles.boldLabel); }
        private void OnGUI()
        {
            var text = new GUIStyle(EditorStyles.label) { wordWrap = true }; scroll = EditorGUILayout.BeginScrollView(scroll); bool working = adding != null || EditorApplication.isCompiling || EditorApplication.isUpdating;
            EditorGUILayout.LabelField("Sells Coins for real money in Meta's store. Meta takes the payment and pays you. Until everything here is done, nobody can be charged, and the Vault keeps handing out free test Coins.", text);
            if (Event.current.type == EventType.Layout) problem = working ? "Unity is busy. Wait a moment." : Problem(); EditorGUILayout.HelpBox(problem == null ? "This copy of the game is ready. Press Test at the bottom to check the account server, then build for Quest." : "Not ready yet. " + problem, problem == null ? MessageType.Info : MessageType.Warning);

            Step("1. Meta's dashboard"); EditorGUILayout.LabelField("Open your app there. Its App ID is on the API page. Paste it here. Never paste the App Secret here: that one belongs in step 3.", text);
            using (new EditorGUILayout.HorizontalScope()) { id = EditorGUILayout.TextField("App ID", id).Trim(); using (new EditorGUI.DisabledScope(!ShopKey.Fits(id) || id == AppId)) if (GUILayout.Button("Save", GUILayout.Width(70))) { Save(id); Say("Saved.", MessageType.Info); } if (GUILayout.Button("Open Meta", GUILayout.Width(90))) Application.OpenURL("https://developers.meta.com/horizon/manage/"); }
            EditorGUILayout.LabelField("Add these four add-ons (Monetization > Add-ons). All four are Consumable. The SKU has to match letter for letter. The prices are only a suggestion.", text);
            for (int i = 0; i < Wares.CoinPacks.Length; i++) using (new EditorGUILayout.HorizontalScope()) { CoinPack p = Wares.CoinPacks[i]; EditorGUILayout.LabelField($"{p.id}     {p.name}, {p.coins:N0} Coins     ${Prices[i]}"); if (GUILayout.Button("Copy SKU", GUILayout.Width(90))) EditorGUIUtility.systemCopyBuffer = p.id; }
            EditorGUILayout.LabelField("Under Requirements > Data Use Checkup, ask for User ID, User Profile and In-App Purchases. Without them Meta refuses every purchase.", text);

            Step("2. Meta's shop files"); using (new EditorGUI.DisabledScope(working || HasSdk)) if (GUILayout.Button(HasSdk ? "They are in this copy of the game" : adding != null ? "Getting them..." : "Get Meta's Shop Files", GUILayout.Height(26))) { EditorPrefs.SetBool(WantPref, true); Add(SdkAt); }

            Step("3. The account server"); EditorGUILayout.LabelField("It asks Meta whether a purchase was really paid for, and keeps everybody's Coins where nobody can change them. It runs at Unity, in your own Unity Cloud project.", text);
            if (GUILayout.Button(Linked ? $"Linked to \"{CloudProjectSettings.projectName}\"" : "Link This Project To Unity Cloud")) SettingsService.OpenProjectSettings("Project/Services");
            using (new EditorGUILayout.HorizontalScope()) { if (GUILayout.Button("Get .NET 8 SDK")) Application.OpenURL("https://dotnet.microsoft.com/download/dotnet/8.0"); if (GUILayout.Button("Open Unity Cloud (Secret Manager)")) Application.OpenURL("https://cloud.unity.com/"); }
            EditorGUILayout.LabelField("In Unity Cloud's Secret Manager add two project secrets: META_APP_ID with the App ID, and META_APP_SECRET with the App Secret from Meta's API page.", text);
            using (new EditorGUI.DisabledScope(working || !Linked)) if (GUILayout.Button(!HasTools ? "Get Unity's Upload Window" : "Open The Upload Window", GUILayout.Height(26))) Upload();
            if (HasTools) EditorGUILayout.LabelField("In that window tick Accounts and press Deploy Selection.", text);

            Step("4. Test"); using (new EditorGUI.DisabledScope(working || busy || !Linked)) if (GUILayout.Button(busy ? "Asking the server..." : "Test The Account Server", GUILayout.Height(28))) Test();
            if (say.Length > 0) EditorGUILayout.HelpBox(say, tone); EditorGUILayout.EndScrollView();
        }
        private void Upload()
        {
            if (!File.Exists(Server)) { File.WriteAllText(Server, "{\n  \"modulePath\": \"../../../Cloud/Accounts.sln\"\n}\n"); AssetDatabase.ImportAsset(Server); }
            if (!HasTools) { Add(CloudAt, DeployAt); Say("Unity is getting its upload window. When it is done, press the button again.", MessageType.Info); return; }
            if (!EditorApplication.ExecuteMenuItem("Services/Deployment") && !EditorApplication.ExecuteMenuItem("Window/Deployment")) Say("Open Services > Deployment in Unity's menu.", MessageType.Info);
        }

        // ================================================================================================ is the server there?
        [Serializable] private sealed class Pass { public string idToken = ""; }
        /// <summary>Asks for a pack with a made-up buyer. The right answer is no, and which no it is says how far the server is.</summary>
        private async void Test()
        {
            busy = true; Say("", MessageType.None); try
            {
                Remember(); string project = Application.cloudProjectId, pass = SessionState.GetString("BeyondApe.ShopPass", "");
                if (pass.Length == 0) { (long code, string text) a = await Post("https://player-auth.services.api.unity.com/v1/authentication/anonymous", "{}", project, null); try { pass = JsonUtility.FromJson<Pass>(a.text ?? "")?.idToken ?? ""; } catch (ArgumentException) { } if (pass.Length == 0) { Say(a.code == 0 ? "Unity Cloud can't be reached. Is this computer online?" : $"Unity Cloud didn't let the test in ({a.code}). Check that the project is linked, and that Player Authentication is on in Unity Cloud.", MessageType.Error); return; } SessionState.SetString("BeyondApe.ShopPass", pass); }
                (long code, string text) r = await Post($"https://cloud-code.services.api.unity.com/v1/projects/{project}/modules/{Module}/PaidAtMeta", "{\"params\":{\"user\":\"1\",\"nonce\":\"test\",\"pack\":\"" + Wares.CoinPacks[0].id + "\"}}", null, pass); string t = r.text ?? "";
                if (r.code == 401) { SessionState.EraseString("BeyondApe.ShopPass"); Say("Unity Cloud forgot the test. Press Test again.", MessageType.Warning); }
                else if (r.code == 404) Say("The account server isn't online yet. Upload it in step 3.", MessageType.Warning);
                else if (t.Contains("not set up on the account server")) Say("The account server is online, but it doesn't have both secrets yet: META_APP_ID and META_APP_SECRET, in Unity Cloud's Secret Manager.", MessageType.Warning);
                else if (t.Contains("does not accept the secrets")) Say("The account server is online and has both secrets, but Meta doesn't accept them. Compare META_APP_ID and META_APP_SECRET with the API page on Meta's site: no spaces, and both from the same app.", MessageType.Warning);
                else if (t.Contains("could not confirm who you are")) Say("Everything answers. The account server is online, Meta accepts its secrets, and a made-up purchase was refused, as it should be. Next: build for Quest, upload the build to Meta, and buy one pack as a test user.", MessageType.Info);
                else if (t.Contains("Meta is not answering")) Say("The account server is online, but Meta gave it no clear answer. Try again in a minute. If it stays like this, compare both secrets with the API page on Meta's site.", MessageType.Warning);
                else Say($"The account server gave an unexpected answer ({r.code}). The Console window has it.", MessageType.Error); if (r.code != 200) Debug.LogWarning($"Account server: {r.code} {t}");
            }
            finally { busy = false; Repaint(); }
        }
        private static async Task<(long, string)> Post(string url, string body, string project, string pass)
        {
            using var q = new UnityWebRequest(url, "POST") { uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body)), downloadHandler = new DownloadHandlerBuffer(), timeout = 20 }; q.SetRequestHeader("Content-Type", "application/json"); if (project != null) q.SetRequestHeader("ProjectId", project); if (pass != null) q.SetRequestHeader("Authorization", "Bearer " + pass);
            UnityWebRequestAsyncOperation o = q.SendWebRequest(); while (!o.isDone) await Task.Yield(); return (q.responseCode, q.downloadHandler.text);
        }
    }
}
