using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace ZeroPoint.EditorTools
{
    // The gameplay exports use a 100x Armature with 1/100 bone offsets.
    // Unity blends scale and offsets independently, so matching only the
    // final world-space size still stretches the skeleton during a fade.
    sealed class GameplayRigUnits : AssetPostprocessor
    {
        void OnPreprocessModel()
        {
            if(!assetPath.StartsWith("Assets/_Project/ThirdPerson/ZP_Gameplay_TPP/Transitions/"))return;
            var model=(ModelImporter)assetImporter;
            model.animationType=ModelImporterAnimationType.Generic;
            model.preserveHierarchy=true;
            model.avatarSetup=ModelImporterAvatarSetup.NoAvatar;
            model.animationCompression=ModelImporterAnimationCompression.Off;
        }

        void OnPreprocessAnimation()
        {
            if(!assetPath.StartsWith("Assets/_Project/ThirdPerson/ZP_Gameplay_TPP/Transitions/"))return;
            var model=(ModelImporter)assetImporter;
            var clips=model.defaultClipAnimations;
            foreach(var clip in clips){
                clip.name=System.IO.Path.GetFileNameWithoutExtension(assetPath);
                clip.loopTime=clip.name.Contains("FreeIdle");
            }
            model.clipAnimations=clips;
        }

        void OnPostprocessAnimation(GameObject model, AnimationClip clip)
        {
            if(!assetPath.StartsWith("Assets/_Project/ThirdPerson/ZP_Gameplay_TPP/"))return;
            var scale=AnimationUtility.GetEditorCurve(clip,
                EditorCurveBinding.FloatCurve("Armature",typeof(Transform),"m_LocalScale.x"));
            if(scale==null || !Mathf.Approximately(scale.Evaluate(0),100f))return;

            var bindings=new List<EditorCurveBinding>();
            var curves=new List<AnimationCurve>();
            foreach(var binding in AnimationUtility.GetCurveBindings(clip)){
                bool armature=binding.path=="Armature" && binding.propertyName.StartsWith("m_LocalScale.");
                if(!armature && !(binding.path.StartsWith("Armature/") &&
                    binding.propertyName.StartsWith("m_LocalPosition.")))continue;
                float factor=armature?.01f:100f;
                var curve=AnimationUtility.GetEditorCurve(clip,binding);
                var keys=curve.keys;
                for(int i=0;i<keys.Length;i++){
                    keys[i].value*=factor;
                    keys[i].inTangent*=factor;
                    keys[i].outTangent*=factor;
                }
                curve.keys=keys;
                bindings.Add(binding);
                curves.Add(curve);
            }
            AnimationUtility.SetEditorCurves(clip,bindings.ToArray(),curves.ToArray());
        }
    }
}
