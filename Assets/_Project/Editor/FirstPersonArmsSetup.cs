using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using ZeroPoint.Player;

namespace ZeroPoint.EditorTools
{
    /// <summary>
    /// Menu: Zero_Point > Setup First-Person Arms.
    /// Imports FP_Arms.fbx (Generic rig, looping FP_Idle clip), builds the FirstPersonArms Animator Controller,
    /// makes the Viewmodel layer and adds a Viewmodel Camera (URP overlay) with the arms to the open scene.
    /// Safe to re-run: it replaces what it made before.
    /// </summary>
    public static class FirstPersonArmsSetup
    {
        const string ModelPath = "Assets/_Project/Art/Character/FP_Arms.fbx";
        const string ControllerPath = "Assets/_Project/Animation/FirstPersonArms.controller";
        const string LayerName = "Viewmodel";
        const string CameraName = "Viewmodel Camera";
        const string ArmsName = "FP_Arms";
        const string IdleClip = "FP_Idle";

        static readonly string[] Scenes =
        {
            "Assets/Scenes/SampleScene.unity",
            "Assets/_Project/Scenes/MovementTest.unity",
        };

        [MenuItem("Zero_Point/Setup First-Person Arms", priority = 31)]
        public static void Setup()
        {
            if (SetupInScene()) EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        }

        /// <summary>Headless: Unity -batchmode -executeMethod ZeroPoint.EditorTools.FirstPersonArmsSetup.SetupAllScenesBatch</summary>
        public static void SetupAllScenesBatch()
        {
            bool ok = true;
            try
            {
                foreach (string path in Scenes)
                {
                    if (!File.Exists(path)) { Debug.Log("[Zero_Point] Skipped (not built yet): " + path); continue; }
                    Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                    bool done = SetupInScene();
                    ok &= done;
                    if (done) EditorSceneManager.SaveScene(scene);
                }
            }
            catch (System.Exception e) { Debug.LogException(e); ok = false; }
            Debug.Log("[Zero_Point] First-person arms batch setup " + (ok ? "SUCCEEDED" : "FAILED"));
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }

        /// <summary>Adds (or replaces) the Viewmodel Camera and arms on the scene's PlayerCameraRig. Returns false if it could not.</summary>
        public static bool SetupInScene()
        {
            var clip = ImportModel();
            if (!clip) return false;
            var controller = BuildController(clip);
            int layer = EnsureLayer(LayerName);
            if (layer < 0) return false;

            var rig = Object.FindAnyObjectByType<PlayerCameraRig>(FindObjectsInactive.Include);
            if (!rig)
            {
                Debug.LogError("[Zero_Point] No PlayerCameraRig in the open scene. Run Zero_Point > Setup Character Movement (All) first.");
                return false;
            }
            var baseCam = rig.GetComponent<Camera>();

            var old = rig.transform.Find(CameraName);
            if (old)
            {
                var oldCam = old.GetComponent<Camera>();
                if (oldCam) baseCam.GetUniversalAdditionalCameraData().cameraStack.Remove(oldCam);
                Object.DestroyImmediate(old.gameObject);
            }

            // Overlay camera: draws only the Viewmodel layer, after the world, with its own depth and FOV.
            var camGo = new GameObject(CameraName);
            camGo.transform.SetParent(rig.transform, false);
            var viewCam = camGo.AddComponent<Camera>();
            viewCam.cullingMask = 1 << layer;
            viewCam.nearClipPlane = 0.01f;
            viewCam.farClipPlane = 10f;
            viewCam.fieldOfView = 60f;
            viewCam.GetUniversalAdditionalCameraData().renderType = CameraRenderType.Overlay;

            baseCam.cullingMask &= ~(1 << layer);
            var baseData = baseCam.GetUniversalAdditionalCameraData();
            baseData.cameraStack.RemoveAll(c => !c);
            baseData.cameraStack.Add(viewCam);

            var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            var arms = (GameObject)PrefabUtility.InstantiatePrefab(model, camGo.transform);
            arms.name = ArmsName;
            foreach (var t in arms.GetComponentsInChildren<Transform>(true))
                t.gameObject.layer = layer;
            foreach (var r in arms.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; // no floating arm shadows in the world
                r.updateWhenOffscreen = true;                                      // posed far from the T-pose bounds
            }

            var animator = arms.GetComponent<Animator>();
            if (!animator) animator = arms.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            var fp = arms.AddComponent<FirstPersonArms>();
            fp.cameraRig = rig;
            fp.viewCamera = viewCam;
            fp.cameraBone = arms.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "camera");
            if (!fp.cameraBone)
            {
                Debug.LogError("[Zero_Point] FP_Arms has no `camera` bone. Rebuild it with SourceArt/Character/make_fp_arms.py.");
                return false;
            }
            // Line the model's eye point up with the camera now, so it is also right in the Scene view.
            arms.transform.localRotation = Quaternion.identity;
            arms.transform.localPosition = -arms.transform.InverseTransformPoint(fp.cameraBone.position);

