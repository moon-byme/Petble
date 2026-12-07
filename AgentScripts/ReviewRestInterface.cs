using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using Petble.Activities;
using Petble.Communication;
using Petble.Interaction;
using Newtonsoft.Json;
public static class ReviewRestInterface
{
    const BindingFlags Flags=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
    const string Folder="Artifacts/RestActivity";
    static async Task Until(Func<bool> test,float timeout=20)
    {double end=EditorApplication.timeSinceStartup+timeout;while(!test()){if(EditorApplication.timeSinceStartup>end)throw new Exception("Review condition timeout");await Task.Delay(20);}}
    static async Task Wait(float seconds)
    {double end=EditorApplication.timeSinceStartup+seconds;while(EditorApplication.timeSinceStartup<end)await Task.Delay(20);}
    public static async Task<string> Pass1()
    {
        var activity=UnityEngine.Object.FindAnyObjectByType<RestActivityController>();
        await Until(()=>activity.State==RestActivityState.AwaitingSelection&&Screen.width==1280&&Screen.height==720);
        await Wait(.6f);await Capture("review1");return "Captured first themed review at 1280x720.";
    }
    public static async Task<string> Pass2()
    {
        var activity=UnityEngine.Object.FindAnyObjectByType<RestActivityController>();
        await Until(()=>activity.State==RestActivityState.AwaitingSelection&&Screen.width==1280&&Screen.height==720);
        await Wait(.6f);await Capture("review2");return "Captured second themed review at 1280x720.";
    }
    static async Task Capture(string name)
    {string path=Folder+"/"+name+".png";if(File.Exists(path))File.Delete(path);ScreenCapture.CaptureScreenshot(path);await Until(()=>File.Exists(path));}
    static bool Inside(RectTransform rect)
    {
        var corners=new Vector3[4];rect.GetWorldCorners(corners);Rect safe=Screen.safeArea;
        return corners.All(c=>{Vector2 p=RectTransformUtility.WorldToScreenPoint(null,c);return p.x>=safe.xMin-1&&p.x<=safe.xMax+1&&p.y>=safe.yMin-1&&p.y<=safe.yMax+1;});
    }
    public static async Task<string> Resolutions()
    {
        var result=new List<object>();
        var activity=UnityEngine.Object.FindAnyObjectByType<RestActivityController>();
        var target=UnityEngine.Object.FindAnyObjectByType<RestInteractionTarget>();
        var view=UnityEngine.Object.FindAnyObjectByType<RestInterfaceView>();
        var bubble=UnityEngine.Object.FindAnyObjectByType<ThoughtBubbleController>();
        var canvas=view.GetComponent<Canvas>();
        foreach(var size in new[]{new Vector2Int(1920,1080),new Vector2Int(1280,720),new Vector2Int(800,600),new Vector2Int(720,1280)})
        {
            SetResolution(size.x,size.y);await Until(()=>Screen.width==size.x&&Screen.height==size.y);await Wait(.8f);Canvas.ForceUpdateCanvases();
            bool projected=target.ProjectArea(Camera.main,canvas.scaleFactor,out var center,out var radii);
            var panels=new[]{"Progression","ShibiPanel/Activity-affection","ShibiPanel/Activity-give-paw","ShibiPanel/Activity-music"}.Select(name=>view.transform.Find(name) as RectTransform).ToArray();
            bool safe=panels.All(p=>p!=null&&p.rect.width>0&&Inside(p))&&Inside(bubble.BubbleRect);
            Vector3 head=Camera.main.WorldToScreenPoint(bubble.FollowTarget.position);
            bool menuClear=panels.Skip(1).All(r=>!RectTransformUtility.RectangleContainsScreenPoint(r,head,null));
            var item=new{width=Screen.width,height=Screen.height,projected,center=new{center.x,center.y},radii=new{radii.x,radii.y},safe,menuClear,bodyIdle=activity.State==RestActivityState.AwaitingSelection};
            result.Add(item);await Capture("play-"+size.x+"x"+size.y);
            if(!projected||!safe||!menuClear)throw new Exception(JsonConvert.SerializeObject(item));
        }
        SetResolution(1280,720);await Until(()=>Screen.width==1280&&Screen.height==720);
        string json=JsonConvert.SerializeObject(result,Formatting.Indented);File.WriteAllText(Folder+"/resolutions.json",json);return json;
    }
    public static async Task<string> RestResolutions()
    {
        var pose=UnityEngine.Object.FindAnyObjectByType<RestPoseController>();
        var view=UnityEngine.Object.FindAnyObjectByType<RestInterfaceView>();
        var bubble=UnityEngine.Object.FindAnyObjectByType<ThoughtBubbleController>();
        if(!pose.TryRest())throw new Exception("Rest pose unavailable for visual check.");
        await Until(()=>pose.IsResting);var reports=new List<object>();
        foreach(var size in new[]{new Vector2Int(1280,720),new Vector2Int(720,1280)})
        {
            SetResolution(size.x,size.y);await Until(()=>Screen.width==size.x&&Screen.height==size.y);await Wait(.7f);
            var zzz=(RectTransform)view.transform.Find("RestZzz");
            Vector3 head=Camera.main.WorldToScreenPoint(bubble.FollowTarget.position);
            bool headVisible=head.z>0&&Screen.safeArea.Contains(head);
            bool safe=Inside(zzz);
            reports.Add(new{size.x,size.y,headVisible,zzzInside=safe,restLoop=pose.IsResting});
            await Capture("rest-"+size.x+"x"+size.y);
            if(!headVisible||!safe)throw new Exception("Rest framing outside screen.");
        }
        pose.WakeForFutureActivity();await Until(()=>pose.IsIdle);SetResolution(1280,720);await Until(()=>Screen.width==1280&&Screen.height==720);
        string json=JsonConvert.SerializeObject(reports,Formatting.Indented);File.WriteAllText(Folder+"/rest-resolutions.json",json);return json;
    }
    public static async Task<string> Assets()
    {
        await Until(()=>!EditorApplication.isPlayingOrWillChangePlaymode);
        var before=JsonConvert.DeserializeObject<Dictionary<string,string>>(File.ReadAllText(Folder+"/transforms-before.json"));
        var after=new Dictionary<string,string>();var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        foreach(var root in scene.GetRootGameObjects())foreach(var t in root.GetComponentsInChildren<Transform>(true))
            after[root.name+"/"+AnimationUtility.CalculateTransformPath(t,root.transform)]=t.localPosition.ToString("R")+"|"+t.localRotation.ToString("R")+"|"+t.localScale.ToString("R");
        var changed=before.Keys.Where(k=>!after.ContainsKey(k)||before[k]!=after[k]).ToArray();
        var fixedChanges=changed.Where(k=>k!="ShibiCommunication/").ToArray();
        bool missing=scene.GetRootGameObjects().Any(g=>g.GetComponentsInChildren<Transform>(true).Any(t=>GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject)>0));
        var roots=scene.GetRootGameObjects();bool inactive=roots.Count(g=>(g.name=="Ball"||g.name=="BallInteraction")&&!g.activeSelf)==2;
        var report=new{originalTransforms=before.Count,drivenCanvasChanges=changed.Except(fixedChanges).ToArray(),fixedChanges,missingScripts=missing,ballRetainedInactive=inactive,sceneSaved=!scene.isDirty};
        string json=JsonConvert.SerializeObject(report,Formatting.Indented);File.WriteAllText(Folder+"/assets.json",json);
        if(fixedChanges.Length>0||missing||!inactive||scene.isDirty)throw new Exception(json);return json;
    }
    public static string RefineDepth()
    {
        if(Application.isPlaying)throw new Exception("Stop Play Mode.");
        var view=UnityEngine.Object.FindAnyObjectByType<RestInterfaceView>();
        foreach(var name in new[]{"Progression/Bar","Progression/PawBadge","Progression/LevelBadge","Affection","GivePaw","Music"})
        {
            var go=view.transform.Find(name).gameObject;
            var shadow=go.GetComponent<UnityEngine.UI.Shadow>()??go.AddComponent<UnityEngine.UI.Shadow>();
            shadow.effectColor=new Color(.27f,.17f,.14f,.22f);shadow.effectDistance=new Vector2(1.5f,-3);shadow.useGraphicAlpha=true;
        }
        foreach(var name in new[]{"Affection","GivePaw","Music"})((RectTransform)view.transform.Find(name+"/Icon")).sizeDelta=new Vector2(82,82);
        var barFill=(RectTransform)view.transform.Find("Progression/Bar/Fill");barFill.sizeDelta=new Vector2(374,66);barFill.anchoredPosition=new Vector2(25,0);
        view.transform.Find("GivePaw/Icon").GetComponent<UnityEngine.UI.Image>().color=new Color(1,.78f,.44f);
        var bubble=UnityEngine.Object.FindAnyObjectByType<ThoughtBubbleController>();
        var bubbleSettings=new SerializedObject(bubble);bubbleSettings.FindProperty("pictogramScale").floatValue=.84f;bubbleSettings.ApplyModifiedPropertiesWithoutUndo();
        view.transform.Find("PawCursor/DwellTrack").GetComponent<UnityEngine.UI.Image>().color=new Color(1,.98f,.86f,.35f);
        AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        return "Soft depth on new HUD/menu only; softened cursor track.";
    }
    public static string HD()=>SetResolution(1280,720);
    public static string SetResolution(int width,int height)
    {
        Type gv=typeof(Editor).Assembly.GetType("UnityEditor.GameView");
        var window=EditorWindow.GetWindow(gv);
        var selected=gv.GetProperty("selectedSizeIndex",Flags);
        if(!SessionState.GetBool("Petble.Rest.sizeSaved",false))
        {SessionState.SetInt("Petble.Rest.originalSize",(int)selected.GetValue(window));SessionState.SetBool("Petble.Rest.sizeSaved",true);}
        var sizesType=typeof(Editor).Assembly.GetType("UnityEditor.GameViewSizes");
        var singleton=typeof(ScriptableSingleton<>).MakeGenericType(sizesType);
        object sizes=singleton.GetProperty("instance",BindingFlags.Public|BindingFlags.Static).GetValue(null);
        Type groupType=typeof(Editor).Assembly.GetType("UnityEditor.GameViewSizeGroupType");
        object group=sizesType.GetMethod("GetGroup").Invoke(sizes,new[]{Enum.Parse(groupType,"Standalone")});
        int builtin=(int)group.GetType().GetMethod("GetBuiltinCount").Invoke(group,null);
        int custom=(int)group.GetType().GetMethod("GetCustomCount").Invoke(group,null);
        string label="Petble Rest QA "+width+"x"+height;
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
        if(SessionState.GetBool("Petble.Rest.sizeSaved",false))
        {gv.GetProperty("selectedSizeIndex",Flags).SetValue(window,SessionState.GetInt("Petble.Rest.originalSize",0));SessionState.SetBool("Petble.Rest.sizeSaved",false);}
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
            if(((string)size.GetType().GetProperty("baseText",Flags).GetValue(size)).StartsWith("Petble Rest QA "))
                group.GetType().GetMethod("RemoveCustomSize").Invoke(group,new object[]{builtin+i});
        }
        window.Repaint();return "Restored Game View; remaining custom sizes: "+group.GetType().GetMethod("GetCustomCount").Invoke(group,null);
    }

}
