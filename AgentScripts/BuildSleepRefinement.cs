using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Animations;
using TMPro;
using UnityEngine.SceneManagement;
using Petble.Activities;
using Newtonsoft.Json;
public static class BuildSleepRefinement
{
    const string Folder="Artifacts/SleepRefinement";
    static Transform Joint(GameObject root,string name)=>root.GetComponentsInChildren<Transform>(true).Single(t=>t.name==name);
    public static string InspectRig()
    {
        if(EditorApplication.isPlaying)throw new Exception("Stop Play Mode.");
        Directory.CreateDirectory(Folder);
        var dog=GameObject.Find("baby");var source=AssetDatabase.LoadAllAssetsAtPath("Assets/Molder/Dog/baby.glb").OfType<AnimationClip>().First(c=>c.name.Contains("PixCap"));
        var preview=EditorSceneManager.NewPreviewScene();var clone=UnityEngine.Object.Instantiate(dog);SceneManager.MoveGameObjectToScene(clone,preview);
        object report;
        try
        {
            var jaw=Joint(clone,"jaw_jnt.41");
            var lower=new[]{53,54,55,56,57}.Select(i=>Joint(clone,"L_lower_lip_"+(i-52)+"_jnt."+i)).ToArray();
            var upper=new[]{92,93,94,95,96}.Select(i=>Joint(clone,"L_upperlip_"+(i-91)+"_jnt."+i)).ToArray();
            float best=float.PositiveInfinity;int frame=0;Quaternion closed=Quaternion.identity;
            for(int f=0;f<=857;f++)
            {
                source.SampleAnimation(clone,f/24f);float gap=Enumerable.Range(0,5).Average(i=>Vector3.Distance(lower[i].position,upper[i].position));
                if(gap<best){best=gap;frame=f;closed=jaw.localRotation;}
            }
            var side=AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Animations/Shibi/Clips/RestSide.anim");side.SampleAnimation(clone,0);
            report=new{jointCount=dog.GetComponentInChildren<SkinnedMeshRenderer>().bones.Length,blendShapes=dog.GetComponentInChildren<SkinnedMeshRenderer>().sharedMesh.blendShapeCount,jaw=jaw.name,jawPath=AnimationUtility.CalculateTransformPath(jaw,clone.transform),sideJaw=new{jaw.localRotation.x,jaw.localRotation.y,jaw.localRotation.z,jaw.localRotation.w},minimumLipGapFrame=frame,minimumLipGapSourceSeconds=frame/24f,minimumLipGap=best,closedJaw=new{closed.x,closed.y,closed.z,closed.w},facialJoints=dog.GetComponentsInChildren<Transform>(true).Where(t=>t.name.Contains("lid")||t.name.Contains("eye")||t.name.Contains("jaw")||t.name.Contains("lip")||t.name.Contains("tongue")).Select(t=>t.name).ToArray()};
        }
        finally{EditorSceneManager.ClosePreviewScene(preview);}
        string json=JsonConvert.SerializeObject(report,Formatting.Indented);File.WriteAllText(Folder+"/rig.json",json);return json;
    }

