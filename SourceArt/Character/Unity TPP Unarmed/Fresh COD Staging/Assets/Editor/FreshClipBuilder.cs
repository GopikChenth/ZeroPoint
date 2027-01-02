using System;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static class FreshClipBuilder
{
    const string Folder = "Assets/FreshCOD";
    [Serializable] public class Data
    {
        public string path;
        public string clipName;
        public float fps;
        public bool loop;
        public Track[] tracks;
    }
    [Serializable] public class Track
    {
        public string path;
        public string property;
        public float[] values;
    }

    public static void Build()
    {
        Directory.CreateDirectory(Folder);
        AssetDatabase.Refresh();
        var paths = new List<string>();
        AssetDatabase.StartAssetEditing();
        try
        {
            foreach (string line in File.ReadLines("motion.jsonl"))
            {
                var data = JsonUtility.FromJson<Data>(line);
                var file = Folder + "/" + data.path;
                Directory.CreateDirectory(Path.GetDirectoryName(file));
                var clip = new AnimationClip {name = data.clipName, frameRate = data.fps};
                var bindings = new List<EditorCurveBinding>();
                var curves = new List<AnimationCurve>();
                foreach (var track in data.tracks)
                {
                    var keys = new Keyframe[track.values.Length];
                    for (int i = 0; i < keys.Length; i++)
                    {
                        float v = track.values[i];
                        if (!float.IsFinite(v)) throw new InvalidDataException(file);
                        float before = i == 0 ? 0 : (v - track.values[i - 1]) * data.fps;
                        float after = i == keys.Length - 1 ? 0 : (track.values[i + 1] - v) * data.fps;
                        keys[i] = new Keyframe(i / data.fps, v, before, after);
                    }
                    bindings.Add(EditorCurveBinding.FloatCurve(track.path, typeof(Transform), track.property));
                    curves.Add(new AnimationCurve(keys));
                }
                AnimationUtility.SetEditorCurves(clip, bindings.ToArray(), curves.ToArray());
                clip.EnsureQuaternionContinuity();
                var settings = AnimationUtility.GetAnimationClipSettings(clip);
                settings.loopTime = data.loop;
                settings.startTime = 0;
                settings.stopTime = clip.length;
                AnimationUtility.SetAnimationClipSettings(clip, settings);
                AssetDatabase.CreateAsset(clip, file);
                paths.Add(file);
            }
        }
        finally { AssetDatabase.StopAssetEditing(); }
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        int count = 0;
        foreach (var file in paths)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(file);
            if (!clip || clip.length <= 0 || AnimationUtility.GetCurveBindings(clip).Length == 0)
                throw new InvalidDataException(file);
            count++;
        }
        Debug.Log("Verified fresh clips " + count);
        if (count != 385) throw new InvalidDataException("Incomplete export");
    }

    public static void Check()
    {
        var rig = new HashSet<string>(File.ReadAllLines("paths.txt")); var used = new HashSet<AnimationClip>();
        foreach (string name in new[] {"Player", "Pistol", "Rifle", "Shotgun"})
        {
            string path = Folder + "/Controllers/" + name + ".controller";
            var controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(path);
            if (!controller) throw new InvalidDataException(path);
            foreach (var clip in controller.animationClips)
            {
                if (!clip || !AssetDatabase.GetAssetPath(clip).StartsWith(Folder + "/"))
                    throw new InvalidDataException("Unresolved clip in " + name);
                foreach(var binding in AnimationUtility.GetCurveBindings(clip)) if (binding.path.Length>0 && !rig.Contains("ZeroPointLoadout/" + (name=="Player"?"Alpha":name) + "/" + binding.path)) throw new InvalidDataException(clip.name+" "+binding.path); used.Add(clip);
            }
            Debug.Log(name + " references " + controller.animationClips.Length);
        }
        Debug.Log("Unity verified " + used.Count + " distinct controller clips");
        if (used.Count != 385) throw new InvalidDataException("Controller coverage mismatch"); AssetDatabase.ExportPackage(Folder,Path.GetFullPath("../Fresh COD Gameplay/FreshCOD.unitypackage"),ExportPackageOptions.Recurse);
    }
}

