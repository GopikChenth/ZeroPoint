using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace ZeroPoint.EditorTools
{
    public static class ThirdPersonMotionBuilder
    {
        const string Path = "Assets/_Project/ThirdPerson/Generated/Player.controller";

        // Keep the original Humanoid files intact for the legacy player.
        static AnimationClip Import(string name, bool loop)
        {
            string target = "Assets/_Project/ThirdPerson/Player/" + name + ".fbx";
            if (!AssetImporter.GetAtPath(target) &&
                !AssetDatabase.CopyAsset("Assets/_Project/Art/Character/Animations/Anim_" + name + ".fbx", target))
                throw new InvalidOperationException(target);
            var importer = (ModelImporter)AssetImporter.GetAtPath(target);
            if (importer.animationType != ModelImporterAnimationType.Generic)
            {
                importer.sourceAvatar = null;
                importer.animationType = ModelImporterAnimationType.Generic;
                importer.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
                var clips = importer.defaultClipAnimations;
                foreach (var clip in clips) clip.loopTime = loop;
                importer.clipAnimations = clips;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAllAssetsAtPath(target).OfType<AnimationClip>()
                .First(c => !c.name.StartsWith("__preview"));
        }

        // Find the dominant number of left/right steps in the source loop.
        // Sample the original take so repeated builds never trim a trimmed clip.
        static ChildMotion Stride(AnimationClip source, Vector2 axis, GameObject rig)
        {
            const int samples = 72;
            var legs = rig.transform.Find("Armature/root/pelvis");
            var left = legs.Find("thigh_l/calf_l/foot_l");
            var right = legs.Find("thigh_r/calf_r/foot_r");
            var waves = new Vector2[4];
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)samples;
                source.SampleAnimation(rig, source.length * t);
                float lift = left.position.y - right.position.y;
                for (int k = 1; k <= 3; k++)
                {
                    float angle = 2 * Mathf.PI * t * k;
                    waves[k] += lift * new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                }
            }
            int cycles = 1;
            for (int k = 2; k <= 3; k++)
                if (waves[k].sqrMagnitude > waves[cycles].sqrMagnitude) cycles = k;
            var wave = waves[cycles];
            float phase = Mathf.Atan2(wave.y, wave.x) / (2 * Mathf.PI);
            // Start on the right-foot swing. Tactical sprint has that same phase.
            float offset = Mathf.Repeat(phase - .5f, 1);
            AnimationClip stride = source;
            if (cycles > 1)
            {
                string path = AssetDatabase.GetAssetPath(source);
                var importer = (ModelImporter)AssetImporter.GetAtPath(path);
                var clips = importer.clipAnimations;
                var full = clips.Single(c => c.name == source.name);
                string name = System.IO.Path.GetFileNameWithoutExtension(path) + "_Stride";
                float length = (full.lastFrame - full.firstFrame) / cycles;
                float first = full.firstFrame + (cycles == 3 ? length : 0);
                var take = clips.FirstOrDefault(c => c.name == name);
                if (take == null || !Mathf.Approximately(take.firstFrame, first) ||
                    !Mathf.Approximately(take.lastFrame, first + length))
                {
                    take = new ModelImporterClipAnimation {
                        name = name, takeName = full.takeName, firstFrame = first, lastFrame = first + length,
                        loopTime = true, loopPose = true, keepOriginalPositionY = true
                    };
                    importer.clipAnimations = clips.Where(c => c.name != name).Append(take).ToArray();
                    importer.SaveAndReimport();
                }
                stride = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().Single(c => c.name == name);
            }
            return new ChildMotion {motion = stride, position = axis, timeScale = 1, cycleOffset = offset};
        }

        const string UnarmedFolder = "Assets/_Project/ThirdPerson/ZP_Unarmed_TPP/";

        [MenuItem("Zero_Point/Build Unarmed Movement")]
        public static void BuildUnarmed()
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(Path);
            var source = AssetDatabase.LoadAssetAtPath<AnimatorController>(UnarmedFolder+"TPP_Unarmed_Blends.controller");
            var machine = controller.layers[0].stateMachine;
            AnimatorState State(string name)
            {
                var key = "Unarmed_"+name;
                var state = machine.states.FirstOrDefault(x=>x.state.name==key).state;
                return state ? state : machine.AddState(key);
            }
            BlendTree Tree(string key)
            {
                var state=State(key);
                if(state.motion is BlendTree existing)return existing;
                var tree=new BlendTree {name=state.name};
                AssetDatabase.AddObjectToAsset(tree,controller);
                state.motion=tree;
                EditorUtility.SetDirty(state);
                return tree;
            }
            // The supplied takes already share contact phases and stride lengths.
            // Preserve their normalized diagonals and skip legacy stride extraction.
            foreach(var gait in new[]{"Walk","Run","Sprint","CrouchWalk","ProneCrawl"})
            {
                var reference=(BlendTree)source.layers[0].stateMachine.states
                    .Single(x=>x.state.name=="Unarmed_"+gait).state.motion;
                var children=reference.children;
                if(children.Length!=8 || children.Any(c=>!c.motion || !c.motion.isLooping))
                    throw new InvalidOperationException("Incomplete unarmed loop set "+gait);
                string key=gait=="Run"?"Jog":gait=="CrouchWalk"?"Crouch_Walk":gait;
                var tree=Tree(key);
                tree.blendType=BlendTreeType.SimpleDirectional2D;
                tree.blendParameter="Strafe";
                tree.blendParameterY="Forward";
                tree.children=children;
                EditorUtility.SetDirty(tree);
                if(key=="Sprint" || key=="ProneCrawl")continue;
                foreach(var child in children){
                    var v=child.position;
                    if(Mathf.Abs(v.x)>.01f && Mathf.Abs(v.y)>.01f)continue;
                    string dir=v.x<0?"Left":v.x>0?"Right":v.y>0?"Fwd":"Bwd";
                    var state=State(key+"_"+dir);
                    state.motion=child.motion;
                    EditorUtility.SetDirty(state);
                }
            }
            var move=Tree("Move");
            move.blendType=BlendTreeType.Simple1D;
            move.blendParameter="JogBlend";
            move.useAutomaticThresholds=false;
            move.children=new[]{
                new ChildMotion{motion=Tree("Walk"),threshold=0,timeScale=1},
                new ChildMotion{motion=Tree("Jog"),threshold=.5f,timeScale=1},
                new ChildMotion{motion=Tree("Sprint"),threshold=1,timeScale=1}
            };
            EditorUtility.SetDirty(move);
            void Action(string key,string take,bool timed=false,float seconds=0)
            {
                string path=System.IO.Directory.GetFiles(UnarmedFolder+"Originals",
                    "Anim_ZP_TPP_Loco_"+take+"_*.fbx",System.IO.SearchOption.AllDirectories).Single();
                var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(path.Replace((char)92,'/'));
                if(!clip || !AnimationUtility.GetCurveBindings(clip).Any(b=>b.path=="Armature/root/pelvis"))
                    throw new InvalidOperationException("Invalid unarmed bindings "+take);
                var state=State(key);
                state.motion=clip;
                state.speed=seconds>0 ? clip.length/seconds : timed ? clip.length : 1;
                state.speedParameter="ActionRate";
                state.speedParameterActive=timed;
                EditorUtility.SetDirty(state);
            }
            Action("Crouch_Entry","CrouchEntry",seconds:.28f);
            Action("Crouch_Idle","CrouchIdle");
            Action("Crouch_Exit","CrouchExit",seconds:.28f);
            Action("Tactical","TacSprint");
            Action("Vault","Vault",true);
            Action("Mantle","Mantle",true);
            Action("MantleHigh","MantleHigh",true);
            Action("Hang","LedgeHang");
            Action("Climb","LedgeClimbUp",true);
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Zero_Point/Build TPS Movement")]
        public static void Build()
        {
            var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(Path);
            var machine = ctrl.layers[0].stateMachine;
            AnimatorState State(string name)
            {
                var state = machine.states.FirstOrDefault(s => s.state.name == name).state;
                return state ? state : machine.AddState(name);
            }
            foreach (string key in new[] {"Strafe", "Forward", "JogBlend", "ActionRate"})
                if (!ctrl.parameters.Any(p => p.name == key))
                    ctrl.AddParameter(key, AnimatorControllerParameterType.Float);
            foreach (string action in new[] {"Grab", "Hang", "Climb"})
                State(action).motion = Import("Ledge_" + action, action == "Hang");
            State("Tactical").motion = Import("Sprint_Tactical_Fwd", true);
            foreach (string name in new[] {"Vault","Mantle","Grab","Climb","RunningSlide4UE5",
                                            "DiveRoll_F","DiveRoll_B","DiveRoll_L","DiveRoll_R"})
            {
                var state = State(name);
                state.speed = state.motion.averageDuration;
                state.speedParameter = "ActionRate";
                state.speedParameterActive = true;
                EditorUtility.SetDirty(state);
            }
            var rig = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/ThirdPerson/Player/Alpha.fbx"));
            try
            {
                foreach (string group in new[] {"Rifle", "Pistol"})
                foreach (string gait in new[] {"Walk", "Jog", "Crouch_Walk"})
                {
                    string key = group + "_" + gait;
                    var state = State(key);
                    var tree = state.motion as BlendTree;
                    if (!tree)
                    {
                        tree = new BlendTree {name = key, blendType = BlendTreeType.SimpleDirectional2D,
                            blendParameter = "Strafe", blendParameterY = "Forward"};
                        AssetDatabase.AddObjectToAsset(tree, ctrl);
                        state.motion = tree;
                    }
                    ChildMotion Child(string suffix, Vector2 axis) => Stride(
                        (AnimationClip)machine.states.Single(x => x.state.name == key + "_" + suffix).state.motion,
                        axis, rig);
                    tree.children = new[] { Child("Fwd", Vector2.up), Child("Bwd", Vector2.down),
                        Child("Left", Vector2.left), Child("Right", Vector2.right) };
                    EditorUtility.SetDirty(tree);
                    EditorUtility.SetDirty(state);
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(rig); }
            // One running clock for walk and jog keeps the planted foot
            // consistent while the capsule accelerates through both gaits.
            foreach (string group in new[] {"Rifle", "Pistol"})
            {
                var state = State(group + "_Move");
                var tree = state.motion as BlendTree;
                if (!tree)
                {
                    tree = new BlendTree { name = state.name };
                    AssetDatabase.AddObjectToAsset(tree, ctrl);
                    state.motion = tree;
                }
                tree.blendType = BlendTreeType.Simple1D;
                tree.blendParameter = "JogBlend";
                tree.useAutomaticThresholds = false;
                tree.children = new[] {
                    new ChildMotion {motion = State(group + "_Walk").motion, threshold = 0, timeScale = 1},
                    new ChildMotion {motion = State(group + "_Jog").motion, threshold = 1, timeScale = 1}
                };
                EditorUtility.SetDirty(tree);
                EditorUtility.SetDirty(state);
            }
            EditorUtility.SetDirty(ctrl);
            AssetDatabase.SaveAssets();
            BuildUnarmed();
            ThirdPersonActionBuilder.Build();
        }
    }
}
