using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Petble.Activities;
using Petble.Communication;
using Petble.Interaction;
using UnityEngine;
using UnityEditor;
public static class ValidateInvitationLock
{
    private static readonly List<object> checks=new List<object>();
    private sealed class Pointer:IInteractionPointerSource
    {
        public Vector2 position=new Vector2(.97f,.08f);
        public PointerSample ReadSample()=>new PointerSample(position,Time.realtimeSinceStartupAsDouble,true,PointerDataKind.SyntheticTest,"invitation-lock-validation");
    }
    private static T Find<T>()where T:UnityEngine.Object=>UnityEngine.Object.FindAnyObjectByType<T>();
    private static async Task Until(Func<bool> condition,string reason,float timeout=30)
    {
        double end=EditorApplication.timeSinceStartup+timeout;
        while(!condition()){if(EditorApplication.timeSinceStartup>end)throw new TimeoutException(reason);EditorApplication.QueuePlayerLoopUpdate();await Task.Delay(16);}
    }
    private static async Task Delay(float seconds){float start=Time.unscaledTime;await Until(()=>Time.unscaledTime-start>=seconds,"delay");}
    private static void Check(bool ok,string description,object data=null)
    {
        checks.Add(new{passed=ok,description,data});Directory.CreateDirectory("Artifacts/InvitationLock");
        File.WriteAllText("Artifacts/InvitationLock/checks.json",JsonConvert.SerializeObject(checks,Formatting.Indented));
        if(!ok)throw new Exception(description);
    }
    private static Vector2 Center(Transform item)
    {var rt=(RectTransform)item;Vector2 p=RectTransformUtility.WorldToScreenPoint(null,rt.TransformPoint(rt.rect.center));return new Vector2(p.x/Screen.width,p.y/Screen.height);}
    public static async Task<object> Run()
    {
        if(!Application.isPlaying)throw new Exception("Play Mode required");checks.Clear();
        var input=new Pointer();var router=Find<PointerInputRouter>();router.SetSource(input);
        var rest=Find<RestActivityController>();var affection=Find<AffectionActivity>();var paw=Find<GivePawActivity>();
        var needs=Find<PetNeedsController>();var pose=Find<RestPoseController>();var view=Find<RestInterfaceView>();var progress=Find<ProgressionController>();
        var row=view.transform.Find("ShibiPanel");var heart=row.Find("Activity-affection");var menu=heart.GetComponent<DwellSelector>();
        var outside=new Vector2(.97f,.08f);int initial=progress.Model.Total;
        try
        {
            if(paw.IsActive)paw.Cancel();rest.Cancel();await Until(()=>pose.IsIdle&&!paw.IsActive&&!affection.IsActive,"free Idle");
            input.position=outside;await Until(()=>menu.IsSelecting&&menu.IsArmed,"menu");
            Check(rest.TryRequestRest(),"Operator can present Rest invitation");
            await Until(()=>needs.ThoughtBubble.Opacity>.99f,"balloon");
            string pending=rest.AttemptId;
            foreach(string id in new[]{"rest","affection","give-paw"})
            {
                var icon=row.Find("Activity-"+id);input.position=Center(icon);await Delay(2.1f);
                Check(rest.AttemptId==pending&&needs.ActiveNeed==PetNeedType.Rest&&!paw.IsActive&&!affection.IsActive&&icon.GetComponent<DwellSelector>().Progress==0,
                    "Rest balloon locks "+id+" icon");
            }
            rest.Pause();await Delay(.2f);Check(rest.State==RestActivityState.Paused&&needs.ActiveNeed==PetNeedType.Rest,"Pause preserves locked invitation");rest.Resume();
            rest.Cancel();input.position=outside;await Until(()=>menu.IsSelecting&&menu.IsArmed,"cancel unlock");
            input.position=Center(heart);await Until(()=>affection.FollowsPointer,"heart invitation");await Delay(.2f);
            rest.Cancel();await Until(()=>!needs.ThoughtBubble.IsRequested&&needs.ThoughtBubble.Opacity<.001f,"balloon hidden");
            await Delay(2.2f);Check(!affection.IsActive&&menu.Progress==0,"Held heart does not reopen cancelled invitation without a fresh exit");
            input.position=outside;await Until(()=>menu.IsArmed,"fresh exit");input.position=Center(heart);
            await Until(()=>affection.FollowsPointer,"fresh request");input.position=outside;await Until(()=>affection.Available&&rest.Selector.IsArmed,"halo");
            var canvas=view.GetComponent<Canvas>();affection.ProjectArea(Camera.main,canvas.scaleFactor,out var center,out _);
            input.position=new Vector2(center.x/Screen.width,center.y/Screen.height);
            await Until(()=>!affection.FollowsPointer,"response");
            await Delay(.2f);rest.Cancel();input.position=outside;
            await Until(()=>!affection.IsActive,"cancel response");
            Check(progress.Model.Total==initial&&!pose.Animator.GetBool("TailWag")&&pose.IsIdle,"Cancel before reaction credit restores Idle and tail without reward");
            await Until(()=>menu.IsSelecting&&menu.IsArmed,"menu after cancellation");input.position=Center(heart);
            await Until(()=>affection.FollowsPointer,"request after cancel");input.position=outside;
            await Until(()=>affection.Available&&rest.Selector.IsArmed,"halo again");affection.ProjectArea(Camera.main,canvas.scaleFactor,out center,out _);
            input.position=new Vector2(center.x/Screen.width,center.y/Screen.height);await Until(()=>!affection.FollowsPointer,"reacting");
            await Delay(1.2f);
            var data=Resources.Load<AffectionReactionPose>("Affection/ReactionPose");var joints=pose.Animator.GetComponentsInChildren<Transform>();
            await Awaitable.EndOfFrameAsync();
            var tailJoint=joints.Single(t=>t.name==data.tailReference[0].jointName);
            var baseline=(Quaternion[])typeof(AffectionActivity).GetField("baseTailRotations",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(affection);
            float native=Quaternion.Angle(data.tailReference[0].localRotation,baseline[0]);float actual=Quaternion.Angle(data.tailReference[0].localRotation,tailJoint.localRotation);
            Check(native>.01f&&Mathf.Abs(actual/native-1.35f)<.03f,"Tail rotation amplitude follows configurable 1.35 gain",new{native,actual,gain=actual/native});
            var head=joints.Single(t=>t.name=="head_jnt.40");var before=head.localRotation;var tailBefore=tailJoint.localRotation;
            rest.Pause();await Delay(.4f);
            await Awaitable.EndOfFrameAsync();
            Check(Quaternion.Angle(before,head.localRotation)<.01f&&Quaternion.Angle(tailBefore,tailJoint.localRotation)<.01f,"Pause freezes head and tail expression");
            rest.Resume();input.position=outside;await Until(()=>!affection.IsActive,"complete");await Delay(.1f);
            await Awaitable.EndOfFrameAsync();
            Check(Quaternion.Angle(before,head.localRotation)>3&&pose.IsIdle&&!pose.Animator.GetBool("TailWag"),"Head-up pose is released after smooth return to animated Idle");
            return new{passed=checks.Count};
        }
        finally{if(affection.IsActive)affection.Cancel();router.SetSource(null);}
    }
}
