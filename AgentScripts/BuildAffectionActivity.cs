using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using Petble.Activities;
public static class BuildAffectionActivity
{
    public static object Configure()
    {
        if(Application.isPlaying)throw new Exception("Edit Mode required");
        var scene=EditorSceneManager.GetActiveScene();
        if(scene.path!="Assets/Scenes/SampleScene.unity")throw new Exception("SampleScene required");
        // Initial dirty scene was copied and confirmed byte-identical to disk before edits.
        var importer=(TextureImporter)AssetImporter.GetAtPath("Assets/Resources/Affection/Pictogram.png");
        importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;
        importer.alphaIsTransparency=true;importer.mipmapEnabled=false;importer.maxTextureSize=1024;
        importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();
        var rest=UnityEngine.Object.FindAnyObjectByType<RestActivityController>();
        var so=new SerializedObject(rest.Selector);so.FindProperty("dwellSeconds").floatValue=2.25f;so.ApplyModifiedProperties();
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        return new{scene=scene.path,dwell=rest.Selector.DwellSeconds,pictogram=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Affection/Pictogram.png")!=null};
    }
    public static object PublishValidatedCatalog()
    {
        if(Application.isPlaying)throw new Exception("Edit Mode required");
        var report=System.IO.File.ReadAllText("Artifacts/Affection/activities.json");
        if(System.IO.File.ReadAllText("Artifacts/Affection/status.txt")!="PASS")throw new Exception("Complete passing run required");
        if(!report.Contains("\"passed\": true")||report.Contains("\"passed\": false"))throw new Exception("Passing validation report required");
        var catalog=AssetDatabase.LoadAssetAtPath<ActivityCatalog>("Assets/Activities/ActivityCatalog.asset");
        catalog.activities.Single(a=>a.id=="affection").implemented=true;
        EditorUtility.SetDirty(catalog);AssetDatabase.SaveAssetIfDirty(catalog);
        return new{affection=catalog.activities.Single(a=>a.id=="affection").implemented};
    }
}
