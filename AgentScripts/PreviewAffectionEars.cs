using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
public static class PreviewAffectionEars
{
    public static object Run()
    {
        var response=AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Resources/Affection/Response.anim");
        var idle=AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Animations/Shibi/Clips/Idle.anim");
        var active=UnityEngine.SceneManagement.SceneManager.GetActiveScene();bool dirty=active.isDirty;
        var scene=EditorSceneManager.NewPreviewScene();var preview=new PreviewRenderUtility();Mesh baked=null;Texture2D sheet=null;
        try
        {
            var copy=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Molder/Dog/baby.glb"),scene);
            copy.GetComponent<Animator>().enabled=false;preview.AddSingleGO(copy);
            var skin=copy.GetComponentInChildren<SkinnedMeshRenderer>();idle.SampleAnimation(copy,0);
            var bounds=skin.bounds;baked=new Mesh{hideFlags=HideFlags.HideAndDontSave};
            var visual=new GameObject("TemporaryReviewMesh");UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(visual,copy.scene);
            visual.transform.SetParent(copy.transform,false);visual.AddComponent<MeshFilter>().sharedMesh=baked;
            visual.AddComponent<MeshRenderer>().sharedMaterials=skin.sharedMaterials;skin.enabled=false;
            var head=copy.GetComponentsInChildren<Transform>(true).Single(t=>t.name=="head_jnt.40");
            var center=head.position;float size=Mathf.Max(bounds.size.x,bounds.size.y,bounds.size.z);
            preview.camera.fieldOfView=32;preview.camera.nearClipPlane=.01f;preview.camera.farClipPlane=100;
            preview.camera.clearFlags=CameraClearFlags.SolidColor;preview.camera.backgroundColor=new Color(.23f,.26f,.3f,1);
            preview.camera.transform.position=center+new Vector3(.18f,.10f,2.5f).normalized*size*.95f;
            preview.camera.transform.rotation=Quaternion.LookRotation(center-preview.camera.transform.position);
            preview.ambientColor=new Color(.55f,.55f,.55f,1);
            preview.lights[0].intensity=1.5f;preview.lights[0].transform.rotation=Quaternion.Euler(40,30,0);
            preview.lights[1].intensity=.8f;preview.lights[1].transform.rotation=Quaternion.Euler(20,190,0);
            float[] times={0,1.4f,2.05f,4.75f};
            sheet=new Texture2D(320*4,320,TextureFormat.RGB24,false);
            for(int i=0;i<times.Length;i++)
            {
                idle.SampleAnimation(copy,times[i]%idle.length);response.SampleAnimation(copy,times[i]);skin.enabled=true;skin.BakeMesh(baked);skin.enabled=false;baked.RecalculateBounds();
                visual.GetComponent<MeshFilter>().sharedMesh=null;visual.GetComponent<MeshFilter>().sharedMesh=baked;
                preview.BeginPreview(new Rect(0,0,320,320),GUIStyle.none);preview.Render(true);var texture=preview.EndPreview();
                var rt=RenderTexture.GetTemporary(320,320,0,RenderTextureFormat.ARGB32);var previous=RenderTexture.active;
                try{Graphics.Blit(texture,rt);RenderTexture.active=rt;sheet.ReadPixels(new Rect(0,0,320,320),i*320,0);}
                finally{RenderTexture.active=previous;RenderTexture.ReleaseTemporary(rt);}
            }
            sheet.Apply();Directory.CreateDirectory("Artifacts/AffectionEars");File.WriteAllBytes("Artifacts/AffectionEars/Preview.png",sheet.EncodeToPNG());
            var report=new{times,clip=response.name,activeSceneUnchanged=active==UnityEngine.SceneManagement.SceneManager.GetActiveScene(),dirtyStateUnchanged=dirty==active.isDirty};
            File.WriteAllText("Artifacts/AffectionEars/preview.json",Newtonsoft.Json.JsonConvert.SerializeObject(report,Newtonsoft.Json.Formatting.Indented));
            return report;
        }
        finally{preview.Cleanup();if(sheet!=null)UnityEngine.Object.DestroyImmediate(sheet);if(baked!=null)UnityEngine.Object.DestroyImmediate(baked);EditorSceneManager.ClosePreviewScene(scene);}
    }
}
