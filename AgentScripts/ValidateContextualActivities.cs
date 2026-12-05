using System;
using System.Collections;
using System.IO;
using System.Linq;
using Petble.Activities;
using Petble.Communication;
using Petble.Interaction;
using UnityEditor.Media;
using UnityEngine;
using UnityEngine.UI;

public sealed class ValidateContextualActivities : MonoBehaviour
{
    private const string Folder="Artifacts/ContextualActivities";
    private readonly Input input=new Input();
    private RestActivityController rest;
    private GivePawActivity paw;
    private RestInteractionTarget rug;
    private PetNeedsController needs;
    private ProgressionController rewards;
    private PointerInputRouter router;
    private Canvas canvas;
    private Image hand;
    private MediaEncoder encoder;
    private bool recording, oldBackground;

    private sealed class Input : IInteractionPointerSource
    {
        public Vector2 Position=new Vector2(.95f,.08f);
        public PointerSample ReadSample()=>new PointerSample(Position,Time.realtimeSinceStartupAsDouble,true,PointerDataKind.SyntheticTest,"context-test");
    }

    public static void StartValidation()
    {
        Directory.CreateDirectory(Folder);
        File.WriteAllText(Folder+"/checks.txt","");
        var runner=new GameObject(nameof(ValidateContextualActivities)).AddComponent<ValidateContextualActivities>();
        runner.StartCoroutine(runner.Run());
    }

    private static void Write(string line)=>File.AppendAllText(Folder+"/checks.txt",line+"\n");
    private static void Assert(bool result,string message)
    {
        if(result){Write("PASS "+message);return;}
        Write("FAIL "+message);
        throw new InvalidOperationException(message);
    }

    private static IEnumerator WaitFor(Func<bool> condition,string label)
    {
        double end=Time.realtimeSinceStartupAsDouble+60;
        while(!condition()&&Time.realtimeSinceStartupAsDouble<end)yield return null;
        Assert(condition(),label);
    }

    private void Aim(IDwellTarget target,bool towardRug=false)
    {
        if(!target.ProjectArea(Camera.main,canvas.scaleFactor,out var center,out var radii))
            throw new InvalidOperationException("Target projection unavailable");
        if(towardRug)center.y-=radii.y*.65f;
        input.Position=new Vector2(center.x/Screen.width,center.y/Screen.height);
    }

    private void Outside()=>input.Position=new Vector2(.95f,.08f);
    private bool Event(string activity,string name,string who)=>
        rest.EventLog.Records.Any(r=>r.activityId==activity&&r.eventName==name&&r.initiator==who);

