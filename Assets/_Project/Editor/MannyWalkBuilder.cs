using System;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using ZeroPoint.ThirdPerson;
using Object = UnityEngine.Object;

namespace ZeroPoint.EditorTools
{
    public static class MannyWalkBuilder
    {
        const string Folder = "Assets/FreshCOD/MannyNative/";
        const int Samples = 52;

        [MenuItem("Zero_Point/Rebuild Manny Walk and Crouch Idle")]
        public static void Build()
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/FreshCOD/Controllers/Player.controller");
            var rig = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "Manny_COD.fbx"));
            var mesh = new Mesh();
            try
            {
                var tree = AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GetAssetPath(controller))
                    .OfType<BlendTree>().Single(t => t.name == "Unarmed_Walk");
                var children = tree.children;
                var clips = new Dictionary<string, AnimationClip>();
                foreach (var path in System.IO.Directory.GetFiles(Folder + "Directional/Walk", "*.fbx"))
                {
                    var source = AssetDatabase.LoadAllAssetsAtPath(path.Replace('\\','/'))
                        .OfType<AnimationClip>().Single(c => !c.name.StartsWith("__"));
                    string direction = source.name.Split('_')[5];
                    clips.Add(direction, Bake(rig, mesh, source, direction));
                }
                for (int i = 0; i < children.Length; i++)
                {
                    var p = children[i].position;
                    var dir = (p.y > .3f ? "Fwd" : p.y < -.3f ? "Back" : "") +
                              (p.x > .3f ? "R" : p.x < -.3f ? "L" : "");
                    children[i].motion = clips[dir];
                }
                tree.children = children;
                EditorUtility.SetDirty(tree);
                foreach (var child in controller.layers[0].stateMachine.states)
                {
                    var state = child.state;
                    if (!state.name.StartsWith("Unarmed_Walk_")) continue;
                    string dir = state.name.Substring("Unarmed_Walk_".Length)
                        .Replace("Left","L").Replace("Right","R").Replace("Bwd","Back");
                    state.motion = clips[dir];
                    EditorUtility.SetDirty(state);
                }
                BuildCrouchIdle(controller, rig);
                BuildFootwork();
                AssetDatabase.SaveAssets();
            }
            finally
            {
                Object.DestroyImmediate(mesh);
                Object.DestroyImmediate(rig);
            }
        }

        [MenuItem("Zero_Point/Rebuild Unarmed Walk Transitions")]
        public static void BuildFootwork()
        {
            var rig = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Folder+"Manny_COD.fbx"));
            var source = Object.Instantiate(rig);
            var mesh = new Mesh();
            try { BakeFootwork(rig,source,mesh); }
            finally
            {
                Object.DestroyImmediate(mesh);
                Object.DestroyImmediate(source);
                Object.DestroyImmediate(rig);
            }
        }

        static void BakeFootwork(GameObject rig, GameObject source, Mesh mesh)
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/FreshCOD/Controllers/Player.controller");
            // Only the pelvis and legs pass this layer's mask. Keep the curated
            // unarmed upper body and let the capsule supply all root motion.
            var layer = controller.layers.Single(l => l.name == "Footwork");
            var machine = layer.stateMachine;
            void Add(string name,string take,float seconds)
            {
                var clip = AssetDatabase.LoadAllAssetsAtPath(Folder + "Footwork/Anim_ZP_TPP_Loco_" + take + ".fbx")
                    .OfType<AnimationClip>().Single(c => !c.name.StartsWith("__"));
                var state = machine.states.FirstOrDefault(s => s.state.name == name).state;
                if (!state) state = machine.AddState(name,new Vector3(650,60*machine.states.Length,0));
                // The mask includes the pelvis. Raw centimetre translations would
                // pull the whole mesh away from the capsule during a crossfade.
                string dir = name=="WalkReverse_BackL" ? "FwdR" :
                    name=="WalkReverse_BackR" ? "FwdL" : name.Split('_')[1];
                var gait = AssetDatabase.LoadAssetAtPath<AnimationClip>(Folder+"MannyWalk_"+dir+".anim");
                state.motion = MannySprintBuilder.TransferStep(rig,source,mesh,clip,gait,name,seconds,fullTake:true);
                state.speed = 1;
                EditorUtility.SetDirty(state);
            }
            foreach (string dir in new[] {"Fwd","FwdR","L","R","BackL","BackR"})
                Add("WalkStart_"+dir,"WalkStart_"+dir+"_RM_001",.32f);
            Add("WalkStop_Back","SlowWalkStop_Back_RM_001",.48f);
            Add("WalkReverse_BackR","WalkTransition_FwdL_RM_007",.40f);
            Add("WalkReverse_BackL","WalkStart_FwdR_RM_004",.40f);
            EditorUtility.SetDirty(machine);
            AssetDatabase.SaveAssets();
        }

        static void BuildCrouchIdle(AnimatorController controller, GameObject rig)
        {
            AnimationClip Load(string path) => AssetDatabase.LoadAllAssetsAtPath(Folder + path)
                .OfType<AnimationClip>().Single(c => !c.name.StartsWith("__"));
            var source = Load("Originals/Movement/Anim_ZP_TPP_Loco_CrouchIdle_Unarmed_Adapted_InPlace_001.fbx");
            var head = MannyRig.Find(rig.transform, "head");
            Load("Additional/Unarmed_Idle_Ready.fbx").SampleAnimation(rig, 0);
            var forward = head.rotation;
            // Keep the crouch pose closest to the standing gaze, without replaying
            // the short head turn on every loop.
            float best = float.PositiveInfinity, time = 0;
            for (int i = 0; i < 44; i++)
            {
                float t = source.length*i/44;
                source.SampleAnimation(rig,t);
                float angle = Quaternion.Angle(forward,head.rotation);
                if (angle < best) { best = angle; time = t; }
            }
            source.SampleAnimation(rig,time);
            var spine = MannyRig.Find(rig.transform, "spine_03");
            var rest = spine.localRotation;
            var axis = spine.parent.InverseTransformDirection(rig.transform.right);
            const string path = Folder + "MannyCrouchIdle.anim";
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            bool create = !clip;
            if (create) clip = new AnimationClip { name = "MannyCrouchIdle" };
            clip.ClearCurves();
            const float cycle = 3.6f;
            var bindings = AnimationUtility.GetCurveBindings(source)
                .Where(b => b.type == typeof(Transform) && !b.propertyName.StartsWith("m_LocalScale")).ToArray();
            AnimationCurve Pose(EditorCurveBinding binding)
            {
                var bone = rig.transform.Find(binding.path);
                int index = "xyzw".IndexOf(binding.propertyName.Last());
                if (binding.propertyName.StartsWith("m_LocalPosition"))
                    return AnimationCurve.Constant(0,cycle,bone.localPosition[index]);
                if (!binding.propertyName.StartsWith("m_LocalRotation"))
                    throw new InvalidOperationException(binding.propertyName);
                if (bone != spine) return AnimationCurve.Constant(0,cycle,bone.localRotation[index]);
                var inhale = Quaternion.AngleAxis(-.55f,axis)*rest;
                return new AnimationCurve(new Keyframe(0,rest[index]), new Keyframe(cycle*.5f,inhale[index]),
                    new Keyframe(cycle,rest[index]));
            }
            AnimationUtility.SetEditorCurves(clip,bindings,bindings.Select(Pose).ToArray());
            clip.EnsureQuaternionContinuity();
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = true;
            AnimationUtility.SetAnimationClipSettings(clip,settings);
            if (create) AssetDatabase.CreateAsset(clip,path);
            else EditorUtility.SetDirty(clip);
            var idle = controller.layers[0].stateMachine.states.Single(s => s.state.name == "Unarmed_Crouch_Idle").state;
            idle.motion = clip;
            EditorUtility.SetDirty(idle);
        }

        static AnimationClip Bake(GameObject rig, Mesh mesh, AnimationClip source, string direction)
        {
            var hips = MannyRig.Find(rig.transform, "pelvis");
            var feet = new[] { MannyRig.Find(hips,"foot_l"), MannyRig.Find(hips,"foot_r") };
            var skin = rig.GetComponentInChildren<SkinnedMeshRenderer>();
            var bones = AnimationUtility.GetCurveBindings(source).Where(b => b.type == typeof(Transform))
                .Select(b => rig.transform.Find(b.path)).Distinct().Where(t => t).ToArray();
            var rotations = new Quaternion[Samples, bones.Length];
            var positions = new Vector3[Samples, bones.Length];
            var center = Vector3.zero;
            var sole = new float[Samples,2];
            var ankles = new Vector3[Samples,2];
            var neutral = new Quaternion[2];
            for (int i = 0; i < Samples; i++)
            {
                source.SampleAnimation(rig, source.length * i / Samples);
                center += hips.position / Samples;
                for (int j = 0; j < bones.Length; j++)
                {
                    rotations[i,j] = bones[j].localRotation;
                    positions[i,j] = bones[j].localPosition;
                }
                for (int k = 0; k < 2; k++)
                {
                    ankles[i,k] = feet[k].position;
                    if (i == (k == 0 ? 46 : 20)) neutral[k] = feet[k].rotation;
                }
                Measure(skin, mesh, feet, sole, i);
            }

            // Leave room for the knees to flex at full extension.
            float sink = direction == "Fwd" ? .022f : 0;

            // A circular Gaussian preserves timing and filters across the loop boundary.
            float Filter(int i, Func<int,float> value)
            {
                float sum = 0, weight = 0;
                for (int n = -6; n <= 6; n++)
                {
                    float w = Mathf.Exp(-n*n / 15f);
                    sum += value((i+n+Samples)%Samples) * w;
                    weight += w;
                }
                return sum / weight;
            }

            var curves = new Dictionary<EditorCurveBinding,Keyframe[]>();
            void Key(Transform t, string property, int i, float value)
            {
                var key = EditorCurveBinding.FloatCurve(AnimationUtility.CalculateTransformPath(t,rig.transform),
                    typeof(Transform),property);
                if (!curves.TryGetValue(key,out var keys)) curves[key] = keys = new Keyframe[Samples+1];
                keys[i] = new Keyframe(i*source.length/Samples, value);
            }
            var measured = new float[Samples,2];
            for (int i = 0; i <= Samples; i++)
            {
                int frame = i % Samples;
                for (int j = 0; j < bones.Length; j++)
                {
                    Quaternion q = rotations[frame,j];
                    Vector3 p = positions[frame,j];
                    for (int a = 0; a < 4; a++)
                    {
                        q[a] = Filter(frame, f => rotations[f,j][a] *
                            (Quaternion.Dot(rotations[f,j], rotations[frame,j]) < 0 ? -1 : 1));
                        if (a < 3) p[a] = Filter(frame, f => positions[f,j][a]);
                    }
                    bones[j].SetLocalPositionAndRotation(p,q.normalized);
                }
                var delta = hips.position - center;

                hips.position = center - Vector3.up*sink + Vector3.Scale(delta,new Vector3(.76f,.32f,.28f));
                var targets = new Vector3[2];
                var lift = new float[2];
                for (int k = 0; k < 2; k++)
                {
                    var foot = feet[k];
                    for (int a = 0; a < 3; a++)
                        targets[k][a] = Filter(frame, f => ankles[f,k][a]);
                    lift[k] = Mathf.Max(0, Filter(frame, f => sole[f,k]) - .008f);
                    if (direction == "Fwd")
                    {
                        // The left heel lands at 72% of the take, right half a cycle earlier.
                        float phase = Mathf.Repeat((float)frame/Samples - .72f + .5f*k,1);
                        float swing = Mathf.Clamp01((phase-.50f)*2);
                        float arc = Mathf.Sin(Mathf.PI*swing);
                        // Constant backward travel in stance cancels the motor's forward motion.
                        float stride = 1.85f * source.length;
                        targets[k].z = center.z + stride*(.25f-phase+Mathf.SmoothStep(0,1,swing));
                        targets[k].x = Mathf.Lerp(targets[k].x, k == 0 ? -.105f : .105f, .55f);
                        lift[k] = .076f * arc * arc;
                        float pitch = 22*Mathf.Sin(2*Mathf.PI*swing)*arc;
                        foot.rotation = Quaternion.AngleAxis(pitch, Vector3.right)*neutral[k];
                    }
                }
                Measure(skin, mesh, feet, measured, frame);
                for (int k = 0; k < 2; k++)
                {
                    targets[k].y = feet[k].position.y - measured[frame,k] + .003f + lift[k];
                    SolveLeg(feet[k], targets[k], direction == "Fwd" ? (k == 0 ? -1 : 1) : 0);
                }
                for (int j = 0; j < bones.Length; j++)
                {
                    var t = bones[j];
                    for (int a = 0; a < 4; a++)
                    {
                        Key(t,"m_LocalRotation."+"xyzw"[a],i,t.localRotation[a]);
                        if (a < 3 && (t == hips || t == hips.parent || t.name == "COD"))
                            Key(t,"m_LocalPosition."+"xyz"[a],i,t.localPosition[a]);
                    }
                }
            }
            string name = "MannyWalk_" + direction;
            string output = Folder + name + ".anim";
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(output);
            bool create = !clip;
            if (create) clip = new AnimationClip { name = name };
            clip.ClearCurves();
            clip.frameRate = Samples/source.length;
            var bindings = curves.Keys.ToArray();
            AnimationCurve Smooth(Keyframe[] keys)
            {
                if (keys.All(key => Mathf.Abs(key.value - keys[0].value) < .00001f))
                    return AnimationCurve.Constant(0, source.length, keys[0].value);
                var curve = new AnimationCurve(keys);
                for (int i = 1; i < Samples; i++) curve.SmoothTangents(i,0);
                float slope = (keys[1].value-keys[Samples-1].value)*.5f*clip.frameRate;
                curve.MoveKey(0,new Keyframe(0,keys[0].value,slope,slope));
                curve.MoveKey(Samples,new Keyframe(source.length,keys[0].value,slope,slope));
                return curve;
            }
            AnimationUtility.SetEditorCurves(clip, bindings, bindings.Select(b => Smooth(curves[b])).ToArray());
            clip.EnsureQuaternionContinuity();
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = true;
            AnimationUtility.SetAnimationClipSettings(clip,settings);
            if (create) AssetDatabase.CreateAsset(clip,output);
            else EditorUtility.SetDirty(clip);
            return clip;
        }

        internal static void Measure(SkinnedMeshRenderer skin, Mesh mesh, Transform[] feet, float[,] heights, int frame)
        {
            skin.BakeMesh(mesh);
            Vector3 l = feet[0].position, r = feet[1].position;
            heights[frame,0] = heights[frame,1] = float.PositiveInfinity;
            foreach (var vertex in mesh.vertices)
            {
                Vector3 p = skin.transform.TransformPoint(vertex);
                int k = (p-l).sqrMagnitude < (p-r).sqrMagnitude ? 0 : 1;
                heights[frame,k] = Mathf.Min(heights[frame,k],p.y);
            }
        }

        internal static void SolveLeg(Transform foot, Vector3 target, int side)
        {
            var knee = foot.parent;
            var hip = knee.parent;
            var rotation = foot.rotation;
            Vector3 upper = knee.position-hip.position;
            float lower = Vector3.Distance(knee.position,foot.position);
            var reach = target-hip.position;
            var axis = reach.normalized;
            float len = Mathf.Clamp(reach.magnitude,.01f,upper.magnitude+lower-.004f);
            float along = (upper.sqrMagnitude-lower*lower+len*len)/(2*len);
            // A nearly straight source leg gives an unstable bend direction.
            var pole = Vector3.ProjectOnPlane(side == 0 ? upper : new Vector3(side*.12f,0,1),axis);
            if (pole.sqrMagnitude < .0001f) pole = Vector3.ProjectOnPlane(Vector3.forward,axis);
            var bend = Mathf.Sqrt(Mathf.Max(0,upper.sqrMagnitude-along*along));
            hip.rotation = Quaternion.FromToRotation(upper,axis*along+pole.normalized*bend)*hip.rotation;
            knee.rotation = Quaternion.FromToRotation(foot.position-knee.position,
                hip.position+axis*len-knee.position)*knee.rotation;
            foot.rotation = rotation;
        }
    }
}
