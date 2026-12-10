using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Petble.Activities;
using Petble.Interaction;
public static class ValidateRestCursorProgress
{
    private sealed class Pointer:IInteractionPointerSource
    {
        public Vector2 position=new Vector2(.97f,.08f);
        public PointerSample ReadSample()=>new PointerSample(position,Time.realtimeSinceStartupAsDouble,true,PointerDataKind.SyntheticTest,"rest-cursor-progress");
    }
    private static async Task Until(Func<bool> test,string label,float timeout=40)
    {
        double end=EditorApplication.timeSinceStartup+timeout;
        while(!test()){if(EditorApplication.timeSinceStartup>end)throw new TimeoutException(label);EditorApplication.QueuePlayerLoopUpdate();await Task.Delay(16);}
    }
    private static Vector2 Center(RectTransform r){Vector2 p=RectTransformUtility.WorldToScreenPoint(null,r.TransformPoint(r.rect.center));return new Vector2(p.x/Screen.width,p.y/Screen.height);}
    public static async Task<object> Run(bool expectClear)
    {
        if(!Application.isPlaying)throw new Exception("Play Mode required");
        var rest=UnityEngine.Object.FindAnyObjectByType<RestActivityController>();var pose=UnityEngine.Object.FindAnyObjectByType<RestPoseController>();
        var affection=UnityEngine.Object.FindAnyObjectByType<AffectionActivity>();var paw=UnityEngine.Object.FindAnyObjectByType<GivePawActivity>();
        var view=UnityEngine.Object.FindAnyObjectByType<RestInterfaceView>();var target=UnityEngine.Object.FindAnyObjectByType<RestInteractionTarget>();
        var router=UnityEngine.Object.FindAnyObjectByType<PointerInputRouter>();var input=new Pointer();router.SetSource(input);
        var outside=input.position;var canvas=view.GetComponent<Canvas>();var row=view.transform.Find("ShibiPanel");
        var restIcon=(RectTransform)row.Find("Activity-rest");var menu=restIcon.GetComponent<DwellSelector>();
        var cursor=(Image)new SerializedObject(view).FindProperty("cursorProgress").objectReferenceValue;
        try
        {
            if(paw.IsActive)paw.Cancel();rest.Cancel();await Until(()=>pose.IsIdle&&!paw.IsActive&&!affection.IsActive,"initial Idle");
            float readyAt=Time.unscaledTime;await Until(()=>Time.unscaledTime-readyAt>.4f,"initial release");
            await Until(()=>menu.IsSelecting&&menu.IsArmed,"menu ready");
            await Until(()=>{if(rest.State==RestActivityState.AwaitingSelection)return true;input.position=menu.IsSelecting&&menu.IsArmed?Center(restIcon):outside;return false;},"Rest invitation");input.position=outside;
            await Until(()=>rest.Selector.IsSelecting&&rest.Selector.IsArmed,"halo ready");
            target.ProjectArea(Camera.main,canvas.scaleFactor,out var center,out _);input.position=new Vector2(center.x/Screen.width,center.y/Screen.height);
            await Until(()=>rest.Selector.Progress>.25f,"partial progress");await Awaitable.EndOfFrameAsync();float partial=cursor.fillAmount;
            await Until(()=>rest.State==RestActivityState.Resting,"Rest confirmed");input.position=outside;await Awaitable.EndOfFrameAsync();
            float atRest=rest.Selector.Progress;float ringAtRest=cursor.fillAmount;
            await Until(()=>rest.State==RestActivityState.Awake&&pose.IsIdle,"natural wake");await Awaitable.EndOfFrameAsync();
            float after=rest.Selector.Progress;float ringAfter=cursor.fillAmount;bool ringEnabled=cursor.enabled;
            var next=(RectTransform)row.Find("Activity-affection");var nextMenu=next.GetComponent<DwellSelector>();
            await Until(()=>nextMenu.IsSelecting&&nextMenu.IsArmed,"next menu ready");input.position=Center(next);
            await Until(()=>nextMenu.Progress>.15f,"next menu progress");await Awaitable.EndOfFrameAsync();float nextFill=cursor.fillAmount;
            await Until(()=>affection.FollowsPointer,"next invitation");
            var result=new{partial,atRest,ringAtRest,after,ringAfter,ringEnabled,nextFill,nextRequest=affection.FollowsPointer,
                preservedSelectionSeconds=rest.EventLog.Records.Last(e=>e.activityId=="rest"&&e.eventName=="selection_completed").selectionSeconds,
                passed=partial>0&&partial<1&&atRest==0&&ringAtRest==0&&after==0&&ringAfter==0&&!ringEnabled&&nextFill>0&&nextFill<1&&affection.FollowsPointer};
            Directory.CreateDirectory("Artifacts/RestCursorProgress");File.WriteAllText("Artifacts/RestCursorProgress/"+(expectClear?"after":"before")+".json",JsonConvert.SerializeObject(result,Formatting.Indented));
            if(expectClear&&!result.passed)throw new Exception("Rest progress did not reset or menu regressed");return result;
        }
        finally{if(affection.IsActive)affection.Cancel();router.SetSource(null);}
    }
}
