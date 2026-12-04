using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEditor;
using UnityEngine.SceneManagement;
using Petble.Interaction;
using Petble.Communication;
using Newtonsoft.Json;
public static class ValidateBallInteraction
{
    const string Folder="Artifacts/BallInteraction";
    const BindingFlags Flags=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
    static BallActivityController Activity=>UnityEngine.Object.FindAnyObjectByType<BallActivityController>();
    static BallInteractionTarget Target=>UnityEngine.Object.FindAnyObjectByType<BallInteractionTarget>();
    static Animator Dog=>GameObject.Find("baby").GetComponent<Animator>();
    static List<object> checks;
    static int continuityRetries;
    sealed class TestPointer:IInteractionPointerSource
    {
        public Vector2 point=new Vector2(.05f,.05f);
        public bool valid=true;
        public double age;
        public string source="synthetic-pointer";
        public PointerSample ReadSample()=>new PointerSample(point,Time.realtimeSinceStartupAsDouble-age,valid,PointerDataKind.SyntheticTest,source);
    }
    static async Task Wait(float seconds)
    {double end=EditorApplication.timeSinceStartup+seconds;while(EditorApplication.timeSinceStartup<end)await Task.Delay(20);}
    static async Task Until(Func<bool> condition,float seconds=15)
    {double end=EditorApplication.timeSinceStartup+seconds;while(!condition()&&EditorApplication.timeSinceStartup<end){if(!Application.isPlaying)throw new Exception("Play Mode exited during validation.");await Task.Delay(20);}if(!condition())throw new Exception("Timed out awaiting expected Player state: "+Activity.State);}
    static void Check(string name,bool passed,object detail=null)
    {
        checks.Add(new{name,passed,detail});
        File.WriteAllText(Folder+"/tests.json",JsonConvert.SerializeObject(new{checks},Formatting.Indented));
        if(!passed)throw new Exception("Failed: "+name);
    }
    static Vector2 BallPoint()
    {Vector3 point=Camera.main.WorldToScreenPoint(Target.Visual.position);return new Vector2(point.x/Screen.width,point.y/Screen.height);}
    static int Selections(string id)=>Activity.EventLog.Records.Count(e=>e.attemptId==id&&e.eventName=="selection_completed");
    static async Task AwaitRequest()=>await Until(()=>Activity.State==BallActivityState.AwaitingSelection);
    static async Task Arm(TestPointer pointer)
    {pointer.point=new Vector2(.05f,.05f);await Until(()=>Activity.Selector.IsArmed);pointer.point=BallPoint();}
    static async Task Capture(string name)
    {
        string file=Folder+"/"+name+".png";if(File.Exists(file))File.Delete(file);
        ScreenCapture.CaptureScreenshot(file);await Until(()=>File.Exists(file));await Wait(.1f);
    }

