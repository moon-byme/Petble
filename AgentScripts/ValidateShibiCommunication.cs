using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEngine.SceneManagement;
using Petble.Communication;
using Newtonsoft.Json;

public static class ValidateShibiCommunication
{
    const BindingFlags Flags=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
    const string Folder="Artifacts/ThoughtBubbles";
    static List<object> checks;
    static ThoughtBubbleController Bubble => UnityEngine.Object.FindAnyObjectByType<ThoughtBubbleController>();
    static PetNeedsController Needs => UnityEngine.Object.FindAnyObjectByType<PetNeedsController>();
    static Animator Dog => GameObject.Find("baby").GetComponent<Animator>();
    static void Check(string name,bool passed,object detail=null)
    {
        checks.Add(new {name,passed,detail});
        File.WriteAllText(Folder+"/playmode.json",JsonConvert.SerializeObject(new {checks},Formatting.Indented));
        if(!passed)throw new Exception("Failed: "+name);
    }
    static async Task Wait(float seconds)
    {
        double end=EditorApplication.timeSinceStartup+seconds;
        while(EditorApplication.timeSinceStartup<end)await Task.Delay(30);
    }
    static async Task Until(Func<bool> condition,float timeout=10)
    {
        double end=EditorApplication.timeSinceStartup+timeout;
        while(!condition()&&EditorApplication.timeSinceStartup<end)await Task.Delay(30);
        if(!condition())throw new TimeoutException("Player did not reach expected condition.");
    }

