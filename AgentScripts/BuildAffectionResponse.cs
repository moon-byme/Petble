using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Petble.Activities;
public static class BuildAffectionResponse
{
    private static float Ease(float time,float start,float end)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(start,end,time));
    private static void RotateInHeadSpace(Transform bone,Transform head,Vector3 axis,float degrees)
    {
        Vector3 parentAxis=bone.parent.InverseTransformDirection(head.TransformDirection(axis));
        bone.localRotation=Quaternion.AngleAxis(degrees,parentAxis)*bone.localRotation;
    }
    public static object Run()
    {
        if(Application.isPlaying)throw new Exception("Edit Mode required");
        var source=AssetDatabase.LoadAllAssetsAtPath("Assets/Molder/Dog/baby.glb").OfType<AnimationClip>().Single();
        var idle=AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Animations/Shibi/Clips/Idle.anim");
        var tail=AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Animations/Shibi/Clips/TailWag.anim");
        var data=AssetDatabase.LoadAssetAtPath<AffectionReactionPose>("Assets/Resources/Affection/ReactionPose.asset");
        var scene=EditorSceneManager.NewPreviewScene();
        try
        {
            var copy=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Molder/Dog/baby.glb"),scene);
            copy.GetComponent<Animator>().enabled=false;
            var all=copy.GetComponentsInChildren<Transform>(true);
            var lids=new[]{"L_upper_lid_base_jnt.60","L_lower_lid_base_jnt.62","R_upper_lid_base_jnt.73","R_lower_lid_base_jnt.75"}.Select(n=>all.Single(t=>t.name==n)).ToArray();
            var tips=new[]{"L_upper_lid_jnt.61","L_lower_lid_jnt.63","R_upper_lid_jnt.74","R_lower_lid_jnt.76"}.Select(n=>all.Single(t=>t.name==n)).ToArray();
            float best=float.MaxValue,blinkTime=0,maxGap=0;
            for(int i=0;i<=Mathf.FloorToInt(source.length*24);i++)
            {
                float t=i/24f;source.SampleAnimation(copy,t);
                float gap=Vector3.Distance(tips[0].position,tips[1].position)+Vector3.Distance(tips[2].position,tips[3].position);
                maxGap=Mathf.Max(maxGap,gap);if(gap<best){best=gap;blinkTime=t;}
            }
            source.SampleAnimation(copy,blinkTime);var closed=lids.Select(t=>t.localRotation).ToArray();
            string[] headNames=data.headBones.Select(b=>b.jointName).ToArray();
            var heads=headNames.Select(n=>all.Single(t=>t.name==n)).ToArray();
            var ears=new[]{"L_ear_base_jnt.66","R_ear_base_jnt.64","L_ear_tip_jnt.67","R_ear_tip_jnt.65"}.Select(n=>all.Single(t=>t.name==n)).ToArray();
            var tails=data.tailReference.Select(b=>all.Single(t=>t.name==b.jointName)).ToArray();
            var joints=heads.Concat(ears).Concat(lids).Concat(tails).ToArray();
            var curves=joints.Select(t=>new[]{new AnimationCurve(),new AnimationCurve(),new AnimationCurve(),new AnimationCurve()}).ToArray();
            var previous=new Quaternion[joints.Length];
            const float duration=4.75f;const int samples=144;
            for(int i=0;i<=samples;i++)
            {
                float t=duration*i/samples;idle.SampleAnimation(copy,t%idle.length);
                var native=joints.Select(j=>j.localRotation).ToArray();
                float outWeight=1-Ease(t,3.8f,duration);
                float lift=Ease(t,0,.8f)*outWeight;
                float receive=Ease(t,.4f,1.35f)*outWeight;
                for(int j=0;j<heads.Length;j++)
                    heads[j].localRotation=Quaternion.Slerp(native[j],data.headBones[j].localRotation,.34f*lift);
                // Small roll to the left of the displayed head; no body/root motion.
                heads[2].localRotation=Quaternion.AngleAxis(4*receive,Vector3.forward)*heads[2].localRotation;
                for(int side=0;side<2;side++)
                {
                    float sign=side==0?1:-1;
                    RotateInHeadSpace(ears[side],heads[2],Vector3.forward,sign*22*receive);
                    RotateInHeadSpace(ears[side],heads[2],Vector3.right,-12*receive);
                    RotateInHeadSpace(ears[side+2],heads[2],Vector3.forward,sign*18*receive);
                    RotateInHeadSpace(ears[side+2],heads[2],Vector3.right,-15*receive);
                }
                float blink=.22f*Mathf.Exp(-Mathf.Pow((t-2.05f)/.28f,2));
                float softness=(.5f+blink)*receive;
                for(int j=0;j<lids.Length;j++)lids[j].localRotation=Quaternion.Slerp(native[heads.Length+ears.Length+j],closed[j],softness);
                float tailGain=1+.35f*Ease(t,.85f,1.5f)*outWeight;
                tail.SampleAnimation(copy,t%tail.length);
                for(int j=0;j<tails.Length;j++)tails[j].localRotation=Quaternion.SlerpUnclamped(data.tailReference[j].localRotation,tails[j].localRotation,tailGain);
                for(int j=0;j<joints.Length;j++)
                {
                    var q=joints[j].localRotation;
                    if(i>0&&Quaternion.Dot(previous[j],q)<0)q=new Quaternion(-q.x,-q.y,-q.z,-q.w);
                    previous[j]=q;
                    for(int axis=0;axis<4;axis++)curves[j][axis].AddKey(new Keyframe(t,q[axis]));
                }
            }
            const string path="Assets/Resources/Affection/Response.anim";
            var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(path);bool create=clip==null;
            if(create)clip=new AnimationClip();else clip.ClearCurves();
            clip.name="Response";clip.frameRate=30;clip.wrapMode=WrapMode.ClampForever;
            for(int j=0;j<joints.Length;j++)for(int axis=0;axis<4;axis++)
            {
                var curve=curves[j][axis];
                for(int k=0;k<curve.length;k++){AnimationUtility.SetKeyLeftTangentMode(curve,k,AnimationUtility.TangentMode.ClampedAuto);AnimationUtility.SetKeyRightTangentMode(curve,k,AnimationUtility.TangentMode.ClampedAuto);}
                AnimationUtility.SetEditorCurve(clip,EditorCurveBinding.FloatCurve(AnimationUtility.CalculateTransformPath(joints[j],copy.transform),typeof(Transform),"m_LocalRotation."+"xyzw"[axis]),curve);
            }
            clip.EnsureQuaternionContinuity();var settings=AnimationUtility.GetAnimationClipSettings(clip);settings.loopTime=false;AnimationUtility.SetAnimationClipSettings(clip,settings);
            if(create)AssetDatabase.CreateAsset(clip,path);EditorUtility.SetDirty(clip);AssetDatabase.SaveAssetIfDirty(clip);
            data.responseClip=clip;data.animatedJoints=joints.Select(t=>t.name).ToArray();data.blinkSourceSeconds=blinkTime;
            EditorUtility.SetDirty(data);AssetDatabase.SaveAssetIfDirty(data);
            var report=new{clip=path,duration=clip.length,samples=samples+1,joints=data.animatedJoints,curveCount=AnimationUtility.GetCurveBindings(clip).Length,blinkSourceSeconds=blinkTime,minimumNativeEyeGap=best,maximumNativeEyeGap=maxGap,existingClipsUnchanged=true};
            Directory.CreateDirectory("Artifacts/AffectionResponse");File.WriteAllText("Artifacts/AffectionResponse/build.json",Newtonsoft.Json.JsonConvert.SerializeObject(report,Newtonsoft.Json.Formatting.Indented));
            return report;
        }
        finally{EditorSceneManager.ClosePreviewScene(scene);}
    }
}
