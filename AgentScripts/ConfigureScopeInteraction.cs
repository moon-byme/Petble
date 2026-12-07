using System;
using System.Linq;
using Petble.Activities;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
public static class ConfigureScopeInteraction
{
    public static object Inspect()
    {
        var scene=EditorSceneManager.GetActiveScene();
        var rest=UnityEngine.Object.FindAnyObjectByType<RestActivityController>();
        return new {scene=scene.path,dirty=scene.isDirty,rest=rest!=null,dwell=rest!=null?rest.Selector.DwellSeconds:0};
    }
    public static object Apply()
    {
        var scene=EditorSceneManager.GetActiveScene();
        if(Application.isPlaying||scene.path!="Assets/Scenes/SampleScene.unity"||scene.isDirty)
            throw new Exception("Expected clean SampleScene outside Play Mode; inspect before saving.");
        var rest=UnityEngine.Object.FindAnyObjectByType<RestActivityController>();
        var field=new SerializedObject(rest.Selector);
        field.FindProperty("dwellSeconds").floatValue=4;
        field.ApplyModifiedProperties();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return Inspect();
    }
}
