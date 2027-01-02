using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using ZeroPoint.ThirdPerson;

namespace ZeroPoint.EditorTools
{
    public static class MannyKnifeBuilder
    {
        const string Folder="Assets/FreshCOD/MannyNative/";
        // The baseball slide finishes by turning back toward the start. The
        // motor owns heading, so keep the lean and leg work without that pivot.
        static void StraightenSlide(AnimationClip clip,Transform hip)
        {
            var rig=hip.root;
            var left=MannyRig.Find(hip,"upperarm_l");
            var right=MannyRig.Find(hip,"upperarm_r");
            var path=AnimationUtility.CalculateTransformPath(hip,rig);
            var curves=Enumerable.Range(0,7).Select(_=>new AnimationCurve()).ToArray();
            int frames=Mathf.RoundToInt(clip.length*clip.frameRate);
            Quaternion previous=Quaternion.identity;
            for(int i=0;i<=frames;i++){
                float phase=(float)i/frames,time=phase*clip.length;
                clip.SampleAnimation(rig.gameObject,time);
                var across=Vector3.ProjectOnPlane(right.position-left.position,rig.up);
                float yaw=Vector3.SignedAngle(rig.right,across,rig.up);
                float recovery=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.55f,1,phase));
                float twist=13f*Mathf.Sin(yaw*Mathf.Deg2Rad)*(1-recovery);
                hip.rotation=Quaternion.AngleAxis(twist-yaw,rig.up)*hip.rotation;
                // Remove the sideways drift around the planted foot during the spin.
                var p=rig.InverseTransformPoint(hip.position);
                p.x=Mathf.Clamp(p.x*.32f,-.08f,.08f)*(1-recovery);
                p.z=Mathf.Lerp(p.z,-.12f,recovery);
                hip.position=rig.TransformPoint(p);
                var q=hip.localRotation;
                if(Quaternion.Dot(q,previous)<0)q=new Quaternion(-q.x,-q.y,-q.z,-q.w);
                previous=q;
                for(int k=0;k<7;k++)curves[k].AddKey(time,k<4?q[k]:hip.localPosition[k-4]);
            }
            for(int k=0;k<7;k++){
                for(int i=0;i<=frames;i++)curves[k].SmoothTangents(i,0);
                var property=k<4?"m_LocalRotation."+"xyzw"[k]:"m_LocalPosition."+"xyz"[k-4];
                AnimationUtility.SetEditorCurve(clip,EditorCurveBinding.FloatCurve(path,typeof(Transform),property),curves[k]);
            }
            clip.EnsureQuaternionContinuity();
        }

        public static void RebuildSlide()
        {
            var rig=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Folder+"Manny_COD.fbx"));
            try{
                var raw=AssetDatabase.LoadAllAssetsAtPath(Folder+"Knife/Traversal/Anim_ZP_TPP_Knife_Slide_RM_001.fbx")
                    .OfType<AnimationClip>().Single(c=>!c.name.StartsWith("__"));
                ConvertClip(raw,MannyRig.Find(rig.transform,"pelvis"),"Slide_RM");
                AssetDatabase.SaveAssets();
            }
            finally{Object.DestroyImmediate(rig);}
        }
        static AnimationClip ConvertClip(AnimationClip raw,Transform hip,string key)
        {
            string path=Folder+"Knife_"+key+".anim";
            var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            bool create=!clip;
            if(create)clip=new AnimationClip{name="Knife_"+key,frameRate=raw.frameRate};
            clip.ClearCurves();
            var bindings=AnimationUtility.GetCurveBindings(raw).Where(b=>
                b.path.StartsWith("COD/") && (b.propertyName.StartsWith("m_LocalRotation") ||
                (b.path.EndsWith("/"+hip.name) && b.propertyName.StartsWith("m_LocalPosition")))).ToArray();
            var curves=bindings.Select(b=>AnimationUtility.GetEditorCurve(raw,b)).ToArray();
            var up=System.Array.FindIndex(bindings,b=>b.propertyName=="m_LocalPosition.z");
            if(up>=0 && Mathf.Abs(curves[up].Evaluate(raw.length*.5f))>3){
                for(int i=0;i<curves.Length;i++){
                    if(!bindings[i].propertyName.StartsWith("m_LocalPosition"))continue;
                    curves[i].keys=curves[i].keys.Select(k=>{
                        k.value*=.01f;k.inTangent*=.01f;k.outTangent*=.01f;return k;
                    }).ToArray();
                }
            }
            // Generic imports omit channels held at the source FBX pose. The
            // player's bind pose differs, especially for the grip and idle legs.
            var source=AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GetAssetPath(raw));
            var sourceHip=MannyRig.Find(source.transform,"pelvis");
            var all=bindings.Zip(curves,(b,c)=>(b,c)).ToDictionary(p=>p.b,p=>p.c);
            foreach(var bone in sourceHip.GetComponentsInChildren<Transform>(true)){
                string bonePath=AnimationUtility.CalculateTransformPath(bone,source.transform);
                void Constant(string property,float value){
                    var binding=EditorCurveBinding.FloatCurve(bonePath,typeof(Transform),property);
                    if(!all.ContainsKey(binding))all.Add(binding,AnimationCurve.Constant(0,raw.length,value));
                }
                for(int i=0;i<4;i++)Constant("m_LocalRotation."+"xyzw"[i],bone.localRotation[i]);
                if(bone==sourceHip){
                    var pos=bone.localPosition;
                    if(pos.magnitude>3)pos*=.01f;
                    for(int i=0;i<3;i++)Constant("m_LocalPosition."+"xyz"[i],pos[i]);
                }
            }
            AnimationUtility.SetEditorCurves(clip,all.Keys.ToArray(),all.Values.ToArray());
            clip.EnsureQuaternionContinuity();
            if(key=="Slide_RM")StraightenSlide(clip,hip);
            var settings=AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime=raw.isLooping;
            AnimationUtility.SetAnimationClipSettings(clip,settings);
            if(create)AssetDatabase.CreateAsset(clip,path);
            else EditorUtility.SetDirty(clip);
            return clip;
        }
        [MenuItem("Zero_Point/Rebuild Manny Knife")]
        public static void Build()
        {
            var controller=AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/FreshCOD/Controllers/Player.controller");
            var clips=AssetDatabase.FindAssets("t:Model",new[]{Folder+"Knife"})
                .Select(id=>AssetDatabase.GUIDToAssetPath(id))
                .ToDictionary(path=>System.IO.Path.GetFileNameWithoutExtension(path).Replace("Anim_ZP_TPP_","").Replace("Knife_","").Replace("_001",""),
                    path=>AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().Single(c=>!c.name.StartsWith("__")));
            if(clips.Count!=54)throw new System.Exception($"Knife pack contains {clips.Count} clips");
            var rig=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Folder+"Manny_COD.fbx"));
            try
            {
                var hip=MannyRig.Find(rig.transform,"pelvis");
                foreach(var pair in clips.ToArray())
                {
                    var c=clips[pair.Key]=ConvertClip(pair.Value,hip,pair.Key);
                    var bad=AnimationUtility.GetCurveBindings(c).FirstOrDefault(b=>!rig.transform.Find(b.path));
                    if(!string.IsNullOrEmpty(bad.path))throw new System.Exception(pair.Key+" missing "+bad.path);
                    c.SampleAnimation(rig,c.length*.5f);
                    Debug.Log($"Knife sample {pair.Key} {c.length} loop {c.isLooping} pelvis {hip.localPosition} head {MannyRig.Find(rig.transform,"head").position}");
                    if(pair.Key=="StandIdle"){
                        var h=MannyRig.Find(rig.transform,"hand_r");
                        foreach(string n in new[]{"index_01_r","index_03_r","pinky_01_r","pinky_03_r"})
                            Debug.Log($"Knife grip {n} {h.InverseTransformPoint(MannyRig.Find(h,n).position):F5} wrist {h.position} scale {h.lossyScale}");
                    }
                    if(hip.localPosition.magnitude>2)throw new System.Exception(pair.Key+" scale");
                }
            }
            finally { Object.DestroyImmediate(rig); }
            void State(string key,Motion motion,float duration=0,string rate="",int layer=0)
            {
                var machine=controller.layers[layer].stateMachine;
                string name="Knife_"+key;
                var state=machine.states.FirstOrDefault(s=>s.state.name==name).state;
                if(!state)state=machine.AddState(name,new Vector3(1600,60*machine.states.Length,0));
                state.motion=motion;
                state.speed=duration>0?((AnimationClip)motion).length/duration:1;
                state.speedParameter=rate;
                state.speedParameterActive=rate.Length>0;
                EditorUtility.SetDirty(state);
                EditorUtility.SetDirty(machine);
            }
            BlendTree Tree(string key,bool directional=true)
            {
                string name="KnifeTree_"+key;
                var t=AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GetAssetPath(controller)).OfType<BlendTree>().SingleOrDefault(b=>b.name==name);
                if(!t){
                    t=new BlendTree{name=name,hideFlags=HideFlags.HideInHierarchy};
                    AssetDatabase.AddObjectToAsset(t,controller);
                }
                t.children=new ChildMotion[0];
                t.blendType=directional?BlendTreeType.SimpleDirectional2D:BlendTreeType.Simple1D;
                t.blendParameter=directional?"Strafe":"JogBlend";
                t.blendParameterY="Forward";
                t.useAutomaticThresholds=false;
                EditorUtility.SetDirty(t);
                return t;
            }
            BlendTree Gait(string key)
            {
                var t=Tree(key);
                foreach(string d in new[]{"Fwd","FwdR","R","BackR","Back","BackL","L","FwdL"}){
                    var axis=new Vector2(d.EndsWith("L")?-1:d.EndsWith("R")?1:0,d.StartsWith("Fwd")?1:d.StartsWith("Back")?-1:0);
                    var take=key=="Sprint"?key+d:key+"_"+d+"_InPlace";
                    if(!clips[take].isLooping)throw new System.Exception("Missing loop "+take);
                    t.AddChild(clips[take],axis.normalized);
                }
                return t;
            }
            var move=Tree("Move",false);
            move.AddChild(Gait("Walk"),0f);
            move.AddChild(Gait("Run"),.5f);
            move.AddChild(Gait("Sprint"),1f);
            State("Move",move,0,"GaitRate");
            State("Crouch_Walk",Gait("CrouchWalk"),0,"GaitRate");
            State("ProneCrawl",Gait("ProneCrawl"),0,"GaitRate");
            State("Tactical",clips["TacSprintFwd"],0,"GaitRate");
            State("Idle_Ready",clips["StandIdle"]);
            State("Crouch_Idle",clips["CrouchIdle"]);
            State("ProneIdle",clips["ProneIdle"]);
            State("Crouch_Entry",clips["CrouchEntry"],.26f);
            State("Crouch_Exit",clips["CrouchExit"],.26f);
            foreach(string side in new[]{"Left","Right"})
                State("Turn"+side+"_90",clips["Turn90"+side+"_RM"],.48f);
            State("Slide",clips["Slide_RM"],1,"ActionRate");
            State("DiveToProne",clips["DiveToProne_RM"],.70f);
            State("StandToProne",clips["StandToProne_RM"],.55f);
            State("ProneToStand",clips["ProneToStand_RM"],.55f);
            State("Melee",clips["Stab_Adapted_Upper"],.88f,"",1);
            State("ProneStrike",clips["Prone_Strike"],.90f);
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            Debug.Log("Knife clips bound "+controller.animationClips.Distinct().Count(c=>clips.ContainsValue(c)));
        }
    }
}