            EditorUtility.SetDirty(baseCam);
            EditorUtility.SetDirty(baseData);
            Debug.Log($"[Zero_Point] First-person arms ready in '{rig.gameObject.scene.name}': layer {layer} '{LayerName}', " +
                      $"{arms.GetComponentsInChildren<SkinnedMeshRenderer>(true).Length} skinned meshes, eye point {fp.cameraBone.position - arms.transform.position}, " +
                      $"camera stack {baseData.cameraStack.Count}. Press V in Play mode for first person.");
            return true;
        }

        /// <summary>
        /// Headless check, saves nothing: plays the idle clip's first frame on the arms in each scene and reports
        /// where the wrists end up relative to the camera, that the clip moves them, plus the layer and camera-stack wiring.
        /// Unity -batchmode -executeMethod ZeroPoint.EditorTools.FirstPersonArmsSetup.VerifyBatch
        /// </summary>
        public static void VerifyBatch()
        {
            bool ok = true;
            try
            {
                ImportModel(); // makes sure the import settings are current before checking
                foreach (string path in Scenes)
                {
                    if (!File.Exists(path)) continue;
                    EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                    var fp = Object.FindAnyObjectByType<FirstPersonArms>(FindObjectsInactive.Include);
                    if (!fp) { Debug.LogError("[Zero_Point] VERIFY " + path + ": no FirstPersonArms."); ok = false; continue; }
                    var animator = fp.GetComponent<Animator>();
                    var ctrl = animator.runtimeAnimatorController;
                    var clip = ctrl ? ctrl.animationClips.FirstOrDefault() : null;
                    var baseCam = fp.cameraRig ? fp.cameraRig.GetComponent<Camera>() : null;
                    int layer = LayerMask.NameToLayer(LayerName);
                    if (!clip || !baseCam || !fp.viewCamera || !fp.cameraBone) { Debug.LogError("[Zero_Point] VERIFY " + path + ": missing clip, camera or bone."); ok = false; continue; }

                    Transform Bone(string n) => fp.GetComponentsInChildren<Transform>(true).First(t => t.name == n);
                    Vector3 restL = fp.viewCamera.transform.InverseTransformPoint(Bone("hand_l").position);
                    clip.SampleAnimation(fp.gameObject, 0f);
                    Vector3 l = fp.viewCamera.transform.InverseTransformPoint(Bone("hand_l").position);
                    Vector3 r = fp.viewCamera.transform.InverseTransformPoint(Bone("hand_r").position);
                    Vector3 eye = fp.viewCamera.transform.InverseTransformPoint(fp.cameraBone.position);
                    // The model's default pose is already the idle's first frame, so prove the clip drives the bones
                    // with the breathing: a quarter of the way through the loop the wrists are 4 mm higher.
                    clip.SampleAnimation(fp.gameObject, clip.length * 0.25f);
                    float rise = fp.viewCamera.transform.InverseTransformPoint(Bone("hand_l").position).y - l.y;
                    bool breathing = Mathf.Abs(rise - 0.004f) < 0.001f;
                    var stack = baseCam.GetUniversalAdditionalCameraData().cameraStack;
                    bool wiring = stack.Contains(fp.viewCamera)
                                  && fp.viewCamera.GetUniversalAdditionalCameraData().renderType == CameraRenderType.Overlay
                                  && fp.viewCamera.cullingMask == 1 << layer && (baseCam.cullingMask & (1 << layer)) == 0
                                  && fp.GetComponentsInChildren<Renderer>(true).All(x => x.gameObject.layer == layer);
                    // Expected from make_fp_arms_anims.py: wrists 0.205 m to each side, 0.25 m below and 0.36 m ahead of the camera.
                    bool pose = (l - new Vector3(-0.205f, -0.25f, 0.36f)).magnitude < 0.02f && (r - new Vector3(0.205f, -0.25f, 0.36f)).magnitude < 0.02f;
                    Debug.Log($"[Zero_Point] VERIFY {Path.GetFileNameWithoutExtension(path)}: eye offset {eye.magnitude * 1000f:0.0} mm, " +
                              $"left wrist rest {restL:F3} -> idle {l:F3}, right wrist idle {r:F3}, pose {(pose ? "OK" : "WRONG")}, breathing rise {rise * 1000f:0.0} mm {(breathing ? "OK" : "WRONG")}, wiring {(wiring ? "OK" : "WRONG")}");
                    ok &= pose && breathing && wiring && eye.magnitude < 0.002f;
                }
            }
            catch (System.Exception e) { Debug.LogException(e); ok = false; }
            Debug.Log("[Zero_Point] First-person arms verify " + (ok ? "PASSED" : "FAILED"));
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }

