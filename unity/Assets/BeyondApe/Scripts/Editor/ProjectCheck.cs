using System.Collections.Generic;
using System.Linq;
using Unity.Netcode;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEditor.XR.Management;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.XR.OpenXR;

namespace BeyondApe.EditorTools
{
    /// <summary>Looks through the whole project for anything missing or set wrongly. Runs from the menu, before every build, and as a test.</summary>
    public static class ProjectCheck
    {
        private const string Root = "Assets/BeyondApe";
        private static readonly string[] Scenes = { "Boot", "Lobby", "YellowHalls", "Pipeworks", "DrownedBaths", "Sandbox", "Sanctuary", "PartyRoom", "SimonSays", "RedLight", "FloorIsLava", "HotPotato", "NightHouse" };

        [MenuItem("Beyond Ape/Check Project", priority = 40)]
        private static void FromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            string open = SceneManager.GetActiveScene().path; List<string> bad = Settings(BuildTargetGroup.Standalone).Concat(Settings(BuildTargetGroup.Android)).Concat(Assets()).Concat(InScenes()).Distinct().ToList(); if (open.Length > 0) EditorSceneManager.OpenScene(open);
            foreach (string s in bad) Debug.LogError(s); if (bad.Count == 0) Debug.Log("Beyond Ape: scenes, prefabs, scripts, shaders and settings are all in order.");
            foreach (string s in Notes()) Debug.Log(s);
        }

