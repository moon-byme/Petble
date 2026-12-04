using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
using Petble.Activities;
using Petble.Interaction;
using Newtonsoft.Json;
public static class ReviewRewardLayout
{
    const BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
    const string Folder="Artifacts/RewardLayout";
    static object Field(object o,string name)=>o.GetType().GetField(name,Flags).GetValue(o);
    static async Task Until(Func<bool> check,float timeout=45)
    {double end=EditorApplication.timeSinceStartup+timeout;while(!check()){if(EditorApplication.timeSinceStartup>end)throw new Exception("Reward layout timeout");await Task.Delay(10);}}
    sealed class Pointer:IInteractionPointerSource
    {
        public Vector2 point=new Vector2(.98f,.05f);
        public PointerSample ReadSample()=>new PointerSample(point,Time.realtimeSinceStartupAsDouble,true,PointerDataKind.SyntheticTest,"reward-layout-technical-test");
    }
    public static async Task<string> Run()
    {
        if(!Application.isPlaying)throw new Exception("Enter Play Mode");Directory.CreateDirectory(Folder);
        var activity=UnityEngine.Object.FindAnyObjectByType<RestActivityController>();var pose=UnityEngine.Object.FindAnyObjectByType<RestPoseController>();
        var view=UnityEngine.Object.FindAnyObjectByType<RestInterfaceView>();var progress=UnityEngine.Object.FindAnyObjectByType<ProgressionController>();
        var target=UnityEngine.Object.FindAnyObjectByType<RestInteractionTarget>();var pointer=new Pointer();
        UnityEngine.Object.FindAnyObjectByType<PointerInputRouter>().SetSource(pointer);
        activity.Cancel();await Until(()=>pose.IsIdle&&activity.State==RestActivityState.Cancelled);progress.ResetSession();await Until(()=>activity.TryRequestRest());
        await Until(()=>activity.Selector.IsArmed);
        Vector3 targetScreen=Camera.main.WorldToScreenPoint(target.transform.position);pointer.point=new Vector2(targetScreen.x/Screen.width,targetScreen.y/Screen.height);
        await Until(()=>progress.Model.Total==4&&view.ActiveTokens==4);
        pointer.point=new Vector2(.98f,.05f); // Keep the simulation cursor separate from the four reward paws in the capture.
        await Until(()=>(float)Field(view,"clock")>=.60f);activity.Pause();
        var starts=(Vector2[])Field(view,"starts");var body=(Rect)Field(view,"rewardBodyRect");var images=(Image[])Field(view,"tokenImages");
        var canvas=view.GetComponent<Canvas>();var root=(RectTransform)canvas.transform;Vector2 headPoint;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(root,Camera.main.WorldToScreenPoint(((Transform)Field(view,"head")).position),null,out headPoint);
        var oldOffsets=new[]{new Vector2(-175,-110),new Vector2(180,-130),new Vector2(-205,-245),new Vector2(205,-255)};
        Vector2 low,high;RectTransformUtility.ScreenPointToLocalPointInRectangle(root,Screen.safeArea.min,null,out low);RectTransformUtility.ScreenPointToLocalPointInRectangle(root,Screen.safeArea.max,null,out high);low+=Vector2.one*80;high-=Vector2.one*80;
        var old=oldOffsets.Select(o=>new Vector2(Mathf.Clamp(headPoint.x+o.x,low.x,high.x),Mathf.Clamp(headPoint.y+o.y,low.y,high.y))).ToArray();
        double before=old.Average(v=>Vector2.Distance(v,body.center)),after=starts.Average(v=>Vector2.Distance(v,body.center));
        var rects=starts.Select((v,i)=>new Rect(v-images[i].rectTransform.sizeDelta*.5f,images[i].rectTransform.sizeDelta)).ToArray();
        var face=(Rect)Field(view,"rewardFaceRect");var vertices=(System.Collections.Generic.List<Vector2>)Field(view,"rewardProjectedVertices");
        bool clear=rects.All(r=>!r.Overlaps(face)),bodyClear=true,separated=true;
        for(int i=0;i<starts.Length;i++)
        {Vector2 half=images[i].rectTransform.sizeDelta*.5f*.65f+Vector2.one*4;Rect core=new Rect(starts[i]-half,half*2+Vector2.up*(float)(Field(view,"floatSeconds"))*22);bodyClear&=!vertices.Any(v=>core.Contains(v));}
        for(int i=0;i<rects.Length;i++)for(int j=i+1;j<rects.Length;j++)separated&=!rects[i].Overlaps(rects[j]);
        bool size=images.All(i=>i.rectTransform.sizeDelta==new Vector2(76,76));
        bool currentPose=pose.IsResting&&body.width*canvas.scaleFactor>200&&body.width*canvas.scaleFactor<260;
        if(!clear||!bodyClear||!separated||!size||!currentPose||after>=before)throw new Exception("Reward geometry assertion failed: "+JsonConvert.SerializeObject(new{clear,separated,size,currentPose,before,after}));
        string path=Folder+"/reward-layout.png";if(File.Exists(path))File.Delete(path);ScreenCapture.CaptureScreenshot(path);await Until(()=>File.Exists(path));
        var report=new{clearOfFace=clear,clearOfBodyDuringFloat=bodyClear,noPawnOverlap=separated,sizeUnchanged=size,usesRestingPose=currentPose,previousMeanDistanceCanvas=before,meanDistanceCanvas=after,reductionPercent=(1-after/before)*100,body=new{body.x,body.y,body.width,body.height},starts=starts.Select(v=>new{v.x,v.y}).ToArray(),floatSeconds=Field(view,"floatSeconds"),flightSeconds=Field(view,"flightSeconds"),tokenStagger=Field(view,"tokenStagger"),source="SyntheticTest"};
        activity.Resume();await Until(()=>view.DisplayedPaws==4&&view.ArrivedTokens==4);bool duplicateRejected=!progress.Complete("rest",activity.AttemptId);if(!duplicateRejected||progress.Model.Total!=4)throw new Exception("Reward accounting regression");
        await Until(()=>activity.State==RestActivityState.Awake);if(!pose.IsIdle)throw new Exception("Wake regression");
        string json=JsonConvert.SerializeObject(new{layout=report,arrivedTokens=view.ArrivedTokens,displayedPaws=view.DisplayedPaws,duplicateRejected,returnedToIdle=pose.IsIdle},Formatting.Indented);File.WriteAllText(Folder+"/validation.json",json);return json;
    }
}
