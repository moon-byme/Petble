using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEditor;
using UnityEngine.SceneManagement;
using UnityEditor.SceneManagement;
using Petble.Activities;
using Petble.Communication;
using Newtonsoft.Json;
public static class RefineRestAppearance
{
    const string Folder="Artifacts/RestAppearance";
    static async Task Until(Func<bool> check,float seconds=25)
    {double end=EditorApplication.timeSinceStartup+seconds;while(!check()){if(EditorApplication.timeSinceStartup>end)throw new Exception("Rest appearance check timed out");await Task.Delay(20);}}
    static async Task Wait(float seconds)
    {double end=EditorApplication.timeSinceStartup+seconds;while(EditorApplication.timeSinceStartup<end)await Task.Delay(20);}
    static async Task Capture(string name)
    {string path=Folder+"/"+name+".png";if(File.Exists(path))File.Delete(path);ScreenCapture.CaptureScreenshot(path);await Until(()=>File.Exists(path));}
    public static async Task<string> PreviewSide()
    {
        if(!Application.isPlaying)throw new Exception("Enter Play Mode");
        Directory.CreateDirectory(Folder);
        var activity=UnityEngine.Object.FindAnyObjectByType<RestActivityController>();activity.Cancel();activity.enabled=false;
        var pose=UnityEngine.Object.FindAnyObjectByType<RestPoseController>();await Until(()=>pose.IsIdle);
        var dog=pose.Animator;Vector3 position=dog.transform.position,scale=dog.transform.localScale;
        var head=UnityEngine.Object.FindAnyObjectByType<ThoughtBubbleController>().FollowTarget;
        float idleHeadY=head.position.y;
        dog.SetInteger("RestMode",1);
        await Until(()=>dog.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.RestSide.Enter"));
        bool entered=true;
        await Until(()=>dog.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.RestSide.Rest")&&!dog.IsInTransition(0));
        await Wait(.6f);await Capture("side-preview");
        float sideHeadY=head.position.y;
        dog.SetInteger("RestMode",0);
        await Until(()=>dog.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.RestSide.Exit"));
        bool exited=true;await Until(()=>pose.IsIdle);
        var report=new{entered,exited,returnedToIdle=pose.IsIdle,idleHeadY,sideHeadY,rootPositionUnchanged=dog.transform.position==position,rootScaleUnchanged=dog.transform.localScale==scale};
        activity.enabled=true;
        string json=JsonConvert.SerializeObject(report,Formatting.Indented);File.WriteAllText(Folder+"/preview.json",json);return json;
    }
    public static string ConfigureSide()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new Exception("Stop Play Mode");
        var scene=SceneManager.GetActiveScene();if(scene.path!="Assets/Scenes/SampleScene.unity"||scene.isDirty)throw new Exception("Inspect saved SampleScene");
        var pose=UnityEngine.Object.FindAnyObjectByType<RestPoseController>();
        var so=new SerializedObject(pose);so.FindProperty("restMode").intValue=1;so.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        var needs=UnityEngine.Object.FindAnyObjectByType<PetNeedsController>();var reference=new SerializedObject(needs).FindProperty("restPictogram").objectReferenceValue;
        string guid=AssetDatabase.AssetPathToGUID("Assets/Activities/Art/Rest.png");
        if(reference==null||AssetDatabase.GetAssetPath(reference)!="Assets/Activities/Art/Rest.png")throw new Exception("Rest pictogram reference changed");
        return JsonConvert.SerializeObject(new{restMode=1,guid,restPictogramPreserved=true,sceneSaved=!scene.isDirty});
    }
}
