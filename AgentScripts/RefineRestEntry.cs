using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Collections;
using UnityEditor.Media;
using System.Threading.Tasks;
using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using Petble.Activities;
using Newtonsoft.Json;
public static class RefineRestEntry
{
    const string Folder="Artifacts/RestEntry";
    static AnimatorController Controller=>AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/Animations/Shibi/Shibi.controller");
    static AnimatorStateMachine Side=>Controller.layers[0].stateMachine.stateMachines.Single(s=>s.stateMachine.name=="RestSide").stateMachine;
    static Transform Joint(GameObject root,string name)=>root.GetComponentsInChildren<Transform>(true).Single(t=>t.name==name);
    static object V(Vector3 p)=>new{p.x,p.y,p.z};
    public static string Inspect()
    {
        if(EditorApplication.isPlaying)throw new Exception("Stop Play Mode");Directory.CreateDirectory(Folder);
        var enter=Side.states.Single(s=>s.state.name=="Enter").state;var rest=Side.states.Single(s=>s.state.name=="Rest").state;
        var idle=Controller.layers[0].stateMachine.states.Single(s=>s.state.name=="Idle").state;
        var clip=(AnimationClip)enter.motion;var bindings=AnimationUtility.GetCurveBindings(clip);
        var source=AssetDatabase.LoadAllAssetsAtPath("Assets/Molder/Dog/baby.glb").OfType<AnimationClip>().Single();
        var dog=GameObject.Find("baby");var scene=EditorSceneManager.NewPreviewScene();var copy=UnityEngine.Object.Instantiate(dog);SceneManager.MoveGameObjectToScene(copy,scene);copy.GetComponent<Animator>().enabled=false;
        var samples=new List<object>();var detailed=new List<object>();var mesh=new Mesh();
        try
        {
            var head=Joint(copy,"head_jnt.40");var cog=Joint(copy,"COG_jnt.5");var renderer=copy.GetComponentInChildren<SkinnedMeshRenderer>();
            var paws=renderer.bones.Where(t=>t.name.Contains("hand")||t.name.Contains("foot")).ToArray();
            for(int f=0;f<=857;f++)
            {
                source.SampleAnimation(copy,f/24f);
                samples.Add(new{frame=f,head=V(head.position),cog=V(cog.position),paws=paws.Select(t=>new{name=t.name,position=V(t.position)}).ToArray()});
                if(f>=24&&f<=132)
                {
                    renderer.BakeMesh(mesh,true);float min=mesh.vertices.Min(v=>renderer.transform.TransformPoint(v).y);
                    detailed.Add(new{frame=f,headY=head.position.y,cogY=cog.position.y,minMeshY=min});
                }
            }
        }
        finally{UnityEngine.Object.DestroyImmediate(mesh);EditorSceneManager.ClosePreviewScene(scene);}
        File.WriteAllText(Folder+"/source-frames.json",JsonConvert.SerializeObject(samples));
        File.WriteAllText(Folder+"/entry-ground-samples.json",JsonConvert.SerializeObject(detailed,Formatting.Indented));
        var report=new{length=clip.length,speed=enter.speed,curveCount=bindings.Length,keyCounts=bindings.Select(b=>AnimationUtility.GetEditorCurve(clip,b).length).Distinct().ToArray(),incoming=idle.transitions.Where(t=>t.destinationStateMachine==Side).Select(t=>new{t.duration,t.hasFixedDuration,t.hasExitTime}).ToArray(),outgoing=enter.transitions.Select(t=>new{t.duration,t.exitTime,t.hasExitTime,destination=t.destinationState.name}).ToArray(),paws=dog.GetComponentInChildren<SkinnedMeshRenderer>().bones.Where(t=>t.name.Contains("hand")||t.name.Contains("foot")).Select(t=>t.name).ToArray(),encoderConstructors=typeof(UnityEditor.Media.MediaEncoder).GetConstructors().Select(x=>x.ToString()).ToArray(),videoFields=typeof(UnityEditor.Media.VideoTrackAttributes).GetFields().Select(x=>x.Name+":"+x.FieldType.Name).ToArray()};
        string json=JsonConvert.SerializeObject(report,Formatting.Indented);File.WriteAllText(Folder+"/inspection.json",json);return json;
    }

