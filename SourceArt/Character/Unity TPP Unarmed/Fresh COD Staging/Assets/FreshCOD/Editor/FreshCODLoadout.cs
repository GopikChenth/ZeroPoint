using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
public static class FreshCODLoadout
{
    const string Project = "Assets/_Project/ThirdPerson/";
    const string Original = Project + "Generated/";
    const string Fresh = "Assets/FreshCOD/Controllers/";
    const string Prefab = Project + "Resources/ZeroPointLoadout.prefab";

    [MenuItem("Tools/Zero Point/Apply Fresh COD")]
    static void Apply() => Switch(Original, Fresh);
    [MenuItem("Tools/Zero Point/Restore Original Controllers")]
    static void Restore() => Switch(Fresh, Original);

    static void Switch(string from, string to)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Exit Play Mode first.");
        var pending = new HashSet<string>{"Player.controller","Pistol.controller","Shotgun.controller","Rifle.controller"};
        var root = PrefabUtility.LoadPrefabContents(Prefab);
        try
        {
            foreach (var animator in root.GetComponentsInChildren<Animator>(true))
            {
                if (!animator.runtimeAnimatorController) continue;
                string path = AssetDatabase.GetAssetPath(animator.runtimeAnimatorController);
                var file = Path.GetFileName(path);
                if (path != from + file || !pending.Remove(file)) continue;
                var controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(to + file);
                if (!controller || controller.animationClips.Length == 0) throw new InvalidDataException(to + file);
                if (to == Fresh)
                    foreach (var clip in controller.animationClips)
                    {
                        if (!clip) throw new InvalidDataException(file);
                        foreach (var binding in AnimationUtility.GetCurveBindings(clip))
                            if (binding.path.Length > 0 && !animator.transform.Find(binding.path))
                                throw new InvalidDataException(clip.name + " missing " + binding.path);
                    }
                animator.runtimeAnimatorController = controller;
            }
            if (pending.Count != 0) throw new InvalidOperationException("No changes saved. Check current controllers for " + string.Join(", ",pending));
            PrefabUtility.SaveAsPrefabAsset(root, Prefab, out bool saved);
            if (!saved) throw new IOException(Prefab);
            Debug.Log("ZeroPointLoadout now uses " + to);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }
}
