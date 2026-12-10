using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Petble.Activities;
using Petble.Communication;
using Petble.Interaction;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
public static class ValidateAffectionLayout
{
 const BindingFlags Flags=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
 const string Folder="Artifacts/Affection";
 static async Task Until(Func<bool> condition)
 {double end=EditorApplication.timeSinceStartup+30;while(!condition()){if(EditorApplication.timeSinceStartup>end)throw new TimeoutException("layout condition");await Task.Delay(20);}}
 static bool Inside(RectTransform rect)
 {var corners=new Vector3[4];rect.GetWorldCorners(corners);return corners.Select(p=>RectTransformUtility.WorldToScreenPoint(null,p)).All(p=>Screen.safeArea.Contains(p));}
 static object Group()
 {
  var type=typeof(Editor).Assembly.GetType("UnityEditor.GameViewSizes");
  var instance=typeof(ScriptableSingleton<>).MakeGenericType(type).GetProperty("instance",BindingFlags.Public|BindingFlags.Static).GetValue(null);
  return type.GetMethod("GetGroup").Invoke(instance,new[]{Enum.Parse(typeof(Editor).Assembly.GetType("UnityEditor.GameViewSizeGroupType"),"Standalone")});
 }
 public static async Task<object> Run()
 {
  if(!Application.isPlaying)throw new Exception("Play Mode required");Directory.CreateDirectory(Folder);
  var gv=typeof(Editor).Assembly.GetType("UnityEditor.GameView");var window=EditorWindow.GetWindow(gv);
  var selected=gv.GetProperty("selectedSizeIndex",Flags);int previous=(int)selected.GetValue(window);
  var group=Group();int builtin=(int)group.GetType().GetMethod("GetBuiltinCount").Invoke(group,null);
  int custom=(int)group.GetType().GetMethod("GetCustomCount").Invoke(group,null);
  var rest=UnityEngine.Object.FindAnyObjectByType<RestActivityController>();var paw=UnityEngine.Object.FindAnyObjectByType<AffectionActivity>();
  var view=UnityEngine.Object.FindAnyObjectByType<RestInterfaceView>();var pose=UnityEngine.Object.FindAnyObjectByType<RestPoseController>();
  var needs=UnityEngine.Object.FindAnyObjectByType<PetNeedsController>();var canvas=view.GetComponent<Canvas>();
  var router=UnityEngine.Object.FindAnyObjectByType<PointerInputRouter>();router.SetSource(new LayoutPointer());
  var results=new List<object>();
  try
  {
   if(paw.IsActive)paw.Cancel();rest.Cancel();
   await Until(()=>pose.IsIdle&&!paw.IsActive&&rest.FreeSecondsRemaining<=0);
   if(rest.State==RestActivityState.AwaitingSelection)rest.Cancel();
   rest.Cancel();if(!paw.TryRequest())throw new Exception("Affection invitation unavailable");await Until(()=>paw.Available);
   foreach(var dimensions in new[]{new Vector2Int(1920,1080),new Vector2Int(1280,720),new Vector2Int(800,600),new Vector2Int(720,1280)})
   {
    var sizeType=typeof(Editor).Assembly.GetType("UnityEditor.GameViewSize");var kind=typeof(Editor).Assembly.GetType("UnityEditor.GameViewSizeType");
    var ctor=sizeType.GetConstructor(Flags,null,new[]{kind,typeof(int),typeof(int),typeof(string)},null);
    int count=(int)group.GetType().GetMethod("GetCustomCount").Invoke(group,null);
    var size=ctor.Invoke(new[]{Enum.Parse(kind,"FixedResolution"),(object)dimensions.x,dimensions.y,"Affection QA "+dimensions});
    group.GetType().GetMethod("AddCustomSize").Invoke(group,new[]{size});selected.SetValue(window,builtin+count);window.Repaint();
    await Until(()=>Screen.width==dimensions.x&&Screen.height==dimensions.y);await Task.Delay(400);Canvas.ForceUpdateCanvases();
    var row=(RectTransform)view.transform.Find("ShibiPanel");var progress=(RectTransform)view.transform.Find("Progression");
    bool safe=Inside(row)&&Inside(progress)&&Inside(needs.ThoughtBubble.BubbleRect);
    bool original=Enumerable.Range(0,row.childCount).All(i=>row.GetChild(i).GetComponent<Outline>()==null);
    bool projected=paw.ProjectArea(Camera.main,canvas.scaleFactor,out var center,out var radii);
    bool haloSafe=projected&&Screen.safeArea.Contains(center-radii)&&Screen.safeArea.Contains(center+radii);
    var corners=new Vector3[4];needs.ThoughtBubble.BubbleRect.GetWorldCorners(corners);
    var bmin=RectTransformUtility.WorldToScreenPoint(null,corners[0]);var bmax=RectTransformUtility.WorldToScreenPoint(null,corners[2]);
    bool bubbleSeparate=!new Rect(center-radii,radii*2).Overlaps(Rect.MinMaxRect(bmin.x,bmin.y,bmax.x,bmax.y));
    results.Add(new{width=Screen.width,height=Screen.height,safe,original,haloSafe,bubbleSeparate});
    File.WriteAllText(Folder+"/layout.json",JsonConvert.SerializeObject(results,Formatting.Indented));
    ScreenCapture.CaptureScreenshot(Folder+"/Layout-"+dimensions.x+"x"+dimensions.y+".png");await Task.Delay(400);
    if(!safe||!original||!haloSafe||!bubbleSeparate)throw new Exception("Layout failed at "+dimensions);
   }
   return new{passed=results.Count,resolutions=results};
  }
  finally
  {
   selected.SetValue(window,previous);
   int count=(int)group.GetType().GetMethod("GetCustomCount").Invoke(group,null);
   for(int i=count-1;i>=custom;i--)group.GetType().GetMethod("RemoveCustomSize").Invoke(group,new object[]{builtin+i});
   window.Repaint();router.SetSource(null);if(paw.IsActive)paw.Cancel();
  }
 }
 private sealed class LayoutPointer:IInteractionPointerSource
 {public PointerSample ReadSample()=>new PointerSample(new Vector2(.97f,.08f),Time.realtimeSinceStartupAsDouble,true,PointerDataKind.SyntheticTest,"layout-validation");}
}
