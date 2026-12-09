using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using System.Threading.Tasks;
using Newtonsoft.Json;
using UnityEngine;
using UnityEditor;
using Petble.Activities;
using Petble.Interaction;
using Petble.Communication;
public static class ValidateRestMenuRecovery
{
    private const string Folder="Artifacts/RestMenuRecovery";
    private static readonly Vector2 Outside=new Vector2(.97f,.08f);
    private sealed class Pointer:IInteractionPointerSource
    {
        public Vector2 position=Outside;public bool valid=true;
        public int slowFrames;private int lastSlowFrame=-1;public float maximumDelta;
        public PointerSample ReadSample()
        {
            maximumDelta=Mathf.Max(maximumDelta,Time.unscaledDeltaTime);
            if(Time.unscaledDeltaTime>.2f&&lastSlowFrame!=Time.frameCount){lastSlowFrame=Time.frameCount;slowFrames++;}
            return new PointerSample(position,Time.realtimeSinceStartupAsDouble,valid,PointerDataKind.SyntheticTest,"rest-menu-recovery");
        }
    }
    private static async Task Until(Func<bool> condition,string reason,float seconds=35)
    {
        double end=EditorApplication.timeSinceStartup+seconds;
        while(!condition()){if(EditorApplication.timeSinceStartup>end)throw new TimeoutException(reason);EditorApplication.QueuePlayerLoopUpdate();await Task.Delay(16);}
    }
    private static async Task Delay(float seconds)
    {float start=Time.unscaledTime;await Until(()=>Time.unscaledTime-start>=seconds,"delay",seconds+15);}
    private static Vector2 Center(Transform icon)
    {var rt=(RectTransform)icon;Vector2 p=RectTransformUtility.WorldToScreenPoint(null,rt.TransformPoint(rt.rect.center));return new Vector2(p.x/Screen.width,p.y/Screen.height);}
    public static Task<object> Run(bool holdIcon)=>RunCase(holdIcon,"none");
    public static async Task<object> All()
    {
        await Run(false);await Safety();return new{passedScenarios=8};
    }
    public static async Task<object> Safety()
    {
        await Run(true);await WithInputLoss();await WithPause();
        return new {passedScenarios=6};
    }
    public static Task<object> WithInputLoss()=>RunCase(true,"input-loss");
    public static Task<object> WithPause()=>RunCase(true,"pause");
    private static async Task<object> RunCase(bool holdIcon,string interruption)
    {
        if(!Application.isPlaying)throw new Exception("Play Mode required");Directory.CreateDirectory(Folder);
        var rest=UnityEngine.Object.FindAnyObjectByType<RestActivityController>();var pose=UnityEngine.Object.FindAnyObjectByType<RestPoseController>();
        var view=UnityEngine.Object.FindAnyObjectByType<RestInterfaceView>();var needs=UnityEngine.Object.FindAnyObjectByType<PetNeedsController>();
        var progress=UnityEngine.Object.FindAnyObjectByType<ProgressionController>();var router=UnityEngine.Object.FindAnyObjectByType<PointerInputRouter>();
        var paw=UnityEngine.Object.FindAnyObjectByType<GivePawActivity>();var affection=UnityEngine.Object.FindAnyObjectByType<AffectionActivity>();
        var target=UnityEngine.Object.FindAnyObjectByType<RestInteractionTarget>();var canvas=view.GetComponent<Canvas>();
        var row=view.transform.Find("ShibiPanel");var input=new Pointer();router.SetSource(input);
        var result=new List<object>();bool allRequested=true;string suffix=interruption=="none"?(holdIcon?"held":"approached"):interruption;
        try
        {
            if(paw.IsActive)paw.Cancel();if(affection.IsActive)affection.Cancel();rest.Cancel();
            await Until(()=>pose.IsIdle&&!paw.IsActive&&!affection.IsActive,"initial Idle");progress.ResetSession();await Delay(.4f);
            for(int trial=0;trial<2;trial++)
            {
                int gapsBefore=input.slowFrames;
                var restIcon=row.Find("Activity-rest");var restMenu=restIcon.GetComponent<DwellSelector>();
                input.position=Outside;await Until(()=>restMenu.IsArmed,"rest menu rearm");
                await Until(()=>{if(rest.State==RestActivityState.AwaitingSelection)return true;input.position=restMenu.IsSelecting&&restMenu.IsArmed?Center(restIcon):Outside;return false;},"rest request");input.position=Outside;
                await Until(()=>rest.Selector.IsSelecting&&rest.Selector.IsArmed,"rest target rearm");
                await Until(()=>
                {
                    if(rest.State==RestActivityState.Resting)return true;
                    if(!rest.Selector.IsSelecting||!rest.Selector.IsArmed)input.position=Outside;
                    else if(target.ProjectArea(Camera.main,canvas.scaleFactor,out var c,out _))input.position=new Vector2(c.x/Screen.width,c.y/Screen.height);
                    return false;
                },"settled rest");
                var otherIcon=row.Find(trial==0?"Activity-affection":"Activity-give-paw");var menu=otherIcon.GetComponent<DwellSelector>();
                input.position=holdIcon?Center(otherIcon):Outside;
                await Delay(.3f);
                bool busyBlocked=menu.Progress==0&&!paw.IsActive&&!affection.IsActive;
                bool interruptionResets=true;
                if(interruption=="input-loss")
                {
                    input.valid=false;await Delay(.2f);
                    interruptionResets=menu.Progress==0&&!menu.IsArmed;input.valid=true;
                }
                if(interruption=="pause")
                {
                    rest.Pause();float sleepTime=view.SleepSignalTime;await Delay(.3f);
                    interruptionResets=menu.Progress==0&&!menu.IsArmed&&Mathf.Abs(sleepTime-view.SleepSignalTime)<.01f;
                    rest.Resume();
                }
                await Until(()=>rest.State==RestActivityState.Awake&&pose.IsIdle,"full natural wake");
                bool armedAtWake=menu.IsArmed;
                var ended=rest.EventLog.Records.Last(e=>e.eventName=="activity_ended"&&e.activityId=="rest");
                input.position=Center(otherIcon);await Delay(view.MenuDwellSeconds+.35f);
                bool requested=trial==0?affection.FollowsPointer:paw.IsActive;
                var flags=BindingFlags.Instance|BindingFlags.NonPublic;
                bool canMenu=(bool)typeof(RestActivityController).GetProperty("CanRequestFromMenu",flags).GetValue(rest);
                float remaining=rest.FreeSecondsRemaining;
                bool afterExit=requested;
                if(!requested)
                {
                    input.position=Outside;await Delay(.2f);input.position=Center(otherIcon);
                    await Delay(view.MenuDwellSeconds+.3f);afterExit=trial==0?affection.FollowsPointer:paw.IsActive;
                }
                string next=trial==0?"affection":"give-paw";
                double requestTime=rest.EventLog.Records.Where(e=>e.eventName=="request_presented"&&e.activityId==next&&e.monotonicSeconds>=ended.monotonicSeconds).Select(e=>e.monotonicSeconds).DefaultIfEmpty(-1).Last();
                double secondsAfterIdle=requestTime-ended.monotonicSeconds;
                allRequested &= requested==(interruption=="none") && afterExit && remaining>0 &&
                    progress.Model.Total==(trial==0?5:6) && busyBlocked && interruptionResets && secondsAfterIdle>=view.MenuDwellSeconds;
                result.Add(new{trial,holdIcon,interruption,slowFrames=input.slowFrames-gapsBefore,input.maximumDelta,busyBlocked,interruptionResets,secondsAfterIdle,restState=rest.State.ToString(),pose.IsIdle,armedAtWake,canMenu,requested,afterExit,remaining,
                    total=progress.Model.Total,need=needs.ActiveNeed.ToString(),menuProgress=menu.Progress});
                File.WriteAllText(Folder+"/"+suffix+".json",JsonConvert.SerializeObject(result,Formatting.Indented));
                if(affection.IsActive)affection.Cancel();if(paw.IsActive)paw.Cancel();input.position=Outside;await Delay(.2f);
            }
            if(!allRequested)throw new Exception("Menus failed to recover immediately after natural Rest, or rewards/cooldown changed");
            return new{passed=result.Count,holdIcon,results=result};
        }
        catch(Exception error)
        {
            var menu=row.Find("Activity-rest").GetComponent<DwellSelector>();
            File.WriteAllText(Folder+"/failure.json",JsonConvert.SerializeObject(new{error=error.Message,state=rest.State.ToString(),need=needs.ActiveNeed?.ToString(),bubbleRequested=needs.ThoughtBubble.IsRequested,opacity=needs.ThoughtBubble.Opacity,
                pawActive=paw.IsActive,affectionActive=affection.IsActive,pose.IsIdle,menuActive=menu.IsSelecting,menuArmed=menu.IsArmed,progress=menu.Progress,input.slowFrames,input.maximumDelta},Formatting.Indented));
            throw;
        }
        finally{router.SetSource(null);if(affection.IsActive)affection.Cancel();if(paw.IsActive)paw.Cancel();}
    }
}
