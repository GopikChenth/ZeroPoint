using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using ZeroPoint.ThirdPerson;
using Object = UnityEngine.Object;

namespace ZeroPoint.EditorTools
{
    public static class MannySprintBuilder
    {
        const string Folder = "Assets/FreshCOD/MannyNative/";
        const string Prefix = "Anim_ZP_TPP_Loco_";
        static AnimationClip Load(string path) => AssetDatabase.LoadAllAssetsAtPath(Folder + path + ".fbx")
            .OfType<AnimationClip>().Single(c => !c.name.StartsWith("__"));

        [MenuItem("Zero_Point/Rebuild Unarmed Sprint")]
        public static void Build()
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/FreshCOD/Controllers/Player.controller");
            var rig = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Folder+"Manny_COD.fbx"));
            var source = Object.Instantiate(rig);
            var mesh = new Mesh();
            try
            {
                var sprint = AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GetAssetPath(controller))
                    .OfType<BlendTree>().Single(t => t.name=="Unarmed_Sprint");
                var children = sprint.children;
                for (int i=0;i<children.Length;i++)
                {
                    var axis = children[i].position;
                    string dir = (axis.y>.3f?"Fwd":axis.y<-.3f?"Back":"")+(axis.x>.3f?"R":axis.x<-.3f?"L":"");
                    var take = Load("Directional/Sprint/"+Prefix+"Sprint_"+dir+"_Unarmed_Blend_InPlace_001");
                    children[i].motion = Cycle(rig,source,mesh,take,take,dir,false);
                }
                sprint.children = children;
                EditorUtility.SetDirty(sprint);

                var state = controller.layers[0].stateMachine.states.Single(s=>s.state.name=="Unarmed_Tactical").state;
                var tactical = state.motion as BlendTree;
                if (!tactical)
                {
                    tactical = new BlendTree { name="Unarmed_TacSprint", hideFlags=HideFlags.HideInHierarchy };
                    AssetDatabase.AddObjectToAsset(tactical,controller);
                    state.motion = tactical;
                }
                tactical.blendType = BlendTreeType.Simple1D;
                tactical.blendParameter = "Strafe";
                tactical.useAutomaticThresholds = false;
                var forward = Load("Originals/Movement/"+Prefix+"TacSprint_Fwd_Unarmed_Adapted_RM_001");
                tactical.children = new[]{"FwdL","Fwd","FwdR"}.Select((dir,i)=>{
                    var legs = i==1 ? forward : Load("SprintSource/"+Prefix+"TacSprint_"+dir+"_RM_001");
                    return new ChildMotion { motion=Cycle(rig,source,mesh,forward,legs,dir,true),
                        threshold=(i-1)*.7071068f, timeScale=1, directBlendParameter="Strafe" };
                }).ToArray();
                EditorUtility.SetDirty(state);
                EditorUtility.SetDirty(tactical);

                var footwork = controller.layers.Single(l=>l.name=="Footwork").stateMachine;
                void Add(string name,string file,float seconds)
                {
                    var take = Load("SprintSource/"+Prefix+file);
                    var step = footwork.states.FirstOrDefault(s=>s.state.name==name).state;
                    if (!step) step = footwork.AddState(name,new Vector3(980,footwork.states.Length*60,0));
                    string dir = name.Split('_')[1];
                    if (name.StartsWith("SprintTurn")) dir = "Fwd"+dir;
                    var gait = children.Single(child=>child.motion.name=="MannySprint_"+dir).motion as AnimationClip;
                    step.motion = TransferStep(rig,source,mesh,take,gait,name,seconds);
                    step.speed = 1;
                    EditorUtility.SetDirty(step);
                }
                Add("SprintTurn_L","SprintTransition_FwdL_RM_003",.27f);
                Add("SprintTurn_R","SprintTransition_FwdR_RM_003",.27f);
                Add("SprintAccel_BackL","SprintTransition_BackL_RM_009",.30f);
                Add("SprintAccel_BackR","RunTransition_BackR_RM_027",.35f);
                Add("SprintAccel_R","RunTransition_R_RM_023",.35f);
                EditorUtility.SetDirty(footwork);
                AssetDatabase.SaveAssets();
            }
            finally
            {
                Object.DestroyImmediate(rig);
                Object.DestroyImmediate(source);
                Object.DestroyImmediate(mesh);
            }
        }

        // The raw takes mix centimetre and metre translations. Transfer orientations
        // only, retaining the player's bind lengths and unarmed torso pose.
        static Action<float> LowerBody(GameObject rig,GameObject source,AnimationClip take)
        {
            var roles = new[]{"thigh_l","calf_l","foot_l","ball_l","thigh_r","calf_r","foot_r","ball_r"};
            var from = roles.Select(s=>MannyRig.Find(source.transform,s)).ToArray();
            var to = roles.Select(s=>MannyRig.Find(rig.transform,s)).ToArray();
            return phase=>{
                take.SampleAnimation(source,take.length*phase);
                for (int i=0;i<to.Length;i++) to[i].rotation = from[i].rotation;
            };
        }

        internal static AnimationClip TransferStep(GameObject rig,GameObject source,Mesh mesh,AnimationClip take,AnimationClip basePose,string name,float seconds,bool fullTake=false)
        {
            var hips = MannyRig.Find(rig.transform,"pelvis");
            var transfer = LowerBody(rig,source,take);
            var bones = new[]{"pelvis","thigh_l","calf_l","foot_l","ball_l","thigh_r","calf_r","foot_r","ball_r"}
                .Select(s=>MannyRig.Find(rig.transform,s)).ToArray();
            var skin = rig.GetComponentInChildren<SkinnedMeshRenderer>();
            var feet = new[]{bones[3],bones[7]};
            var heights = new float[1,2];
            var pose = new Quaternion[bones.Length];
            return MannyTraversalBuilder.Bake(rig,bones,"Manny"+name,seconds,t=>{
                basePose.SampleAnimation(rig,t*seconds);
                for(int j=1;j<bones.Length;j++) pose[j]=bones[j].localRotation;
                hips.parent.localPosition = Vector3.zero;
                // Use only the accelerating entry of the longer run takes.
                transfer(fullTake ? t : t*Mathf.Min(1,seconds/take.length));
                for(int j=1;j<bones.Length;j++)
                    bones[j].localRotation=Quaternion.Slerp(pose[j],bones[j].localRotation,.52f);
                MannyWalkBuilder.Measure(skin,mesh,feet,heights,0);
                for(int k=0;k<2;k++)
                {
                    float correction=Mathf.Max(0,.004f-heights[0,k]);
                    MannyWalkBuilder.SolveLeg(feet[k],feet[k].position+Vector3.up*correction,0);
                }
            });
        }

        static AnimationClip Cycle(GameObject rig,GameObject source,Mesh mesh,AnimationClip upper,AnimationClip legs,string dir,bool tactical)
        {
            var hips = MannyRig.Find(rig.transform,"pelvis");
            var bones = hips.parent.GetComponentsInChildren<Transform>(true);
            var feet = new[]{MannyRig.Find(hips,"foot_l"),MannyRig.Find(hips,"foot_r")};
            var skin = rig.GetComponentInChildren<SkinnedMeshRenderer>();
            var transfer = LowerBody(rig,source,legs);
            const int count = 32;
            var poses = new Quaternion[count,bones.Length];
            var positions = new Vector3[count];
            var center = Vector3.zero;
            // Right strafe leads on the opposite foot. Align it before mixing diagonals.
            float shift = dir=="R" ? .5f : 0;
            for (int i=0;i<count;i++)
            {
                float phase = Mathf.Repeat((float)i/count+shift,1);
                upper.SampleAnimation(rig,upper.length*phase);
                hips.parent.localPosition = Vector3.zero;
                if (legs!=upper) transfer(phase);
                positions[i] = hips.position;
                center += positions[i]/count;
                for (int j=0;j<bones.Length;j++) poses[i,j] = bones[j].localRotation;
            }
            var heights = new float[1,2];
            string name = (tactical?"MannyTacSprint_":"MannySprint_")+dir;
            return MannyTraversalBuilder.Bake(rig,bones,name,upper.length,t=>{
                float f = t*count;
                int i = Mathf.FloorToInt(f)%count;
                int prev = (i+count-1)%count, next = (i+1)%count, after = (i+2)%count;
                float u = f-Mathf.Floor(f);
                for (int j=0;j<bones.Length;j++)
                {
                    Quaternion Mid(int a,int b,int c) => Quaternion.Slerp(poses[b,j],
                        Quaternion.Slerp(poses[a,j],poses[c,j],.5f),.48f);
                    bones[j].localRotation = Quaternion.Slerp(Mid(prev,i,next),Mid(i,next,after),u);
                }
                Vector3 Smooth(int a,int b,int c) => (positions[a]+2*positions[b]+positions[c])*.25f;
                var delta = Vector3.Lerp(Smooth(prev,i,next),Smooth(i,next,after),u)-center;
                hips.position = center+Vector3.Scale(delta,new Vector3(.85f,.60f,.72f));
                MannyWalkBuilder.Measure(skin,mesh,feet,heights,0);
                for (int k=0;k<2;k++)
                {
                    // A short stance followed by a flight phase. Retain the source
                    // heel kick while clearing the floor through the swing.
                    float phase = Mathf.Repeat(t+.5f*k+.04f,1);
                    float swing = Mathf.Clamp01((phase-.17f)/.66f);
                    float arc = Mathf.Sin(Mathf.PI*swing);
                    float lift = Mathf.Max(.145f*arc*arc,Mathf.Max(0,heights[0,k])*arc);
                    var target = feet[k].position + Vector3.up*(lift+.003f-heights[0,k]);
                    MannyWalkBuilder.SolveLeg(feet[k],target,0);
                }
            },true);
        }
    }
}
