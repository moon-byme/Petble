using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json;
using UnityEngine;
using UnityEditor;
using Petble.Activities;
using Petble.Communication;
using Petble.Interaction;
public static class ValidateAffectionResponse
{
    private sealed class Pointer:IInteractionPointerSource
    {
        public Vector2 position=new Vector2(.97f,.08f);
        public PointerSample ReadSample()=>new PointerSample(position,Time.realtimeSinceStartupAsDouble,true,PointerDataKind.SyntheticTest,"affection-response-validation");
    }
    private static T Find<T>()where T:UnityEngine.Object=>UnityEngine.Object.FindAnyObjectByType<T>();
    private static async Task Until(Func<bool> condition,string why,float timeout=35)
    {
        double end=EditorApplication.timeSinceStartup+timeout;
        while(!condition()){if(EditorApplication.timeSinceStartup>end)throw new TimeoutException(why);EditorApplication.QueuePlayerLoopUpdate();await Task.Delay(16);}
    }
    private static async Task Delay(float time){float start=Time.unscaledTime;await Until(()=>Time.unscaledTime-start>=time,"delay");}
    private static Vector2 Center(Transform t){var r=(RectTransform)t;Vector2 p=RectTransformUtility.WorldToScreenPoint(null,r.TransformPoint(r.rect.center));return new Vector2(p.x/Screen.width,p.y/Screen.height);}
    public static async Task<object> Run()
    {
        if(!Application.isPlaying)throw new Exception("Play Mode required");
        var rest=Find<RestActivityController>();var affection=Find<AffectionActivity>();var paw=Find<GivePawActivity>();var pose=Find<RestPoseController>();
        var needs=Find<PetNeedsController>();var progress=Find<ProgressionController>();var view=Find<RestInterfaceView>();
        var router=Find<PointerInputRouter>();var input=new Pointer();router.SetSource(input);
        var outside=input.position;var menu=view.transform.Find("ShibiPanel/Activity-affection").GetComponent<DwellSelector>();var canvas=view.GetComponent<Canvas>();
        var all=pose.Animator.GetComponentsInChildren<Transform>(true);
        Transform Joint(string name)=>all.Single(t=>t.name==name);
        var head=Joint("head_jnt.40");var left=Joint("L_ear_base_jnt.66");var right=Joint("R_ear_base_jnt.64");
        float Gap()=>Vector3.Distance(Joint("L_upper_lid_jnt.61").position,Joint("L_lower_lid_jnt.63").position)+Vector3.Distance(Joint("R_upper_lid_jnt.74").position,Joint("R_lower_lid_jnt.76").position);
        try
        {
            if(paw.IsActive)paw.Cancel();rest.Cancel();await Until(()=>pose.IsIdle&&!affection.IsActive&&!paw.IsActive,"Idle");progress.ResetSession();
            await Delay(.4f);await Awaitable.EndOfFrameAsync();
            var headBase=head.localRotation;var leftBase=left.localRotation;var rightBase=right.localRotation;float open=Gap();
            var earTips=new[]{Joint("L_ear_tip_jnt.67"),Joint("R_ear_tip_jnt.65")};var tipBase=earTips.Select(t=>t.localRotation).ToArray();float maxTip=0;
            await Until(()=>menu.IsSelecting&&menu.IsArmed,"heart ready");input.position=Center(menu.transform);await Until(()=>affection.FollowsPointer,"invite");input.position=outside;
            await Until(()=>affection.Available&&rest.Selector.IsArmed,"halo");affection.ProjectArea(Camera.main,canvas.scaleFactor,out var center,out _);
            input.position=new Vector2(center.x/Screen.width,center.y/Screen.height);await Until(()=>!affection.FollowsPointer,"reaction");input.position=outside;
            float minGap=open,maxHead=0,maxEar=0,minTilt=1;float start=Time.unscaledTime;
            while(Time.unscaledTime-start<2.4f)
            {
                await Awaitable.EndOfFrameAsync();minGap=Mathf.Min(minGap,Gap());maxHead=Mathf.Max(maxHead,Quaternion.Angle(headBase,head.localRotation));
                maxEar=Mathf.Max(maxEar,Mathf.Min(Quaternion.Angle(leftBase,left.localRotation),Quaternion.Angle(rightBase,right.localRotation)));
                maxTip=Mathf.Max(maxTip,Mathf.Min(Quaternion.Angle(tipBase[0],earTips[0].localRotation),Quaternion.Angle(tipBase[1],earTips[1].localRotation)));
                minTilt=Mathf.Min(minTilt,Vector3.Dot(head.up,Camera.main.transform.right));
                await Task.Delay(16);
            }
            rest.Pause();await Awaitable.EndOfFrameAsync();var frozen=all.Select(t=>t.localRotation).ToArray();
            await Delay(.35f);await Awaitable.EndOfFrameAsync();float pauseError=all.Select((t,i)=>Quaternion.Angle(t.localRotation,frozen[i])).Max();rest.Resume();
            await Until(()=>!affection.IsActive,"return");await Awaitable.EndOfFrameAsync();float finalHead=Quaternion.Angle(headBase,head.localRotation);
            float finalEars=Mathf.Max(Quaternion.Angle(leftBase,left.localRotation),Quaternion.Angle(rightBase,right.localRotation));
            var idle=AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Animations/Shibi/Clips/Idle.anim");
            float nativeTime=Mathf.Repeat(pose.Animator.GetCurrentAnimatorStateInfo(0).normalizedTime,1)*idle.length;
            var restored=new[]{head,left,right,earTips[0],earTips[1],Joint("L_upper_lid_base_jnt.60"),Joint("L_lower_lid_base_jnt.62"),Joint("R_upper_lid_base_jnt.73"),Joint("R_lower_lid_base_jnt.75")};
            float nativeError=0;
            foreach(var joint in restored)
            {
                string path=AnimationUtility.CalculateTransformPath(joint,pose.Animator.transform);
                var q=new Quaternion();
                for(int axis=0;axis<4;axis++)q[axis]=AnimationUtility.GetEditorCurve(idle,EditorCurveBinding.FloatCurve(path,typeof(Transform),"m_LocalRotation."+"xyzw"[axis])).Evaluate(nativeTime);
                nativeError=Mathf.Max(nativeError,Quaternion.Angle(joint.localRotation,q.normalized));
            }
            var result=new{nativeIdleErrorDegrees=nativeError,headMotionDegrees=maxHead,earRelaxationDegrees=maxEar,earTipBendDegrees=maxTip,eyeGapRatio=minGap/open,pauseError,finalHeadDegrees=finalHead,finalEarDegrees=finalEars,screenLeftTilt=minTilt,paws=progress.Model.Total,
                passed=minTilt<-.03f&&maxHead>2&&maxHead<18&&maxEar>7&&maxEar<35&&maxTip>5&&maxTip<35&&minGap/open<.8f&&pauseError<.1f&&nativeError<.5f&&progress.Model.Total==5};
            Directory.CreateDirectory("Artifacts/AffectionResponse");File.WriteAllText("Artifacts/AffectionResponse/runtime.json",JsonConvert.SerializeObject(result,Formatting.Indented));
            if(!result.passed)throw new Exception("Authored expression or restoration failed; inspect runtime.json");return result;
        }
        finally{if(affection.IsActive)affection.Cancel();router.SetSource(null);}
    }
}
