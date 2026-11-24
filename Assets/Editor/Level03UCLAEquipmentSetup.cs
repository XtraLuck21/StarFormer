using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>Install approved B accessories without replacing the existing helmet/armor.</summary>
public static class Level03UCLAEquipmentSetup
{
    const string Path = "Assets/Art/Level03UCLAEquipment/TrojanWeaponsB.png";
    [MenuItem("StarFormer/Level03/Apply UCLA Equipment B")]
    public static void Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play Mode first.");
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        AssetDatabase.Refresh();
        var importer = (TextureImporter)AssetImporter.GetAtPath(Path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.spritePixelsPerUnit = 128;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.isReadable = true;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.maxTextureSize = 2048;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.filterMode = FilterMode.Bilinear;
        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        settings.spriteGenerateFallbackPhysicsShape = false;
        importer.SetTextureSettings(settings);
        importer.SaveAndReimport();
        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(Path);
        int split = Mathf.RoundToInt(texture.width * .4f);
        // Alpha bounds are computed in two disjoint accessory regions; preserve source alpha.
#pragma warning disable 618
        importer.spritesheet = new[] {
            Slice(texture, "TrojanShortSpearB", 0, split),
            Slice(texture, "TrojanSunShieldB", split, texture.width)
        };
#pragma warning restore 618
        importer.isReadable = false;
        importer.SaveAndReimport();
        var sprites = AssetDatabase.LoadAllAssetsAtPath(Path).OfType<Sprite>().ToArray();
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/" + Level03ChapterFlow.UCLAScene + ".unity");
        var appearance = Object.FindFirstObjectByType<Level03StarEquipment>();
        if (appearance == null) throw new InvalidOperationException("UCLA is missing its equipment component.");
        var so = new SerializedObject(appearance);
        so.FindProperty("spearSprite").objectReferenceValue = sprites.Single(s => s.name == "TrojanShortSpearB");
        so.FindProperty("shieldSprite").objectReferenceValue = sprites.Single(s => s.name == "TrojanSunShieldB");
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("UCLA B equipment installed. Only accessory sprite references changed in scene.");
    }
    static SpriteMetaData Slice(Texture2D texture, string name, int start, int end)
    {
        var pixels = texture.GetPixels32();
        int minX=end, minY=texture.height, maxX=start, maxY=0;
        for (int y=0;y<texture.height;y++)
            for(int x=start;x<end;x++)
                if(pixels[y*texture.width+x].a>32)
                { minX=Math.Min(minX,x);maxX=Math.Max(maxX,x);minY=Math.Min(minY,y);maxY=Math.Max(maxY,y); }
        if (maxX<=minX || maxY<=minY) throw new InvalidOperationException("Empty accessory: "+name);
        minX=Math.Max(start,minX-2);minY=Math.Max(0,minY-2);
        maxX=Math.Min(end-1,maxX+2);maxY=Math.Min(texture.height-1,maxY+2);
        return new SpriteMetaData { name=name,rect=new Rect(minX,minY,maxX-minX+1,maxY-minY+1),alignment=9,pivot=new Vector2(.5f,.5f) };
    }
}