    private IEnumerator Run()
    {
        rest=FindAnyObjectByType<RestActivityController>();
        paw=FindAnyObjectByType<GivePawActivity>();
        rug=FindAnyObjectByType<RestInteractionTarget>();
        needs=FindAnyObjectByType<PetNeedsController>();
        rewards=FindAnyObjectByType<ProgressionController>();
        router=FindAnyObjectByType<PointerInputRouter>();
        canvas=FindAnyObjectByType<RestInterfaceView>().GetComponent<Canvas>();
        hand=GameObject.Find("GivePawOpenPalm").GetComponent<Image>();
        oldBackground=Application.runInBackground;
        Application.runInBackground=true;
        router.SetSource(input);
        recording=true;
        StartCoroutine(Recording());
        try
        {
            Assert(GameObject.Find("ShibiPanel")==null&&canvas.transform.Find("Progression")!=null,"Activity row removed; progression visible");
            yield return WaitFor(()=>needs.ActiveNeed==PetNeedType.Rest&&rest.Selector.IsArmed,"Shibi invites Rest with rug halo");
            Aim(paw);
            yield return WaitFor(()=>paw.Available&&Event("give-paw","context_preview_started","child"),"Moving from pending Rest to Paw switches safely");
            Assert(!needs.ActiveNeed.HasValue&&rewards.Model.Total==0,"Switch ends the invitation without a reward");
            Outside();
            yield return WaitFor(()=>!paw.IsActive&&!hand.enabled,"Leaving Paw early restores the usual cursor");
            Assert(rewards.Model.Total==0,"Brief Paw hover grants no reward");

            Assert(rest.TryRequestRest(),"Rest invitation can be offered again");
            yield return WaitFor(()=>rest.Selector.IsArmed,"Invited Rest is armed outside its target");
            Aim(rug,true);
            yield return WaitFor(()=>rewards.Model.Total==4,"Invited Rest grants four paws");
            Assert(Event("rest","reward_granted","shibi")&&!paw.TryRequest(),"Rest records Shibi and blocks Paw during sleep");
            Outside();

            yield return WaitFor(()=>rest.FreeSecondsRemaining>0,"Rest returns to Idle before the interval");
            Aim(paw);
            yield return new WaitForSecondsRealtime(1.2f);
            Assert(!paw.IsActive&&rewards.Model.Total==4,"Hover cannot trigger during the interval");
            Outside();
            yield return WaitFor(()=>needs.ActiveNeed==PetNeedType.GivePaw&&rest.Selector.IsArmed,"Shibi invites Give Paw after the interval");
            Aim(paw);
            yield return WaitFor(()=>rewards.Model.Total==8,"Invited Paw grants four paws");
            Assert(Event("give-paw","reward_granted","shibi"),"Invited Paw logs Shibi");
            Outside();
            yield return WaitFor(()=>!paw.IsActive&&rest.FreeSecondsRemaining==0,"Paw finishes and its interval expires");
            yield return null;

            Aim(rug,true);
            yield return WaitFor(()=>rug.Available&&Event("rest","context_preview_started","child"),"Rug reveals its halo without an invitation");
            Assert(!needs.ActiveNeed.HasValue,"Spontaneous Rest has no thought bubble");
            yield return WaitFor(()=>rewards.Model.Total==9,"Spontaneous Rest grants one repeat paw");
            Assert(Event("rest","reward_granted","child"),"Spontaneous Rest logs child");
            Outside();
            yield return WaitFor(()=>rest.State==RestActivityState.Awake&&rest.FreeSecondsRemaining==0,"Repeated Rest and interval finish");
            yield return null;

            Aim(paw);
            yield return WaitFor(()=>paw.Available&&!needs.ActiveNeed.HasValue,"Paw halo appears without an invitation");
            Assert(hand.enabled||!Application.isFocused,"Open hand shown on Paw hover when focused");
            yield return WaitFor(()=>rewards.Model.Total==10,"Spontaneous Paw grants one repeat paw");
            Assert(Event("give-paw","reward_granted","child")&&rewards.Model.Level==0,"Spontaneous Paw logs child and level gate remains");
            Outside();
            yield return WaitFor(()=>!paw.IsActive,"Spontaneous Paw returns to Idle");
            Write("PASS COMPLETE");
        }
        finally
        {
            recording=false;
            router.SetSource(null);
            Application.runInBackground=oldBackground;
            File.WriteAllText(Folder+"/events.json",rest.EventLog.ToJson());
        }
    }

    private IEnumerator Recording()
    {
        encoder=new MediaEncoder(Folder+"/ContextualActivities.mp4",new VideoTrackAttributes
        {
            frameRate=new MediaRational(12),width=(uint)Screen.width,height=(uint)Screen.height,includeAlpha=false
        });
        double next=0;
        while(recording)
        {
            yield return new WaitForEndOfFrame();
            if(Time.realtimeSinceStartupAsDouble<next)continue;
            next=Time.realtimeSinceStartupAsDouble+1d/12;
            var frame=ScreenCapture.CaptureScreenshotAsTexture();
            if(frame!=null)
            {
                encoder.AddFrame(frame);
                Destroy(frame);
            }
        }
        encoder.Dispose();
        encoder=null;
    }

    private void OnDestroy()
    {
        encoder?.Dispose();
    }
}