    public static string Assets()
    {
        if(Application.isPlaying)throw new Exception("Exit Play Mode before preservation audit.");
        var before=JsonConvert.DeserializeObject<Dictionary<string,string>>(File.ReadAllText(Folder+"/transforms-before.json"));
        var after=new Dictionary<string,string>();
        foreach(var root in SceneManager.GetActiveScene().GetRootGameObjects())
        foreach(var t in root.GetComponentsInChildren<Transform>(true))
            after["/"+root.name+"/"+AnimationUtility.CalculateTransformPath(t,root.transform)]=t.localPosition.ToString("R")+"|"+t.localRotation.ToString("R")+"|"+t.localScale.ToString("R");
        var changed=before.Where(pair=>!after.ContainsKey(pair.Key)||after[pair.Key]!=pair.Value).Select(pair=>pair.Key).ToArray();
        var b=Bubble;var n=Needs;
        var canvas=n.GetComponent<Canvas>();var scaler=n.GetComponent<CanvasScaler>();
        bool references=b!=null&&b.FollowTarget!=null&&b.WorldCamera==Camera.main&&n.ThoughtBubble==b&&n.PlayPictogram!=null;
        bool missing=SceneManager.GetActiveScene().GetRootGameObjects().Any(root=>root.GetComponentsInChildren<Transform>(true).Any(t=>GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject)>0));
        var report=new{existingTransforms=before.Count,changedTransforms=changed,validReferences=references,missingScripts=missing,
            canvas=canvas.renderMode.ToString(),referenceResolution=scaler.referenceResolution.ToString(),sceneSaved=!SceneManager.GetActiveScene().isDirty,
            originalController=AssetDatabase.GetAssetPath(Dog.runtimeAnimatorController),rootMotion=Dog.applyRootMotion,
            prefab=PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(b.gameObject)};
        string json=JsonConvert.SerializeObject(report,Formatting.Indented);
        File.WriteAllText(Folder+"/assets.json",json);
        if(changed.Length>0||!references||missing||SceneManager.GetActiveScene().isDirty)throw new Exception("Preservation audit failed: "+json);
        return json;
    }
    public static string Landscape()=>SetResolution(1920,1080);
    public static string HD()=>SetResolution(1280,720);
    public static string Classic()=>SetResolution(1024,768);
    public static string Small()=>SetResolution(800,600);
    public static string Portrait()=>SetResolution(720,1280);
    public static string SetResolution(int width,int height)
    {
        Type gv=typeof(Editor).Assembly.GetType("UnityEditor.GameView");
        var window=EditorWindow.GetWindow(gv);
        var selected=gv.GetProperty("selectedSizeIndex",Flags);
        if(!SessionState.GetBool("Petble.UI.sizeSaved",false))
        {SessionState.SetInt("Petble.UI.originalSize",(int)selected.GetValue(window));SessionState.SetBool("Petble.UI.sizeSaved",true);}
        var sizesType=typeof(Editor).Assembly.GetType("UnityEditor.GameViewSizes");
        var singleton=typeof(ScriptableSingleton<>).MakeGenericType(sizesType);
        object sizes=singleton.GetProperty("instance",BindingFlags.Public|BindingFlags.Static).GetValue(null);
        Type groupType=typeof(Editor).Assembly.GetType("UnityEditor.GameViewSizeGroupType");
        object group=sizesType.GetMethod("GetGroup").Invoke(sizes,new[]{Enum.Parse(groupType,"Standalone")});
        int builtin=(int)group.GetType().GetMethod("GetBuiltinCount").Invoke(group,null);
        int custom=(int)group.GetType().GetMethod("GetCustomCount").Invoke(group,null);
        string label="Petble UI QA "+width+"x"+height;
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
        if(SessionState.GetBool("Petble.UI.sizeSaved",false))
        {gv.GetProperty("selectedSizeIndex",Flags).SetValue(window,SessionState.GetInt("Petble.UI.originalSize",0));SessionState.SetBool("Petble.UI.sizeSaved",false);}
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
            if(((string)size.GetType().GetProperty("baseText",Flags).GetValue(size)).StartsWith("Petble UI QA "))
                group.GetType().GetMethod("RemoveCustomSize").Invoke(group,new object[]{builtin+i});
        }
        window.Repaint();return "Restored Game View; remaining custom sizes: "+group.GetType().GetMethod("GetCustomCount").Invoke(group,null);
    }
    public static string Layout()
    {
        Canvas.ForceUpdateCanvases();
        var b=Bubble;var corners=new Vector3[4];b.BubbleRect.GetWorldCorners(corners);
        var safe=Screen.safeArea;
        bool inside=corners.All(p=>p.x>=safe.xMin-.5f&&p.x<=safe.xMax+.5f&&p.y>=safe.yMin-.5f&&p.y<=safe.yMax+.5f);
        var picture=b.BubbleRect.Find("Pictogram") as RectTransform;
        var pc=new Vector3[4];picture.GetWorldCorners(pc);
        var report=new {width=Screen.width,height=Screen.height,frame=Time.frameCount,inside,
            visible=b.IsVisible,opacity=b.Opacity,image=b.CurrentImage.name,
            cloudWidth=corners[2].x-corners[0].x,cloudHeight=corners[2].y-corners[0].y,
            iconWidth=pc[2].x-pc[0].x,head=b.WorldCamera.WorldToScreenPoint(b.FollowTarget.position).ToString("R"),
            cloudCenter=b.BubbleRect.position.ToString("R"),state=Needs.State.ToString()};
        string json=JsonConvert.SerializeObject(report,Formatting.Indented);
        File.WriteAllText(Folder+"/layout-"+Screen.width+"x"+Screen.height+".json",json);
        if(!inside||!b.IsVisible)throw new Exception("Visible cloud outside safe screen.");
        return json;
    }

    public static async Task<string> CapturePass()
    {
        if(!Application.isPlaying)throw new Exception("Enter Play Mode.");
        var reports=new List<object>();
        foreach(var size in new[]{new Vector2Int(1920,1080),new Vector2Int(1280,720),new Vector2Int(1024,768),new Vector2Int(800,600),new Vector2Int(720,1280)})
        {
            SetResolution(size.x,size.y);
            await Until(()=>Screen.width==size.x&&Screen.height==size.y);
            await Wait(.6f);
            reports.Add(JsonConvert.DeserializeObject(Layout()));
            await Capture("play-"+size.x+"x"+size.y);
        }
        SetResolution(1280,720);await Until(()=>Screen.width==1280&&Screen.height==720);await Wait(.4f);
        Dog.SetInteger("RestMode",1);Dog.Play("Base Layer.RestSide.Rest",0,.3f);Dog.Update(0);
        await Wait(.5f);Layout();await Capture("rest-tracking");
        Dog.SetInteger("RestMode",0);Dog.Play("Base Layer.Idle",0,0);Dog.Update(0);await Wait(.4f);
        Bubble.ReplaceImage(AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/Shibi/Art/BallAlternate.png"));
        await Until(()=>Bubble.CurrentImage.name=="BallAlternate"&&Bubble.Opacity>.999f);
        await Capture("replacement");
        Needs.ClearNeed();await Until(()=>!Bubble.IsVisible);await Capture("hidden");
        Needs.TryRequestPlay();await Until(()=>Bubble.Opacity>.999f);
        await Capture("review-2-final");
        var json=JsonConvert.SerializeObject(new{resolutions=reports},Formatting.Indented);
        File.WriteAllText(Folder+"/resolutions.json",json);return json;
    }
    static async Task Capture(string name)
    {
        string path=Folder+"/"+name+".png";
        if(File.Exists(path))File.Delete(path);
        ScreenCapture.CaptureScreenshot(path);
        await Until(()=>File.Exists(path));
        await Wait(.2f);
    }
    public static async Task<string> PlayMode()
    {
        if(!Application.isPlaying)throw new Exception("Enter Play Mode first.");
        checks=new List<object>();
        var b=Bubble;var n=Needs;var a=Dog;
        int first=Time.frameCount;await Wait(.4f);
        Check("Real Player frames advance",Time.frameCount>first,new{first,last=Time.frameCount});
        await Until(()=>n.ActiveNeed==PetNeedType.Play&&b.Opacity>.999f);
        Check("Automatic single Play request in Idle",n.IsBodyIdle&&b.IsVisible&&a.GetBool("TailWag"));
        Check("No simultaneous or unsupported needs",!n.TryRequestPlay()&&Enum.GetValues(typeof(PetNeedType)).Cast<PetNeedType>().Where(x=>x!=PetNeedType.Play).All(x=>!n.TryRequest(x)));
        Check("Decorative UI does not intercept input",!b.GetComponent<CanvasGroup>().blocksRaycasts&&
            !n.GetComponentsInChildren<Graphic>(true).Any(g=>g.raycastTarget)&&n.GetComponent<GraphicRaycaster>()==null);
        n.ClearNeed();await Until(()=>!b.IsVisible);
        Check("Clear fades and releases owned tail",n.ActiveNeed==null&&!a.GetBool("TailWag"));
        var alt=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/Shibi/Art/BallAlternate.png");
        Check("Show configured image",b.Show(null,0));await Until(()=>b.Opacity>.999f);
        Check("Replace sprite",b.ReplaceImage(alt));await Until(()=>b.CurrentImage==alt&&b.Opacity>.999f);
        Check("Reject null replacement",!b.ReplaceImage(null));
        b.Hide();await Until(()=>!b.IsVisible);
        Check("Hide replacement",!b.IsRequested&&!b.IsVisible);
        b.Show(null,.8f);await Until(()=>b.Opacity>.999f);
        n.SetPaused(true);float remaining=b.RemainingDuration;await Wait(.5f);
        Check("Pause freezes presentation lifetime",Mathf.Abs(b.RemainingDuration-remaining)<.03f);
        n.SetPaused(false);await Until(()=>!b.IsRequested&&b.Opacity<.001f);
        Check("Finite duration expires",!b.IsVisible);
        Check("Request after clear",n.TryRequestPlay());await Until(()=>b.Opacity>.999f);
        n.SetPaused(true);await Wait(.15f);
        Check("Pause releases owned tail",!a.GetBool("TailWag"));
        n.SetPaused(false);await Wait(.15f);
        Check("Resume restores reinforcement",a.GetBool("TailWag"));
        n.ClearNeed(true);
        a.SetBool("TailWag",true);
        Check("Request with existing tail",n.TryRequestPlay());n.ClearNeed(true);
        Check("Does not cancel external tail",a.GetBool("TailWag"));a.SetBool("TailWag",false);
        // Sample the existing real Animator states. No asset or model transform is authored here.
        var poses=new[]{("Base Layer.RestSide.Rest",1),("Base Layer.RestBelly.Rest",2),
            ("Base Layer.Roll.Roll",0),("Base Layer.GivePaw.Hold",0),("Base Layer.LookAround",0)};
        foreach(var pose in poses)
        {
            a.SetInteger("RestMode",pose.Item2);a.Play(pose.Item1,0,.3f);a.Update(0);await Wait(.25f);
            int state=a.GetCurrentAnimatorStateInfo(0).fullPathHash;
            Check("Reject busy without queue: "+pose.Item1,!n.TryRequestPlay()&&n.ActiveNeed==null);
            Check("Direct bubble on animated head: "+pose.Item1,b.Show());await Wait(.5f);
            Check("Screen bounds: "+pose.Item1,(bool)JsonConvert.DeserializeObject<Newtonsoft.Json.Linq.JObject>(Layout())["inside"]);
            Check("Body state not interrupted: "+pose.Item1,a.GetCurrentAnimatorStateInfo(0).fullPathHash==state);
            b.Hide(true);
        }
        a.SetInteger("RestMode",0);a.Play("Base Layer.Idle",0,0);a.Update(0);await Wait(.3f);
        Check("Busy requests were not queued",n.ActiveNeed==null&&!b.IsRequested);
        Check("Active Play before external body action",n.TryRequestPlay());
        a.SetTrigger("LookAround");await Until(()=>!n.IsBodyIdle);await Wait(.2f);
        Check("Reinforcement yields to body action",!a.GetBool("TailWag")&&n.ActiveNeed==PetNeedType.Play);
        a.ResetTrigger("LookAround");a.Play("Base Layer.Idle",0,0);a.Update(0);await Wait(.3f);
        n.ClearNeed(true);
        var anchor=b.FollowTarget;var temp=new GameObject("Temporary UI validation anchor");
        try
        {
            b.SetFollowTarget(temp.transform);
            foreach(var uv in new[]{new Vector2(.01f,.01f),new Vector2(.99f,.01f),new Vector2(.01f,.99f),new Vector2(.99f,.99f)})
            {
                temp.transform.position=b.WorldCamera.ViewportToWorldPoint(new Vector3(uv.x,uv.y,60));b.Show();await Wait(.3f);
                Check("Clamp edge "+uv,(bool)JsonConvert.DeserializeObject<Newtonsoft.Json.Linq.JObject>(Layout())["inside"]);
            }
            temp.transform.position=b.WorldCamera.transform.position-b.WorldCamera.transform.forward*10;await Wait(.2f);
            Check("Behind camera suppresses UI",!b.IsVisible&&b.Opacity==0);
            b.SetFollowTarget(null);await Wait(.2f);
            Check("Missing anchor safe",!b.IsVisible&&!b.Show());
        }
        finally {b.SetFollowTarget(anchor);UnityEngine.Object.Destroy(temp);}
        var camera=b.WorldCamera; var canvas=b.GetComponentInParent<Canvas>(); b.Configure(canvas,null,anchor); Check("Missing camera safe",!b.Show()); b.Configure(canvas,camera,anchor);
        n.ClearNeed(true);Check("Restore request",n.TryRequestPlay());await Until(()=>b.Opacity>.999f);
        b.enabled=false;await Wait(.1f);
        Check("Disable bubble clears active need",n.ActiveNeed==null&&!a.GetBool("TailWag"));
        b.enabled=true;
        n.Configure(b,a,null);Check("Missing pictogram rejected",!n.TryRequestPlay());
        n.Configure(b,a,AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/Shibi/Art/Ball.png"));
        Check("Recover configured references",n.TryRequestPlay());await Until(()=>b.Opacity>.999f);
        n.enabled=false;await Wait(.1f);
        Check("Disable needs cleans up",!b.IsVisible&&!a.GetBool("TailWag"));
        n.enabled=true;await Until(()=>n.ActiveNeed==PetNeedType.Play&&b.Opacity>.999f);
        Check("Re-enable restores one startup request",n.ActiveNeed==PetNeedType.Play);
        string result=JsonConvert.SerializeObject(new{passed=checks.Count,firstFrame=first,lastFrame=Time.frameCount,checks},Formatting.Indented);
        File.WriteAllText(Folder+"/playmode.json",result);return result;
    }
}