        // ------------------------------------------------------------------ assets

        static AnimationClip ImportModel()
        {
            AssetDatabase.Refresh();
            if (!(AssetImporter.GetAtPath(ModelPath) is ModelImporter importer))
            {
                Debug.LogError("[Zero_Point] Arms model not found at " + ModelPath + ". Build it with SourceArt/Character/make_fp_arms.py.");
                return null;
            }

            var clips = importer.defaultClipAnimations;
            bool needsImport = importer.animationType != ModelImporterAnimationType.Generic
                               || !importer.importAnimation || importer.importCameras || importer.importLights
                               || importer.animationCompression != ModelImporterAnimationCompression.Off
                               || importer.clipAnimations.Length != clips.Length
                               || importer.clipAnimations.Any(c => !c.loopTime);
            if (needsImport)
            {
                importer.animationType = ModelImporterAnimationType.Generic;
                importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                importer.importAnimation = true;
                // Unity's default keyframe reduction drops motion under 0.5 degrees, which flattens the breathing
                // and would blur fine hand work. The arms fill the screen, so keep every key.
                importer.animationCompression = ModelImporterAnimationCompression.Off;
                importer.importCameras = false;
                importer.importLights = false;
                importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
                for (int i = 0; i < clips.Length; i++)
                {
                    // One take per file for now; it is the idle loop.
                    if (clips.Length == 1) clips[i].name = IdleClip;
                    clips[i].loopTime = true;
                }
                importer.clipAnimations = clips;
                importer.SaveAndReimport();
            }

            var all = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<AnimationClip>()
                .Where(c => !c.name.StartsWith("__preview__")).ToArray();
            var clip = all.FirstOrDefault(c => c.name == IdleClip) ?? all.FirstOrDefault();
            if (!clip)
                Debug.LogError("[Zero_Point] FP_Arms.fbx has no animation. Run SourceArt/Character/make_fp_arms_anims.py.");
            else
                Debug.Log($"[Zero_Point] FP arms clip '{clip.name}': {clip.length:0.00} s, loops={clip.isLooping}");
            return clip;
        }

        /// <summary>Updated in place (never deleted), so scenes keep their reference to it.</summary>
        static AnimatorController BuildController(AnimationClip idle)
        {
            var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (!ctrl) ctrl = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            var sm = ctrl.layers[0].stateMachine;
            var state = sm.states.Select(s => s.state).FirstOrDefault(s => s.name == "Idle");
            if (!state) state = sm.AddState("Idle", new Vector3(300, 0));
            state.motion = idle;
            sm.defaultState = state;
            EditorUtility.SetDirty(ctrl);
            AssetDatabase.SaveAssets();
            return ctrl;
        }

        static int EnsureLayer(string name)
        {
            int existing = LayerMask.NameToLayer(name);
            if (existing >= 0) return existing;

            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (assets.Length == 0) { Debug.LogError("[Zero_Point] Could not open the Tags and Layers settings."); return -1; }
            var tagManager = new SerializedObject(assets[0]);
            var layers = tagManager.FindProperty("layers");
            for (int i = 6; i < layers.arraySize; i++) // 0-5 are Unity's built-in layers
            {
                var slot = layers.GetArrayElementAtIndex(i);
                if (!string.IsNullOrEmpty(slot.stringValue)) continue;
                slot.stringValue = name;
                tagManager.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.SaveAssets();
                Debug.Log($"[Zero_Point] Added layer {i} '{name}'.");
                return i;
            }
            Debug.LogError("[Zero_Point] No free layer slot for '" + name + "'.");
            return -1;
        }
    }
}
