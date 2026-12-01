using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEditor;
using Newtonsoft.Json;
public static class InspectBallQuality
{
    const string Folder="Artifacts/BallInteraction";
    const BindingFlags Flags=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
    public static string Inspect()
    {
        var camera=Camera.main;var data=camera.GetComponent<UniversalAdditionalCameraData>();
        var pipeline=(UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline;
        Type type=typeof(Editor).Assembly.GetType("UnityEditor.GameView");var window=EditorWindow.GetWindow(type);
        object zoom=type.GetField("m_ZoomArea",Flags)?.GetValue(window);
        string scale=zoom?.GetType().GetProperty("scale",Flags)?.GetValue(zoom)?.ToString();
        object low=type.GetProperty("lowResolutionForAspectRatios",Flags)?.GetValue(window);
        var report=new{renderWidth=Screen.width,renderHeight=Screen.height,windowRect=window.position.ToString(),
            previewScale=scale??"Unavailable",lowResolutionForAspectRatios=low,
            renderScale=pipeline.renderScale,msaa=pipeline.msaaSampleCount,postProcessAA=data.antialiasing.ToString(),
            dynamicResolution=camera.allowDynamicResolution,textureMipmapLimit=QualitySettings.globalTextureMipmapLimit,
            conclusion="Preview zoom and render pixel coverage must be distinguished from source texture detail. MSAA reduces edge aliasing; it cannot restore texture detail.",
            unchangedOriginalAssets=true};
        string json=JsonConvert.SerializeObject(report,Formatting.Indented);File.WriteAllText(Folder+"/quality.json",json);return json;
    }
    static async Task Wait(float seconds){double end=EditorApplication.timeSinceStartup+seconds;while(EditorApplication.timeSinceStartup<end)await Task.Delay(30);}
    static async Task Capture(string name)
    {string path=Folder+"/"+name+".png";if(File.Exists(path))File.Delete(path);ScreenCapture.CaptureScreenshot(path);await Wait(.7f);if(!File.Exists(path))throw new Exception("Capture not written.");}
    public static async Task<string> CompareAA()
    {
        if(!Application.isPlaying)throw new Exception("Enter Play Mode.");
        var original=QualitySettings.renderPipeline;
        var source=(UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline;
        var temporary=UnityEngine.Object.Instantiate(source);temporary.name="TemporaryTechnicalAATest";
        try
        {
            await Capture("quality-msaa1");
            temporary.msaaSampleCount=4;QualitySettings.renderPipeline=temporary;await Wait(1.5f);
            await Capture("quality-msaa4");
        }
        finally{QualitySettings.renderPipeline=original;UnityEngine.Object.Destroy(temporary);}
        await Wait(.7f);
        string json=JsonConvert.SerializeObject(new{testedSamples=new[]{1,4},persistentAssetChange=false,restoredAsset=UnityEditor.AssetDatabase.GetAssetPath(GraphicsSettings.currentRenderPipeline)},Formatting.Indented);
        File.WriteAllText(Folder+"/quality-comparison.json",json);return json;
    }
}
