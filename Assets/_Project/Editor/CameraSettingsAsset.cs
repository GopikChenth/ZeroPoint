using UnityEditor;
using UnityEngine;
using ZeroPoint.Player;

namespace ZeroPoint.EditorTools
{
    /// <summary>Finds or creates the project's camera settings asset and plugs it into player cameras.</summary>
    public static class CameraSettingsAsset
    {
        public const string Path = "Assets/_Project/Settings/CameraSettings.asset";

        public static CameraSettings GetOrCreate()
        {
            var s = AssetDatabase.LoadAssetAtPath<CameraSettings>(Path);
            if (s) return s;
            if (!AssetDatabase.IsValidFolder("Assets/_Project/Settings"))
                AssetDatabase.CreateFolder("Assets/_Project", "Settings");
            s = ScriptableObject.CreateInstance<CameraSettings>();
            AssetDatabase.CreateAsset(s, Path);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Zero_Point] Created camera settings at {Path}");
            return s;
        }

        [MenuItem("Zero_Point/Camera Settings", priority = 60)]
        public static void SelectSettings()
        {
            var s = GetOrCreate();
            foreach (var rig in Object.FindObjectsByType<PlayerCameraRig>(FindObjectsInactive.Include))
            {
                if (rig.settings == s) continue;
                Undo.RecordObject(rig, "Assign Camera Settings");
                rig.settings = s;
                EditorUtility.SetDirty(rig);
                UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(rig.gameObject.scene);
            }
            Selection.activeObject = s;
            EditorGUIUtility.PingObject(s);
        }
    }
}
