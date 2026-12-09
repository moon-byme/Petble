using System;
using UnityEditor;
using UnityEngine;
public static class ConfigurePettingHand
{
    public static object Run()
    {
        if(Application.isPlaying)throw new Exception("Edit Mode required");
        const string path="Assets/Resources/Affection/PettingHand.png";
        var importer=AssetImporter.GetAtPath(path) as TextureImporter;
        if(importer==null)throw new Exception("Petting hand asset missing");
        importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;
        importer.alphaIsTransparency=true;importer.mipmapEnabled=false;importer.maxTextureSize=2048;
        importer.textureCompression=TextureImporterCompression.Uncompressed;importer.wrapMode=TextureWrapMode.Clamp;
        importer.SaveAndReimport();
        var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(path);
        return new{sprite=path,ready=sprite!=null};
    }
}
