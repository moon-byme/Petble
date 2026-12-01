using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEditor;
using UnityEditor.SceneManagement;
using Petble.Interaction;
using Petble.Communication;
using Newtonsoft.Json;

public static class BuildBallInteraction
{
    const string Root="Assets/Interaction";
    const string Art=Root+"/Art";
    const string Prefab=Root+"/Ball.prefab";
    public static string Build()
    {
        if(EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode)throw new Exception("Exit Play Mode.");
        var scene=SceneManager.GetActiveScene();
        if(scene.path!="Assets/Scenes/SampleScene.unity" || scene.isDirty)throw new Exception("Save and inspect SampleScene before building.");
        if(scene.GetRootGameObjects().Any(g=>g.name=="BallInteraction"))throw new Exception("Feature already exists. Edit it in place.");
        Directory.CreateDirectory(Art);Directory.CreateDirectory("Artifacts/BallInteraction");
        var before=Snapshot();
        File.WriteAllText("Artifacts/BallInteraction/build-transforms-before.json",JsonConvert.SerializeObject(before,Formatting.Indented));
        var camera=Camera.main;
        var dog=scene.GetRootGameObjects().Single(g=>g.name=="baby");
        var needs=UnityEngine.Object.FindAnyObjectByType<PetNeedsController>();
        var canvas=needs.GetComponent<Canvas>();
        GenerateArt();
        var mesh=BuildMesh();AssetDatabase.CreateAsset(mesh,Art+"/BallMesh.asset");
        var material=new Material(Shader.Find("Universal Render Pipeline/Lit")){name="ShibiBall"};
        material.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Art+"/BallSurface.png"));
        material.SetColor("_BaseColor",Color.white);material.SetFloat("_Smoothness",.22f);material.SetFloat("_Metallic",0);
        material.SetTexture("_EmissionMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Art+"/BallSurface.png"));
        material.SetColor("_EmissionColor",new Color(.24f,.24f,.24f,1));material.EnableKeyword("_EMISSION");
        AssetDatabase.CreateAsset(material,Art+"/Ball.mat");
        var preview=EditorSceneManager.NewPreviewScene();
        GameObject ballPrefab;
        try
        {
            var root=new GameObject("PlayBall",typeof(BallInteractionTarget));
            SceneManager.MoveGameObjectToScene(root,preview);
            var visual=new GameObject("Visual",typeof(MeshFilter),typeof(MeshRenderer));
            visual.transform.SetParent(root.transform,false);
            visual.GetComponent<MeshFilter>().sharedMesh=mesh;visual.GetComponent<MeshRenderer>().sharedMaterial=material;
            root.GetComponent<BallInteractionTarget>().Configure(visual.transform,visual.GetComponent<MeshRenderer>());
            var area=new SerializedObject(root.GetComponent<BallInteractionTarget>());area.FindProperty("interactionRadius").floatValue=135;area.ApplyModifiedPropertiesWithoutUndo();
            ballPrefab=PrefabUtility.SaveAsPrefabAsset(root,Prefab);
        }
        finally{EditorSceneManager.ClosePreviewScene(preview);}
        var ball=(GameObject)PrefabUtility.InstantiatePrefab(ballPrefab,scene);
        var target=ball.GetComponent<BallInteractionTarget>();
        Ray ray=camera.ViewportPointToRay(new Vector3(.61f,.20f,0));
        var room=scene.GetRootGameObjects().Single(g=>g.name=="room_clean");
        Vector3 floor=FloorHit(room,ray,dog.transform.position.y-1);
        ball.transform.position=floor+Vector3.up*(target.VisualDiameter*.5f+.03f);
        // Align the middle yellow panel with the camera without changing the mesh or icon.
        Vector3 toward=camera.transform.position-ball.transform.position;
        float theta=Mathf.Atan2(toward.z,toward.x)*Mathf.Rad2Deg;
        target.Visual.localRotation=Quaternion.Euler(0,90-theta,0);
        PrefabUtility.RecordPrefabInstancePropertyModifications(target.Visual);
        Undo.RegisterCreatedObjectUndo(ball,"Create interactive ball");

        var activityObject=new GameObject("BallInteraction");activityObject.SetActive(false);
        Undo.RegisterCreatedObjectUndo(activityObject,"Create ball interaction");
        var mouse=activityObject.AddComponent<MousePointerInput>();
        var selector=activityObject.AddComponent<DwellSelector>();
        var reaction=activityObject.AddComponent<ShibiReactionController>();
        var log=activityObject.AddComponent<InteractionEventLog>();
        var activity=activityObject.AddComponent<BallActivityController>();
        selector.Configure(mouse,target,camera,canvas);reaction.Configure(dog.GetComponent<Animator>());
        var indicator=new GameObject("BallDwellIndicator",typeof(RectTransform),typeof(CanvasGroup),typeof(DwellProgressView));
        indicator.transform.SetParent(canvas.transform,false);
        var indicatorRect=(RectTransform)indicator.transform;
        indicatorRect.anchorMin=Vector2.zero;indicatorRect.anchorMax=Vector2.one;indicatorRect.offsetMin=indicatorRect.offsetMax=Vector2.zero;
        var circle=new GameObject("Circle",typeof(RectTransform));circle.transform.SetParent(indicator.transform,false);
        var ring=(RectTransform)circle.transform;ring.anchorMin=ring.anchorMax=ring.pivot=new Vector2(.5f,.5f);
        ring.sizeDelta=Vector2.one*184;
        Image track=Image("Track",ring,Art+"/DwellTrack.png");
        Image progress=Image("Progress",ring,Art+"/DwellFill.png");
        progress.type=UnityEngine.UI.Image.Type.Filled;progress.fillMethod=UnityEngine.UI.Image.FillMethod.Radial360;
        progress.fillOrigin=(int)UnityEngine.UI.Image.Origin360.Top;progress.fillClockwise=true;progress.fillAmount=0;
        var group=indicator.GetComponent<CanvasGroup>();group.alpha=0;group.blocksRaycasts=false;group.interactable=false;
        var view=indicator.GetComponent<DwellProgressView>();view.Configure(target,selector,camera,canvas,ring,progress,group);
        activity.Configure(needs,selector,view,reaction,log,dog.GetComponent<Animator>());
        activityObject.SetActive(true);
        var after=Snapshot();
        var changed=before.Keys.Where(k=>!after.ContainsKey(k)||after[k]!=before[k]).ToArray();
        if(changed.Length>0)throw new Exception("Existing transforms changed: "+string.Join(",",changed));
        AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        var report=new{prefab=Prefab,position=ball.transform.position.ToString("R"),floor=floor.ToString("R"),
            visualDiameter=target.VisualDiameter,interactionRadiusReferencePixels=135,dwellSeconds=selector.DwellSeconds,
            viewport=camera.WorldToViewportPoint(ball.transform.position).ToString("R"),existingTransformsPreserved=before.Count,
            originalCameraUnchanged=true,proceduralMeshVertices=mesh.vertexCount,triangles=mesh.triangles.Length/3};
        string json=JsonConvert.SerializeObject(report,Formatting.Indented);
        File.WriteAllText("Artifacts/BallInteraction/build.json",json);return json;
    }


    public static string RefineTargetArea()
    {
        if(EditorApplication.isPlaying)throw new Exception("Exit Play Mode.");
        var contents=PrefabUtility.LoadPrefabContents(Prefab);
        try
        {
            var so=new SerializedObject(contents.GetComponent<BallInteractionTarget>());
            so.FindProperty("interactionRadius").floatValue=135;so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(contents,Prefab);
        }
        finally{PrefabUtility.UnloadPrefabContents(contents);}
        AssetDatabase.SaveAssets();
        return "Interaction radius 135 reference pixels: ring surrounds the visual ball in portrait too.";
    }
    public static string RefineReadability()
    {
        var material=AssetDatabase.LoadAssetAtPath<Material>(Art+"/Ball.mat");
        material.SetTexture("_EmissionMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Art+"/BallSurface.png"));
        material.SetColor("_EmissionColor",new Color(.24f,.24f,.24f,1));material.EnableKeyword("_EMISSION");
        EditorUtility.SetDirty(material);AssetDatabase.SaveAssets();
        return "Second visual pass: gentle fill on the new ball material; room assets unchanged.";
    }
    public static Dictionary<string,string> Snapshot()
    {
        var result=new Dictionary<string,string>();
        foreach(var root in SceneManager.GetActiveScene().GetRootGameObjects())
        foreach(var t in root.GetComponentsInChildren<Transform>(true))
            result["/"+root.name+"/"+AnimationUtility.CalculateTransformPath(t,root.transform)]=t.localPosition.ToString("R")+"|"+t.localRotation.ToString("R")+"|"+t.localScale.ToString("R");
        return result;
    }
    static Image Image(string name,RectTransform parent,string path)
    {
        var go=new GameObject(name,typeof(RectTransform),typeof(Image));go.transform.SetParent(parent,false);
        var rect=(RectTransform)go.transform;rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;
        var image=go.GetComponent<Image>();image.sprite=AssetDatabase.LoadAssetAtPath<Sprite>(path);image.raycastTarget=false;return image;
    }
    static Mesh BuildMesh()
    {
        const int nx=96,ny=64;
        var vertices=new Vector3[(nx+1)*(ny+1)];var normals=new Vector3[vertices.Length];var uv=new Vector2[vertices.Length];
        var triangles=new int[nx*ny*6];int ti=0;
        for(int y=0;y<=ny;y++)for(int x=0;x<=nx;x++)
        {
            float phi=Mathf.PI*y/ny,theta=2*Mathf.PI*x/nx;int i=y*(nx+1)+x;
            normals[i]=new Vector3(Mathf.Sin(phi)*Mathf.Cos(theta),Mathf.Cos(phi),Mathf.Sin(phi)*Mathf.Sin(theta));
            vertices[i]=normals[i]*.5f;uv[i]=new Vector2((float)x/nx,1-(float)y/ny);
            if(x<nx && y<ny){int b=i+nx+1;triangles[ti++]=i;triangles[ti++]=i+1;triangles[ti++]=b;triangles[ti++]=i+1;triangles[ti++]=b+1;triangles[ti++]=b;}
        }
        var mesh=new Mesh{name="ProceduralSoftPanelBall",vertices=vertices,normals=normals,uv=uv,triangles=triangles};
        mesh.RecalculateBounds();mesh.RecalculateTangents();return mesh;
    }
    static Vector3 FloorHit(GameObject room,Ray ray,float fallback)
    {
        float nearest=float.PositiveInfinity;
        foreach(var filter in room.GetComponentsInChildren<MeshFilter>(true))
        {
            var mesh=filter.sharedMesh;if(mesh==null)continue;
            Vector3[] v;int[] t;
            try{v=mesh.vertices;t=mesh.triangles;}catch{continue;}
            var matrix=filter.transform.localToWorldMatrix;
            for(int i=0;i<t.Length;i+=3)
            {
                Vector3 a=matrix.MultiplyPoint3x4(v[t[i]]),b=matrix.MultiplyPoint3x4(v[t[i+1]]),c=matrix.MultiplyPoint3x4(v[t[i+2]]);
                Vector3 e1=b-a,e2=c-a;
                if(Mathf.Abs(Vector3.Cross(e1,e2).normalized.y)<.85f)continue;
                Vector3 p=Vector3.Cross(ray.direction,e2);float det=Vector3.Dot(e1,p);
                if(Mathf.Abs(det)<.000001f)continue;
                Vector3 s=ray.origin-a;float u=Vector3.Dot(s,p)/det;if(u<0||u>1)continue;
                Vector3 q=Vector3.Cross(s,e1);float w=Vector3.Dot(ray.direction,q)/det;if(w<0||u+w>1)continue;
                float distance=Vector3.Dot(e2,q)/det;if(distance>0&&distance<nearest)nearest=distance;
            }
        }
        if(float.IsPositiveInfinity(nearest))
        {var plane=new Plane(Vector3.up,new Vector3(0,fallback,0));if(!plane.Raycast(ray,out nearest))throw new Exception("No floor intersection.");}
        return ray.GetPoint(nearest);
    }
    static void GenerateArt()
    {
        var colors=new[]{new Color32(242,121,99,255),new Color32(250,190,77,255),new Color32(68,166,181,255)};
        Write("BallSurface",1024,512,(x,y)=>{
            float panel=x/1024f*6;int index=Mathf.FloorToInt(panel)%3;float seam=Mathf.Min(panel-Mathf.Floor(panel),Mathf.Ceil(panel)-panel);
            Color color=colors[index];
            float grain=(Mathf.PerlinNoise(x*.41f,y*.41f)-.5f)*.055f;
            color*=1+grain;
            if(seam<.012f)color=Color.Lerp(new Color(60/255f,86/255f,99/255f),color,seam/.012f);
            color.a=1;return color;
        });
        Write("DwellTrack",256,256,(x,y)=>{
            float radius=Vector2.Distance(new Vector2(x,y),new Vector2(128,128));
            Color color=radius>123||radius<108?new Color(.23f,.34f,.39f):new Color(1,.99f,.96f);
            color.a=Mathf.Clamp01(126-radius)*Mathf.Clamp01(radius-104);return color;
        });
        Write("DwellFill",256,256,(x,y)=>{
            float radius=Vector2.Distance(new Vector2(x,y),new Vector2(128,128));
            return new Color(1,1,1,Mathf.Clamp01(123-radius)*Mathf.Clamp01(radius-108));
        });
        AssetDatabase.Refresh();
        foreach(string file in Directory.GetFiles(Art,"*.png"))
        {
            var importer=(TextureImporter)AssetImporter.GetAtPath(file.Replace('\\','/'));
            bool surface=file.Contains("BallSurface");
            importer.textureType=surface?TextureImporterType.Default:TextureImporterType.Sprite;
            if(!surface)importer.spriteImportMode=SpriteImportMode.Single;
            importer.sRGBTexture=true;importer.mipmapEnabled=surface;importer.alphaIsTransparency=!surface;
            importer.wrapMode=surface?TextureWrapMode.Repeat:TextureWrapMode.Clamp;
            importer.filterMode=FilterMode.Bilinear;importer.textureCompression=TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }
        void Write(string name,int width,int height,Func<float,float,Color> pixel)
        {
            var texture=new Texture2D(width,height,TextureFormat.RGBA32,false);
            var pixels=new Color32[width*height];
            for(int y=0;y<height;y++)for(int x=0;x<width;x++)pixels[y*width+x]=pixel(x+.5f,y+.5f);
            texture.SetPixels32(pixels);texture.Apply();File.WriteAllBytes(Art+"/"+name+".png",texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
        }
    }
}
