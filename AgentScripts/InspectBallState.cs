using System;
using UnityEngine;
using UnityEditor;
using Petble.Interaction;
using Petble.Communication;
using Newtonsoft.Json;
public static class InspectBallState
{
    public static string Read()
    {
        if(!Application.isPlaying)throw new InvalidOperationException("Use during Play Mode.");
        var activity=UnityEngine.Object.FindAnyObjectByType<BallActivityController>();
        var needs=UnityEngine.Object.FindAnyObjectByType<PetNeedsController>();
        var a=GameObject.Find("baby").GetComponent<Animator>();
        var target=UnityEngine.Object.FindAnyObjectByType<BallInteractionTarget>();var canvas=needs.GetComponent<Canvas>();
        bool projected=target.Project(Camera.main,canvas.scaleFactor,out Vector2 center,out float radius);
        return JsonConvert.SerializeObject(new{playing=Application.isPlaying,paused=EditorApplication.isPaused,focused=Application.isFocused,
            background=Application.runInBackground,frame=Time.frameCount,delta=Time.unscaledDeltaTime,timeScale=Time.timeScale,
            activity=activity.State.ToString(),needs=needs.State.ToString(),activeNeed=needs.ActiveNeed?.ToString(),
            bubble=needs.ThoughtBubble.IsVisible,opacity=needs.ThoughtBubble.Opacity,bodyIdle=needs.IsBodyIdle,
            animator=new{a.enabled,a.isInitialized,a.speed,state=a.GetCurrentAnimatorStateInfo(0).fullPathHash,normalized=a.GetCurrentAnimatorStateInfo(0).normalizedTime,transition=a.IsInTransition(0),rest=a.GetInteger("RestMode")},
            dwell=new{activity.Selector.Progress,activity.Selector.IsArmed,activity.Selector.IsSelecting,kind=activity.Selector.LastSample.Kind.ToString(),valid=activity.Selector.LastSample.Valid},
            projection=new{projected,target.enabled,canvasScale=canvas.scaleFactor,center=center.ToString("R"),radius,cameraRect=Camera.main.pixelRect.ToString(),safe=Screen.safeArea.ToString(),lastPosition=activity.Selector.LastSample.Position.ToString("R"),sampleAge=Time.realtimeSinceStartupAsDouble-activity.Selector.LastSample.Timestamp,configuration=activity.Selector.HasConfiguration},
            resolution=new{Screen.width,Screen.height}},Formatting.Indented);
    }
}
