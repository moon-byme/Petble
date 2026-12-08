using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using Petble.Activities;
public static class BuildAffectionReactionPose
{
    public static object Run()
    {
        if(Application.isPlaying)throw new Exception("Edit Mode required");
        var source=AssetDatabase.LoadAllAssetsAtPath("Assets/Molder/Dog/baby.glb").OfType<AnimationClip>().Single();
        var tail=AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Animations/Shibi/Clips/TailWag.anim");
        var idle=AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Animations/Shibi/Clips/Idle.anim");
        var preview=EditorSceneManager.NewPreviewScene();
        try
        {
            var copy=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Molder/Dog/baby.glb"),preview);
            copy.GetComponent<Animator>().enabled=false;
            var joints=copy.GetComponentsInChildren<Transform>(true);
            const string path="Assets/Resources/Affection/ReactionPose.asset";
            var asset=AssetDatabase.LoadAssetAtPath<AffectionReactionPose>(path);
            bool create=asset==null;if(create)asset=ScriptableObject.CreateInstance<AffectionReactionPose>();
            asset.sourceSeconds=.6f;source.SampleAnimation(copy,asset.sourceSeconds);
            asset.headBones=new[]{"neck_base_jnt.38","neck_mid_jnt.39","head_jnt.40","jaw_jnt.41"}
                .Select(n=>new AffectionReactionPose.BonePose{jointName=n,localRotation=joints.Single(t=>t.name==n).localRotation}).ToArray();
            var paths=AnimationUtility.GetCurveBindings(tail).Select(b=>b.path).Distinct().ToArray();
            if(paths.Length!=7)throw new Exception("Expected seven tail joints");
            var tails=paths.Select(p=>copy.transform.Find(p)).ToArray();
            asset.tailReference=tails.Select(t=>new AffectionReactionPose.BonePose{jointName=t.name,localRotation=Quaternion.identity}).ToArray();
            for(int i=0;i<48;i++)
            {
                idle.SampleAnimation(copy,0);tail.SampleAnimation(copy,tail.length*i/48f);
                for(int j=0;j<tails.Length;j++)asset.tailReference[j].localRotation=
                    i==0?tails[j].localRotation:Quaternion.Slerp(asset.tailReference[j].localRotation,tails[j].localRotation,1f/(i+1));
            }
            if(create)AssetDatabase.CreateAsset(asset,path);EditorUtility.SetDirty(asset);AssetDatabase.SaveAssetIfDirty(asset);
            var scene=EditorSceneManager.GetActiveScene();
            if(scene.path!="Assets/Scenes/SampleScene.unity")throw new Exception("SampleScene required");
            if(scene.isDirty)
            {
                string snapshot="C:/Users/camar/.codex/backups/Petble-20261208-affection/EditorBefore2s.unity";
                EditorSceneManager.SaveScene(scene,snapshot,true);
                if(!System.IO.File.ReadAllBytes(snapshot).SequenceEqual(System.IO.File.ReadAllBytes(scene.path)))
                    throw new Exception("Unrelated scene changes preserved in snapshot; inspect before saving");
            }
            var rest=UnityEngine.Object.FindAnyObjectByType<RestActivityController>();
            var so=new SerializedObject(rest.Selector);so.FindProperty("dwellSeconds").floatValue=2;so.ApplyModifiedProperties();
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            return new{asset=path,headBones=asset.headBones.Length,tailBones=asset.tailReference.Length,dwell=rest.Selector.DwellSeconds};
        }
        finally{EditorSceneManager.ClosePreviewScene(preview);}
    }
}