        /// <summary>Things that are not wrong, but that you may want to know.</summary>
        public static IEnumerable<string> Notes()
        {
            if (OnlinePlay.Problem(false) is string p) yield return "Internet play isn't ready: " + p + " See Beyond Ape > Online Play. Until then lobby codes work between headsets on the same Wi-Fi.";
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android)) yield return $"To build for Quest, add Android Build Support to Unity {Application.unityVersion} in Unity Hub.";
        }

        // ================================================================================================ settings
        public static List<string> Settings(BuildTargetGroup group)
        {
            var bad = new List<string>(); void Need(bool ok, string s) { if (!ok) bad.Add(s); }
            Need(PlayerSettings.colorSpace == ColorSpace.Linear, "Player settings: Color Space must be Linear.");
            Need(PhysicsSwitch.On, "Physics settings: GameObject SDK must be PhysX. Set to None, no floor or wall is solid.");
            for (int i = 6; i <= 11; i++) Need(LayerMask.LayerToName(i).Length > 0, $"Tags and Layers: layer {i} has no name.");
            Need(Layer("World", Layers.World) && Layer("See Through", Layers.SeeThrough) && Layer("Player", Layers.Player) && Layer("Own Head", Layers.OwnHead) && Layer("Loading", Layers.Loading) && Layer("Mirror", Layers.Mirror), "Tags and Layers: the layers are not in the order the game expects.");
            for (int i = 0; i < Scenes.Length; i++) Need(i < EditorBuildSettings.scenes.Length && EditorBuildSettings.scenes[i].enabled && EditorBuildSettings.scenes[i].path == $"{Root}/Scenes/{Scenes[i]}.unity", $"Build Profiles: scene {i} must be {Scenes[i]}.");
            Need(GraphicsSettings.defaultRenderPipeline is UniversalRenderPipelineAsset, "Graphics settings: no Universal Render Pipeline asset is set.");
            for (int i = 0; i < QualitySettings.count; i++) Need(QualitySettings.GetRenderPipelineAssetAt(i) is UniversalRenderPipelineAsset, $"Quality settings: level {QualitySettings.names[i]} has no render pipeline asset.");
            var xr = XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(group);
            Need(xr && xr.InitManagerOnStart && xr.Manager && xr.Manager.activeLoaders.Any(l => l is OpenXRLoader), $"XR Plug-in Management: OpenXR must be ticked for {group}, with Initialize XR on Startup.");
            OpenXRSettings o = OpenXRSettings.GetSettingsForBuildTargetGroup(group); Need(o && o.GetFeatures().Any(f => f && f.enabled && f is UnityEngine.XR.OpenXR.Features.Interactions.OculusTouchControllerProfile), $"XR Plug-in Management > OpenXR: no controller profiles are on for {group}.");
            if (group == BuildTargetGroup.Android)
            {
                Need(o && o.GetFeatures().Any(f => f && f.enabled && f.GetType().Name == "MetaQuestFeature"), "XR Plug-in Management > OpenXR > Android: Meta Quest Support is off.");
                Need(PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android) == ScriptingImplementation.IL2CPP && PlayerSettings.Android.targetArchitectures == AndroidArchitecture.ARM64, "Player settings for Android: Quest needs IL2CPP and ARM64.");
            }
            return bad;
        }
        private static bool Layer(string name, int n) => LayerMask.NameToLayer(name) == n;

        // ================================================================================================ prefabs, materials and data
        public static List<string> Assets()
        {
            var bad = new List<string>();
            foreach (string p in Paths("t:Prefab")) { var g = AssetDatabase.LoadAssetAtPath<GameObject>(p); if (!g) { bad.Add($"{p}: does not load."); continue; } Object(g, p, bad); }
            foreach (string p in Paths("t:Material")) { var m = AssetDatabase.LoadAssetAtPath<Material>(p); if (!m || !m.shader || m.shader.name == "Hidden/InternalErrorShader") bad.Add($"{p}: its shader is missing."); }
            foreach (string p in Paths("t:Shader")) { var s = AssetDatabase.LoadAssetAtPath<Shader>(p); if (!s || ShaderUtil.ShaderHasError(s)) bad.Add($"{p}: does not compile. {Why(s)}"); }
            foreach (string p in Paths("t:ScriptableObject")) foreach (UnityEngine.Object o in AssetDatabase.LoadAllAssetsAtPath(p)) { if (!o) bad.Add($"{p}: a script is missing."); else if (o is ScriptableObject) Links(o, p, bad); }
            var net = AssetDatabase.LoadAssetAtPath<NetworkPrefabsList>(Root + "/Settings/NetworkPrefabs.asset"); if (!net || net.PrefabList.Count == 0 || net.PrefabList.Any(e => !e.Prefab || !e.Prefab.GetComponent<NetworkObject>())) bad.Add("Settings/NetworkPrefabs.asset: a network prefab is missing.");
            return bad;
        }
        private static string Why(Shader s) => !s ? "" : string.Join(" ", ShaderUtil.GetShaderMessages(s).Where(m => m.severity == UnityEditor.Rendering.ShaderCompilerMessageSeverity.Error).Take(3).Select(m => $"{m.message} ({System.IO.Path.GetFileName(m.file)} line {m.line})."));
        private static IEnumerable<string> Paths(string what) => AssetDatabase.FindAssets(what, new[] { Root }).Select(AssetDatabase.GUIDToAssetPath).Distinct();

        // ================================================================================================ scenes
        public static List<string> InScenes()
        {
            var bad = new List<string>();
            foreach (string n in Scenes)
            {
                string p = $"{Root}/Scenes/{n}.unity"; Scene s = EditorSceneManager.OpenScene(p, OpenSceneMode.Single); foreach (GameObject g in s.GetRootGameObjects()) Object(g, p, bad);
                Level l = UnityEngine.Object.FindAnyObjectByType<Level>(); if (n != "Boot" && (!l || !l.grids || l.zones.Length == 0 || l.pieces.Length != l.squares.Length || l.pieces.Any(r => !r))) bad.Add($"{p}: its Level is incomplete.");
                if (n == "Boot" && !UnityEngine.Object.FindAnyObjectByType<App>()?.session) bad.Add($"{p}: the App has no Session.");
            }
            return bad;
        }

        private static void Object(GameObject g, string at, List<string> bad)
        {
            foreach (Transform t in g.GetComponentsInChildren<Transform>(true))
            {
                string where = $"{at}: {Name(t)}"; if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject) > 0) bad.Add($"{where}: a script is missing.");
                if (PrefabUtility.IsPrefabAssetMissing(t.gameObject)) bad.Add($"{where}: its prefab is missing.");
                foreach (Component c in t.GetComponents<Component>())
                {
                    if (!c) continue; Links(c, where, bad);
                    if (c is Renderer r && !(c is ParticleSystemRenderer) && r.sharedMaterials.Any(m => !m)) bad.Add($"{where}: a material is missing.");
                    if (c is MeshFilter { sharedMesh: null } f && !f.GetComponent<TMPro.TMP_Text>()) bad.Add($"{where}: a mesh is missing."); if (c is MeshCollider { sharedMesh: null }) bad.Add($"{where}: a collision mesh is missing.");
                }
            }
        }
        /// <summary>References that point at something that no longer exists. Ones left empty on purpose are fine.</summary>
        private static void Links(UnityEngine.Object o, string where, List<string> bad)
        {
            using var s = new SerializedObject(o); SerializedProperty p = s.GetIterator();
            while (p.Next(true)) if (p.propertyType == SerializedPropertyType.ObjectReference && p.objectReferenceValue == null && p.objectReferenceInstanceIDValue != 0) bad.Add($"{where}: {o.GetType().Name}.{p.propertyPath} points at something that is gone.");
        }
        private static string Name(Transform t) => t.parent ? Name(t.parent) + "/" + t.name : t.name;

        /// <summary>A build with XR switched off would open as a flat window, so it stops here with the reason instead.</summary>
        private sealed class BeforeBuild : IPreprocessBuildWithReport
        {
            public int callbackOrder => -1000;
            public void OnPreprocessBuild(BuildReport report) { List<string> bad = Settings(report.summary.platformGroup); if (bad.Count > 0) throw new BuildFailedException("Beyond Ape can't be built yet.\n" + string.Join("\n", bad)); }
        }
    }
}
