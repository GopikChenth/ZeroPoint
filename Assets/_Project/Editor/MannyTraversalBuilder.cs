using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using ZeroPoint.ThirdPerson;
using Object = UnityEngine.Object;

namespace ZeroPoint.EditorTools
{
    // Derive contiguous, in-place poses from the original takes. The motor owns travel.
    public static class MannyTraversalBuilder
    {
        const string Folder = "Assets/FreshCOD/MannyNative/";
        [MenuItem("Zero_Point/Rebuild Manny Jump and Traversal")]
        public static void Build()
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/FreshCOD/Controllers/Player.controller");
            var states = controller.layers[0].stateMachine.states.ToDictionary(s => s.state.name, s => s.state);
            var jump = (AnimationClip)states["Unarmed_Jump_Flight"].motion;
            var hang = (AnimationClip)states["Unarmed_Hang"].motion;
            var vault = (AnimationClip)states["Unarmed_Vault"].motion;
            var rig = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Folder+"Manny_COD.fbx"));
            try
            {
                var hips = MannyRig.Find(rig.transform,"pelvis");
                var bones = hips.parent.GetComponentsInChildren<Transform>(true);
                void JumpPose(float phase)
                {
                    jump.SampleAnimation(rig,phase*jump.length);
                    hips.parent.localPosition = Vector3.zero;
                    var p = hips.position;
                    // Remove the authored ballistic arc and the backward lunge, retaining knee flexion.
                    float tuck = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.31f,.46f,phase)) *
                        (1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.56f,.74f,phase)));
                    p.y = .934f + .026f*tuck + Mathf.Min(0,p.y-.934f)*.66f;
                    p.z = -.12f + (p.z+.12f)*.29f;
                    hips.position = p;
                }
                void Segment(string name,float start,float end,float seconds)
                {
                    var state = states["Unarmed_Jump_"+name];
                    state.motion = Bake(rig,bones,"MannyJump"+name,seconds,t=>JumpPose(Mathf.Lerp(start,end,t)));
                    EditorUtility.SetDirty(state);
                }
                Segment("Takeoff",.245f,.31f,.12f);
                Segment("Airborne",.31f,.75f,.44f);
                Segment("Touchdown",.75f,1,.34f);

                JumpPose(.36f);
                var startRot = bones.Select(b=>b.localRotation).ToArray();
                var startHip = hips.localPosition;
                var grab = states["Unarmed_Grab"];
                grab.motion = Bake(rig,bones,"MannyLedgeCatch",.4f,t=>{
                    hang.SampleAnimation(rig,0);
                    hips.parent.localPosition = Vector3.zero;
                    float reach = Mathf.SmoothStep(0,1,Mathf.Clamp01(t/.70f));
                    float settle = Mathf.SmoothStep(0,1,t);
                    for(int i=0;i<bones.Length;i++)
                        bones[i].localRotation = Quaternion.Slerp(startRot[i],bones[i].localRotation,reach);
                    hips.localPosition = Vector3.Lerp(startHip,hips.localPosition,settle);
                    // Carry the legs forward, then absorb the catch before settling into hang.
                    hips.position += Vector3.forward*(.085f*Mathf.Sin(Mathf.PI*t)) -
                        Vector3.up*(.055f*Mathf.Pow(Mathf.Sin(Mathf.PI*Mathf.InverseLerp(.56f,1,t)),2));
                });
                grab.speed = grab.motion.averageDuration;
                EditorUtility.SetDirty(grab);
                // The native side vault frees the left hand and tucks the legs over the rail.
                foreach (var state in states.Values.Where(s=>s.name.EndsWith("_VaultLow") || s.name.EndsWith("_Vault")))
                {
                    state.motion = vault;
                    state.speed = vault.length;
                    EditorUtility.SetDirty(state);
                }
                AssetDatabase.SaveAssets();
            }
            finally { Object.DestroyImmediate(rig); }
        }

        internal static AnimationClip Bake(GameObject rig,Transform[] bones,string name,float duration,Action<float> sample,bool loop=false)
        {
            int count = Mathf.RoundToInt(duration*60);
            var bindings = bones.SelectMany(t=>{
                string path = AnimationUtility.CalculateTransformPath(t,rig.transform);
                return "xyzw".Select(axis=>EditorCurveBinding.FloatCurve(path,typeof(Transform),"m_LocalRotation."+axis));
            }).ToList();
            var hips = MannyRig.Find(rig.transform,"pelvis");
            foreach(var t in new[]{hips.parent,hips})
                foreach(char axis in "xyz")
                    bindings.Add(EditorCurveBinding.FloatCurve(AnimationUtility.CalculateTransformPath(t,rig.transform),
                        typeof(Transform),"m_LocalPosition."+axis));
            var values = bindings.Select(b=>new Keyframe[count+1]).ToArray();
            var previous = new Quaternion[bones.Length];
            for(int i=0;i<=count;i++)
            {
                float u = (float)i/count;
                sample(u);
                int index=0;
                for(int j=0;j<bones.Length;j++)
                {
                    var q=bones[j].localRotation;
                    if(i>0 && Quaternion.Dot(q,previous[j])<0) q=new Quaternion(-q.x,-q.y,-q.z,-q.w);
                    previous[j]=q;
                    for(int a=0;a<4;a++)values[index++][i]=new Keyframe(duration*u,q[a]);
                }
                foreach(var t in new[]{hips.parent,hips})
                    for(int a=0;a<3;a++)values[index++][i]=new Keyframe(duration*u,t.localPosition[a]);
            }
            AnimationCurve Curve(Keyframe[] keys)
            {
                if(keys.All(k=>Mathf.Abs(k.value-keys[0].value)<.00001f))
                    return AnimationCurve.Constant(0,duration,keys[0].value);
                var curve=new AnimationCurve(keys);
                for(int i=1;i<count;i++)curve.SmoothTangents(i,0);
                if(loop)
                {
                    float slope=(keys[1].value-keys[count-1].value)*.5f*count/duration;
                    curve.MoveKey(0,new Keyframe(0,keys[0].value,slope,slope));
                    curve.MoveKey(count,new Keyframe(duration,keys[0].value,slope,slope));
                }
                return curve;
            }
            string path=Folder+name+".anim";
            var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            bool create=!clip;
            if(create)clip=new AnimationClip{name=name};
            clip.ClearCurves();
            clip.frameRate=count/duration;
            AnimationUtility.SetEditorCurves(clip,bindings.ToArray(),values.Select(Curve).ToArray());
            clip.EnsureQuaternionContinuity();
            if(loop)
            {
                var settings=AnimationUtility.GetAnimationClipSettings(clip);
                settings.loopTime=true;
                AnimationUtility.SetAnimationClipSettings(clip,settings);
            }
            if(create)AssetDatabase.CreateAsset(clip,path);
            else EditorUtility.SetDirty(clip);
            return clip;
        }
    }
}
