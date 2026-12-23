using System.IO;
using UnityEditor;
using UnityEngine;

namespace BeyondApe.EditorTools
{
    /// <summary>
    /// Unity 6 lets a project pick its physics engine, and "None" is one of the choices: then every floor and wall is thin air.
    /// Looks when the project opens, and puts it back to PhysX if it has been switched off.
    /// </summary>
    [InitializeOnLoad]
    internal static class PhysicsSwitch
    {
        private const string File = "ProjectSettings/DynamicsManager.asset", Setting = "m_CurrentBackendId", Told = "BeyondApe.PhysicsTold";
        /// <summary>Unity's numbers for its built-in PhysX, and for none at all.</summary>
        private const uint PhysX = 4072204805, None = 3737844653;

        static PhysicsSwitch() => EditorApplication.delayCall += Look;

        private static SerializedProperty Find()
        {
            Object[] all = AssetDatabase.LoadAllAssetsAtPath(File); return all.Length > 0 && all[0] ? new SerializedObject(all[0]).FindProperty(Setting) : null;
        }
        /// <summary>True unless the project says to run without a physics engine. Versions of Unity without the choice always have one.</summary>
        public static bool On { get { SerializedProperty p = Find(); return p == null || p.uintValue != None && p.uintValue != 0; } }

        private static void Look()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || On) return;
            SerializedProperty p = Find(); p.uintValue = PhysX; p.serializedObject.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(p.serializedObject.targetObject); AssetDatabase.SaveAssets();
            Debug.LogWarning("Beyond Ape: Unity's physics was switched off in this project (Project Settings > Physics > GameObject SDK was None). It is set to PhysX again, which starts working the next time Unity opens the project."); if (Application.isBatchMode || SessionState.GetBool(Told, false)) return; SessionState.SetBool(Told, true);
            if (EditorUtility.DisplayDialog("Beyond Ape", "Unity's physics was switched off in this project, so nothing would have been solid. It has been switched on again.\n\nUnity has to restart for that to work.", "Restart Unity now", "Later")) EditorApplication.OpenProject(Directory.GetCurrentDirectory());
        }
    }
}
