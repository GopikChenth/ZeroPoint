using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;

namespace ZeroPoint.EditorTools
{
    public static class ThirdPersonActionBuilder
    {
        const string Folder = "Assets/_Project/ThirdPerson/Actions/";
        const string Generated = "Assets/_Project/ThirdPerson/Generated/";

        static AnimationClip Clip(string key)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(Folder + key + ".fbx");
            if (!clip || !AnimationUtility.GetCurveBindings(clip).Any(b => b.path == "Armature/root/pelvis"))
                throw new InvalidOperationException("Missing character pelvis binding in " + key);
            return clip;
        }

        static AnimatorState State(AnimatorStateMachine sm, string key, Motion motion, float seconds = 0)
        {
            var state = sm.states.FirstOrDefault(x => x.state.name == key).state;
            if (!state) state = sm.AddState(key);
            state.motion = motion;
            state.speed = seconds > 0 ? motion.averageDuration / seconds : 1;
            EditorUtility.SetDirty(state);
            return state;
        }

        static Vector2 Coordinates(string suffix)
        {
            var col = suffix.Substring(0, suffix.Split('_')[0].Length-1);
            float x = col switch { "LB" => -150, "L" => -90, "R" => 90, "RB" => 150, _ => 0 };
            float y = suffix.Split('_')[0].Last() switch { 'U' => 90, 'D' => -90, _ => 0 };
            if (suffix.EndsWith("_45")) y *= .5f;
            return new Vector2(x,y);
        }

        [MenuItem("Zero_Point/Build TPS Actions")]
        public static void Build()
        {
            var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(Generated+"Player.controller");
            foreach (var key in new[]{"LookYaw","LookPitch"})
                if (!ctrl.parameters.Any(p => p.name == key))
                    ctrl.AddParameter(key, AnimatorControllerParameterType.Float);
            foreach (var name in new[]{"Landing","Recovery","Aim"})
                if (!ctrl.layers.Any(l => l.name == name)) ctrl.AddLayer(name);
            var layers = ctrl.layers;
            var upper = layers.Single(l => l.name == "Upper");
            var landing = layers.Single(l => l.name == "Landing");
            var recovery = layers.Single(l => l.name == "Recovery");
            var aim = layers.Single(l => l.name == "Aim");
            if (!landing.avatarMask)
            {
                var mask = UnityEngine.Object.Instantiate(upper.avatarMask);
                mask.name = "Landing legs";
                for(int j=0;j<mask.transformCount;j++)
                {
                    string path = mask.GetTransformPath(j);
                    mask.SetTransformActive(j,path=="Armature/root/pelvis" || path.Contains("/thigh_"));
                }
                AssetDatabase.AddObjectToAsset(mask,ctrl);
                landing.avatarMask = mask;
            }
            recovery.blendingMode = AnimatorLayerBlendingMode.Additive;
            recovery.avatarMask = aim.avatarMask = upper.avatarMask;
            landing.defaultWeight = recovery.defaultWeight = aim.defaultWeight = 0;
            ctrl.layers = layers;
            var baseLayer = layers[0].stateMachine;
            foreach (string group in new[]{"Rifle","Pistol","Unarmed"})
            {
                foreach (string suffix in new[]{"TurnLeft_90","TurnRight_90","Crouch_TurnLeft_90","Crouch_TurnRight_90",
                    "Crouch_Entry","Crouch_Exit","Jump_Start_Loop","Jump_Apex","Jump_Fall_Land"})
                {
                    string key=group+"_"+suffix;
                    float seconds=suffix.Contains("Turn")?.48f:suffix.StartsWith("Crouch")?.28f:
                        suffix=="Jump_Apex"?.16f:suffix=="Jump_Fall_Land"?.32f:0;
                    // Keep the stance-matched takes installed by BuildUnarmed.
                    if(group=="Unarmed" && (suffix=="Crouch_Entry" || suffix=="Crouch_Exit")){
                        var current=baseLayer.states.FirstOrDefault(x=>x.state.name==key).state;
                        if(current && current.motion && current.motion.name.StartsWith(
                            "Anim_ZP_TPP_Loco_"+suffix.Replace("_","")+"_"))continue;
                    }
                    State(baseLayer,key,Clip(key),seconds);
                }
                State(recovery.stateMachine,group,Clip(group+"_Jump_RecoveryAdditive"),.48f);
            }
            State(landing.stateMachine,"Soft",Clip("Light_Land"),.46f);
            State(landing.stateMachine,"Heavy",Clip("Heavy_Land"),.68f);
            State(upper.stateMachine,"Pistol_Melee",Clip("Pistol_Melee"),.88f);
            foreach(string key in new[]{"Rifle_Idle_ADS","Rifle_Idle_Hipfire","Rifle_Crouch_Idle","Pistol_Idle_ADS","Unarmed_Idle_Ready"})
            {
                var sm=aim.stateMachine;
                var existing=sm.states.FirstOrDefault(x=>x.state.name==key).state;
                var tree=existing ? existing.motion as BlendTree : null;
                if(!tree)
                {
                    tree = new BlendTree {name=key+"_Aim",blendType=BlendTreeType.FreeformCartesian2D,
                        blendParameter="LookYaw",blendParameterY="LookPitch"};
                    AssetDatabase.AddObjectToAsset(tree,ctrl);
                }
                string prefix=key+"_AO_";
                tree.children=System.IO.Directory.GetFiles(Folder,prefix+"*.fbx")
                    .Select(System.IO.Path.GetFileNameWithoutExtension).OrderBy(n=>n)
                    .Select(n=>new ChildMotion {motion=Clip(n),position=Coordinates(n.Substring(prefix.Length)),timeScale=1}).ToArray();
                if(tree.children.Length<9)throw new InvalidOperationException(key);
                EditorUtility.SetDirty(tree);
                var state=State(sm,key,tree);
                state.speed=0;
            }
            EditorUtility.SetDirty(ctrl);
            AssetDatabase.SaveAssets();
            GameplayPicks.Build();
        }
    }
}
