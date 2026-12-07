using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ZeroPoint.EditorTools
{
    /// <summary>
    /// Menu: Zero_Point > Setup UE Character.
    /// Imports the Unreal-style character as a Humanoid with an explicit bone map
    /// (so twist/IK bones are never mistaken for limb bones), then places it in the open scene.
    /// </summary>
    public static class CharacterSetupTool
    {
        const string ModelPath = "Assets/_Project/Art/Character/Mixamo_RIG_UE.fbx";
        const string SceneObjectName = "UE_Character";

        // UE4-style bone name -> Unity Humanoid bone name
        static readonly Dictionary<string, string> BoneMap = BuildMap();

        static Dictionary<string, string> BuildMap()
        {
            var map = new Dictionary<string, string>
            {
                { "pelvis", "Hips" },
                { "spine_01", "Spine" },
                { "spine_02", "Chest" },
                { "spine_03", "UpperChest" },
                { "neck_01", "Neck" },
                { "head", "Head" },
            };

            foreach (var (s, side) in new[] { ("l", "Left"), ("r", "Right") })
            {
                map[$"clavicle_{s}"] = $"{side}Shoulder";
                map[$"upperarm_{s}"] = $"{side}UpperArm";
                map[$"lowerarm_{s}"] = $"{side}LowerArm";
                map[$"hand_{s}"] = $"{side}Hand";
                map[$"thigh_{s}"] = $"{side}UpperLeg";
                map[$"calf_{s}"] = $"{side}LowerLeg";
                map[$"foot_{s}"] = $"{side}Foot";
                map[$"ball_{s}"] = $"{side}Toes";

                foreach (var (ue, unity) in new[] { ("thumb", "Thumb"), ("index", "Index"), ("middle", "Middle"), ("ring", "Ring"), ("pinky", "Little") })
                {
                    map[$"{ue}_01_{s}"] = $"{side} {unity} Proximal";
                    map[$"{ue}_02_{s}"] = $"{side} {unity} Intermediate";
                    map[$"{ue}_03_{s}"] = $"{side} {unity} Distal";
                }
            }
            return map;
        }

        [MenuItem("Zero_Point/Setup UE Character", priority = 20)]
        public static void Setup()
        {
            AssetDatabase.Refresh();
            if (!(AssetImporter.GetAtPath(ModelPath) is ModelImporter importer))
            {
                Debug.LogError($"[Zero_Point] Character not found at {ModelPath}");
                return;
            }

            // Pass 1: make it a Humanoid so Unity builds the skeleton description.
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation = false;
            importer.importCameras = false;
            importer.importLights = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            importer.SaveAndReimport();

            // Pass 2: replace the automatic guesses with our exact bone map.
            var validNames = new HashSet<string>(HumanTrait.BoneName);
            var desc = importer.humanDescription;
            var skeletonNames = new HashSet<string>(desc.skeleton.Select(b => b.name));
            var human = new List<HumanBone>();
            foreach (var kv in BoneMap)
            {
                if (!validNames.Contains(kv.Value))
                {
                    Debug.LogWarning($"[Zero_Point] Unknown Humanoid bone name '{kv.Value}'");
                    continue;
                }
                if (!skeletonNames.Contains(kv.Key))
                {
                    Debug.LogWarning($"[Zero_Point] Bone '{kv.Key}' not found in the model");
                    continue;
                }
                var hb = new HumanBone { boneName = kv.Key, humanName = kv.Value };
                hb.limit.useDefaultValues = true;
                human.Add(hb);
            }
            desc.human = human.ToArray();
            importer.humanDescription = desc;
            importer.SaveAndReimport();

            var avatar = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<Avatar>().FirstOrDefault();
            if (avatar == null || !avatar.isValid || !avatar.isHuman)
            {
                Debug.LogError($"[Zero_Point] Avatar problem: exists={avatar != null} valid={avatar?.isValid} human={avatar?.isHuman}");
                return;
            }
            Debug.Log($"[Zero_Point] Character imported as Humanoid. Mapped {human.Count} bones. Avatar valid.");

            PlaceInScene(avatar);
        }

        static void PlaceInScene(Avatar avatar)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            var old = GameObject.Find(SceneObjectName);
            if (old) Undo.DestroyObjectImmediate(old);

            var go = (GameObject)PrefabUtility.InstantiatePrefab(model);
            go.name = SceneObjectName;
            // Faces the default camera (which looks down +Z from behind the origin).
            go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.Euler(0f, 180f, 0f));

            var animator = go.GetComponent<Animator>();
            if (!animator) animator = go.AddComponent<Animator>();
            animator.avatar = avatar;
            animator.applyRootMotion = false;

            Undo.RegisterCreatedObjectUndo(go, "Place UE Character");
            EditorSceneManager.MarkSceneDirty(go.scene);
            Selection.activeGameObject = go;

            var renderers = go.GetComponentsInChildren<SkinnedMeshRenderer>();
            int maxBones = renderers.Length > 0 ? renderers.Max(r => r.bones.Length) : 0;
            Debug.Log($"[Zero_Point] Placed '{SceneObjectName}' in scene '{go.scene.name}' ({renderers.Length} skinned meshes, up to {maxBones} bones each).");
        }
    }
}