    public static string Configure(float x,float y,float z,float w)
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new Exception("Stop Play Mode");
        var scene=SceneManager.GetActiveScene();
        if(scene.path!="Assets/Scenes/SampleScene.unity")throw new Exception("Wrong scene");
        var dog=GameObject.Find("baby");var jaw=Joint(dog,"jaw_jnt.41");
        var controller=dog.GetComponent<Animator>().runtimeAnimatorController as AnimatorController;
        if(controller.layers.Any(l=>l.name=="RestFace"))throw new Exception("Face layer already configured");
        string path=AnimationUtility.CalculateTransformPath(jaw,dog.transform);
        var clip=new AnimationClip{name="RestMouthClosed",frameRate=24};
        float[] values={x,y,z,w};string[] axes={"x","y","z","w"};
        for(int i=0;i<4;i++)AnimationUtility.SetEditorCurve(clip,EditorCurveBinding.FloatCurve(path,typeof(Transform),"m_LocalRotation."+axes[i]),AnimationCurve.Constant(0,1,values[i]));
        var settings=AnimationUtility.GetAnimationClipSettings(clip);settings.loopTime=true;AnimationUtility.SetAnimationClipSettings(clip,settings);
        AssetDatabase.CreateAsset(clip,"Assets/Animations/Shibi/Clips/RestMouthClosed.anim");
        var mask=new AvatarMask{name="RestFace"};mask.AddTransformPath(dog.transform,true);
        for(int i=0;i<(int)AvatarMaskBodyPart.LastBodyPart;i++)mask.SetHumanoidBodyPartActive((AvatarMaskBodyPart)i,false);
        for(int i=0;i<mask.transformCount;i++)mask.SetTransformActive(i,mask.GetTransformPath(i)==path);
        AssetDatabase.CreateAsset(mask,"Assets/Animations/Shibi/RestFace.mask");
        controller.AddLayer("RestFace");var layers=controller.layers;var layer=layers[layers.Length-1];
        layer.avatarMask=mask;layer.defaultWeight=0;layer.blendingMode=AnimatorLayerBlendingMode.Override;
        var state=layer.stateMachine.AddState("ClosedMouth");state.motion=clip;state.writeDefaultValues=false;layer.stateMachine.defaultState=state;controller.layers=layers;
        var view=UnityEngine.Object.FindAnyObjectByType<RestInterfaceView>();var so=new SerializedObject(view);
        var parent=(RectTransform)so.FindProperty("zzz").objectReferenceValue;
        var old=parent.GetComponent<TMP_Text>();old.enabled=false;parent.anchoredPosition=Vector2.zero;parent.gameObject.SetActive(true);
        var letters=so.FindProperty("sleepLetters");letters.arraySize=8;
        for(int i=0;i<8;i++)
        {
            var go=new GameObject("SleepZ"+(i+1),typeof(RectTransform));go.transform.SetParent(parent,false);
            var rect=go.GetComponent<RectTransform>();rect.sizeDelta=new Vector2(80,80);
            var text=go.AddComponent<TextMeshProUGUI>();text.font=old.font;text.text="Z";text.fontSize=44;text.fontStyle=FontStyles.Bold;
            text.alignment=TextAlignmentOptions.Center;text.color=new Color(.62f,.57f,.80f,0);text.raycastTarget=false;text.enabled=false;
            rect.localRotation=Quaternion.Euler(0,0,9);letters.GetArrayElementAtIndex(i).objectReferenceValue=text;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(controller);AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        var report=new{faceLayer=controller.layers.Length-1,path,curves=AnimationUtility.GetCurveBindings(clip).Length,maskActive=Enumerable.Range(0,mask.transformCount).Where(mask.GetTransformActive).Select(mask.GetTransformPath).ToArray(),letters=8,sceneSaved=!scene.isDirty};
        string json=JsonConvert.SerializeObject(report,Formatting.Indented);File.WriteAllText(Folder+"/configuration.json",json);return json;
    }
    public static string CaptureFace(string name)
    {
        var head=Joint(GameObject.Find("baby"),"head_jnt.40");
        var go=new GameObject("TemporaryFaceEvidenceCamera");var camera=go.AddComponent<Camera>();camera.CopyFrom(Camera.main);
        var rt=new RenderTexture(768,768,24);var previous=RenderTexture.active;
        try
        {
            camera.transform.rotation=Camera.main.transform.rotation;camera.transform.position=head.position-camera.transform.forward*18;
            camera.orthographic=true;camera.orthographicSize=4.4f;camera.aspect=1;camera.nearClipPlane=.1f;camera.farClipPlane=100;
            camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;
            var image=new Texture2D(768,768,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,768,768),0,0);image.Apply();
            Directory.CreateDirectory(Folder);File.WriteAllBytes(Folder+"/"+name+".png",image.EncodeToPNG());UnityEngine.Object.DestroyImmediate(image);
        }
        finally{RenderTexture.active=previous;UnityEngine.Object.DestroyImmediate(go);UnityEngine.Object.DestroyImmediate(rt);}
        return "Unity close-up rendered; main camera and model transforms preserved.";
    }

    static async Task Until(Func<bool> check,float timeout=25)
    {double end=EditorApplication.timeSinceStartup+timeout;while(!check()){if(EditorApplication.timeSinceStartup>end)throw new Exception("Sleep preview timed out");await Task.Delay(20);}}
    static async Task Delay(float seconds)
    {double end=EditorApplication.timeSinceStartup+seconds;while(EditorApplication.timeSinceStartup<end)await Task.Delay(20);}
    public static async Task<string> Preview()
    {
        if(!Application.isPlaying)throw new Exception("Enter Play Mode");
        var activity=UnityEngine.Object.FindAnyObjectByType<RestActivityController>();var pose=UnityEngine.Object.FindAnyObjectByType<RestPoseController>();
        var view=UnityEngine.Object.FindAnyObjectByType<RestInterfaceView>();
        activity.Cancel();activity.enabled=false;await Until(()=>pose.IsIdle);
        if(!pose.TryRest())throw new Exception("Cannot enter rest");
        double started=Time.realtimeSinceStartupAsDouble;await Until(()=>pose.RestFaceWeight>.99f);
        double closureSeconds=Time.realtimeSinceStartupAsDouble-started;
        bool closedDuringEntry=!pose.IsResting&&pose.Animator.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.RestSide.Enter");
        if(!closedDuringEntry)throw new Exception("Mouth closure still waits for the rest loop");
        pose.SetPaused(true);await Delay(.15f);CaptureFace("early-closed");pose.SetPaused(false);
        await Until(()=>pose.IsResting&&pose.RestFaceWeight>.99f);
        pose.SetPaused(true);await Delay(.15f);CaptureFace("face-closed");
        int layer=pose.Animator.GetLayerIndex("RestFace");pose.Animator.SetLayerWeight(layer,0);pose.Animator.Update(0);await Delay(.15f);var originalJaw=Joint(GameObject.Find("baby"),"jaw_jnt.41").localRotation;CaptureFace("face-original");
        pose.Animator.SetLayerWeight(layer,1);pose.Animator.Update(0);await Delay(.15f);var closedJaw=Joint(GameObject.Find("baby"),"jaw_jnt.41").localRotation;CaptureFace("face-closed");pose.SetPaused(false);
        view.BeginSleepSignals();await Until(()=>view.EmittedSleepLetters>=4);view.SetPaused(true);pose.SetPaused(true);
        string path=Folder+"/sleep-signals.png";if(File.Exists(path))File.Delete(path);ScreenCapture.CaptureScreenshot(path);await Until(()=>File.Exists(path));
        var report=new{closureSeconds,closedDuringEntry,jawChangedDegrees=Quaternion.Angle(originalJaw,closedJaw),closedJaw=new{closedJaw.x,closedJaw.y,closedJaw.z,closedJaw.w},letters=view.EmittedSleepLetters,active=view.ActiveSleepLetters,faceWeight=pose.RestFaceWeight,restMode=pose.Animator.GetInteger("RestMode"),state=pose.Animator.GetCurrentAnimatorStateInfo(0).fullPathHash};
        view.SetPaused(false);view.StopSleepSignals();pose.SetPaused(false);pose.WakeNaturally();await Until(()=>pose.IsIdle);activity.enabled=true;
        string json=JsonConvert.SerializeObject(report,Formatting.Indented);File.WriteAllText(Folder+"/visual-preview.json",json);return json;
    }
}
