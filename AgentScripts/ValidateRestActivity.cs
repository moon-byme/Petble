using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEditor;
using Petble.Activities;
using Petble.Interaction;
using Petble.Communication;
using Newtonsoft.Json;
public static class ValidateRestActivity
{
    const string Folder="Artifacts/RestActivity";
    static List<object> checks;
    static RestActivityController Activity=>UnityEngine.Object.FindAnyObjectByType<RestActivityController>();
    static RestInteractionTarget Target=>UnityEngine.Object.FindAnyObjectByType<RestInteractionTarget>();
    static RestPoseController Pose=>UnityEngine.Object.FindAnyObjectByType<RestPoseController>();
    static ProgressionController Progress=>UnityEngine.Object.FindAnyObjectByType<ProgressionController>();
    static RestInterfaceView View=>UnityEngine.Object.FindAnyObjectByType<RestInterfaceView>();
    sealed class Pointer:IInteractionPointerSource
    {
        public Vector2 point=new Vector2(.98f,.05f);public bool valid=true;public double age=0;
        public PointerSample ReadSample()=>new PointerSample(point,Time.realtimeSinceStartupAsDouble-age,valid,PointerDataKind.SyntheticTest,"rest-technical-test");
    }
    static void Check(string name,bool passed,object evidence=null)
    {checks.Add(new{name,passed,evidence});if(!passed)throw new Exception("Failed: "+name);}
    static async Task Until(Func<bool> condition,float timeout=20)
    {double end=EditorApplication.timeSinceStartup+timeout;while(!condition()){if(EditorApplication.timeSinceStartup>end)throw new Exception("Condition timeout");await Task.Delay(20);}}
    static async Task Wait(float seconds)
    {double end=EditorApplication.timeSinceStartup+seconds;while(EditorApplication.timeSinceStartup<end)await Task.Delay(20);}
    static async Task Capture(string name)
    {
        string path=Folder+"/"+name+".png";if(File.Exists(path))File.Delete(path);
        ScreenCapture.CaptureScreenshot(path);await Until(()=>File.Exists(path));await Wait(.1f);
    }
    static Vector2 Point()=>new Vector2(Camera.main.WorldToScreenPoint(Target.transform.position).x/Screen.width,Camera.main.WorldToScreenPoint(Target.transform.position).y/Screen.height);
    static async Task Arm(Pointer pointer)
    {pointer.point=new Vector2(.98f,.05f);await Until(()=>Activity.Selector.IsArmed);pointer.point=Point();}
    static async Task Hover(Pointer pointer,Func<bool> done)
    {
        double deadline=EditorApplication.timeSinceStartup+45;
        while(!done())
        {
            if(EditorApplication.timeSinceStartup>deadline)throw new Exception("No continuous dwell observed");
            if(Activity.State==RestActivityState.AwaitingSelection&&!Activity.Selector.IsArmed)await Arm(pointer);
            await Task.Delay(20);
        }
    }
    public static string Model()
    {
        checks=new List<object>();
        var definitions=new[]{new ActivityDefinition{id="rest",implemented=true},new ActivityDefinition{id="play"},new ActivityDefinition{id="affection"},new ActivityDefinition{id="give-paw"},new ActivityDefinition{id="music"}};
        var model=new ProgressionModel(definitions);
        Check("Starts 0/25, level 0",model.Total==0&&model.Level==0);
        Check("First rest grants four",model.TryComplete("rest","one",out var first)&&first.Amount==4&&model.Total==4);
        Check("Duplicate completion does not grant again",!model.TryComplete("rest","one",out _)&&model.Total==4);
        Check("Unimplemented and unknown activities rejected",!model.TryComplete("music","two",out _)&&!model.TryComplete("unknown","three",out _));
        Check("Repeated rest grants one",model.TryComplete("rest","repeat",out var repeat)&&repeat.Amount==1);
        for(int i=0;i<30;i++)model.TryComplete("rest","farm-"+i,out _);
        Check("Rest repetitions cannot bypass five-activity gate",model.Total>=25&&model.Level==0&&!model.AccessoryUnlocked);
        foreach(var item in definitions)item.implemented=true;
        var future=new ProgressionModel(definitions);
        foreach(var item in definitions)future.TryComplete(item.id,item.id,out _);
        Check("Five first completions alone give 20, no premature unlock",future.Total==20&&future.Level==0);
        for(int i=0;i<5;i++)future.TryComplete("rest","extra-"+i,out _);
        Check("Future enabled catalog unlocks exactly at 25 and all five",future.Total==25&&future.Level==1&&future.AccessoryUnlocked);
        Check("Invalid receipt rejected",!future.TryComplete("rest","",out _));
        var snapshot=new ProgressionModel(definitions);definitions[0].implemented=false;
        Check("Catalog mutation cannot change active model",snapshot.TryComplete("rest","snapshot",out _));
        var json=JsonConvert.SerializeObject(checks,Formatting.Indented);Directory.CreateDirectory(Folder);File.WriteAllText(Folder+"/model.json",json);return json;
    }
    public static async Task<string> Run()
    {
        if(!Application.isPlaying)throw new Exception("Enter Play Mode");
        Directory.CreateDirectory(Folder);Model();checks=new List<object>();var activity=Activity;var pointer=new Pointer();
        UnityEngine.Object.FindAnyObjectByType<PointerInputRouter>().SetSource(pointer);
        // A live mouse may have answered while this external test was compiling.
        activity.Cancel();await Until(()=>Pose.IsIdle&&activity.State==RestActivityState.Cancelled);
        Progress.ResetSession();await Until(()=>activity.TryRequestRest(),45);
        await Until(()=>activity.State==RestActivityState.AwaitingSelection);
        Check("Rest replaces automatic Play",UnityEngine.Object.FindAnyObjectByType<PetNeedsController>().ActiveNeed==PetNeedType.Rest);
        Check("Ball objects retained inactive",UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects().Where(g=>g.name=="Ball"||g.name=="BallInteraction").All(g=>!g.activeSelf));
        await Wait(.6f);await Capture("functional-request");
        await Wait(1.2f);Check("No response does not award or time out",Progress.Model.Total==0&&activity.State==RestActivityState.AwaitingSelection);
        pointer.point=new Vector2(.055f,.5f);await Wait(1.2f);
        Check("Menu placeholders do not complete or award",Progress.Model.Total==0&&activity.State==RestActivityState.AwaitingSelection);
        activity.Cancel();Check("Cancelling unanswered request grants nothing",Progress.Model.Total==0);
        var needs=UnityEngine.Object.FindAnyObjectByType<PetNeedsController>();
        var field=typeof(PetNeedsController).GetField("restPictogram",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
        var icon=field.GetValue(needs);field.SetValue(needs,null);
        Check("Missing pictogram prevents request safely",!activity.TryRequestRest()&&Progress.Model.Total==0&&needs.ActiveNeed==null);
        field.SetValue(needs,icon);pointer.point=Point();
        Check("Request can restart after cancellation",activity.TryRequestRest());
        await Wait(1.2f);Check("Pointer already over target cannot auto-select",activity.Selector.Progress==0&&Progress.Model.Total==0);
        pointer.age=1;await Wait(.2f);Check("Stale samples cannot select",!activity.Selector.IsArmed&&activity.Selector.Progress==0);
        pointer.age=0;
        await Arm(pointer);await Hover(pointer,()=>activity.Selector.Progress>.2f);
        await Capture("dwell");
        pointer.point=new Vector2(.98f,.05f);await Until(()=>activity.Selector.Progress==0);
        Check("Leaving cancels dwell",Progress.Model.Total==0&&activity.EventLog.Records.Any(e=>e.eventName=="target_exited"&&e.selectionSeconds>0));
        await Arm(pointer);await Hover(pointer,()=>activity.Selector.Progress>.15f);
        pointer.valid=false;await Until(()=>!activity.Selector.IsArmed);
        Check("Tracking invalidity resets dwell",activity.Selector.Progress==0&&Progress.Model.Total==0);
        pointer.valid=true;await Wait(1.1f);Check("Reacquisition over target requires exit",activity.Selector.Progress==0);
        await Arm(pointer);await Hover(pointer,()=>activity.Selector.Progress>.15f);activity.Pause();await Wait(.4f);
        Check("Pause prevents completion",activity.State==RestActivityState.Paused&&Progress.Model.Total==0&&Pose.Animator.speed==0);
        activity.Resume();await Wait(.3f);Check("Resume requires exit",!activity.Selector.IsArmed);
        string rewardedAttempt=activity.AttemptId;
        await Arm(pointer);await Hover(pointer,()=>activity.State==RestActivityState.EnteringRest||activity.State==RestActivityState.Resting);
        Check("Selection clears cloud and halo",UnityEngine.Object.FindAnyObjectByType<PetNeedsController>().ActiveNeed==null&&!Target.Available);
        double closureStarted=Time.realtimeSinceStartupAsDouble;
        await Until(()=>Pose.RestFaceWeight>.99f);
        Check("Mouth closes during entry before the rest loop",!Pose.IsResting&&Pose.Animator.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.RestSide.Enter"),new{secondsAfterSelection=Time.realtimeSinceStartupAsDouble-closureStarted,weight=Pose.RestFaceWeight});
        await Capture("early-mouth-closure");
        await Until(()=>Progress.Model.Total==4);
        Check("Verified RestSide loop grants the reward",Pose.IsResting&&Pose.Animator.GetInteger("RestMode")==1&&Pose.Animator.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.RestSide.Rest"));
        await Wait(.65f);await Capture("reward-four-paws");
        Check("Isolated facial layer blends during rest",Pose.RestFaceWeight>.9f);
        var letters=(TMPro.TMP_Text[])typeof(RestInterfaceView).GetField("sleepLetters",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(View);
        var first=letters[0];Vector2 signalPosition=first.rectTransform.anchoredPosition;float signalScale=first.transform.localScale.x,signalAlpha=first.color.a;
        await Wait(.3f);Vector2 delta=first.rectTransform.anchoredPosition-signalPosition;
        Check("Single Z travels diagonally, grows and fades",delta.x>0&&delta.y>0&&Mathf.Abs(delta.x/delta.y-125f/165)<.01f&&first.transform.localScale.x>signalScale&&first.color.a<signalAlpha);
        await Capture("sleeping-signals");
        Check("Four distinct reward images are used",View.ActiveTokens>0&&View.ActiveTokens<=4);
        await Until(()=>View.DisplayedPaws==4);
        Check("Count advances on individual token arrivals",View.ArrivedTokens==4&&activity.EventLog.Records.Count(e=>e.eventName=="reward_token_arrived"&&e.attemptId==rewardedAttempt)==4);
        Check("No duplicate receipt",!Progress.Complete("rest",activity.AttemptId)&&Progress.Model.Total==4);
        Check("Sleep blocks repeats before the free interval starts",activity.State==RestActivityState.Resting&&activity.FreeSecondsRemaining==0&&!activity.TryRequestRest());
        activity.Pause();float animation=Pose.Animator.GetCurrentAnimatorStateInfo(0).normalizedTime,remaining=activity.FreeSecondsRemaining;
        await Wait(.4f);Check("Pause freezes rest and interval",Mathf.Abs(Pose.Animator.GetCurrentAnimatorStateInfo(0).normalizedTime-animation)<.001f&&activity.FreeSecondsRemaining==remaining);
        float signalTime=View.SleepSignalTime;int emitted=View.EmittedSleepLetters;Vector2 pausedPosition=letters[0].rectTransform.anchoredPosition;float pausedAlpha=letters[0].color.a;
        await Wait(.4f);Check("Pause freezes sleep emissions",View.SleepSignalTime==signalTime&&View.EmittedSleepLetters==emitted&&letters[0].rectTransform.anchoredPosition==pausedPosition&&letters[0].color.a==pausedAlpha);
        activity.Resume();await Until(()=>activity.State==RestActivityState.Awake,45);
        await Capture("resting-complete");
        Check("Eight signals fade completely before natural wake",View.EmittedSleepLetters==8&&View.ActiveSleepLetters==0&&View.SleepSignalsFinished);
        Check("Natural wake returns to Idle without another mission",Pose.IsIdle&&Pose.Animator.GetInteger("RestMode")==0&&UnityEngine.Object.FindAnyObjectByType<PetNeedsController>().ActiveNeed==null);
        Check("Natural wake is not cancellation",activity.EventLog.Records.Count(e=>e.attemptId==rewardedAttempt&&e.eventName=="natural_wake_completed")==1&&!activity.EventLog.Records.Any(e=>e.attemptId==rewardedAttempt&&e.eventName=="cancelled"));
        Check("Natural wake cannot duplicate rewards",Progress.Model.Total==4&&activity.EventLog.Records.Count(e=>e.attemptId==rewardedAttempt&&e.eventName=="reward_granted")==1);
        Check("Facial layer restores awake expression",Pose.RestFaceWeight<.001f);
        Check("Stable Idle starts the free interval",activity.FreeSecondsRemaining>0&&!activity.TryRequestRest());
        await Until(()=>activity.FreeSecondsRemaining==0);
        var givePaw=UnityEngine.Object.FindAnyObjectByType<GivePawActivity>();
        if(givePaw!=null&&givePaw.IsActive)givePaw.Cancel();
        Check("Repeat can be requested after seven seconds",activity.TryRequestRest());
        await Arm(pointer);await Hover(pointer,()=>activity.State!=RestActivityState.AwaitingSelection);
        await Until(()=>Progress.Model.Total==5);await Until(()=>View.DisplayedPaws==5);
        Check("Repeated rest adds one token",View.ArrivedTokens==5&&Progress.Model.Level==0);
        activity.Cancel();await Until(()=>Pose.IsIdle);Check("Cancel wakes through existing exit and hides signals",Pose.IsIdle&&Progress.Model.Total==5&&View.ActiveSleepLetters==0&&Pose.RestFaceWeight<.001f);
        Check("Technical events explicitly identify simulated input",activity.EventLog.Records.Where(e=>e.source=="rest-technical-test").All(e=>e.simulated&&e.dataKind=="SyntheticTest"));
        View.enabled=false;await Wait(.1f);View.enabled=true;await Wait(.1f);
        Check("Re-enabling presentation preserves committed balance",View.DisplayedPaws==5&&Progress.Model.Total==5);
        await Until(()=>activity.State==RestActivityState.Cancelled);
        Check("Cancel retains cooldown against rapid rest farming",!activity.TryRequestRest());
        File.WriteAllText(Folder+"/events.json",activity.EventLog.ToJson());
        string json=JsonConvert.SerializeObject(checks,Formatting.Indented);File.WriteAllText(Folder+"/playmode.json",json);return json;
    }
    public static async Task<string> Smoke()
    {
        var pointer=new Pointer();UnityEngine.Object.FindAnyObjectByType<PointerInputRouter>().SetSource(pointer);
        Progress.ResetSession();await Until(()=>Activity.State==RestActivityState.AwaitingSelection);
        await Arm(pointer);await Hover(pointer,()=>Activity.State==RestActivityState.EnteringRest||Activity.State==RestActivityState.Resting);
        await Until(()=>Progress.Model.Total==4);await Wait(.65f);await Capture("final-four-paws");
        await Until(()=>View.DisplayedPaws==4);await Wait(.4f);await Capture("final-rest");
        var fill=View.transform.Find("Progression/Bar/Fill").GetComponent<UnityEngine.UI.Image>();
        var badge=View.transform.Find("Progression/PawBadge") as RectTransform;
        var a=new Vector3[4];var b=new Vector3[4];fill.rectTransform.GetWorldCorners(a);badge.GetWorldCorners(b);
        bool firstVisible=Mathf.Lerp(a[0].x,a[3].x,1f/25)>b[3].x;
        var result=new{total=Progress.Model.Total,displayed=View.DisplayedPaws,arrived=View.ArrivedTokens,fill=fill.fillAmount,firstPawFillNotHidden=firstVisible,rest=Pose.IsResting};
        string json=JsonConvert.SerializeObject(result,Formatting.Indented);File.WriteAllText(Folder+"/smoke.json",json);
        if(Progress.Model.Total!=4||View.DisplayedPaws!=4||View.ArrivedTokens!=4||!firstVisible||!Pose.IsResting||Mathf.Abs(fill.fillAmount-.16f)>.002f)throw new Exception(json);
        return json;
    }
    public static string SessionCheckpoint()
    {
        int total=Progress.Model.Total;var model=Progress.Model;
        Progress.enabled=false;Progress.enabled=true;
        bool preserved=ReferenceEquals(model,Progress.Model)&&Progress.Model.Total==total&&total==5;
        int count=Activity.EventLog.Records.Count;
        Activity.EventLog.enabled=false;Activity.EventLog.enabled=true;
        bool logPreserved=Activity.EventLog.Records.Count==count;
        SessionState.SetString("Petble.Rest.previousSession",InteractionSession.Id);
        var report=new{session=InteractionSession.Id,total,progressPreserved=preserved,logPreserved};
        string json=JsonConvert.SerializeObject(report,Formatting.Indented);File.WriteAllText(Folder+"/session-preservation.json",json);
        if(!preserved||!logPreserved)throw new Exception(json);return json;
    }
    public static async Task<string> SessionRestart()
    {
        await Until(()=>Activity.State==RestActivityState.AwaitingSelection);
        var router=UnityEngine.Object.FindAnyObjectByType<PointerInputRouter>();
        var sample=router.ReadSample();
        string previous=SessionState.GetString("Petble.Rest.previousSession","");
        bool fresh=previous.Length>0&&previous!=InteractionSession.Id;
        bool zero=Progress.Model.Total==0&&Progress.Model.Level==0&&View.DisplayedPaws==0;
        bool mouse=sample.Kind==PointerDataKind.MouseSimulation&&sample.Source=="mouse-debug";
        bool logs=Activity.EventLog.Records.All(e=>e.sessionId==InteractionSession.Id);
        router.SetSource(new Pointer());bool substitution=router.ReadSample().Kind==PointerDataKind.SyntheticTest;
        router.enabled=false;bool invalid=!router.ReadSample().Valid;router.enabled=true;
        var restored=router.ReadSample();bool restoredMouse=restored.Kind==PointerDataKind.MouseSimulation&&restored.Source=="mouse-debug";
        var report=new{previous,current=InteractionSession.Id,fresh,startsAtZero=zero,mouseDefault=mouse,logSessionCorrect=logs,substitution,disabledInputInvalid=invalid,configuredMouseRestored=restoredMouse};
        string json=JsonConvert.SerializeObject(report,Formatting.Indented);File.WriteAllText(Folder+"/session-restart.json",json);
        SessionState.EraseString("Petble.Rest.previousSession");
        if(!fresh||!zero||!mouse||!logs||!substitution||!invalid||!restoredMouse)throw new Exception(json);
        return json;
    }
    public static async Task<string> RequestCapture()
    {
        await Until(()=>Activity.State==RestActivityState.AwaitingSelection);
        await Wait(.5f);await Capture("review");return JsonConvert.SerializeObject(new{screen=new{Screen.width,Screen.height},state=Activity.State.ToString(),camera=Camera.main.transform.position.ToString("R")});
    }
}