    public static string ConfigureSlowEntry()
    {
        if(EditorApplication.isPlaying)throw new Exception("Stop Play Mode");
        var enter=Side.states.Single(s=>s.state.name=="Enter").state;
        var idle=Controller.layers[0].stateMachine.states.Single(s=>s.state.name=="Idle").state;
        enter.speed=.6489f;
        var incoming=idle.transitions.Single(t=>t.destinationStateMachine==Side);incoming.duration=.24f;
        var outgoing=enter.transitions.Single(t=>t.destinationState!=null&&t.destinationState.name=="Rest");outgoing.duration=.28f;
        EditorUtility.SetDirty(enter);EditorUtility.SetDirty(incoming);EditorUtility.SetDirty(outgoing);AssetDatabase.SaveAssets();
        string json=JsonConvert.SerializeObject(new{speed=enter.speed,incoming=incoming.duration,outgoing=outgoing.duration,clip=((AnimationClip)enter.motion).length,expectedEntrySeconds=((AnimationClip)enter.motion).length/enter.speed},Formatting.Indented);
        File.WriteAllText(Folder+"/configuration.json",json);return json;
    }
    public static string ProbeFloor()
    {
        if(EditorApplication.isPlaying)throw new Exception("Stop Play Mode");
        var preview=EditorSceneManager.NewPreviewScene();var dog=UnityEngine.Object.Instantiate(GameObject.Find("baby"));SceneManager.MoveGameObjectToScene(dog,preview);dog.GetComponent<Animator>().enabled=false;
        var source=AssetDatabase.LoadAllAssetsAtPath("Assets/Molder/Dog/baby.glb").OfType<AnimationClip>().Single();var skin=dog.GetComponentInChildren<SkinnedMeshRenderer>();var mesh=new Mesh();
        var filters=GameObject.Find("room_clean").GetComponentsInChildren<MeshFilter>(true).Where(f=>f.sharedMesh!=null&&f.sharedMesh.isReadable).ToArray();
        var surfaces=filters.Select(f=>new{vertices=f.sharedMesh.vertices.Select(v=>f.transform.TransformPoint(v)).ToArray(),triangles=f.sharedMesh.triangles}).ToArray();
        var results=new List<object>();
        try
        {
            foreach(int frame in new[]{35,40,46,50,55,70,106})
            {
                source.SampleAnimation(dog,frame/24f);skin.BakeMesh(mesh,true);Vector3 point=mesh.vertices.Select(v=>skin.transform.TransformPoint(v)).OrderBy(v=>v.y).First();
                float floor=float.NegativeInfinity;
                foreach(var surface in surfaces)for(int i=0;i<surface.triangles.Length;i+=3)
                {
                    Vector3 a=surface.vertices[surface.triangles[i]],b=surface.vertices[surface.triangles[i+1]],c=surface.vertices[surface.triangles[i+2]];
                    float determinant=(b.z-c.z)*(a.x-c.x)+(c.x-b.x)*(a.z-c.z);if(Mathf.Abs(determinant)<.000001f)continue;
                    float u=((b.z-c.z)*(point.x-c.x)+(c.x-b.x)*(point.z-c.z))/determinant;
                    float v=((c.z-a.z)*(point.x-c.x)+(a.x-c.x)*(point.z-c.z))/determinant;
                    if(u<-.0001f||v<-.0001f||u+v>1.0001f)continue;
                    float y=u*a.y+v*b.y+(1-u-v)*c.y;if(y<point.y+1&&y>floor)floor=y;
                }
                results.Add(new{frame,minimum=point.y,floor=float.IsInfinity(floor)?(float?)null:floor,gap=float.IsInfinity(floor)?(float?)null:point.y-floor});
            }
        }
        finally{UnityEngine.Object.DestroyImmediate(mesh);EditorSceneManager.ClosePreviewScene(preview);}
        string json=JsonConvert.SerializeObject(new{readableRoomMeshes=surfaces.Length,samples=results},Formatting.Indented);File.WriteAllText(Folder+"/floor-probe.json",json);return json;
    }
    static async Task Until(Func<bool> condition,float timeout=30)
    {double end=EditorApplication.timeSinceStartup+timeout;while(!condition()){if(EditorApplication.timeSinceStartup>end)throw new Exception("Entry preview timeout");await Task.Delay(10);}}
    public static async Task<string> Validate()
    {
        if(!Application.isPlaying)throw new Exception("Enter Play Mode");
        var activity=UnityEngine.Object.FindAnyObjectByType<RestActivityController>();var pose=UnityEngine.Object.FindAnyObjectByType<RestPoseController>();
        activity.Cancel();activity.enabled=false;await Until(()=>pose.IsIdle);
        Vector3 root=pose.Animator.transform.position,scale=pose.Animator.transform.localScale;Quaternion rotation=pose.Animator.transform.rotation;
        double started=Time.realtimeSinceStartupAsDouble;pose.TryRest();await Until(()=>pose.Animator.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.RestSide.Enter")&&pose.Animator.GetCurrentAnimatorStateInfo(0).normalizedTime>.15f);
        pose.SetPaused(true);float normalized=pose.Animator.GetCurrentAnimatorStateInfo(0).normalizedTime,face=pose.RestFaceWeight;
        var head=Joint(pose.Animator.gameObject,"head_jnt.40");Vector3 frozen=head.position;double pauseStart=Time.realtimeSinceStartupAsDouble;
        await Task.Delay(250);bool pauseFrozen=Mathf.Abs(normalized-pose.Animator.GetCurrentAnimatorStateInfo(0).normalizedTime)<.0001f&&Vector3.Distance(frozen,head.position)<.0001f&&Mathf.Abs(face-pose.RestFaceWeight)<.0001f;
        double paused=Time.realtimeSinceStartupAsDouble-pauseStart;pose.SetPaused(false);await Until(()=>pose.IsResting);double activeSeconds=Time.realtimeSinceStartupAsDouble-started-paused;
        bool closed=pose.RestFaceWeight>.99f;pose.WakeNaturally();await Until(()=>pose.IsIdle);
        bool rootPreserved=root==pose.Animator.transform.position&&rotation==pose.Animator.transform.rotation&&scale==pose.Animator.transform.localScale;
        activity.enabled=true;
        var videos=new List<object>();
        foreach(string name in new[]{"before.mp4","final.mp4","final-detail.mp4"})
        {
            var go=new GameObject("TemporaryVideoValidation");var player=go.AddComponent<UnityEngine.Video.VideoPlayer>();player.playOnAwake=false;player.audioOutputMode=UnityEngine.Video.VideoAudioOutputMode.None;player.renderMode=UnityEngine.Video.VideoRenderMode.APIOnly;
            string error=null;player.errorReceived+=(p,e)=>error=e;player.url=Path.GetFullPath(Folder+"/"+name);player.Prepare();
            try{await Until(()=>player.isPrepared||error!=null);if(error!=null)throw new Exception(error);if(player.frameCount!=180||Math.Abs(player.length-6)>.05)throw new Exception("Video duration mismatch");videos.Add(new{name,player.width,player.height,player.frameCount,player.frameRate,player.length,prepared=player.isPrepared});}
            finally{UnityEngine.Object.DestroyImmediate(go);}
        }
        var report=new{activeEntrySeconds=activeSeconds,pauseFrozen,mouthClosedAtRest=closed,rootPreserved,returnedToIdle=pose.IsIdle,videos,captureDeltaRestored=Time.captureDeltaTime==0};
        string json=JsonConvert.SerializeObject(report,Formatting.Indented);File.WriteAllText(Folder+"/validation.json",json);
        if(!pauseFrozen||!closed||!rootPreserved||activeSeconds<2||activeSeconds>3||Time.captureDeltaTime!=0)throw new Exception(json);return json;
    }
    public static async Task<string> Record(string name)
    {
        if(!Application.isPlaying)throw new Exception("Enter Play Mode");
        var activity=UnityEngine.Object.FindAnyObjectByType<RestActivityController>();var pose=UnityEngine.Object.FindAnyObjectByType<RestPoseController>();
        activity.Cancel();activity.enabled=false;await Until(()=>pose.IsIdle);
        var go=new GameObject("TemporaryRestEntryRecorder");
        var driver=go.AddComponent<RestEntryRecorderDriver>();driver.Pose=pose;driver.Output=Folder+"/"+name;driver.Begin();
        string result;
        try{result=await driver.Completion.Task;}
        finally
        {
            UnityEngine.Object.DestroyImmediate(go);pose.SetPaused(false);pose.WakeNaturally();await Until(()=>pose.IsIdle);activity.enabled=true;
        }
        return result;
    }
}

public sealed class RestEntryRecorderDriver:MonoBehaviour
{
    public RestPoseController Pose;public string Output;
    public readonly TaskCompletionSource<string> Completion=new TaskCompletionSource<string>();
    MediaEncoder encoder,detailEncoder;float previousDelta;bool recording;
    public void Begin()
    {
        Directory.CreateDirectory(Output+"-frames");
        previousDelta=Time.captureDeltaTime;Time.captureDeltaTime=1f/30;recording=true;
        try
        {
            encoder=new MediaEncoder(Output+".mp4",new VideoTrackAttributes{frameRate=new MediaRational(30),width=(uint)Screen.width,height=(uint)Screen.height,includeAlpha=false});
            detailEncoder=new MediaEncoder(Output+"-detail.mp4",new VideoTrackAttributes{frameRate=new MediaRational(30),width=384,height=368,includeAlpha=false});
            StartCoroutine(Capture());
        }
        catch(Exception e){Cleanup();Completion.TrySetException(e);}
    }
    IEnumerator Capture()
    {
        var points=new List<object>();var minima=new List<float>();
        var skin=Pose.Animator.GetComponentInChildren<SkinnedMeshRenderer>();var snapshot=new Mesh();var vertices=new List<Vector3>();
        var joints=Pose.Animator.GetComponentsInChildren<Transform>(true);var head=joints.Single(t=>t.name=="head_jnt.40");var cog=joints.Single(t=>t.name=="COG_jnt.5");
        var paws=skin.bones.Where(t=>t.name.Contains("hand")||t.name.Contains("foot")).ToArray();
        bool entered=false;int stableFrame=-1;Exception failure=null;int count=0;
        for(int i=0;i<180;i++)
        {
            if(i==15&&!Pose.TryRest()){failure=new Exception("Rest request rejected");break;}
            yield return new WaitForEndOfFrame();
            try
            {
                var image=ScreenCapture.CaptureScreenshotAsTexture();
                if(!encoder.AddFrame(image))throw new Exception("MediaEncoder rejected frame");
                var detail=new Texture2D(384,368,TextureFormat.RGBA32,false);detail.SetPixels(image.GetPixels(344,108,384,368));detail.Apply();
                bool detailOk=detailEncoder.AddFrame(detail);DestroyImmediate(detail);if(!detailOk)throw new Exception("Detail encoder rejected frame");
                if(i%2==0)File.WriteAllBytes(Output+"-frames/"+i.ToString("D4")+".png",image.EncodeToPNG());
                DestroyImmediate(image);count++;
                var state=Pose.Animator.GetCurrentAnimatorStateInfo(0);
                entered|=state.IsName("Base Layer.RestSide.Enter");
                if(stableFrame<0&&Pose.IsResting)stableFrame=i;
                float? minY=null;
                if(i%3==0){skin.BakeMesh(snapshot,true);snapshot.GetVertices(vertices);float min=float.PositiveInfinity;foreach(var v in vertices)min=Mathf.Min(min,skin.transform.TransformPoint(v).y);minY=min;minima.Add(min);}
                points.Add(new{frame=i,time=i/30f,headY=head.position.y,cogY=cog.position.y,minMeshY=minY,paws=paws.Select(t=>new{name=t.name,position=new{t.position.x,t.position.y,t.position.z}}).ToArray(),restFaceWeight=Pose.RestFaceWeight,stableRest=Pose.IsResting,entry=state.IsName("Base Layer.RestSide.Enter")});
            }
            catch(Exception e){failure=e;break;}
        }
        DestroyImmediate(snapshot);Cleanup();
        if(failure!=null){Completion.TrySetException(failure);yield break;}
        string json=JsonConvert.SerializeObject(new{frames=count,fps=30,duration=count/30f,entered,minimumMeshY=minima.Min(),stableFrame,transitionSeconds=(stableFrame-15)/30f,mouthClosedAtRest=Pose.RestFaceWeight>.99f,points},Formatting.Indented);
        File.WriteAllText(Output+".json",json);Completion.TrySetResult(json);
    }
    void Cleanup(){if(!recording)return;recording=false;encoder?.Dispose();encoder=null;detailEncoder?.Dispose();detailEncoder=null;Time.captureDeltaTime=previousDelta;}
    void OnDestroy(){Cleanup();if(!Completion.Task.IsCompleted)Completion.TrySetCanceled();}
}
