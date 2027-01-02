using System;
using System.Linq;
using ZeroPoint.ThirdPerson;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace ZeroPoint.EditorTools
{
    public static class LoadoutBuilder
    {
        const string Root = "Assets/_Project/ThirdPerson/";
        static readonly string[] Labels = { "Rifle", "Pistol", "Shotgun" };
        static T Load<T>(string path) where T : UnityEngine.Object =>
            AssetDatabase.LoadAssetAtPath<T>(Root + path) ?? throw new Exception(path);

        static Quaternion Grip(string group, out Quaternion[] support, out Quaternion[] trigger)
        {
            // Capture the prop's neutral orientation in animated wrist space.
            // Sample an isolated instance so the saved rig retains its bind pose.
            var rig = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/FreshCOD/MannyNative/Manny_COD.fbx"));
            try
            {
                var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/FreshCOD/Controllers/Player.controller");
                var clip = controller.animationClips.Single(c => c.name == (group == "Rifle"
                    ? "Anim_ZP_TPP_ARMike4_StandIdle_001" : "Anim_ZP_TPP_PistolParis30_StandIdle_001"));
                clip.SampleAnimation(rig, 0);
                var hand = rig.GetComponentsInChildren<Transform>().First(t => t.name == MannyRig.Bone("hand_r"));
                Quaternion[] Fingers(string side) =>
                    MannyRig.FingerJoints(rig.transform, side).Select(j => j.localRotation).ToArray();
                support = Fingers("l");
                trigger = Fingers("r");
                return Quaternion.Inverse(hand.rotation) * rig.transform.rotation;
            }
            finally { UnityEngine.Object.DestroyImmediate(rig); }
        }

        [MenuItem("Zero_Point/Build TPS Loadout")]
        public static void Build()
        {

            var root = new GameObject("ZeroPointLoadout");
            try
            {
                var combat = root.AddComponent<ThirdPersonCombat>();
                root.GetComponent<AudioSource>().playOnAwake = false;
                combat.effects = Load<Material>("Generated/Orange.mat");
                combat.effects.shader = Shader.Find("Universal Render Pipeline/Unlit");
                combat.effects.color = new Color(1,.55f,.09f);
                EditorUtility.SetDirty(combat.effects);
                var avatar = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/FreshCOD/MannyNative/Manny_COD.fbx"),root.transform);
                avatar.name = "Manny COD";
                avatar.GetComponentInChildren<SkinnedMeshRenderer>().sharedMaterials = new[] {
                    AssetDatabase.LoadAssetAtPath<Material>("Assets/FreshCOD/Manny/Manny02.mat"),
                    AssetDatabase.LoadAssetAtPath<Material>("Assets/FreshCOD/Manny/Manny01.mat")
                };
                if (!avatar.TryGetComponent<Animator>(out var body)) body = avatar.AddComponent<Animator>();
                body.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/FreshCOD/Controllers/Player.controller");
                body.applyRootMotion = false;
                body.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                combat.body = body;
                combat.hand = avatar.GetComponentsInChildren<Transform>().First(t => t.name == MannyRig.Bone("hand_r"));
                var rifle = Grip("Rifle", out combat.supportLong, out combat.triggerLong);
                var pistolGrip = Grip("Pistol", out combat.supportPistol, out _);
                combat.items = new ThirdPersonItem[3];
                var previous=AssetDatabase.LoadAssetAtPath<ThirdPersonCombat>(Root+"Resources/ZeroPointLoadout.prefab");
                for (int i = 0; i < Labels.Length; i++)
                {
                    string label = Labels[i];
                    string prefix = label + "/" + label;
                    var go = UnityEngine.Object.Instantiate(Load<GameObject>(prefix + ".fbx"),root.transform);
                    go.name = label;
                    var anim = go.GetComponent<Animator>();
                    if (!anim) anim = go.AddComponent<Animator>();
                    anim.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/FreshCOD/Controllers/"+label+".controller");
                    anim.applyRootMotion = false;
                    anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                    var material = Load<Material>("Generated/"+label+".mat");
                    material.shader = Shader.Find("Universal Render Pipeline/Lit");
                    string texture = label+"/T_"+label;
                    material.SetTexture("_BaseMap",Load<Texture2D>(texture+"_D.png"));
                    material.SetTexture("_BumpMap",Load<Texture2D>(texture+(i==0?"_Combined_N.png":"_N.png")));
                    material.EnableKeyword("_NORMALMAP");
                    EditorUtility.SetDirty(material);
                    foreach(var r in go.GetComponentsInChildren<Renderer>()) r.sharedMaterial=material;
                    bool shotgun=i==2, pistol=i==1;
                    string sound=pistol?"Pistol":"Rifle";
                    string audio=sound+"/Audio/Weapons_"+sound+"_";
                    int cap=shotgun?8:pistol?12:30;
                    combat.items[i]=new ThirdPersonItem{label=label,visual=go,animator=anim,automatic=i==0,capacity=cap,ammo=cap,reserve=cap*3,
                        shot=Load<AudioClip>(audio+"Punch-Close_01.wav"),empty=Load<AudioClip>(audio+"DryFire_01.wav"),reload=Load<AudioClip>(audio+"ClipIn_01.wav"),
                        handToModel=pistol?pistolGrip:rifle,interval=shotgun?.15f:.1f,rays=shotgun?5:1,spread=shotgun?5:2,range=shotgun?15:50,points=shotgun?50:pistol?20:30,
                        kick=shotgun?2:pistol?.7f:1,tip=shotgun?.44f:pistol?.19f:.70f,reloadTime=shotgun?2.83f:pistol?2:2.2f,
                        sprintToFire=shotgun?.25f:pistol?.13f:.21f,tacSprintToFire=shotgun?.36f:pistol?.21f:.31f,
                        tacSprintSpeedMultiplier=shotgun?.96f:pistol?1.08f:1f,
                        tacSprintDurationMultiplier=shotgun?.85f:pistol?1.35f:1f};
                    var saved=previous ? previous.items?.FirstOrDefault(x=>x.label==label) : null;
                    if(saved!=null){
                        combat.items[i].muzzleSpeed=saved.muzzleSpeed;
                        combat.items[i].bulletGravity=saved.bulletGravity;
                        combat.items[i].recoilPattern=saved.recoilPattern;
                        if(saved.sprintToFire>0)combat.items[i].sprintToFire=saved.sprintToFire;
                        if(saved.tacSprintToFire>0)combat.items[i].tacSprintToFire=saved.tacSprintToFire;
                        if(saved.tacSprintSpeedMultiplier>0)combat.items[i].tacSprintSpeedMultiplier=saved.tacSprintSpeedMultiplier;
                        if(saved.tacSprintDurationMultiplier>0)combat.items[i].tacSprintDurationMultiplier=saved.tacSprintDurationMultiplier;
                        combat.items[i].localOffset=saved.localOffset;
                        combat.items[i].rotation=saved.rotation;
                        combat.items[i].supportOffset=saved.supportOffset;
                        combat.items[i].supportRotation=saved.supportRotation;
                    }
                    go.SetActive(i==0);
                }
                foreach (var child in root.GetComponentsInChildren<Transform>(true)) child.gameObject.layer = 2;
                if(!AssetDatabase.IsValidFolder(Root+"Resources")) AssetDatabase.CreateFolder("Assets/_Project/ThirdPerson","Resources");
                if(!PrefabUtility.SaveAsPrefabAsset(root, Root+"Resources/ZeroPointLoadout.prefab")) throw new Exception("Prefab save failed");
                AssetDatabase.SaveAssets();
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }
    }
}

