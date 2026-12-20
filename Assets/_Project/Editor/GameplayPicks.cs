using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;

namespace ZeroPoint.EditorTools
{
    public static class GameplayPicks
    {
        const string Root="Assets/_Project/ThirdPerson/";
        const string Controller=Root+"Generated/Player.controller";
        const string Pack=Root+"ZP_Gameplay_TPP/";
        const string Free=Root+"ZP_Unarmed_TPP/Originals/";
        // Keep the gait clock independent of weapon handling and timed actions.
        public static void ConfigureGaits(AnimatorController ctrl)
        {
            if(!ctrl.parameters.Any(p=>p.name=="GaitRate"))
                ctrl.AddParameter(new AnimatorControllerParameter {
                    name="GaitRate",type=AnimatorControllerParameterType.Float,defaultFloat=1
                });
            foreach(var child in ctrl.layers[0].stateMachine.states){
                var state=child.state;
                if(!state.name.EndsWith("_Move") && !state.name.EndsWith("_ADS_Walk") &&
                   !state.name.EndsWith("_Crouch_Walk") && !state.name.EndsWith("_ProneCrawl") &&
                   !state.name.EndsWith("_Tactical"))continue;
                state.speedParameter="GaitRate";
                state.speedParameterActive=true;
                EditorUtility.SetDirty(state);
            }
            EditorUtility.SetDirty(ctrl);
        }
        static AnimationClip UnarmedProneIdle(AnimationClip entry)
        {
            // No separate prone idle in the unarmed pack. Hold the two-hand
            // brace at the end of entry and add a small breathing cycle.
            const string path=Root+"Generated/Unarmed_ProneIdle.anim";
            const float period=3.6f;
            var idle=AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            bool create=!idle;
            if(create)idle=new AnimationClip{name="Unarmed_ProneIdle",frameRate=30};
            else idle.ClearCurves();
            var bindings=AnimationUtility.GetCurveBindings(entry);
            var curves=new AnimationCurve[bindings.Length];
            const string chest="Armature/root/pelvis/spine_01/spine_02/spine_03";
            for(int i=0;i<bindings.Length;i++){
                var b=bindings[i];
                float v=AnimationUtility.GetEditorCurve(entry,b).Evaluate(entry.length);
                // Keep the root in place. Only the chest rises on inhale.
                if(b.path=="Armature/root" && b.propertyName.StartsWith("m_LocalPosition."))v=0;
                curves[i]=b.path==chest && b.propertyName.StartsWith("m_LocalPosition.")
                    ? new AnimationCurve(new Keyframe(0,v),new Keyframe(period*.43f,v*1.035f),new Keyframe(period,v))
                    : AnimationCurve.Constant(0,period,v);
            }
            AnimationUtility.SetEditorCurves(idle,bindings,curves);
            var settings=AnimationUtility.GetAnimationClipSettings(idle);
            settings.loopTime=true;
            AnimationUtility.SetAnimationClipSettings(idle,settings);
            if(create)AssetDatabase.CreateAsset(idle,path);
            EditorUtility.SetDirty(idle);
            return idle;
        }
        [MenuItem("Zero_Point/Apply TPP Gameplay Picks")]
        public static void Build()
        {
            var ctrl=AssetDatabase.LoadAssetAtPath<AnimatorController>(Controller);
            var body=ctrl.layers[0].stateMachine;
            var upper=ctrl.layers.Single(x=>x.name=="Upper").stateMachine;
            if(!ctrl.layers[1].avatarMask || ctrl.layers[1].name!="Upper")throw new Exception("Missing upper body mask");
            var files=Directory.GetFiles(Pack,"*.fbx",SearchOption.AllDirectories)
                .Concat(Directory.GetFiles(Free,"*.fbx",SearchOption.AllDirectories))
                .ToDictionary(x=>Path.GetFileNameWithoutExtension(x),x=>x.Replace('\\','/'));
            AnimationClip Clip(string name)
            {
                var file=files["Anim_ZP_TPP_"+name+"_001"];
                if(file.StartsWith(Pack+"Transitions/")){
                    var importer=(ModelImporter)AssetImporter.GetAtPath(file);
                    if(!importer.preserveHierarchy || importer.clipAnimations.Length==0)importer.SaveAndReimport();
                }
                var c=AssetDatabase.LoadAllAssetsAtPath(file).OfType<AnimationClip>().Single(x=>!x.name.StartsWith("__"));
                if(name=="FreeIdle" && !c.isLooping)throw new Exception("Missing idle loop "+file);
                if(c.length<=0 || !AnimationUtility.GetCurveBindings(c).Any(x=>x.path.StartsWith("Armature/root/pelvis")))
                    throw new Exception("Invalid character clip "+file);
                return c;
            }
            AnimatorState State(string name,bool top=false)
            {
                var sm=top?upper:body;
                var state=sm.states.FirstOrDefault(x=>x.state.name==name).state;
                return state?state:sm.AddState(name,new Vector3(top?1200:3300,80*sm.states.Length,0));
            }
            void Put(string key,Motion clip,float seconds=0,bool timed=false,bool top=false)
            {
                var st=State(key,top);
                st.motion=clip;
                st.speed=seconds>0?clip.averageDuration/seconds:timed?clip.averageDuration:1;
                st.speedParameterActive=timed;
                if(timed)st.speedParameter="ActionRate";
                EditorUtility.SetDirty(st);
            }
            BlendTree Tree(string key)
            {
                var tree=State(key).motion as BlendTree;
                if(!tree){
                    tree=new BlendTree{name=key};
                    AssetDatabase.AddObjectToAsset(tree,ctrl);
                }
                Put(key,tree);
                EditorUtility.SetDirty(tree);
                return tree;
            }
            if(!ctrl.parameters.Any(p=>p.name=="JumpPhase"))
                ctrl.AddParameter("JumpPhase",AnimatorControllerParameterType.Float);
            void Jump(string group,AnimationClip take)
            {
                var name=group+"_Jump_Flight";
                Put(name,take);
                var state=State(name);
                state.timeParameter="JumpPhase";
                state.timeParameterActive=true;
            }
            void Phase(string stateName,string source,string parameter)
            {
                if(!ctrl.parameters.Any(p=>p.name==parameter))
                    ctrl.AddParameter(parameter,AnimatorControllerParameterType.Float);
                Put(stateName,Clip(source));
                var state=State(stateName);
                state.timeParameter=parameter;
                state.timeParameterActive=true;
            }
            Phase("Unarmed_Jump_Takeoff","JumpStart_Unarmed","TakeoffPhase");
            Phase("Unarmed_Jump_Airborne","JumpAir_Unarmed","AirPhase");
            Phase("Unarmed_Jump_Touchdown","JumpLand_Unarmed","TouchdownPhase");
            Put("Unarmed_Melee",Clip("Knife_Stab_Adapted_Upper"),.88f,false,true);
            Put("Unarmed_ProneStrike",Clip("Prone_Strike"),.9f,false,true);
            Put("Unarmed_Hang",Clip("Loco_LedgeHang_Unarmed_InPlace"));
            Put("Unarmed_Climb",Clip("Loco_LedgeClimbUp_Fwd_Unarmed_RM"),0,true);
            string[] directions={"Fwd","FwdR","R","BackR","Back","BackL","L","FwdL"};
            foreach(var group in new[]{"Rifle","Pistol"})
            {
                string k=group+"_";
                string id=group=="Rifle"?"ARMike4_":"PistolParis30_";
                AnimationClip Take(string suffix)=>Clip(id+suffix);
                Jump(group,Take("Jump"));
                BlendTree Ring(string state,string kind,bool simple=false)
                {
                    var tree=Tree(k+state);
                    tree.blendType=BlendTreeType.SimpleDirectional2D;
                    tree.blendParameter="Strafe";
                    tree.blendParameterY="Forward";
                    tree.children=directions.Select((direction,i)=>{
                        var clip=Take(kind+(simple?direction:"_"+direction+"_InPlace"));
                        if(!clip.isLooping)throw new Exception("Nonlooping "+clip.name);
                        float rad=i*Mathf.PI/4;
                        var pos=new Vector2(Mathf.Round(Mathf.Sin(rad)*1000000)/1000000,Mathf.Round(Mathf.Cos(rad)*1000000)/1000000);
                        return new ChildMotion{motion=clip,position=pos,timeScale=1};
                    }).ToArray();
                    return tree;
                }
                var walk=Ring("Walk","Walk");
                var jog=Ring("Jog","Run");
                var sprint=Ring("Sprint","Sprint",true);
                Ring("ADS_Walk","ADSWalk",true);
                Ring("Crouch_Walk","CrouchWalk");
                Ring("ProneCrawl","ProneCrawl");
                var move=Tree(k+"Move");
                move.blendType=BlendTreeType.Simple1D;
                move.blendParameter="JogBlend";
                move.useAutomaticThresholds=false;
                move.children=new[]{walk,jog,sprint}.Select((x,i)=>new ChildMotion{motion=x,timeScale=1,threshold=i*.5f}).ToArray();
                Put(k+"Tactical",Take("TacSprintFwd"));
                Put(k+"Idle_Hipfire",Take("StandIdle"));
                Put(k+"Idle_ADS",Take("ADSIdle"));
                Put(k+"Crouch_Idle",Take("CrouchIdle"));
                Put(k+"Crouch_Entry",Take("CrouchEntry"),.28f);
                Put(k+"Crouch_Exit",Take("CrouchExit"),.28f);
                Put(k+"TurnLeft_90",Take("Turn90Left_RM"),.48f);
                Put(k+"TurnRight_90",Take("Turn90Right_RM"),.48f);
                foreach(var act in new[]{"Vault","VaultLow","Mantle","MantleHigh","Slide"})
                    Put(k+act,Take(act+"_RM"),0,true);
                Put(k+"ProneIdle",Take("ProneIdle"));
                Put(k+"StandToProne",Take("StandToProne_RM"),.55f);
                Put(k+"DiveToProne",Take("DiveToProne_RM"),.7f);
                Put(k+"ProneToStand",Take("ProneToStand_RM"),.55f);
                foreach(var act in new[]{"ADSIn","ADSOut","Equip","RaiseFirst","Inspect","Melee","Reload","ReloadEmpty","ReloadFast","ReloadEmptyFast","HipFire","ADSFire"})
                {
                    float length=act.StartsWith("Reload")?(group=="Rifle"?2.2f:2f):
                        act=="Melee"?.88f:act.EndsWith("Fire")?.19f:act=="RaiseFirst"?.85f:
                        act=="Equip"?.45f:act=="Inspect"?(group=="Rifle"?2.5f:6.667f):.2333f;
                    Put(k+act,Take(act+(act=="ADSIn"||act=="ADSOut"?"":"_Upper")),length,false,true);
                }
            }
            Put("Unarmed_Idle_Ready",Clip("FreeIdle"));
            Put("Unarmed_VaultLow",Clip("RailVault"),0,true);
            Put("Unarmed_Grab",Clip("LedgeCatch"),0,true);
            foreach(var group in new[]{"Unarmed","Pistol","Rifle"}){
                foreach(var action in new[]{"CrouchToProne","ProneToCrouch","HardLand"}){
                    string key=group+"_"+action;
                    Put(key,Clip(key),action=="HardLand"?.52f:.55f);
                }
            }

            // The shotgun uses the long-gun movement set and its own handling states.
            foreach(var action in new[]{"Reload","ReloadEmpty","ReloadFast","ReloadEmptyFast","RaiseFirst"})
                Put("Shotgun_"+action,Clip("Akita_"+action),action=="RaiseFirst"?.85f:2.83f,false,true);
            foreach(var action in new[]{"ADSIn","ADSOut","Inspect","Equip","Melee","ADSFire","HipFire"}){
                bool fire=action.EndsWith("Fire");
                var source=State("Rifle_"+action,true);
                Put("Shotgun_"+action,source.motion,fire?.28f:source.motion.averageDuration/source.speed,false,true);
            }

            if(!ctrl.layers.Any(x=>x.name=="Footwork"))ctrl.AddLayer("Footwork");
            var layers=ctrl.layers;
            var feet=layers.Single(x=>x.name=="Footwork");
            feet.avatarMask=layers.Single(x=>x.name=="Landing").avatarMask;
            feet.defaultWeight=0;
            ctrl.layers=layers;
            void Step(string key,float length){
                var sm=feet.stateMachine;
                var st=sm.states.FirstOrDefault(x=>x.state.name==key).state;
                if(!st)st=sm.AddState(key);
                st.motion=Clip(key);
                st.speed=st.motion.averageDuration/length;
                EditorUtility.SetDirty(st);
            }
            foreach(string dir in new[]{"Fwd","R","Back","L"}){
                Step("Start_"+dir,.24f);
                Step("Stop_"+dir,.28f);
                Step("Reverse_"+dir,.36f);
            }
            Step("Pivot180Left",.64f);
            Step("Pivot180Right",.64f);
            Put("Unarmed_Slide",Clip("Unarmed_Slide_Fwd_RM"),0,true);
            Put("Unarmed_ShimmyL",Clip("Loco_LedgeShimmy_L_Unarmed_RM"));
            Put("Unarmed_ShimmyR",Clip("Loco_LedgeShimmy_R_Unarmed_RM"));
            var down=Clip("Loco_StandToProne_Fwd_Unarmed_Adapted_RM");
            Put("Unarmed_StandToProne",down,.55f);
            Phase("Unarmed_ProneToStand","Loco_StandToProne_Fwd_Unarmed_Adapted_RM","ProneExitPhase");
            Put("Unarmed_DiveToProne",Clip("Loco_DiveToProne_Fwd_Unarmed_Adapted_RM"),.7f);
            Put("Unarmed_ProneIdle",UnarmedProneIdle(down));
            var crawl=Tree("Unarmed_ProneCrawl");
            crawl.blendType=BlendTreeType.SimpleDirectional2D;
            crawl.blendParameter="Strafe";
            crawl.blendParameterY="Forward";
            crawl.children=directions.Select((dir,i)=>{
                var path=Root+"ZP_Unarmed_TPP/Directional/ProneCrawl/Anim_ZP_TPP_Loco_ProneCrawl_"+dir+"_Unarmed_Blend_InPlace_001.fbx";
                var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
                if(!clip || !clip.isLooping)throw new Exception("Invalid prone crawl "+path);
                float angle=i*Mathf.PI/4;
                return new ChildMotion{motion=clip,timeScale=1,position=new Vector2(Mathf.Sin(angle),Mathf.Cos(angle))};
            }).ToArray();
            ConfigureGaits(ctrl);
            AssetDatabase.SaveAssets();
            Debug.Log("PICKS saved "+ctrl.animationClips.Length+" controller clips");
        }
    }
}
