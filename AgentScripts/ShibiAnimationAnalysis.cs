using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class ShibiAnimationAnalysis
{
    const string SourcePath = "Assets/Molder/Dog/baby.glb";
    const float SourceRate = 24f;

    [Serializable] public class Loop
    {
        public string name;
        public int startFrame, endFrame;
        public float duration, maxBonePositionMeters, maxLocalAngleDegrees, score;
    }
    [Serializable] public class Report { public Loop[] loops; public string source; public int sourceBindings; }
    class Pose { public Vector3[] positions; public Quaternion[] rotations; }

    public static string Analyze()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Run Analyze outside Play Mode.");
        var source = AssetDatabase.LoadAllAssetsAtPath(SourcePath).OfType<AnimationClip>().Single();
        var scene = EditorSceneManager.NewPreviewScene();
        try
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(SourcePath);
            var copy = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            copy.GetComponent<Animator>().enabled = false;
            var bones = copy.GetComponentsInChildren<Transform>(true);
            var poses = new Dictionary<int, Pose>();
            Func<int, Pose> at = frame =>
            {
                if (poses.TryGetValue(frame, out var cached)) return cached;
                source.SampleAnimation(copy, frame / SourceRate);
                var pose = new Pose {
                    positions = bones.Select(b => copy.transform.InverseTransformPoint(b.position)).ToArray(),
                    rotations = bones.Select(b => b.localRotation).ToArray()
                };
                poses.Add(frame, pose);
                return pose;
            };
            Loop Search(string name, int first, int last, int minFrames, int maxFrames)
            {
                Loop best = null;
                for (int start = first; start <= last - minFrames; start++)
                for (int end = start + minFrames; end <= Math.Min(last, start + maxFrames); end++)
                {
                    var a = at(start); var b = at(end);
                    float maximumPosition = 0, maximumAngle = 0, score = 0;
                    for (int i = 0; i < bones.Length; i++)
                    {
                        float p = Vector3.Distance(a.positions[i], b.positions[i]);
                        float q = Quaternion.Angle(a.rotations[i], b.rotations[i]);
                        var n = bones[i].name;
                        bool major = n.Contains("COG") || n.Contains("spine") || n.Contains("pelvis") || n.Contains("chest") ||
                                     n.Contains("head_jnt") || n.Contains("hand_jnt") || n.Contains("foot_jnt");
                        float weight = major ? 3f : n.Contains("tail") ? 1f : .15f;
                        score += weight * (p * 200f + q * .05f);
                        maximumPosition = Mathf.Max(maximumPosition, p);
                        maximumAngle = Mathf.Max(maximumAngle, q);
                    }
                    if (best == null || score < best.score)
                        best = new Loop { name = name, startFrame = start, endFrame = end, duration = (end-start)/SourceRate,
                            maxBonePositionMeters = maximumPosition, maxLocalAngleDegrees = maximumAngle, score = score };
                }
                return best;
            }
            var report = new Report {
                source = SourcePath,
                sourceBindings = AnimationUtility.GetCurveBindings(source).Length,
                loops = new [] {
                    Search("Idle_Opening", 0, 34, 18, 34),
                    Search("Idle_Middle", 178, 200, 18, 22),
                    Search("Idle_Late", 534, 605, 24, 71),
                    Search("Idle_End", 804, 857, 24, 53),
                    Search("RestSide", 72, 134, 24, 62),
                    Search("RestBelly", 264, 401, 36, 96)
                }
            };
            Directory.CreateDirectory("Artifacts/Shibi");
            var json = Newtonsoft.Json.JsonConvert.SerializeObject(report, Newtonsoft.Json.Formatting.Indented);
            File.WriteAllText("Artifacts/Shibi/loop-analysis.json", json);
            return json;
        }
        finally { EditorSceneManager.ClosePreviewScene(scene); }
    }
}