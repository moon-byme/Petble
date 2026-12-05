using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Petble.Activities;
using Petble.Communication;
using Petble.Interaction;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static class ValidatePetHud
{
    private const string Folder="Artifacts/PetHudSimplified";
    private static readonly string[] Ids={"rest","give-paw","affection","music","play"};
    private sealed class Pointer : IInteractionPointerSource
    {
        public Vector2 Position=new Vector2(.96f,.08f);
        public PointerSample ReadSample()=>new PointerSample(Position,Time.realtimeSinceStartupAsDouble,true,PointerDataKind.SyntheticTest,"hud-validation");
    }
    private static void Write(string line)=>File.AppendAllText(Folder+"/checks.txt",line+"\n");
    private static void Check(bool condition,string description)
    {
        if(!condition)throw new Exception(description);
        Write("PASS "+description);
    }
    private static async Task Until(Func<bool> condition)
    {
        double timeout=EditorApplication.timeSinceStartup+100;
        while(!condition())
        {
            if(EditorApplication.timeSinceStartup>timeout)throw new TimeoutException("Play Mode condition");
            EditorApplication.QueuePlayerLoopUpdate();
            await Task.Delay(20);
        }
    }
    private static async Task Capture(string name)
    {
        string path=Folder+"/"+name+".png";
        if(File.Exists(path))File.Delete(path);
        ScreenCapture.CaptureScreenshot(path);
        await Until(()=>File.Exists(path)&&new FileInfo(path).Length>0);
    }
    private static bool Inside(RectTransform rect)
    {
        var corners=new Vector3[4];
        rect.GetWorldCorners(corners);
        var safe=Screen.safeArea;
        return corners.Select(p=>RectTransformUtility.WorldToScreenPoint(null,p))
            .All(p=>p.x>=safe.xMin-1&&p.y>=safe.yMin-1&&p.x<=safe.xMax+1&&p.y<=safe.yMax+1);
    }
    private static async Task Aim(RestActivityController rest,Pointer pointer,IDwellTarget target,Canvas canvas,Func<bool> finished)
    {
        await Until(()=>{
            if(finished())return true;
            if(!rest.Selector.IsArmed)pointer.Position=new Vector2(.96f,.08f);
            else if(target.ProjectArea(Camera.main,canvas.scaleFactor,out var center,out _))
                pointer.Position=new Vector2(center.x/Screen.width,center.y/Screen.height);
            return false;
        });
    }
    public static async Task Run()
    {
        Directory.CreateDirectory(Folder);
        File.WriteAllText(Folder+"/checks.txt","RUNNING\n");
        var router=UnityEngine.Object.FindAnyObjectByType<PointerInputRouter>();
        var input=new Pointer();
        router.SetSource(input);
        bool previousBackground=Application.runInBackground;
        Application.runInBackground=true;
        try
        {
            var rest=UnityEngine.Object.FindAnyObjectByType<RestActivityController>();
            var pose=UnityEngine.Object.FindAnyObjectByType<RestPoseController>();
            var view=UnityEngine.Object.FindAnyObjectByType<RestInterfaceView>();
            var rewards=UnityEngine.Object.FindAnyObjectByType<ProgressionController>();
            var needs=UnityEngine.Object.FindAnyObjectByType<PetNeedsController>();
            var paw=UnityEngine.Object.FindAnyObjectByType<GivePawActivity>();
            var canvas=view.GetComponent<Canvas>();
            var hud=(RectTransform)view.transform.Find("ShibiPanel");
            Check(hud!=null,"HUD is attached to the live activity canvas");
            Image Cell(string id)=>hud.Find("Activity-"+id).GetComponent<Image>();
            void Click(string id)
            {
                var rect=Cell(id).rectTransform;
                var point=RectTransformUtility.WorldToScreenPoint(null,rect.TransformPoint(rect.rect.center));
                typeof(RestInterfaceView).GetMethod("HandleActivityMenuClick",
                    System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic)
                    .Invoke(view,new object[]{point});
            }
            Check(Ids.All(id=>Cell(id).GetComponent<Outline>()==null),"Buttons use their original artwork without an extra outline");
            Check(Ids.All(id=>Cell(id).transform.Find("Icon").GetComponent<Image>().sprite!=null),"Five pictograms loaded");
            bool Pending(string id)=>Cell(id).transform.Find("Pending/Exclamation").gameObject.activeInHierarchy;
            Check(Ids.All(Pending),"Original exclamation appears on all five buttons");
            Check(hud.Find("PortraitFrame")==null&&hud.Find("NamePlate")==null,"Portrait and name removed");
            var progress=(RectTransform)view.transform.Find("Progression");
            Check(progress!=null&&progress.anchorMin==new Vector2(0,1)&&progress.anchoredPosition==new Vector2(310,-110)&&progress.localScale==Vector3.one,
                "Progression matches the original position and scale");
            await Until(()=>rest.State==RestActivityState.AwaitingSelection&&rest.Selector.IsArmed);
            Check(needs.ActiveNeed==PetNeedType.Rest,"Rest thought bubble remains active");
            Click("give-paw");
            await Until(()=>paw.Available);
            Check(needs.ActiveNeed==PetNeedType.GivePaw,"Paw menu opens the invitation and its halo");
            Click("rest");
            var menuRestTarget=UnityEngine.Object.FindAnyObjectByType<RestInteractionTarget>();
            Check(!paw.IsActive&&menuRestTarget.Available&&needs.ActiveNeed==PetNeedType.Rest,
                "Rest menu replaces a pending invitation and shows the rug halo");
            await Until(()=>rest.Selector.IsArmed);
            foreach(var size in new[]{new Vector2Int(1280,720),new Vector2Int(800,600),new Vector2Int(720,1280)})
            {
                ReviewRestInterface.SetResolution(size.x,size.y);
                await Until(()=>Screen.width==size.x&&Screen.height==size.y);
                await Task.Delay(250);
                Canvas.ForceUpdateCanvases();
                Check(Inside(hud)&&Inside(progress)&&Inside(needs.ThoughtBubble.BubbleRect),$"Safe bounds {size.x}x{size.y}");
                Check(Ids.All(id=>Inside(Cell(id).rectTransform)), $"Activity row fits {size.x}x{size.y}");
                await Capture("Hud-"+size.x+"x"+size.y);
            }
            ReviewRestInterface.SetResolution(1280,720);
            await Until(()=>Screen.width==1280&&Screen.height==720);
            var restTarget=UnityEngine.Object.FindAnyObjectByType<RestInteractionTarget>();
            await Aim(rest,input,restTarget,canvas,()=>rest.State==RestActivityState.Resting);
            Check(rewards.Model.Total==4,"Rest grants four rewards during sleep");
            Click("give-paw");
            Check(!paw.IsActive&&rest.State==RestActivityState.Resting,"Menu does not interrupt sleep");
            Check(!Pending("rest")&&Ids.Skip(1).All(Pending),"Only the completed Rest badge disappears");
            rest.Pause();
            Check(rest.State==RestActivityState.Paused,"Rest pauses during sleep");
            rest.Resume();
            await Until(()=>view.ActiveTokens>0);
            await Capture("Hud-Rewards");
            await Until(()=>view.DisplayedPaws==4);
            Check(view.ArrivedTokens==4&&progress.Find("PawBadge")!=null,"Four tokens arrived at the relocated badge");
            await Until(()=>rest.State==RestActivityState.Awake);
            Check(pose.IsIdle,"Rest returns to stable Idle");
            input.Position=new Vector2(.96f,.08f);
            Check(rest.FreeSecondsRemaining>0&&!paw.IsActive&&!paw.TryRequest(),
                "Automatic Paw invitation waits for the interval");
            Click("give-paw");
            Check(paw.IsActive&&rest.FreeSecondsRemaining>0,"Paw menu opens during the interval");
            await Until(()=>paw.Available);
            Check(needs.ActiveNeed==PetNeedType.GivePaw,"Give Paw shows its original thought bubble");
            await Capture("Hud-GivePaw");
            paw.Cancel();
            Check(!paw.IsActive&&rewards.Model.Total==4,"Cancelling the invitation grants no reward");
            Click("give-paw");
            Check(paw.IsActive,"Give Paw can be requested again after cancelling the invitation");
            await Aim(rest,input,paw,canvas,()=>rewards.Model.Total==8);
            Check(paw.IsActive,"Give Paw remains active during its reward animation");
            await Until(()=>!paw.IsActive);
            Check(pose.IsIdle,"Give Paw returns to stable Idle");
            Check(rest.FreeSecondsRemaining>0&&!rest.TryRequestRest(),"Non-menu Rest waits for the interval");
            Click("rest");
            Check(rest.State==RestActivityState.AwaitingSelection&&restTarget.Available,
                "Rest menu opens during the interval and shows the rug halo");
            rest.Cancel();
            await Until(()=>rest.FreeSecondsRemaining==0);
            Check(paw.TryRequest(),"Give Paw can be repeated after the interval");
            paw.Cancel();
            Check(!paw.IsActive&&rewards.Model.Total==8,"Cancelled repeat grants no reward");
            Check(!Pending("rest")&&!Pending("give-paw")&&Ids.Skip(2).All(Pending),"Completed badges stay hidden after a cancelled repeat");
            await Capture("Hud-Completed");
            rewards.ResetSession();
            Check(Ids.All(Pending),"Reset restores all pending badges");
            Write("PASS COMPLETE");
        }
        catch(Exception e){Write("FAIL "+e);}
        finally
        {
            Application.runInBackground=previousBackground;
            router.SetSource(null);
            ReviewRestInterface.RestoreResolution();
        }
    }
}

