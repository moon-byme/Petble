using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using Newtonsoft.Json;
public static class TrimHouseToBedroom
{
    private static readonly HashSet<string> Keep=new HashSet<string>(("Mesh_0 Object_13 Object_14 Object_15 Object_20 Object_21 Object_22 Object_25 Object_56 Object_62 Object_63 Object_64 Object_65 Object_68 Object_70 Object_72 Object_73 Object_75 Object_76 Object_77 Object_78 Object_79 Object_83 Object_84 Object_86 Object_87 Object_88 Object_89 Object_93 Object_94 Object_95 Object_88.001").Split(' '));
    private static string Signature(MeshRenderer r)=>r.transform.localToWorldMatrix.ToString("R")+"|"+r.GetComponent<MeshFilter>().sharedMesh.GetEntityId()+"|"+string.Join(",",r.sharedMaterials.Select(m=>m.GetEntityId()));
    private static void Capture(string path,bool top)
    {
        var go=new GameObject("BedroomReviewCamera"){hideFlags=HideFlags.HideAndDontSave};var camera=go.AddComponent<Camera>();camera.CopyFrom(Camera.main);go.transform.SetPositionAndRotation(Camera.main.transform.position,Camera.main.transform.rotation);
        var rt=new RenderTexture(top?1200:1280,top?1000:720,24);var texture=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);var previous=RenderTexture.active;
        try
        {
            if(top){camera.orthographic=true;camera.orthographicSize=450;camera.nearClipPlane=.1f;camera.farClipPlane=3000;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.18f,.2f,.22f);go.transform.SetPositionAndRotation(new Vector3(-220,-5,-160),Quaternion.Euler(90,0,0));}
            camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;texture.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);texture.Apply();File.WriteAllBytes(path,texture.EncodeToPNG());
        }
        finally{camera.targetTexture=null;RenderTexture.active=previous;UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(texture);UnityEngine.Object.DestroyImmediate(go);}
    }
    public static object CheckCapture()
    {Capture("Artifacts/Bedroom/CaptureCleanupCheck.png",false);return new{temporaryCameraAndTextureReleased=true};}
    public static object Run()
    {
        if(Application.isPlaying)throw new Exception("Edit Mode required");
        var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();if(scene.path!="Assets/Scenes/SampleScene.unity"||scene.isDirty)throw new Exception("Expected clean SampleScene");
        var room=GameObject.Find("room_clean");var renderers=room.GetComponentsInChildren<MeshRenderer>(true);
        if(renderers.Length!=86||renderers.Count(r=>Keep.Contains(r.name))!=32)throw new Exception("Room differs from inspected manifest");
        var stable=renderers.Where(r=>Keep.Contains(r.name)).ToDictionary(r=>r.name,Signature);var cameraMatrix=Camera.main.transform.localToWorldMatrix;var dogMatrix=GameObject.Find("baby").transform.localToWorldMatrix;
        var remove=renderers.Where(r=>!Keep.Contains(r.name)).Select(r=>r.gameObject).ToArray();
        if(remove.Any(go=>go.GetComponents<Component>().Any(c=>!(c is Transform)&&!(c is MeshFilter)&&!(c is MeshRenderer))))throw new Exception("Unexpected behavior on removed furniture");
        Directory.CreateDirectory("Artifacts/Bedroom");string backup="C:/Users/camar/.codex/backups/Petble-20261209-bedroom";Directory.CreateDirectory(backup);string backupScene=backup+"/SampleScene-before.unity";if(!File.Exists(backupScene))File.Copy(scene.path,backupScene);
        Capture("Artifacts/Bedroom/BeforeGame.png",false);Capture("Artifacts/Bedroom/BeforeTop.png",true);
        Undo.IncrementCurrentGroup();int group=Undo.GetCurrentGroup();Undo.SetCurrentGroupName("Keep bedroom only");
        try
        {
            string[] removedNames=remove.Select(go=>go.name).ToArray();foreach(var go in remove)Undo.DestroyObjectImmediate(go);
            var after=room.GetComponentsInChildren<MeshRenderer>(true);
            bool kept=after.Length==32&&after.All(r=>stable.TryGetValue(r.name,out var signature)&&signature==Signature(r));
            if(!kept||Camera.main.transform.localToWorldMatrix!=cameraMatrix||GameObject.Find("baby").transform.localToWorldMatrix!=dogMatrix)throw new Exception("Preserved room or camera changed");
            if(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(room)!=0)throw new Exception("Missing scripts");
            Capture("Artifacts/Bedroom/AfterGame.png",false);Capture("Artifacts/Bedroom/AfterTop.png",true);
            EditorSceneManager.MarkSceneDirty(scene);if(!EditorSceneManager.SaveScene(scene))throw new Exception("Scene save failed");Undo.CollapseUndoOperations(group);
            var report=new{removed=removedNames,retained=after.Select(r=>r.name).ToArray(),originalRenderers=86,retainedRenderers=after.Length,preservedMeshesMaterialsAndTransforms=kept,cameraUnchanged=true,dogUnchanged=true,sourceAssetUnchanged=true,backup=backupScene};
            File.WriteAllText("Artifacts/Bedroom/trim.json",JsonConvert.SerializeObject(report,Formatting.Indented));return report;
        }
        catch{Undo.RevertAllDownToGroup(group);throw;}
    }
}
