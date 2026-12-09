using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEngine.SceneManagement;
using Newtonsoft.Json;
public static class InspectBedroom
{
    public static void Render(Camera camera,string path,int width=1280,int height=720)
    {
        var rt=new RenderTexture(width,height,24);var texture=new Texture2D(width,height,TextureFormat.RGB24,false);var previous=RenderTexture.active;var target=camera.targetTexture;
        try{camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;texture.ReadPixels(new Rect(0,0,width,height),0,0);texture.Apply();File.WriteAllBytes(path,texture.EncodeToPNG());}
        finally{camera.targetTexture=target;RenderTexture.active=previous;UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(texture);}
    }
    public static object Run()
    {
        if(Application.isPlaying)throw new Exception("Edit Mode required");
        Directory.CreateDirectory("Artifacts/Bedroom");var room=GameObject.Find("room_clean");var scene=room.scene;bool dirty=scene.isDirty;
        var renderers=room.GetComponentsInChildren<MeshRenderer>(true);var rows=new List<object>();
        foreach(var r in renderers)
        {
            var mesh=r.GetComponent<MeshFilter>().sharedMesh;var vertices=mesh.vertices;var world=vertices.Select(r.transform.TransformPoint).ToArray();var triangles=mesh.triangles;
            int inside=0,cross=0,outside=0;
            for(int k=0;k<triangles.Length;k+=3){int count=0;for(int a=0;a<3;a++)if(world[triangles[k+a]].x<-155)count++;if(count==3)inside++;else if(count==0)outside++;else cross++;}
            rows.Add(new{name=r.name,active=r.gameObject.activeInHierarchy,mesh=mesh.name,meshPath=AssetDatabase.GetAssetPath(mesh),triangles=triangles.Length/3,inside,cross,outside,bounds=new{min=new[]{r.bounds.min.x,r.bounds.min.y,r.bounds.min.z},max=new[]{r.bounds.max.x,r.bounds.max.y,r.bounds.max.z}},materials=r.sharedMaterials.Select(m=>new{name=m?.name,path=AssetDatabase.GetAssetPath(m)}).ToArray(),components=r.GetComponents<Component>().Select(c=>c.GetType().Name).ToArray()});
        }
        var references=new List<object>();
        foreach(var root in scene.GetRootGameObjects())foreach(var component in root.GetComponentsInChildren<Component>(true))
        {
            if(component==null||component.transform.IsChildOf(room.transform))continue;
            var so=new SerializedObject(component);var property=so.GetIterator();
            while(property.Next(true))if(property.propertyType==SerializedPropertyType.ObjectReference)
            {var value=property.objectReferenceValue;var t=value is Component c?c.transform:value is GameObject go?go.transform:null;if(t!=null&&t.IsChildOf(room.transform))references.Add(new{owner=component.name,type=component.GetType().Name,property=property.propertyPath,target=t.name});}
        }
        var temp=new GameObject("BedroomInspectionCamera"){hideFlags=HideFlags.HideAndDontSave};var camera=temp.AddComponent<Camera>();camera.CopyFrom(Camera.main);temp.transform.SetPositionAndRotation(Camera.main.transform.position,Camera.main.transform.rotation);
        try
        {
            Render(camera,"Artifacts/Bedroom/BeforeGame.png");
            camera.orthographic=true;camera.orthographicSize=450;camera.nearClipPlane=.1f;camera.farClipPlane=3000;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.18f,.2f,.22f);
            temp.transform.SetPositionAndRotation(new Vector3(-220,-5,-160),Quaternion.Euler(90,0,0));Render(camera,"Artifacts/Bedroom/BeforeTop.png",1200,1000);
        }
        finally{UnityEngine.Object.DestroyImmediate(temp);}
        var report=new{scene=scene.path,dirtyBefore=dirty,dirtyAfter=scene.isDirty,renderers=rows,references};File.WriteAllText("Artifacts/Bedroom/inspection.json",JsonConvert.SerializeObject(report,Formatting.Indented));return new{renderers=rows.Count,externalReferences=references};
    }
}
