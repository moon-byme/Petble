using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Petble.Activities;
using Petble.Interaction;
using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
public static class RecordAffectionActivity
{
    private sealed class Pointer:IInteractionPointerSource
    {
        public Vector2 position=new Vector2(.97f,.08f);
        public PointerSample ReadSample()=>new PointerSample(position,Time.realtimeSinceStartupAsDouble,true,PointerDataKind.SyntheticTest,"affection-recording");
    }
    private static bool recording;
    private static readonly List<object> frames=new List<object>();
    private static async Task Until(Func<bool> condition,string reason,float timeout=40)
    {
        double end=EditorApplication.timeSinceStartup+timeout;
        while(!condition()){if(EditorApplication.timeSinceStartup>end)throw new TimeoutException(reason);EditorApplication.QueuePlayerLoopUpdate();await Task.Delay(16);}
    }
    private static async Task Delay(float seconds)
    {float start=Time.unscaledTime;await Until(()=>Time.unscaledTime-start>=seconds,"delay",seconds+20);}
    private static async Task CaptureFrames(string folder)
    {
        int index=0;double start=Time.realtimeSinceStartupAsDouble;
        var full=new RenderTexture(Screen.width,Screen.height,0,RenderTextureFormat.ARGB32);
        int width=960,height=Mathf.RoundToInt(960f*Screen.height/Screen.width);
        var small=new RenderTexture(width,height,0,RenderTextureFormat.ARGB32);
        full.Create();small.Create();
        var view=UnityEngine.Object.FindAnyObjectByType<RestInterfaceView>();
        var affection=UnityEngine.Object.FindAnyObjectByType<AffectionActivity>();
        var hand=view.transform.Find("AffectionOpenPalm").GetComponent<Image>();
        var head=UnityEngine.Object.FindAnyObjectByType<RestPoseController>().Animator.GetComponentsInChildren<Transform>(true).Single(t=>t.name=="head_jnt.40");
        double reactionStart=-1;
        try
        {
            while(recording)
            {
                await Awaitable.EndOfFrameAsync();
                string name=$"frame-{index++:0000}.jpg";string path=folder+"/"+name;
                double seconds=Time.realtimeSinceStartupAsDouble-start;
                bool stroking=affection.IsActive&&!affection.FollowsPointer;
                if(stroking&&reactionStart<0)reactionStart=Time.realtimeSinceStartupAsDouble;
                double reactionAge=reactionStart<0?-1:Time.realtimeSinceStartupAsDouble-reactionStart;
                RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)view.transform,Camera.main.WorldToScreenPoint(head.position),null,out var headLocal);
                var handRelative=hand.rectTransform.anchoredPosition-headLocal;
                bool handVisible=hand.enabled;int capturedFrame=Time.frameCount;bool focused=Application.isFocused;
                ScreenCapture.CaptureScreenshotIntoRenderTexture(full);Graphics.Blit(full,small);
                var received=new TaskCompletionSource<byte[]>();
                UnityEngine.Rendering.AsyncGPUReadback.Request(small,0,TextureFormat.RGBA32,request=>
                {
                    if(request.hasError)received.TrySetException(new Exception("GPU readback failed"));
                    else received.TrySetResult(request.GetData<byte>().ToArray());
                });
                var raw=await received.Task;
                frames.Add(new{file=name,seconds,frame=capturedFrame,focused,stroking,reactionAge,handVisible,handRelativeX=handRelative.x,handRelativeY=handRelative.y});
                await Task.Run(()=>File.WriteAllBytes(path,ImageConversion.EncodeArrayToJPG(raw,
                    UnityEngine.Experimental.Rendering.GraphicsFormat.R8G8B8A8_UNorm,(uint)width,(uint)height,0,88)));
                await Task.Delay(15);
            }
        }
        finally{full.Release();small.Release();UnityEngine.Object.Destroy(full);UnityEngine.Object.Destroy(small);}
    }
    private static Vector2 Center(Transform transform)
    {var rt=(RectTransform)transform;Vector2 p=RectTransformUtility.WorldToScreenPoint(null,rt.TransformPoint(rt.rect.center));return new Vector2(p.x/Screen.width,p.y/Screen.height);}
    public static async Task<object> Delayed()
    {
        await Task.Delay(5000);
        var gameType=typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");
        if(gameType!=null)EditorWindow.GetWindow(gameType).Focus();
        await Until(()=>Application.isFocused,"real Game View focus before capture",60);
        return await Run();
    }
    public static async Task<object> Run()
    {
        if(!Application.isPlaying)throw new Exception("Play Mode required");
        var gameType=typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");
        if(gameType!=null)EditorWindow.GetWindow(gameType).Focus();
        const string folder="Artifacts/Affection/FramesJpeg";Directory.CreateDirectory(folder);frames.Clear();
        var router=UnityEngine.Object.FindAnyObjectByType<PointerInputRouter>();var input=new Pointer();router.SetSource(input);
        var rest=UnityEngine.Object.FindAnyObjectByType<RestActivityController>();var affection=UnityEngine.Object.FindAnyObjectByType<AffectionActivity>();
        var paw=UnityEngine.Object.FindAnyObjectByType<GivePawActivity>();var pose=UnityEngine.Object.FindAnyObjectByType<RestPoseController>();
        var progress=UnityEngine.Object.FindAnyObjectByType<ProgressionController>();var view=UnityEngine.Object.FindAnyObjectByType<RestInterfaceView>();
        var original=(ActivityCatalog)new SerializedObject(progress).FindProperty("catalog").objectReferenceValue;
        var temporary=UnityEngine.Object.Instantiate(original);temporary.activities.Single(a=>a.id=="affection").implemented=true;
        Task capture=null;
        try
        {
            if(paw.IsActive)paw.Cancel();rest.Cancel();
            await Until(()=>pose.IsIdle&&!paw.IsActive&&!affection.IsActive,"Idle before recording");
            progress.Configure(temporary);progress.ResetSession();
            var icon=view.transform.Find("ShibiPanel/Activity-affection");var menu=icon.GetComponent<DwellSelector>();
            await Delay(.35f);await Until(()=>menu.IsArmed,"heart armed");
            recording=true;capture=CaptureFrames(folder);await Delay(.4f);
            await Until(()=>{if(affection.FollowsPointer)return true;input.position=menu.IsSelecting&&menu.IsArmed?Center(icon):new Vector2(.97f,.08f);return false;},"heart request");
            input.position=new Vector2(.97f,.08f);
            await Until(()=>affection.Available&&rest.Selector.IsArmed,"halo ready");await Delay(1.2f);
            var canvas=view.GetComponent<Canvas>();
            affection.ProjectArea(Camera.main,canvas.scaleFactor,out var center,out _);
            input.position=new Vector2(center.x/Screen.width,center.y/Screen.height);
            await Until(()=>{if(progress.Model.Total==5)return true;input.position=affection.FollowsPointer&&rest.Selector.IsArmed?new Vector2(center.x/Screen.width,center.y/Screen.height):new Vector2(.97f,.08f);return false;},"reaction reward");input.position=new Vector2(.97f,.08f);
            await Until(()=>!affection.IsActive&&view.DisplayedPaws==5,"complete reaction");await Delay(1);
            return new{frames=frames.Count,paws=progress.Model.Total};
        }
        finally
        {
            recording=false;try{if(capture!=null)await capture;}finally{
            File.WriteAllText(folder+"/frames.json",JsonConvert.SerializeObject(frames,Formatting.Indented));
            router.SetSource(null);if(affection.IsActive)affection.Cancel();
            progress.Configure(original);progress.ResetSession();UnityEngine.Object.Destroy(temporary);}
        }
    }
}