    static async Task HoverUntil(TestPointer pointer,Func<bool> reached,float seconds=45)
    {
        double end=EditorApplication.timeSinceStartup+seconds;
        while(!reached())
        {
            if(!Application.isPlaying || EditorApplication.timeSinceStartup>end)throw new Exception("No continuous valid dwell was observed.");
            // Re-enter after an Editor stall exactly as a user must; never bypass the production latch.
            if(!Activity.Selector.IsArmed){continuityRetries++;await Arm(pointer);}
            await Task.Delay(20);
        }
    }
    public static async Task<string> Run()
    {
        if(!Application.isPlaying)throw new Exception("Enter Play Mode.");
        Directory.CreateDirectory(Folder);checks=new List<object>();continuityRetries=0;
        int first=Time.frameCount;await Wait(.3f);Check("Player frames advance",Time.frameCount>first,new{first,last=Time.frameCount});
        var activity=Activity;var selector=activity.Selector;var pointer=new TestPointer();selector.SetPointerSource(pointer);activity.Restart();
        await AwaitRequest();
        string attempt=activity.AttemptId;
        Check("Request starts Play and circular target",UnityEngine.Object.FindAnyObjectByType<PetNeedsController>().ActiveNeed==PetNeedType.Play);
        await Capture("request");
        await Wait(1.1f);Check("No response does not complete or time out",activity.State==BallActivityState.AwaitingSelection&&Selections(attempt)==0);
        pointer.point=BallPoint();activity.Restart();attempt=activity.AttemptId;await AwaitRequest();await Wait(1.2f);
        Check("Pointer already over target cannot auto-select",Selections(attempt)==0&&selector.Progress==0);
        await Arm(pointer);await HoverUntil(pointer,()=>selector.Progress>.2f);
        Check("Dwell shows partial progress",selector.Progress>.1f&&selector.Progress<.9f,new{selector.Progress});
        await Capture("dwell-progress");
        pointer.point=new Vector2(.05f,.05f);await Wait(.15f);
        Check("Leaving resets partial selection",selector.Progress==0&&Selections(attempt)==0);
        Check("Exit records technical dwell duration",activity.EventLog.Records.Any(e=>e.attemptId==attempt&&e.eventName=="target_exited"&&e.selectionSeconds>0));
        pointer.point=BallPoint();await Wait(.35f);pointer.valid=false;await Wait(.15f);
        Check("Invalid input resets progress",selector.Progress==0&&Selections(attempt)==0);
        pointer.valid=true;await Wait(1.1f);Check("Reacquisition requires a valid exit",Selections(attempt)==0&&selector.Progress==0);
        await Arm(pointer);await Wait(.3f);pointer.age=1;await Wait(.15f);
        Check("Stale input is not interpreted as movement failure",selector.Progress==0&&Selections(attempt)==0);
        pointer.age=0;await Arm(pointer);await Wait(.35f);activity.Pause();
        await Capture("paused");await Wait(.4f);
        Check("Pause prevents selection",activity.State==BallActivityState.Paused&&Selections(attempt)==0&&Dog.speed==0);
        activity.Resume();await Wait(1.1f);
        Check("Resume requires leave and re-enter",Selections(attempt)==0&&selector.Progress==0);
        await Arm(pointer);await HoverUntil(pointer,()=>activity.State==BallActivityState.Reacting);
        Check("Dwell completes once and hides request",Selections(attempt)==1&&UnityEngine.Object.FindAnyObjectByType<PetNeedsController>().ActiveNeed==null);
        await Wait(.8f);await Capture("reaction");
        Check("Existing GivePaw action is used",Dog.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.GivePaw.Hold")||Dog.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.GivePaw.Enter"));
        activity.Pause();float animationTime=Dog.GetCurrentAnimatorStateInfo(0).normalizedTime;await Wait(.4f);
        Check("Pause freezes the owned animation",Mathf.Abs(Dog.GetCurrentAnimatorStateInfo(0).normalizedTime-animationTime)<.001f);
        activity.Resume();await Until(()=>activity.State==BallActivityState.Completed,12);
        await Capture("completed");
        Check("Reaction returns naturally to Idle",Dog.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.Idle")&&!Dog.IsInTransition(0));
        await Wait(1.2f);Check("Holding pointer after completion cannot duplicate selection",Selections(attempt)==1);
        var completed=activity.EventLog.Records.Single(e=>e.attemptId==attempt&&e.eventName=="selection_completed");
        Check("Selection duration and simulation are explicit",completed.selectionDurationAvailable&&completed.selectionSeconds>=1&&completed.simulated&&completed.dataKind=="SyntheticTest",new{completed.selectionSeconds,completed.source});
        string old=attempt;activity.Restart();attempt=activity.AttemptId;await AwaitRequest();await Wait(1.1f);
        Check("Restart creates independent attempt and rearms safely",attempt!=old&&Selections(attempt)==0);
        activity.Cancel();activity.Cancel();
        Check("Cancellation is idempotent",activity.State==BallActivityState.Cancelled&&activity.EventLog.Records.Count(e=>e.attemptId==attempt&&e.eventName=="cancelled")==1);
        activity.Restart();activity.Pause();await Wait(.35f);
        Check("Preparation supports pause",activity.State==BallActivityState.Paused);
        activity.Resume();await AwaitRequest();
        Target.enabled=false;pointer.point=BallPoint();await Wait(1.1f);
        Check("Unavailable target cannot be selected",Selections(activity.AttemptId)==0&&selector.Progress==0);
        Target.enabled=true;
        var alternate=new TestPointer{source="alternate-synthetic"};selector.SetPointerSource(alternate);activity.Restart();await AwaitRequest();attempt=activity.AttemptId;
        await Arm(alternate);await HoverUntil(alternate,()=>activity.State==BallActivityState.Reacting);
        Check("Input substitution preserves activity rules",Selections(attempt)==1&&activity.EventLog.Records.Any(e=>e.attemptId==attempt&&e.eventName=="selection_completed"&&e.source=="alternate-synthetic"));
        activity.Cancel();await Until(()=>Dog.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.Idle")&&!Dog.IsInTransition(0),12);
        Check("Cancel lets an entered body action finish without a queued repeat",!UnityEngine.Object.FindAnyObjectByType<ShibiReactionController>().IsBusy);
        var serialized=new SerializedObject(activity);serialized.FindProperty("animator").objectReferenceValue=null;serialized.ApplyModifiedPropertiesWithoutUndo();
        activity.Restart();Check("Missing required animator fails safely",activity.State==BallActivityState.Unavailable);
        serialized.Update();serialized.FindProperty("animator").objectReferenceValue=Dog;serialized.ApplyModifiedPropertiesWithoutUndo();
        activity.Restart();await AwaitRequest();activity.Pause();activity.enabled=false;await Wait(.35f);
        Check("Disable cancels and restores animator speed",activity.State==BallActivityState.Cancelled&&Dog.speed==1&&UnityEngine.Object.FindAnyObjectByType<PetNeedsController>().ActiveNeed==null);
        activity.enabled=true;selector.SetPointerSource(pointer);activity.Restart();await AwaitRequest();
        Check("Re-enable and explicit restart recover",activity.State==BallActivityState.AwaitingSelection);
        Check("No clinical data or tracked motor source was produced",activity.EventLog.Records.All(e=>e.simulated&&e.dataKind!="TrackedMotor"));
        File.WriteAllText(Folder+"/events-synthetic.json",activity.EventLog.ToJson());
        var result=new{passed=checks.Count,continuityRetries,firstFrame=first,lastFrame=Time.frameCount,checks};
        string json=JsonConvert.SerializeObject(result,Formatting.Indented);File.WriteAllText(Folder+"/tests.json",json);return json;
    }
    public static async Task<string> CaptureResolutions()
    {
        if(!Application.isPlaying)throw new Exception("Enter Play Mode.");
        var reports=new List<object>();var pointer=new TestPointer();Activity.Selector.SetPointerSource(pointer);
        foreach(var size in new[]{new Vector2Int(1920,1080),new Vector2Int(1280,720),new Vector2Int(800,600),new Vector2Int(720,1280)})
        {
            SetResolution(size.x,size.y);await Until(()=>Screen.width==size.x&&Screen.height==size.y);Activity.Restart();await AwaitRequest();await Wait(.3f);
            bool targetFits=Target.Project(Camera.main,UnityEngine.Object.FindAnyObjectByType<PetNeedsController>().GetComponent<Canvas>().scaleFactor,out Vector2 point,out float radius);
            var bubble=UnityEngine.Object.FindAnyObjectByType<ThoughtBubbleController>();
            var corners=new Vector3[4];bubble.BubbleRect.GetWorldCorners(corners);
            bool bubbleFits=corners.All(v=>Screen.safeArea.Contains(new Vector2(v.x,v.y)));
            var report=new{width=Screen.width,height=Screen.height,targetFits,bubbleFits,center=point.ToString("R"),radius,visible=bubble.IsVisible};
            reports.Add(report);if(!targetFits||!bubbleFits||!bubble.IsVisible)throw new Exception(JsonConvert.SerializeObject(report));
            await Capture("play-"+size.x+"x"+size.y);
        }
        string json=JsonConvert.SerializeObject(new{resolutions=reports},Formatting.Indented);File.WriteAllText(Folder+"/resolutions.json",json);return json;
    }

    public static async Task<string> ManualMouse()
    {
        if(!Application.isPlaying)throw new Exception("Enter Play Mode.");
        var input=UnityEngine.Object.FindAnyObjectByType<MousePointerInput>();
        Activity.Selector.SetPointerSource(input);Activity.Restart();await AwaitRequest();
        string attempt=Activity.AttemptId;
        await Until(()=>Activity.State==BallActivityState.Reacting,180);
        await Capture("mouse-selected");
        await Until(()=>Activity.State==BallActivityState.Completed,20);
        await Capture("mouse-completed");
        var events=Activity.EventLog.Records.Where(e=>e.attemptId==attempt).ToArray();
        bool passed=events.Count(e=>e.eventName=="selection_completed")==1&&events.All(e=>e.simulated&&e.dataKind=="MouseSimulation");
        string json=JsonConvert.SerializeObject(new{passed,method="Physical mouse in Game View through production MousePointerInput; no click required",events},Formatting.Indented);
        File.WriteAllText(Folder+"/mouse-adapter.json",json);if(!passed)throw new Exception("Manual mouse validation failed.");return json;
    }
    public static string Cleanup() { Activity.Cancel();Activity.Selector.SetPointerSource(UnityEngine.Object.FindAnyObjectByType<MousePointerInput>());return "Restored production mouse input"; }
    public static string Assets()
    {
        if(Application.isPlaying||EditorApplication.isPlayingOrWillChangePlaymode)throw new Exception("Exit Play Mode.");
        var before=JsonConvert.DeserializeObject<Dictionary<string,string>>(File.ReadAllText(Folder+"/build-transforms-before.json"));
        var after=new Dictionary<string,string>();
        foreach(var root in SceneManager.GetActiveScene().GetRootGameObjects())
        foreach(var t in root.GetComponentsInChildren<Transform>(true))
            after["/"+root.name+"/"+AnimationUtility.CalculateTransformPath(t,root.transform)]=t.localPosition.ToString("R")+"|"+t.localRotation.ToString("R")+"|"+t.localScale.ToString("R");
        var allChanged=before.Keys.Where(k=>!after.ContainsKey(k)||after[k]!=before[k]).ToArray();
        var driven=allChanged.Where(k=>k=="/ShibiCommunication/").ToArray();
        var changed=allChanged.Except(driven).ToArray();
        bool missing=SceneManager.GetActiveScene().GetRootGameObjects().Any(g=>g.GetComponentsInChildren<Transform>(true).Any(t=>GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject)>0));
        var report=new{originalTransforms=before.Count,fixedTransformsCompared=before.Count-driven.Length,drivenCanvasChanges=driven,changedTransforms=changed,missingScripts=missing,sceneSaved=!SceneManager.GetActiveScene().isDirty,
            ballPrefab=PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(Target.gameObject),
            controller=AssetDatabase.GetAssetPath(Dog.runtimeAnimatorController)};
        string json=JsonConvert.SerializeObject(report,Formatting.Indented);File.WriteAllText(Folder+"/assets.json",json);
        if(changed.Length>0||missing||SceneManager.GetActiveScene().isDirty)throw new Exception(json);return json;
    }
    public static string HD()=>SetResolution(1280,720);
    public static string SetResolution(int width,int height)
    {
        Type gv=typeof(Editor).Assembly.GetType("UnityEditor.GameView");
        var window=EditorWindow.GetWindow(gv);
        var selected=gv.GetProperty("selectedSizeIndex",Flags);
        if(!SessionState.GetBool("Petble.Ball.sizeSaved",false))
        {SessionState.SetInt("Petble.Ball.originalSize",(int)selected.GetValue(window));SessionState.SetBool("Petble.Ball.sizeSaved",true);}
        var sizesType=typeof(Editor).Assembly.GetType("UnityEditor.GameViewSizes");
        var singleton=typeof(ScriptableSingleton<>).MakeGenericType(sizesType);
        object sizes=singleton.GetProperty("instance",BindingFlags.Public|BindingFlags.Static).GetValue(null);
        Type groupType=typeof(Editor).Assembly.GetType("UnityEditor.GameViewSizeGroupType");
        object group=sizesType.GetMethod("GetGroup").Invoke(sizes,new[]{Enum.Parse(groupType,"Standalone")});
        int builtin=(int)group.GetType().GetMethod("GetBuiltinCount").Invoke(group,null);
        int custom=(int)group.GetType().GetMethod("GetCustomCount").Invoke(group,null);
        string label="Petble Ball QA "+width+"x"+height;
        int index=-1;
        for(int i=0;i<builtin+custom;i++)
        {
            var size=group.GetType().GetMethod("GetGameViewSize").Invoke(group,new object[]{i});
            if((string)size.GetType().GetProperty("baseText",Flags).GetValue(size)==label){index=i;break;}
        }
        if(index<0)
        {
            Type sizeType=typeof(Editor).Assembly.GetType("UnityEditor.GameViewSize");
            Type kind=typeof(Editor).Assembly.GetType("UnityEditor.GameViewSizeType");
            var ctor=sizeType.GetConstructor(Flags,null,new[]{kind,typeof(int),typeof(int),typeof(string)},null);
            object size=ctor.Invoke(new[]{Enum.Parse(kind,"FixedResolution"),(object)width,height,label});
            group.GetType().GetMethod("AddCustomSize").Invoke(group,new[]{size});
            index=builtin+custom;
        }
        selected.SetValue(window,index);
        window.Repaint();
        return "Selected fixed resolution "+width+"x"+height;
    }
    public static string RestoreResolution()
    {
        Type gv=typeof(Editor).Assembly.GetType("UnityEditor.GameView");
        var window=EditorWindow.GetWindow(gv);
        if(SessionState.GetBool("Petble.Ball.sizeSaved",false))
        {gv.GetProperty("selectedSizeIndex",Flags).SetValue(window,SessionState.GetInt("Petble.Ball.originalSize",0));SessionState.SetBool("Petble.Ball.sizeSaved",false);}
        var sizesType=typeof(Editor).Assembly.GetType("UnityEditor.GameViewSizes");
        var singleton=typeof(ScriptableSingleton<>).MakeGenericType(sizesType);
        var sizes=singleton.GetProperty("instance",BindingFlags.Public|BindingFlags.Static).GetValue(null);
        Type groupType=typeof(Editor).Assembly.GetType("UnityEditor.GameViewSizeGroupType");
        var group=sizesType.GetMethod("GetGroup").Invoke(sizes,new[]{Enum.Parse(groupType,"Standalone")});
        int builtin=(int)group.GetType().GetMethod("GetBuiltinCount").Invoke(group,null);
        int custom=(int)group.GetType().GetMethod("GetCustomCount").Invoke(group,null);
        for(int i=custom-1;i>=0;i--)
        {
            var size=group.GetType().GetMethod("GetGameViewSize").Invoke(group,new object[]{builtin+i});
            if(((string)size.GetType().GetProperty("baseText",Flags).GetValue(size)).StartsWith("Petble Ball QA "))
                group.GetType().GetMethod("RemoveCustomSize").Invoke(group,new object[]{builtin+i});
        }
        window.Repaint();return "Restored Game View; remaining custom sizes: "+group.GetType().GetMethod("GetCustomCount").Invoke(group,null);
    }
}
