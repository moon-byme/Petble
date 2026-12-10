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
using UnityEngine.UI;
using TMPro;

// Execute outside Assets through Unity Pipeline; synthetic technical data only.
public static class ValidateScopeInteraction
{
    private const string Folder="Artifacts/ScopeInteraction";
    private static readonly List<object> Checks=new List<object>();
    private sealed class Pointer : IInteractionPointerSource
    {
        public Vector2 Position=new Vector2(.97f,.08f);
        public bool Valid=true;
        public PointerSample ReadSample()=>new PointerSample(Position,Time.realtimeSinceStartupAsDouble,Valid,PointerDataKind.SyntheticTest,"scope-validation");
    }
    private static void Check(bool ok,string description,object data=null)
    {
        Checks.Add(new {passed=ok,description,data});
        File.WriteAllText(Folder+"/checks.json",JsonConvert.SerializeObject(Checks,Formatting.Indented));
        if(!ok)throw new Exception(description);
    }
    private static async Task Until(Func<bool> condition,string description,double seconds=35)
    {
        double end=EditorApplication.timeSinceStartup+seconds;
        while(!condition())
        {
            if(EditorApplication.timeSinceStartup>end)throw new TimeoutException(description);
            EditorApplication.QueuePlayerLoopUpdate();await Task.Delay(16);
        }
    }
    private static async Task Delay(float seconds)
    {
        float start=Time.unscaledTime;
        await Until(()=>Time.unscaledTime-start>=seconds,"game time delay",seconds+15);
    }
    private static Vector2 Outside=>new Vector2(.97f,.08f);
    private static Vector2 Center(RectTransform rect)
    {
        Vector2 p=RectTransformUtility.WorldToScreenPoint(null,rect.TransformPoint(rect.rect.center));
        return new Vector2(p.x/Screen.width,p.y/Screen.height);
    }
    private static async Task Capture(string name)
    {
        string path=Folder+"/"+name+".png";
        if(File.Exists(path))File.Delete(path);
        ScreenCapture.CaptureScreenshot(path);
        await Until(()=>File.Exists(path)&&new FileInfo(path).Length>0,"screenshot");
    }
    private static T Find<T>() where T:UnityEngine.Object=>UnityEngine.Object.FindAnyObjectByType<T>();
    private static T Field<T>(UnityEngine.Object obj,string name) where T:UnityEngine.Object
        =>new SerializedObject(obj).FindProperty(name).objectReferenceValue as T;
    private static bool Pending(Transform row,string id)=>row.Find("Activity-"+id+"/Pending").gameObject.activeSelf;
    private static async Task Aim(Pointer input,DwellSelector selector,IDwellTarget target,Canvas canvas,Func<bool> done)
    {
        input.Position=Outside;
        await Until(()=>selector.IsSelecting&&selector.IsArmed,"halo armed");
        await Until(()=>
        {
            if(done())return true;
            if(!selector.IsArmed)input.Position=Outside;
            else if(target.ProjectArea(Camera.main,canvas.scaleFactor,out var center,out _))
                input.Position=new Vector2(center.x/Screen.width,center.y/Screen.height);
            return false;
        },"halo completion",45);
    }
    private static void Start(string part)
    {
        if(!Application.isPlaying)throw new Exception("Play Mode required");
        Directory.CreateDirectory(Folder);Checks.Clear();
        File.WriteAllText(Folder+"/status.txt","RUNNING "+part);
    }
    public static async Task<object> Activities()
    {
        Start("activities");var router=Find<PointerInputRouter>();var input=new Pointer();router.SetSource(input);
        var rest=Find<RestActivityController>();var pose=Find<RestPoseController>();var view=Find<RestInterfaceView>();
        var progress=Find<ProgressionController>();var needs=Find<PetNeedsController>();var paw=Find<GivePawActivity>();
        var canvas=view.GetComponent<Canvas>();var row=view.transform.Find("ShibiPanel");
        var icon=(RectTransform)row.Find("Activity-give-paw");var menu=icon.GetComponent<DwellSelector>();
        try
        {
            if(paw.IsActive)paw.Cancel();rest.Cancel();
            await Until(()=>pose.IsIdle&&!paw.IsActive,"initial stable Idle");
            input.Position=Outside;await Delay(.35f);await Until(()=>menu.IsArmed,"initial menu rearm");
            input.Position=Center((RectTransform)row.Find("Activity-rest"));
            await Until(()=>rest.State==RestActivityState.AwaitingSelection,"initial invitation");
            string pending=rest.AttemptId;
            input.Position=Center(icon);await Delay(2.1f);
            Check(!paw.IsActive&&needs.ActiveNeed==PetNeedType.Rest&&rest.AttemptId==pending&&menu.Progress==0,"Pending Rest balloon locks other icons without replacing attempt");
            rest.Cancel();input.Position=Outside;await Until(()=>menu.IsSelecting&&menu.IsArmed,"free menu rearm");
            Check(rest.Selector.DwellSeconds==2f&&view.MenuDwellSeconds==1.75f,"Default icon 1.75 s and halo 2 s independently configured");
            Check(progress.Model.Total==0&&progress.Model.Level==0,"Initial balance 0 and level 0");
            view.MenuDwellSeconds=.7f;await Delay(.1f);
            Check(menu.DwellSeconds==.7f&&rest.Selector.DwellSeconds==2f,"Changing icon duration preserves halo duration");
            rest.Selector.SetDwellSeconds(4.5f);
            Check(menu.DwellSeconds==.7f&&rest.Selector.DwellSeconds==4.5f,"Changing halo duration preserves icon duration");
            rest.Selector.SetDwellSeconds(2f);view.MenuDwellSeconds=1.75f;await Delay(.1f);
            Check(row.childCount==5,"Five approved activity icons retained");
            input.Position=Center(icon);await Until(()=>menu.Progress>.15f,"partial icon");
            Check(!paw.IsActive&&progress.Model.Total==0,"Brief icon hover grants no invitation or reward");
            input.Position=Outside;await Delay(.15f);Check(menu.Progress==0,"Leaving icon cancels dwell");
            input.Position=Center(icon);await Until(()=>menu.Progress>.15f,"partial icon before loss");
            input.Valid=false;await Delay(.15f);Check(menu.Progress==0&&!menu.IsArmed,"Icon input loss resets and disarms");
            input.Valid=true;await Delay(.4f);Check(menu.Progress==0,"Returning input inside icon requires exit");
            input.Position=Outside;await Until(()=>menu.IsArmed,"icon rearm");input.Position=Center(icon);
            await Until(()=>menu.Progress>.15f,"icon before pause");rest.Pause();await Delay(.2f);
            Check(menu.Progress==0&&!paw.IsActive,"Pause resets icon dwell");rest.Resume();await Delay(.3f);
            Check(menu.Progress==0,"Resume inside icon requires exit");
            input.Position=Outside;await Until(()=>menu.IsArmed,"icon rearm after pause");
            double started=Time.realtimeSinceStartupAsDouble;input.Position=Center(icon);
            await Until(()=>paw.IsActive,"icon request");double iconSeconds=Time.realtimeSinceStartupAsDouble-started;
            Check(iconSeconds>=1.75&&iconSeconds<2.25,"Icon requests without click after 1.75 s",new{iconSeconds});
            Check(progress.Model.Total==0&&needs.ActiveNeed==PetNeedType.GivePaw,"Icon only opens original pictogram and invitation");
            Check(rest.EventLog.Records.Last(e=>e.eventName=="request_presented").requestOrigin=="child_initiated","Request origin separate from synthetic input source");
            input.Position=Outside;await Until(()=>paw.Available&&rest.Selector.IsArmed,"paw halo");
            paw.ProjectArea(Camera.main,canvas.scaleFactor,out var center,out var radii);
            var joint=pose.Animator.GetComponentsInChildren<Transform>().First(t=>t.name=="LF_toes_jnt.109");
            var projected=Camera.main.WorldToScreenPoint(joint.position);
            Check(Mathf.Abs(center.y-projected.y-12*canvas.scaleFactor)<1,"Halo lowered from 32 to 12 reference pixels without moving rig",new{center=new[]{center.x,center.y},projected=new[]{projected.x,projected.y},radii=new[]{radii.x,radii.y}});
            var halo=view.transform.Find("GivePawHalo").GetComponent<Image>();float minScale=10,maxScale=0,minAlpha=1;
            double end=Time.realtimeSinceStartupAsDouble+2.8;
            while(Time.realtimeSinceStartupAsDouble<end)
            {minScale=Mathf.Min(minScale,halo.transform.localScale.x);maxScale=Mathf.Max(maxScale,halo.transform.localScale.x);minAlpha=Mathf.Min(minAlpha,halo.color.a);await Task.Delay(20);}
            paw.ProjectArea(Camera.main,canvas.scaleFactor,out _,out var afterRadii);
            Check(maxScale-minScale>.15f&&minAlpha>=.88f&&radii==afterRadii,"Local implosion remains visible with fixed accessible area",new{minScale,maxScale,minAlpha});
            input.Position=new Vector2(center.x/Screen.width,center.y/Screen.height);
            await Until(()=>rest.Selector.Progress>.18f,"partial halo");
            await Delay(1.2f);
            Check(pose.IsIdle&&progress.Model.Total==0,"Halo does not confirm at icon dwell duration");
            input.Valid=false;await Delay(.15f);Check(rest.Selector.Progress==0&&!rest.Selector.IsArmed,"Halo input loss resets and disarms");
            input.Valid=true;await Delay(.35f);Check(rest.Selector.Progress==0,"Halo validity restoration inside requires exit");
            input.Position=Outside;await Until(()=>rest.Selector.IsArmed,"halo rearm");
            input.Position=new Vector2(center.x/Screen.width,center.y/Screen.height);
            await Until(()=>rest.Selector.Progress>.15f,"halo partial before pause");paw.SetPaused(true);await Delay(.2f);
            Check(rest.Selector.Progress==0,"Paw pause clears halo progress");paw.SetPaused(false);await Delay(.25f);
            Check(rest.Selector.Progress==0,"Paw resume inside requires exit");
            input.Position=Outside;await Until(()=>rest.Selector.IsArmed,"halo rearm after pause");
            await Capture("GivePawInvitation");
            await Aim(input,rest.Selector,paw,canvas,()=>progress.Model.Total==5);
            var selected=rest.EventLog.Records.Last(e=>e.eventName=="selection_completed"&&e.activityId=="give-paw");
            Check(selected.selectionSeconds>=2f&&selected.selectionSeconds<2.3f,"Halo confirms after 2 seconds",new{selected.selectionSeconds});
            await Until(()=>view.ActiveTokens==5,"reward presentation begins");
            Check(progress.Model.Total==5&&view.ActiveTokens==5,"First Give Paw conclusion grants five animated paws");
            await Delay(.75f);await Capture("FiveRewardPaws");
            Check(!progress.Complete("give-paw",selected.attemptId),"Duplicate completion receipt rejected");
            input.Position=Center((RectTransform)row.Find("Activity-rest"));await Delay(2.7f);
            Check(needs.ActiveNeed!=PetNeedType.Rest,"Icon cannot interrupt the greeting");
            input.Position=Outside;await Until(()=>view.DisplayedPaws==5,"five token arrivals");
            Check(view.ArrivedTokens==5,"Five reward tokens reached badge");
            await Until(()=>!paw.IsActive&&pose.IsIdle,"paw stable idle");
            var pawEnd=rest.EventLog.Records.Last(e=>e.eventName=="activity_ended"&&e.activityId=="give-paw");
            Check(rest.FreeSecondsRemaining>6.8f,"Automatic interval begins only at stable Idle");
            rest.Pause();float remaining=rest.FreeSecondsRemaining;await Delay(.5f);
            Check(Mathf.Abs(rest.FreeSecondsRemaining-remaining)<.01f,"Pause freezes automatic seven-second interval");rest.Resume();
            var restIcon=(RectTransform)row.Find("Activity-rest");input.Position=Outside;await Delay(.15f);
            input.Position=Center(restIcon);await Until(()=>rest.State==RestActivityState.AwaitingSelection,"manual rest during cooldown");
            Check(rest.FreeSecondsRemaining>0&&pose.IsIdle,"Manual dwell request accepted during automatic cooldown");
            input.Position=Outside;await Until(()=>rest.Selector.IsArmed,"rest halo armed");
            await Aim(input,rest.Selector,Find<RestInteractionTarget>(),canvas,()=>rest.State==RestActivityState.Resting);
            Check(progress.Model.Total==10,"First Rest conclusion grants five paws");
            input.Position=Center(icon);await Delay(2.8f);Check(!paw.IsActive,"Icon cannot interrupt sleep");input.Position=Outside;
            await Until(()=>rest.State==RestActivityState.Awake,"natural rest exit",40);
            Check(view.EmittedSleepLetters==8&&pose.IsIdle,"Eight Z emissions and natural wake return to Idle");
            Check(!rest.EventLog.Records.Any(e=>e.eventName=="cancelled"&&e.attemptId==rest.AttemptId),"Natural waking is not cancellation");
            var restEnd=rest.EventLog.Records.Last(e=>e.eventName=="activity_ended"&&e.activityId=="rest");
            await Until(()=>paw.IsActive,"automatic invitation after cooldown",15);
            var next=rest.EventLog.Records.Last(e=>e.eventName=="request_presented");
            double automaticSeconds=next.monotonicSeconds-restEnd.monotonicSeconds;
            Check(automaticSeconds>=7&&automaticSeconds<7.5,"Automatic invitation waits seven seconds after full Idle",new{automaticSeconds});
            Check(next.requestOrigin=="automatic","Automatic request origin logged independently");
            await Aim(input,rest.Selector,paw,canvas,()=>progress.Model.Total==11);
            await Until(()=>view.ActiveTokens==1,"repeat reward presentation begins");
            Check(view.ActiveTokens==1,"Repeated activity grants and animates one paw");
            await Until(()=>!paw.IsActive&&view.DisplayedPaws==11,"repeat completes");
            Check(!Pending(row,"rest")&&!Pending(row,"give-paw")&&Pending(row,"play")&&Pending(row,"affection")&&Pending(row,"music"),"Only completed activity exclamations removed");
            // Placeholders cannot request or grant anything.
            foreach(string id in new[]{"music","play"})
            {input.Position=Center((RectTransform)row.Find("Activity-"+id));await Delay(2.7f);}
            Check(progress.Model.Total==11&&!paw.IsActive,"Unimplemented icons cannot complete activities or grant rewards");
            input.Position=Outside;await Capture("ActivitiesCompleted");
            File.WriteAllText(Folder+"/activity-events.json",rest.EventLog.ToJson());
            File.Copy(Folder+"/checks.json",Folder+"/activities.json",true);
            File.WriteAllText(Folder+"/status.txt","PASS activities");return new {passed=Checks.Count,iconSeconds,automaticSeconds};
        }
        catch(Exception e){File.WriteAllText(Folder+"/status.txt","FAIL "+e);File.WriteAllText(Folder+"/failure-state.json",JsonConvert.SerializeObject(new{state=rest.State.ToString(),active=needs.ActiveNeed?.ToString(),requested=needs.ThoughtBubble.IsRequested,opacity=needs.ThoughtBubble.Opacity,paw=paw.IsActive,menu=menu.IsSelecting,armed=menu.IsArmed,progress=menu.Progress,dt=Time.unscaledDeltaTime,frame=Time.frameCount},Formatting.Indented));throw;}
        finally{router.SetSource(null);}
    }
    public static async Task<object> GoalPresentation()
    {
        Start("goal-presentation");var progress=Find<ProgressionController>();var view=Find<RestInterfaceView>();
        var rest=Find<RestActivityController>();rest.Cancel();progress.ResetSession();
        try
        {
            for(int i=0;i<22;i++)progress.Complete("rest","goal-preview-"+i);
            // Exercise re-enable from committed progress, then a new animated reward beyond the goal.
            view.enabled=false;view.enabled=true;await Delay(.2f);
            var bar=Field<Image>(view,"barFill");var counter=Field<TMP_Text>(view,"counter");
            Check(progress.Model.Total==26&&progress.Model.Level==0&&bar.fillAmount==1&&!counter.enabled,
                "Re-enabled view shows full goal with mandatory activities pending");
            Check(bar.sprite!=null&&bar.sprite.texture.name=="Completed progress alpha","Completed bar uses neutral alpha copy, preserving source asset");
            Check(progress.Complete("rest","goal-preview-extra"),"New reward beyond goal accepted after re-enable");
            await Until(()=>view.DisplayedPaws==27,"extra goal reward arrives");
            Check(view.ArrivedTokens==1&&progress.Model.Level==0,"Additional reward arrives while level remains blocked");
            await Capture("AboveGoalPendingActivities");
            File.Copy(Folder+"/checks.json",Folder+"/goal-presentation.json",true);
            File.WriteAllText(Folder+"/status.txt","PASS goal-presentation");return new{passed=Checks.Count};
        }
        finally{progress.ResetSession();}
    }
    public static async Task<object> Progression()
    {
        Start("progression");var router=Find<PointerInputRouter>();router.SetSource(new Pointer());var progress=Find<ProgressionController>();var view=Find<RestInterfaceView>();
        var rest=Find<RestActivityController>();var paw=Find<GivePawActivity>();
        rest.Cancel();if(paw.IsActive)paw.Cancel();
        var original=Field<ActivityCatalog>(progress,"catalog");
        var counter=Field<TMP_Text>(view,"counter");var bar=Field<Image>(view,"barFill");var level=Field<TMP_Text>(view,"level");
        var synthetic=ScriptableObject.CreateInstance<ActivityCatalog>();
        synthetic.activities=new[]{"rest","play","affection","give-paw","music"}.Select(id=>new ActivityDefinition{id=id,mandatory=true,implemented=true}).ToArray();
        int unlocks=0;Action<string> onUnlock=id=>unlocks++;progress.AccessoryUnlocked+=onUnlock;
        try
        {
            // Scene catalog first: missing implementations can never unlock.
            progress.ResetSession();
            Check(!progress.Complete("music","unimplemented"),"Scene rejects completion of unimplemented Music");
            for(int i=0;i<22;i++)Check(progress.Complete("rest","rest-only-"+i),"Valid rest receipt "+i);
            await Until(()=>view.DisplayedPaws==26,"uncapped rewards above 25",100);
            Check(progress.Model.Total==26&&progress.Model.Level==0&&unlocks==0,"26 paws with mandatory activities pending keeps level 0");
            Check(bar.fillAmount==1&&!counter.enabled&&bar.color.g>bar.color.r&&bar.color.g>bar.color.b,"At 25+ bar is full soft green and numeric counter hidden",new{bar.fillAmount,color=new[]{bar.color.r,bar.color.g,bar.color.b,bar.color.a},counter.enabled});
            int arrivals=view.ArrivedTokens;Check(progress.Complete("rest","above-goal"),"Reward remains accepted beyond 25");
            await Until(()=>view.DisplayedPaws==27,"above goal token");
            Check(view.ArrivedTokens==arrivals+1&&bar.fillAmount==1&&!counter.enabled&&level.text=="0","Extra paw animates and internal total grows with goal display unchanged");
            await Capture("AboveGoalPendingActivities");
            // A temporary in-memory catalog exercises the future all-five gate, without implementing activities or modifying scene assets.
            progress.Configure(synthetic);progress.ResetSession();
            foreach(string id in new[]{"rest","play","affection","give-paw"})Check(progress.Complete(id,"first-"+id),"First synthetic "+id+" +5");
            Check(progress.Model.Total==20&&progress.Model.Level==0,"Four first completions total 20 and do not unlock");
            for(int i=0;i<6;i++)progress.Complete("rest","repeat-"+i);
            Check(progress.Model.Total==26&&progress.Model.Level==0&&unlocks==0,"Even all implemented, 26 with Music pending does not unlock");
            await Until(()=>view.DisplayedPaws==26,"synthetic pending display",60);
            var row=view.transform.Find("ShibiPanel");Check(Pending(row,"music"),"Pending mandatory exclamation retained at 26");
            Check(progress.Complete("music","last-mandatory"),"Last mandatory first completion accepted");
            Check(progress.Model.Total==31&&progress.Model.Level==1&&unlocks==1,"Last mandatory unlocks level and accessory exactly once above threshold");
            Check(!progress.Complete("music","last-mandatory"),"Duplicate final receipt rejected");
            progress.Complete("music","valid-repeat");
            await Until(()=>view.DisplayedPaws==32,"post unlock display");
            Check(unlocks==1&&level.text=="1"&&view.ArrivedTokens==32,"Post unlock reward still animates without duplicate unlock");
            progress.ResetSession();await Delay(.15f);
            Check(counter.enabled&&bar.fillAmount==0&&view.DisplayedPaws==0,"Reset restores numeric counter and empty original bar");
            foreach(var item in synthetic.activities)progress.Complete(item.id,"exact-"+item.id);
            Check(progress.Model.Total==25&&progress.Model.Level==1&&unlocks==2,"Five first completions unlock exactly at 25 in a new session");
            await Until(()=>view.DisplayedPaws==25,"exact goal display",45);
            await Capture("AllFiveSyntheticGate");
            File.Copy(Folder+"/checks.json",Folder+"/progression.json",true);File.WriteAllText(Folder+"/status.txt","PASS progression");return new{passed=Checks.Count,unlocks};
        }
        catch(Exception e)
        {
            var state=new {total=progress.Model.Total,view.DisplayedPaws,view.ActiveTokens,view.ArrivedTokens,
                paused=(bool)typeof(RestInterfaceView).GetField("paused",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(view),
                delta=Time.unscaledDeltaTime,frame=Time.frameCount};
            File.WriteAllText(Folder+"/progression-failure.json",JsonConvert.SerializeObject(state,Formatting.Indented));
            File.WriteAllText(Folder+"/status.txt","FAIL "+e);throw;
        }
        finally{router.SetSource(null);progress.AccessoryUnlocked-=onUnlock;progress.Configure(original);progress.ResetSession();UnityEngine.Object.Destroy(synthetic);}
    }
}
