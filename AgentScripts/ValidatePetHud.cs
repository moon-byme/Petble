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
    private static readonly Color32 Pending=new Color32(232,165,164,255);
    private static readonly Color32 Active=new Color32(243,202,115,255);
    private static readonly Color32 Done=new Color32(163,204,169,255);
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
            Color32 Tint(string id)=>Cell(id).GetComponent<Outline>().effectColor;
            Check(Ids.All(id=>Cell(id).transform.Find("Icon").GetComponent<Image>().sprite!=null),"Five pictograms loaded");
            Check(Ids.All(id=>Cell(id).transform.Find("Pending/Exclamation").gameObject.activeInHierarchy),"Original exclamation appears on all five buttons");
            Check(hud.Find("PortraitFrame")==null&&hud.Find("NamePlate")==null,"Portrait and name removed");
            var progress=(RectTransform)view.transform.Find("Progression");
            Check(progress!=null&&progress.anchorMin==new Vector2(0,1)&&progress.anchoredPosition==new Vector2(310,-110)&&progress.localScale==Vector3.one,
                "Progression matches the original position and scale");
            await Until(()=>rest.State==RestActivityState.AwaitingSelection&&rest.Selector.IsArmed);
            Check(Tint("rest").Equals(Active)&&Ids.Skip(1).All(id=>Tint(id).Equals(Pending)),"Request highlights only Rest");
            Check(needs.ActiveNeed==PetNeedType.Rest,"Rest thought bubble remains active");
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
            Check(Tint("rest").Equals(Active)&&rewards.Model.Total==4,"Reward during sleep leaves Rest gold");
            rest.Pause();
            Check(Tint("rest").Equals(Active),"Pause preserves active tint");
            rest.Resume();
            await Until(()=>view.ActiveTokens>0);
            await Capture("Hud-Rewards");
            await Until(()=>view.DisplayedPaws==4);
            Check(view.ArrivedTokens==4&&progress.Find("PawBadge")!=null,"Four tokens arrived at the relocated badge");
            await Until(()=>rest.State==RestActivityState.Awake);
            Check(Tint("rest").Equals(Done)&&pose.IsIdle,"Rest turns green only at Idle");
            input.Position=new Vector2(.96f,.08f);
            await Until(()=>paw.Available);
            Check(Tint("give-paw").Equals(Active)&&needs.ActiveNeed==PetNeedType.GivePaw,"Give Paw gold with its original thought bubble");
            await Capture("Hud-GivePaw");
            paw.Cancel();
            Check(Tint("give-paw").Equals(Pending)&&rewards.Model.Total==4,"First cancellation restores red without reward");
            Check(paw.TryRequest(),"Give Paw can be requested again after cancelling the invitation");
            await Aim(rest,input,paw,canvas,()=>rewards.Model.Total==8);
            Check(Tint("give-paw").Equals(Active)&&paw.IsActive,"Give Paw stays gold through animated reward");
            await Until(()=>!paw.IsActive);
            Check(Tint("give-paw").Equals(Done)&&pose.IsIdle,"Give Paw turns green at stable Idle");
            await Until(()=>rest.FreeSecondsRemaining==0);
            Check(paw.TryRequest()&&Tint("give-paw").Equals(Active),"Repeat temporarily overrides green with gold");
            paw.Cancel();
            Check(Tint("give-paw").Equals(Done)&&rewards.Model.Total==8,"Cancelled repeat restores green without reward");
            Check(Ids.Skip(2).All(id=>Tint(id).Equals(Pending)),"Unavailable activities have no false completion");
            await Capture("Hud-Completed");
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

