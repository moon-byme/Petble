using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using TMPro;
using Petble.Interaction;
using Petble.Activities;
using Petble.Communication;
using Newtonsoft.Json;
public static class BuildRestActivity
{
    const string Art="Assets/Activities/Art";
    static readonly Color Brown=new Color(.31f,.21f,.18f),Cream=new Color(1,.95f,.80f),Gold=new Color(1,.78f,.29f),Green=new Color(.68f,.83f,.43f),Blue=new Color(.59f,.84f,.91f);
    static TMP_FontAsset font;
    public static string Baseline()
    {
        Directory.CreateDirectory("Artifacts/RestActivity");
        File.WriteAllText("Artifacts/RestActivity/transforms-before.json",JsonConvert.SerializeObject(Snapshot(),Formatting.Indented));
        if(AssetDatabase.FindAssets("t:TMP_FontAsset").Length==0)UnityEditor.AssetPackage.Package.Import("Library/PackageCache/com.unity.ugui@0727b404f3a0/Package Resources/TMP Essential Resources.unitypackage",false);
        return JsonConvert.SerializeObject(new{scene=SceneManager.GetActiveScene().path,roots=SceneManager.GetActiveScene().GetRootGameObjects().Select(g=>g.name).ToArray(),camera=Camera.main.transform.position.ToString("R"),fonts=AssetDatabase.FindAssets("t:TMP_FontAsset").Length});
    }
    public static string Build()
    {
        if(EditorApplication.isPlaying)throw new Exception("Exit Play Mode.");
        var scene=SceneManager.GetActiveScene();
        if(scene.path!="Assets/Scenes/SampleScene.unity"||scene.GetRootGameObjects().Any(g=>g.name=="RestActivity"))throw new Exception("Inspect SampleScene; feature may already exist.");
        var before=Snapshot();
        Directory.CreateDirectory(Art);AssetDatabase.Refresh();
        if(Sprite("Rest")==null)GenerateArt();
        font=AssetDatabase.FindAssets("t:TMP_FontAsset").Select(g=>AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(g))).First(f=>f.name.Contains("LiberationSans SDF"));
        var roots=scene.GetRootGameObjects();var dog=roots.Single(g=>g.name=="baby");var camera=Camera.main;
        var needs=UnityEngine.Object.FindAnyObjectByType<PetNeedsController>();
        var oldCanvas=needs.GetComponent<Canvas>();
        foreach(var name in new[]{"Ball","BallInteraction"})roots.Single(g=>g.name==name).SetActive(false);
        oldCanvas.transform.Find("BallDwellIndicator").gameObject.SetActive(false);
        var so=new SerializedObject(needs);so.FindProperty("requestPlayOnEnable").boolValue=false;so.FindProperty("restPictogram").objectReferenceValue=Sprite("Rest");so.ApplyModifiedPropertiesWithoutUndo();
        var bubble=needs.ThoughtBubble;
        so=new SerializedObject(bubble);so.FindProperty("defaultImage").objectReferenceValue=Sprite("Rest");so.ApplyModifiedPropertiesWithoutUndo();
        var root=new GameObject("RestActivity");root.SetActive(false);
        var mouse=root.AddComponent<MousePointerInput>();var router=root.AddComponent<PointerInputRouter>();router.Configure(mouse);
        var selector=root.AddComponent<DwellSelector>();var pose=root.AddComponent<RestPoseController>();pose.Configure(dog.GetComponent<Animator>());
        var log=root.AddComponent<InteractionEventLog>();var progression=root.AddComponent<ProgressionController>();
        var catalog=ScriptableObject.CreateInstance<ActivityCatalog>();AssetDatabase.CreateAsset(catalog,"Assets/Activities/ActivityCatalog.asset");progression.Configure(catalog);
        var targetGo=new GameObject("RestRugTarget");targetGo.transform.SetParent(root.transform,false);
        var ray=camera.ViewportPointToRay(new Vector3(.50f,.22f,0));
        new Plane(Vector3.up,new Vector3(0,-121.09f,0)).Raycast(ray,out float distance);targetGo.transform.position=ray.GetPoint(distance);
        var halo=GameObject.CreatePrimitive(PrimitiveType.Quad);halo.name="WarmRugHalo";halo.transform.SetParent(targetGo.transform,false);
        UnityEngine.Object.DestroyImmediate(halo.GetComponent<Collider>());
        halo.transform.localRotation=Quaternion.Euler(90,0,0);halo.transform.localScale=new Vector3(24,26,1);
        var material=new Material(Shader.Find("Universal Render Pipeline/Unlit")){name="RestWarmHalo"};
        material.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Art+"/Halo.png"));
        material.SetColor("_BaseColor",Color.white);material.SetFloat("_Surface",1);material.SetFloat("_Blend",0);
        material.SetFloat("_SrcBlend",(float)UnityEngine.Rendering.BlendMode.SrcAlpha);material.SetFloat("_DstBlend",(float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        material.SetFloat("_ZWrite",0);material.SetFloat("_Cull",0);material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");material.renderQueue=3000;
        AssetDatabase.CreateAsset(material,Art+"/RestWarmHalo.mat");halo.GetComponent<Renderer>().sharedMaterial=material;
        halo.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;halo.GetComponent<Renderer>().receiveShadows=false;
        var target=targetGo.AddComponent<RestInteractionTarget>();target.Configure(halo.GetComponent<Renderer>());
        var uiGo=new GameObject("RestInterface",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler));
        uiGo.transform.SetParent(root.transform,false);var canvas=uiGo.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=200;
        var scaler=uiGo.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1080);scaler.matchWidthOrHeight=.5f;
        var ui=uiGo.AddComponent<RestInterfaceView>();selector.Configure(router,target,camera,canvas);
        ui.Configure(canvas,camera,bubble.FollowTarget,router,selector,pose,progression,log);
        RectTransform owner=(RectTransform)uiGo.transform;
        var hud=Rect("Progression",owner,new Vector2(540,150),new Vector2(310,-110),new Vector2(0,1));
        var track=Img("Bar",hud,"Capsule",new Vector2(440,82),new Vector2(42,0));
        var fill=Img("Fill",track.rectTransform,"CapsuleFill",new Vector2(374,66),new Vector2(25,0));fill.type=UnityEngine.UI.Image.Type.Filled;fill.fillMethod=UnityEngine.UI.Image.FillMethod.Horizontal;fill.fillAmount=0;
        var counter=Text("PawCount",hud,"0/25",40,new Vector2(320,68),new Vector2(75,0));
        var badge=Img("PawBadge",hud,"Circle",new Vector2(142,142),new Vector2(-195,0));
        Img("Paw",badge.rectTransform,"PawGreen",new Vector2(94,94),Vector2.zero);
        var levelCircle=Img("LevelBadge",hud,"CircleBlue",new Vector2(58,58),new Vector2(-143,-53));
        var level=Text("Level",levelCircle.rectTransform,"0",31,new Vector2(52,52),Vector2.zero);
        var menu=new RectTransform[3];string[] names={"Affection","GivePaw","Music"},icons={"Heart","Paw","Music"};
        for(int i=0;i<3;i++)
        {
            var item=Img(names[i],owner,"Circle",new Vector2(116,116),new Vector2(105,140-i*148),new Vector2(0,.5f));
            Img("Icon",item.rectTransform,icons[i],new Vector2(74,74),Vector2.zero);
            var pending=Img("Pending",item.rectTransform,"CircleGold",new Vector2(34,34),new Vector2(43,43));Text("Exclamation",pending.rectTransform,"!",26,new Vector2(30,30),Vector2.zero);
            menu[i]=item.rectTransform;
        }
        var zzz=Text("RestZzz",owner,"Zzz",36,new Vector2(130,70),Vector2.zero);zzz.color=new Color(.43f,.28f,.66f);zzz.gameObject.SetActive(false);
        var tokens=new UnityEngine.UI.Image[4];
        for(int i=0;i<tokens.Length;i++){tokens[i]=Img("RewardPaw"+(i+1),owner,"PawGlow",new Vector2(76,76),Vector2.zero);tokens[i].enabled=false;}
        var cursor=Rect("PawCursor",owner,new Vector2(108,108),Vector2.zero);
        var glow=Img("WarmGlow",cursor,"Glow",new Vector2(118,118),Vector2.zero);
        var ring=Img("DwellTrack",cursor,"RingTrack",new Vector2(106,106),Vector2.zero);
        var radial=Img("DwellProgress",cursor,"Ring",new Vector2(106,106),Vector2.zero);radial.type=UnityEngine.UI.Image.Type.Filled;radial.fillMethod=UnityEngine.UI.Image.FillMethod.Radial360;radial.fillOrigin=(int)UnityEngine.UI.Image.Origin360.Top;radial.fillAmount=0;
        Img("Paw",cursor,"Paw",new Vector2(64,64),Vector2.zero);
        so=new SerializedObject(ui);
        Set(so,"badge",badge.rectTransform);Set(so,"cursor",cursor);Set(so,"cursorHalo",glow.rectTransform);Set(so,"zzz",zzz.rectTransform);
        Set(so,"barFill",fill);Set(so,"cursorProgress",radial);Set(so,"counter",counter);Set(so,"level",level);
        var array=so.FindProperty("menuItems");array.arraySize=menu.Length;for(int i=0;i<menu.Length;i++)array.GetArrayElementAtIndex(i).objectReferenceValue=menu[i];
        array=so.FindProperty("tokenImages");array.arraySize=tokens.Length;for(int i=0;i<tokens.Length;i++)array.GetArrayElementAtIndex(i).objectReferenceValue=tokens[i];
        so.ApplyModifiedPropertiesWithoutUndo();
        var activity=root.AddComponent<RestActivityController>();activity.Configure(needs,selector,target,pose,progression,ui,log);
        root.SetActive(true);
        AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        var after=Snapshot();var changed=before.Keys.Where(k=>after[k]!=before[k]).ToArray();
        File.WriteAllText("Artifacts/RestActivity/build.json",JsonConvert.SerializeObject(new{changed,originalTransforms=before.Count,target=targetGo.transform.position.ToString("R"),catalog=catalog.activities},Formatting.Indented));
        return "Rest scene authored. Original transform differences: "+string.Join(",",changed);
    }
    public static string Refine()
    {
        if(EditorApplication.isPlaying)throw new Exception("Stop Play Mode first.");
        GenerateArt();
        var target=UnityEngine.Object.FindAnyObjectByType<RestInteractionTarget>();
        var ray=Camera.main.ViewportPointToRay(new Vector3(.50f,.27f,0));
        new Plane(Vector3.up,new Vector3(0,-121.09f,0)).Raycast(ray,out float distance);
        target.transform.position=ray.GetPoint(distance);
        target.transform.Find("WarmRugHalo").localScale=new Vector3(34,16,1);
        var so=new SerializedObject(target);so.FindProperty("worldRadii").vector2Value=new Vector2(17,8);so.ApplyModifiedPropertiesWithoutUndo();
        var menu=UnityEngine.Object.FindAnyObjectByType<RestInterfaceView>();
        var track=menu.transform.Find("PawCursor/DwellTrack").GetComponent<UnityEngine.UI.Image>();
        track.color=new Color(1,1,1,.4f);
        AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        return "Transparent outlined sprites, rounded bar and oval rug halo refined.";
    }
    public static Dictionary<string,string> Snapshot()
    {
        var data=new Dictionary<string,string>();
        foreach(var root in SceneManager.GetActiveScene().GetRootGameObjects())foreach(var t in root.GetComponentsInChildren<Transform>(true))
            data[root.name+"/"+AnimationUtility.CalculateTransformPath(t,root.transform)]=t.localPosition.ToString("R")+"|"+t.localRotation.ToString("R")+"|"+t.localScale.ToString("R");
        return data;
    }
    static void Set(SerializedObject so,string name,UnityEngine.Object value)=>so.FindProperty(name).objectReferenceValue=value;
    static RectTransform Rect(string name,Transform parent,Vector2 size,Vector2 position,Vector2? anchor=null)
    {
        var go=new GameObject(name,typeof(RectTransform));go.transform.SetParent(parent,false);var r=(RectTransform)go.transform;
        r.anchorMin=r.anchorMax=anchor??new Vector2(.5f,.5f);r.pivot=new Vector2(.5f,.5f);r.sizeDelta=size;r.anchoredPosition=position;return r;
    }
    static UnityEngine.UI.Image Img(string name,Transform parent,string sprite,Vector2 size,Vector2 pos,Vector2? anchor=null)
    {var r=Rect(name,parent,size,pos,anchor);var image=r.gameObject.AddComponent<UnityEngine.UI.Image>();image.sprite=Sprite(sprite);image.raycastTarget=false;return image;}
    static TMP_Text Text(string name,Transform parent,string value,int size,Vector2 dimensions,Vector2 pos)
    {var r=Rect(name,parent,dimensions,pos);var text=r.gameObject.AddComponent<TextMeshProUGUI>();text.font=font;text.text=value;text.fontSize=size;text.fontStyle=FontStyles.Bold;text.alignment=TextAlignmentOptions.Center;text.color=Brown;text.raycastTarget=false;return text;}
    static Sprite Sprite(string name)=>AssetDatabase.LoadAssetAtPath<Sprite>(Art+"/"+name+".png");
    static float Ellipse(Vector2 p,Vector2 c,Vector2 r)=>((p-c)/r).magnitude-1;
    static float Box(Vector2 p,Vector2 c,Vector2 half,float round)
    {Vector2 q=new Vector2(Mathf.Abs(p.x-c.x),Mathf.Abs(p.y-c.y))-half+Vector2.one*round;return new Vector2(Mathf.Max(q.x,0),Mathf.Max(q.y,0)).magnitude+Mathf.Min(Mathf.Max(q.x,q.y),0)-round;}
    static float Paw(Vector2 p)
    {
        float d=Ellipse(p,new Vector2(0,-.22f),new Vector2(.36f,.30f));
        d=Mathf.Min(d,Ellipse(p,new Vector2(-.43f,.15f),new Vector2(.16f,.23f)));
        d=Mathf.Min(d,Ellipse(p,new Vector2(-.17f,.44f),new Vector2(.17f,.24f)));
        d=Mathf.Min(d,Ellipse(p,new Vector2(.20f,.42f),new Vector2(.17f,.24f)));
        return Mathf.Min(d,Ellipse(p,new Vector2(.45f,.12f),new Vector2(.16f,.23f)))*.3f;
    }
    static Color Ink(float d,Color fill,float border=.035f)
    {
        float alpha=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.004f,.004f,d));
        return new Color(d> -border?Brown.r:fill.r,d> -border?Brown.g:fill.g,d> -border?Brown.b:fill.b,alpha);
    }
    static void Save(string name,int w,int h,Func<Vector2,Color> pixel)
    {
        bool preserveRestImporter=name=="Rest"&&File.Exists(Art+"/"+name+".png.meta");
        var tex=new Texture2D(w,h,TextureFormat.RGBA32,false);var colors=new Color[w*h];
        for(int y=0;y<h;y++)for(int x=0;x<w;x++)colors[y*w+x]=pixel(new Vector2((x+.5f)/w*2-1,(y+.5f)/h*2-1));
        tex.SetPixels(colors);tex.Apply();string path=Art+"/"+name+".png";File.WriteAllBytes(path,tex.EncodeToPNG());UnityEngine.Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);if(preserveRestImporter)return;var importer=(TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.mipmapEnabled=false;importer.alphaIsTransparency=true;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.maxTextureSize=1024;importer.SaveAndReimport();
    }
    public static string UpdateRestIllustration()
    {
        string path=Art+"/Rest.png";byte[] meta=File.ReadAllBytes(path+".meta");
        var before=AssetDatabase.LoadAssetAtPath<Sprite>(path);
        AssetDatabase.TryGetGUIDAndLocalFileIdentifier(before,out string guid,out long localId);
        GenerateRestArt();
        var after=AssetDatabase.LoadAssetAtPath<Sprite>(path);
        AssetDatabase.TryGetGUIDAndLocalFileIdentifier(after,out string nextGuid,out long nextId);
        if(guid!=nextGuid||localId!=nextId||!meta.SequenceEqual(File.ReadAllBytes(path+".meta")))throw new Exception("Rest sprite identity or importer changed.");
        return JsonConvert.SerializeObject(new{guid,localId,identityPreserved=true});
    }
    static Color Over(Color top,Color bottom)
    {
        float alpha=top.a+bottom.a*(1-top.a);if(alpha<.0001f)return Color.clear;
        return new Color((top.r*top.a+bottom.r*bottom.a*(1-top.a))/alpha,(top.g*top.a+bottom.g*bottom.a*(1-top.a))/alpha,(top.b*top.a+bottom.b*bottom.a*(1-top.a))/alpha,alpha);
    }
    static Color SoftInk(float distance,Color fill,Color outline,float width)
    {
        float alpha=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.004f,.004f,distance));
        Color color=Color.Lerp(outline,fill,Mathf.SmoothStep(0,1,Mathf.InverseLerp(-width,-width-.012f,distance)));
        color.a=alpha;return color;
    }
    static void GenerateRestArt()
    {
        Save("Rest",512,512,p=>{
            Vector2 q=p-new Vector2(-.07f,-.25f);
            float angle=.10f; q=new Vector2(q.x*Mathf.Cos(angle)-q.y*Mathf.Sin(angle),q.x*Mathf.Sin(angle)+q.y*Mathf.Cos(angle));
            float pillow=Box(q,Vector2.zero,new Vector2(.72f,.34f),.20f)-.018f*Mathf.Cos(q.x*4);
            float shadow=Box(q+new Vector2(0,.04f),Vector2.zero,new Vector2(.73f,.34f),.21f);
            Color c=new Color(.49f,.45f,.56f,Mathf.Exp(-Mathf.Max(0,shadow)*45)*.10f);
            float light=Mathf.Clamp01(.55f+q.y*.75f-q.x*.12f);
            Color fabric=Color.Lerp(new Color(.68f,.75f,.88f),new Color(.88f,.90f,.98f),light);
            Color body=SoftInk(pillow,fabric,new Color(.53f,.47f,.54f),.019f);
            float seam=Mathf.Abs(Box(q,Vector2.zero,new Vector2(.635f,.265f),.155f));
            if(seam<.008f&&pillow<-.045f)body=Color.Lerp(body,new Color(.60f,.65f,.78f,body.a),.35f);
            float highlight=Ellipse(q,new Vector2(-.20f,.10f),new Vector2(.37f,.10f));
            if(highlight<0&&pillow<-.07f)body=Color.Lerp(body,new Color(.96f,.96f,1,body.a),.18f*(1-Mathf.Clamp01(-highlight)));
            c=Over(body,c);
            float outer=(p-new Vector2(.34f,.40f)).magnitude-.30f;
            float cut=.272f-(p-new Vector2(.455f,.49f)).magnitude;
            float crescent=Mathf.Max(outer,cut);
            Color moon=SoftInk(crescent,new Color(1,.89f,.62f),new Color(.67f,.56f,.39f),.014f);
            c=Over(moon,c);
            foreach(var star in new[]{new Vector2(-.37f,.37f),new Vector2(-.12f,.62f)})
            {
                Vector2 d=p-star;float diamond=Mathf.Abs(d.x)*.85f+Mathf.Abs(d.y)*.60f-.028f;
                c=Over(SoftInk(diamond,new Color(1,.90f,.67f),new Color(.78f,.67f,.51f),.005f),c);
            }
            return c;
        });
    }
    static void GenerateArt()
    {
        Save("Circle",256,256,p=>Ink(p.magnitude-.94f,Cream,.065f));
        Save("CircleBlue",128,128,p=>Ink(p.magnitude-.93f,Blue,.10f));
        Save("CircleGold",128,128,p=>Ink(p.magnitude-.93f,Gold,.09f));
        Save("Capsule",640,128,p=>Ink(Box(Vector2.Scale(p,new Vector2(5,1)),Vector2.zero,new Vector2(4.90f,.90f),.80f),Cream,.10f));
        Save("CapsuleFill",640,128,p=>new Color(Gold.r,Gold.g,Gold.b,1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.01f,.01f,Box(Vector2.Scale(p,new Vector2(5,1)),Vector2.zero,new Vector2(4.95f,.95f),.88f)))));
        Save("Paw",256,256,p=>Ink(Paw(p),Cream,.035f));
        Save("PawGreen",256,256,p=>Ink(Paw(p),Green,.035f));
        Save("PawGlow",256,256,p=>{Color c=Ink(Paw(p),Cream,.028f);float a=Mathf.Exp(-Mathf.Max(0,Paw(p))*26)*.4f;if(c.a<.1f)return new Color(1,.78f,.33f,a);return c;});
        Save("Heart",256,256,p=>{
            p.y+=.02f;float d=Mathf.Min(Ellipse(p,new Vector2(-.23f,.2f),new Vector2(.35f,.35f)),Ellipse(p,new Vector2(.23f,.2f),new Vector2(.35f,.35f)))*.3f;
            float triangle=Mathf.Max((Mathf.Abs(p.x)*1.4f-p.y-.60f)/1.72f,p.y-.22f);
            d=Mathf.Min(d,triangle);return Ink(d,new Color(.94f,.56f,.60f),.035f);});
        Save("Music",256,256,p=>{
            float d=Mathf.Min(Ellipse(p,new Vector2(-.34f,-.4f),new Vector2(.24f,.16f))*.2f,Ellipse(p,new Vector2(.35f,-.25f),new Vector2(.24f,.16f))*.2f);
            d=Mathf.Min(d,Box(p,new Vector2(-.16f,.05f),new Vector2(.055f,.5f),.03f));
            d=Mathf.Min(d,Box(p,new Vector2(.53f,.15f),new Vector2(.055f,.5f),.03f));
            d=Mathf.Min(d,Box(p,new Vector2(.18f,.58f),new Vector2(.39f,.09f),.04f));return Ink(d,new Color(.59f,.65f,.88f),.025f);});
        GenerateRestArt();
        Save("Glow",256,256,p=>new Color(1,.81f,.41f,Mathf.Exp(-p.sqrMagnitude*4)*.44f));
        Save("RingTrack",256,256,p=>new Color(1,.98f,.88f,Mathf.Exp(-Mathf.Pow((p.magnitude-.81f)/.055f,2))*.85f));
        Save("Ring",256,256,p=>new Color(1,.75f,.17f,Mathf.Exp(-Mathf.Pow((p.magnitude-.81f)/.055f,2))));
        Save("Halo",1024,1024,p=>{
            float r=p.magnitude;float ring=Mathf.Exp(-Mathf.Pow((r-.78f)/.021f,2));
            float glow=Mathf.Exp(-Mathf.Pow((r-.78f)/.13f,2))*.35f;
            return new Color(1,.78f,.32f,Mathf.Clamp01(ring*.95f+glow+Mathf.Exp(-r*r*2)*.07f));});
    }
}
