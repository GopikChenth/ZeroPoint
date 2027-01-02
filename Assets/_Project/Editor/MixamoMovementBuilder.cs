using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Object = UnityEngine.Object;

public static class MixamoMovementBuilder
{
    const string Root = "Assets/_Project/Art/Mixamo/";
    const string Output = "Assets/_Project/ThirdPerson/Resources/MixamoMovement.prefab";

    static AnimationClip Import(string name)
    {
        string path = Root + "Motions/" + name + ".fbx";
        var importer = (ModelImporter)AssetImporter.GetAtPath(path);
        importer.animationType = ModelImporterAnimationType.Human;
        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        importer.materialImportMode = ModelImporterMaterialImportMode.None;
        var takes = importer.defaultClipAnimations;
        foreach (var take in takes)
        {
            take.name = name;
            take.loopTime = take.loopPose = true;
            // The motor supplies planar travel. Extract it instead of baking it into the hips.
            take.lockRootRotation = take.lockRootHeightY = true;
            take.lockRootPositionXZ = false;
            take.keepOriginalPositionXZ = false;
            take.keepOriginalPositionY = false;
            take.keepOriginalOrientation = true;
            take.heightFromFeet = true;
        }
        importer.clipAnimations = takes;
        importer.SaveAndReimport();
        var clip = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
            .FirstOrDefault(c => c.name == name && c.humanMotion && c.isLooping);
        if (!clip) throw new InvalidOperationException("Invalid humanoid motion " + path);
        return clip;
    }

    [MenuItem("Zero_Point/Build Mixamo Movement")]
    public static void Build()
    {
        var rig = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Mixamo_RIG_UE.fbx"));
        try
        {
            rig.name = "MixamoMovement";
            var animator = rig.GetComponent<Animator>();
            if (!animator || !animator.avatar || !animator.avatar.isValid || !animator.avatar.isHuman)
                throw new InvalidOperationException("Invalid Mixamo UE avatar");
            string[] names = { "Idle Norm", "Walking Norm", "Walking Backwards Norm", "Left Strafe Walking",
                "Right Strafe Walking", "Run Forward", "Running Backward", "Left Strafe", "Right Strafe",
                "Sprint", "Crouching Idle", "Crouched Walking", "Falling Idle" };
            var clips = names.Select(Import).ToArray();
            const string file = Root + "Locomotion.controller";
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(file);
            if (!controller)
            {
                controller = AnimatorController.CreateAnimatorControllerAtPath(file);
                foreach (string param in new[] { "Side", "Forward", "CrawlSpeed", "Low", "Air" })
                    controller.AddParameter(param, AnimatorControllerParameterType.Float);
                controller.layers[0].stateMachine.AddState("Locomotion");
            }
            BlendTree Tree(string parameter)
            {
                var tree = AssetDatabase.LoadAllAssetsAtPath(file).OfType<BlendTree>().FirstOrDefault(t => t.name == parameter);
                if (!tree)
                {
                    tree = new BlendTree { name = parameter, hideFlags = HideFlags.HideInHierarchy };
                    AssetDatabase.AddObjectToAsset(tree, controller);
                }
                tree.children = Array.Empty<ChildMotion>();
                tree.blendParameter = parameter;
                tree.useAutomaticThresholds = false;
                EditorUtility.SetDirty(tree);
                return tree;
            }
            var ground = Tree("Side");
            ground.blendType = BlendTreeType.FreeformDirectional2D;
            ground.blendParameterY = "Forward";
            ground.AddChild(clips[0], Vector2.zero);
            Vector2[] axes = { Vector2.up, Vector2.down, Vector2.left, Vector2.right };
            for (int i = 0; i < 4; ++i)
            {
                ground.AddChild(clips[1+i], axes[i]);
                ground.AddChild(clips[5+i], axes[i]*2);
            }
            ground.AddChild(clips[9], Vector2.up*3);
            var crouch = Tree("CrawlSpeed");
            crouch.AddChild(clips[10], 0f);
            crouch.AddChild(clips[11], 1f);
            var stance = Tree("Low");
            stance.AddChild(ground, 0f);
            stance.AddChild(crouch, 1f);
            var air = Tree("Air");
            air.AddChild(stance, 0f);
            air.AddChild(clips[12], 1f);
            var state = controller.layers[0].stateMachine.states.Single().state;
            state.motion = air;
            EditorUtility.SetDirty(state);
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            foreach (var mesh in rig.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                string path = Root + mesh.name + ".mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (!mat)
                {
                    mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                    mat.color = mesh.name.Contains("Joint") ? new Color(.10f,.14f,.18f) : new Color(.73f,.79f,.84f);
                    AssetDatabase.CreateAsset(mat, path);
                }
                mesh.sharedMaterial = mat;
            }
            AssetDatabase.SaveAssets();
            if (!PrefabUtility.SaveAsPrefabAsset(rig, Output)) throw new InvalidOperationException(Output);
            animator.Rebind();
            animator.Update(0);
            var foot = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
            foreach (var axis in new[] {Vector2.up,Vector2.down,Vector2.left,Vector2.right,Vector2.up*2,Vector2.up*3})
            {
                animator.SetFloat("Side",axis.x);
                animator.SetFloat("Forward",axis.y);
                var bounds = new Bounds(foot.position, Vector3.zero);
                for (int i=0;i<60;i++) { animator.Update(1f/60); bounds.Encapsulate(foot.position); }
                if (!(bounds.size.magnitude > .12f) || rig.transform.position.magnitude>.001f)
                    throw new InvalidOperationException("Motion failed " + axis);
                Debug.Log("Mixamo test " + axis + " foot travel " + bounds.size);
            }
            Debug.Log("Mixamo movement validated: " + controller.animationClips.Length + " clips");
        }
        finally { Object.DestroyImmediate(rig); }
    }
}
