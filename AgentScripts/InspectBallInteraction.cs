using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEditor;
using UnityEditor.SceneManagement;
using Newtonsoft.Json;

public static class InspectBallInteraction
{
    const string Folder="Artifacts/BallInteraction";
    public static Dictionary<string,string> Transforms()
    {
        var result=new Dictionary<string,string>();
        foreach(var root in SceneManager.GetActiveScene().GetRootGameObjects())
        foreach(var t in root.GetComponentsInChildren<Transform>(true))
            result["/"+root.name+"/"+AnimationUtility.CalculateTransformPath(t,root.transform)]=t.localPosition.ToString("R")+"|"+t.localRotation.ToString("R")+"|"+t.localScale.ToString("R");
        return result;
    }
    public static string Baseline()
    {
        Directory.CreateDirectory(Folder);
        var scene=SceneManager.GetActiveScene();
        File.WriteAllText(Folder+"/transforms-before.json",JsonConvert.SerializeObject(Transforms(),Formatting.Indented));
        var camera=Camera.main;
        var pipeline=GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        var extra=camera.GetComponent<UniversalAdditionalCameraData>();
        var type=typeof(Editor).Assembly.GetType("UnityEditor.GameView");
        var game=EditorWindow.GetWindow(type);
        object Read(string name)
        {
            try{return type.GetProperty(name,BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic)?.GetValue(game)?.ToString();}
            catch{return "Unavailable";}
        }
        var textures=new List<object>();
        foreach(var root in scene.GetRootGameObjects().Where(x=>x.name=="baby"||x.name=="room_clean"))
        foreach(var material in root.GetComponentsInChildren<Renderer>(true).SelectMany(x=>x.sharedMaterials).Where(m=>m!=null).Distinct())
        foreach(var slot in material.GetTexturePropertyNames())
        {
            var texture=material.GetTexture(slot);if(texture==null)continue;
            textures.Add(new{root=root.name,material=material.name,slot,texture=texture.name,width=texture.width,height=texture.height,filter=texture.filterMode.ToString(),aniso=texture.anisoLevel,mipmaps=(texture as Texture2D)?.mipmapCount,path=AssetDatabase.GetAssetPath(texture)});
        }
        var dog=scene.GetRootGameObjects().Single(g=>g.name=="baby");
        var bounds=dog.GetComponentsInChildren<Renderer>(true).Select(x=>x.bounds).ToArray();
        var report=new {
            scene=scene.path,dirty=scene.isDirty,playing=Application.isPlaying,roots=scene.GetRootGameObjects().Select(x=>x.name).ToArray(),transforms=Transforms().Count,
            camera=new {position=camera.transform.position.ToString("R"),rotation=camera.transform.rotation.ToString("R"),camera.fieldOfView,camera.allowMSAA,camera.allowDynamicResolution,camera.pixelWidth,camera.pixelHeight,antiAliasing=extra.antialiasing.ToString(),aaQuality=extra.antialiasingQuality.ToString(),postProcessing=extra.renderPostProcessing},
            quality=new {index=QualitySettings.GetQualityLevel(),name=QualitySettings.names[QualitySettings.GetQualityLevel()],QualitySettings.antiAliasing,QualitySettings.globalTextureMipmapLimit,anisotropic=QualitySettings.anisotropicFiltering.ToString()},
            urp=new {path=AssetDatabase.GetAssetPath(pipeline),pipeline.renderScale,pipeline.msaaSampleCount,upscaling=pipeline.upscalingFilter.ToString()},
            gameView=new{targetSize=Read("targetSize"),selectedSizeIndex=Read("selectedSizeIndex"),lowResolution=Read("lowResolutionForAspectRatios")},
            sceneView=new{effects=SceneView.lastActiveSceneView?.sceneViewState.showImageEffects,camera=SceneView.lastActiveSceneView?.camera?.pixelRect.ToString()},
            volumes=UnityEngine.Object.FindObjectsByType<Volume>(FindObjectsSortMode.None).Select(v=>new{v.name,effects=v.sharedProfile?.components.Select(c=>new{type=c.GetType().Name,c.active}).ToArray()}).ToArray(),
            dogBounds=bounds.Select(b=>new{center=b.center.ToString("R"),size=b.size.ToString("R"),min=b.min.ToString("R")}).ToArray(),textures
        };
        string json=JsonConvert.SerializeObject(report,Formatting.Indented);
        File.WriteAllText(Folder+"/baseline.json",json);
        if(scene.isDirty) {Directory.CreateDirectory("Temp/restore/ball-interaction");EditorSceneManager.SaveScene(scene,"Temp/restore/ball-interaction/scene-memory.unity",true);}
        return json;
    }
}
