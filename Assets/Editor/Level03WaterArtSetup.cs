using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

/// <summary>Repeatable art installation; existing colliders and body parameters must remain byte-for-byte equivalent.</summary>
public static class Level03WaterArtSetup
{
    const string Folder="Assets/Art/Level03WaterCourtyard";
    const string Shared="Assets/Art/Level03FireRope";
    static Transform root;
    static Sprite square;
    static Material material;
    static TMP_FontAsset font;
    static readonly Color Cream=new Color(1,.88f,.63f);
    [MenuItem("StarFormer/Level03/Apply Water Courtyard and Helmet")]
    public static void Apply()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stop Play Mode first.");
        if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        Import(Folder+"/CourtyardBackground.png",new Vector2(.5f,.5f),2048);
        Import(Folder+"/TrojanMedallion.png",new Vector2(.5f,.5f),512);
        Import(Folder+"/TrojanHelmetA.png",new Vector2(.50f,.25f),512);
        Import(Folder+"/TrojanArmorB.png",new Vector2(.5f,.5f),512);
        material=AssetDatabase.LoadAssetAtPath<Material>(Shared+"/Presentation.mat");
        font=CreateFont();
        foreach(string sceneName in new[]{Level03ChapterFlow.StartScene,Level03ChapterFlow.WaterScene,Level03ChapterFlow.CarrierScene,Level03ChapterFlow.UCLAScene})
        {
            var scene=EditorSceneManager.OpenScene("Assets/Scenes/"+sceneName+".unity");
            var p=Object.FindFirstObjectByType<PlayerPossessionController>();
            string before=GeometrySnapshot();
            var appearance=p.GetComponent<Level03StarEquipment>();if(appearance==null)appearance=p.gameObject.AddComponent<Level03StarEquipment>();
            Set(appearance,"armorSprite",sceneName==Level03ChapterFlow.CarrierScene || sceneName==Level03ChapterFlow.UCLAScene?Load("TrojanArmorB.png"):null);
            Set(appearance,"helmetSprite",Load("TrojanHelmetA.png"));Set(appearance,"softGlow",SharedSprite("SoftGlow.png"));Set(appearance,"presentationMaterial",material);
            if(sceneName==Level03ChapterFlow.WaterScene)InstallWater();
            if(before!=GeometrySnapshot())throw new InvalidOperationException("Art changed collision/body geometry: "+sceneName);
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        }
        AssetDatabase.SaveAssets();EditorSceneManager.OpenScene("Assets/Scenes/Level03-water.unity");
        File.WriteAllText("/private/tmp/courtyard-setup.txt","PASS: four scenes saved; collider, rigidbody and controller geometry unchanged. Water artwork has no colliders.\n");
    }
    [MenuItem("StarFormer/Level03/Apply Trojan Armor B")]
    public static void ApplyArmor()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stop Play Mode first.");
        if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        Import(Folder+"/TrojanArmorB.png",new Vector2(.5f,.5f),512);
        foreach(string sceneName in new[]{Level03ChapterFlow.CarrierScene,Level03ChapterFlow.UCLAScene})
        {
            var scene=EditorSceneManager.OpenScene("Assets/Scenes/"+sceneName+".unity");
            string before=GeometrySnapshot();
            var appearance=Object.FindFirstObjectByType<Level03StarEquipment>();
            if(appearance==null)throw new InvalidOperationException("Missing chapter appearance in "+sceneName);
            Set(appearance,"armorSprite",Load("TrojanArmorB.png"));
            var settings=new SerializedObject(appearance);
            settings.FindProperty("armorWidth").floatValue=.88f;settings.FindProperty("armorVerticalOffset").floatValue=-.06f;
            settings.ApplyModifiedPropertiesWithoutUndo();
            if(before!=GeometrySnapshot())throw new InvalidOperationException("Armor changed collision geometry: "+sceneName);
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        }
        AssetDatabase.SaveAssets();EditorSceneManager.OpenScene("Assets/Scenes/"+Level03ChapterFlow.CarrierScene+".unity");
    }
    static void InstallWater()
    {
        var old=GameObject.Find("Water Fountain Courtyard Art");if(old!=null)Object.DestroyImmediate(old);
        root=new GameObject("Water Fountain Courtyard Art").transform;
        var room=Object.FindFirstObjectByType<Level03WaterRoom>();
        var readability=room.GetComponent<Level03WaterReadability>();if(readability!=null)readability.enabled=false;
        square=GameObject.Find("Floor").GetComponent<SpriteRenderer>().sprite;
        var controls=GameObject.Find("Controls");if(controls!=null)controls.SetActive(false);
        var hud=room.player.GetComponent<FormControlsHUD>();if(hud==null)hud=room.player.gameObject.AddComponent<FormControlsHUD>();
        Set(hud,"formBook",AssetDatabase.LoadAssetAtPath<HelpBookContent>("Assets/UI/HelpBook/CollectionContent.asset"));
        var art=root.gameObject.AddComponent<Level03WaterCourtyard>();
        Set(art,"room",room);Set(art,"surfaceShader",Shader.Find("StarFormer/Water Sample Surface"));Set(art,"pipeShader",Shader.Find("StarFormer/Water Sample Pipe"));
        Set(art,"trojanEmblem",Load("TrojanMedallion.png"));Set(art,"presentationMaterial",material);Set(art,"collegeFont",font);
        room.roomCamera.backgroundColor=new Color(.085f,.11f,.18f);
        var bg=Art("Twilight campus colonnade",Load("CourtyardBackground.png"),new Vector2(-.5f,4.3f),new Vector2(35,19.69f),-40);bg.color=new Color(.72f,.76f,.85f);
        foreach(var collider in Object.FindObjectsByType<BoxCollider2D>(FindObjectsSortMode.None))
        {
            if(collider.isTrigger||collider.attachedRigidbody!=null||!collider.enabled||collider.gameObject==room.exitGate)continue;
            var renderer=collider.GetComponent<SpriteRenderer>();if(renderer==null)continue;
            Bounds b=collider.bounds;renderer.enabled=false;
            var tile=Art(collider.name+" stone face",SharedSprite("StoneTile.png"),b.center,b.size,0);
            tile.drawMode=SpriteDrawMode.Tiled;tile.transform.localScale=Vector3.one;tile.size=b.size;
            if(b.size.x>=1)
            {
                Rect(collider.name+" coping",new Vector2(b.center.x,b.max.y-.045f),new Vector2(b.size.x,.09f),Cream,2);
                for(float x=b.min.x+.75f;x<b.max.x;x+=.75f)Rect("Coping seam",new Vector2(x,b.max.y-.045f),new Vector2(.018f,.09f),new Color(.44f,.36f,.30f),3);
            }
        }
        // Keep the gate's existing collider and active-state semantics. Decorations are children.
        var oldGate=room.exitGate.transform.Find("Courtyard gate seams");if(oldGate!=null)Object.DestroyImmediate(oldGate.gameObject);
        var gateDecor=new GameObject("Courtyard gate seams").transform;gateDecor.SetParent(room.exitGate.transform,false);
        room.exitGate.GetComponent<SpriteRenderer>().color=new Color(.33f,.32f,.43f);
        for(float y=.4f;y<10;y+=.65f)
        {
            var seam=Rect("Gate seam",new Vector2(-11.15f,y),new Vector2(.30f,.025f),new Color(.13f,.15f,.22f),3);
            seam.transform.SetParent(gateDecor,true);
        }
        var gate=Art("Stage arch",SharedSprite("CastleGate.png"),new Vector2(-12.6f,4),new Vector2(3.2f,2.67f),-4);
        Text("Exit sign","EXIT",new Vector2(-12.6f,4.5f),new Vector2(1.1f,.5f),2.8f,4);
        Set(art,"exitArch",gate);Set(art,"exitGlowSprite",SharedSprite("SoftGlow.png"));
        room.exitSensor.GetComponent<SpriteRenderer>().enabled=false;
        var exit=GameObject.Find("Exit hint");if(exit!=null)exit.SetActive(false);
        // One short rule board; dismiss as the controlled Bubble enters its area.
        var hintRoot=new GameObject("Water rule board").transform;hintRoot.SetParent(root,false);
        var board=Art("Water field note",SharedSprite("WelcomeBoard.png"),new Vector2(6.35f,7.72f),new Vector2(10.4f,3.8f),1);
        board.transform.SetParent(hintRoot,true);
        var heading=Text("Hint heading","Water can lift or limit.",new Vector2(6.35f,8.55f),new Vector2(8.8f,.75f),3.5f,4);
        var ballRule=Text("Ball rule","Master water to unlock",new Vector2(6.35f,7.75f),new Vector2(8.8f,.8f),3.5f,4);
        var bubbleRule=Text("Bubble rule","every form's full potential.",new Vector2(6.35f,6.95f),new Vector2(8.8f,.8f),3.5f,4);
        heading.transform.SetParent(hintRoot,true);ballRule.transform.SetParent(hintRoot,true);bubbleRule.transform.SetParent(hintRoot,true);
        Set(art,"hintBoard",hintRoot.gameObject);
        Rect("Courtyard title background",new Vector2(-.5f,11.35f),new Vector2(10.8f,.70f),new Color(.32f,.025f,.08f),0);
        Text("Courtyard name","TROJAN FOUNTAIN COURT",new Vector2(-.5f,11.35f),new Vector2(10.5f,.6f),3.7f,4);
        var objective=Text("Courtyard objective","RELEASE BOTH LOCKS / 0 OF 2",new Vector2(-.5f,10.65f),new Vector2(12,.55f),3.2f,4);Set(art,"objective",objective);
        // Non-interactive tanks use the same stone palette; water shader remains unchanged.
        foreach(string name in new[]{"Header tank","Catch tank outline"})
        {
            var r=GameObject.Find(name).GetComponent<SpriteRenderer>();r.color=new Color(.50f,.48f,.55f);
        }
        if(root.GetComponentsInChildren<Collider2D>(true).Length!=0)throw new InvalidOperationException("Decorations must not collide.");
    }
    static SpriteRenderer Art(string name,Sprite sprite,Vector2 pos,Vector2 size,int order)
    {
        var r=new GameObject(name,typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();r.transform.SetParent(root,false);r.sprite=sprite;r.sharedMaterial=material;r.sortingOrder=order;r.transform.position=pos;r.transform.localScale=new Vector3(size.x/sprite.bounds.size.x,size.y/sprite.bounds.size.y,1);return r;
    }
    static SpriteRenderer Rect(string name,Vector2 pos,Vector2 size,Color color,int order){var r=Art(name,square,pos,size,order);r.color=color;return r;}
    static TMP_Text Text(string name,string content,Vector2 pos,Vector2 size,float fontSize,int order)
    {
        var t=new GameObject(name,typeof(TextMeshPro)).GetComponent<TextMeshPro>();t.transform.SetParent(root,false);t.transform.position=new Vector3(pos.x,pos.y,-1);t.font=font;t.text=content;t.fontSize=fontSize;t.color=Cream;t.alignment=TextAlignmentOptions.Center;t.textWrappingMode=TextWrappingModes.NoWrap;t.rectTransform.sizeDelta=size;t.GetComponent<MeshRenderer>().sortingOrder=order;return t;
    }
    static LineRenderer Line(string name,Vector3[] v,float width,Color c,int order)
    {
        var l=new GameObject(name,typeof(LineRenderer)).GetComponent<LineRenderer>();l.transform.SetParent(root,false);l.sharedMaterial=material;l.positionCount=v.Length;l.SetPositions(v);l.startWidth=l.endWidth=width;l.startColor=l.endColor=c;l.sortingOrder=order;return l;
    }
    static Sprite Load(string file)=>AssetDatabase.LoadAssetAtPath<Sprite>(Folder+"/"+file);
    static Sprite SharedSprite(string file)=>AssetDatabase.LoadAssetAtPath<Sprite>(Shared+"/"+file);
    static void Set(Object o,string name,Object value){var so=new SerializedObject(o);so.FindProperty(name).objectReferenceValue=value;so.ApplyModifiedPropertiesWithoutUndo();}
    static void Import(string path,Vector2 pivot,int max)
    {
        var i=(TextureImporter)AssetImporter.GetAtPath(path);i.textureType=TextureImporterType.Sprite;i.spriteImportMode=SpriteImportMode.Single;i.spritePixelsPerUnit=128;i.alphaIsTransparency=true;i.mipmapEnabled=false;i.filterMode=FilterMode.Bilinear;i.textureCompression=TextureImporterCompression.Uncompressed;i.maxTextureSize=max;i.npotScale=TextureImporterNPOTScale.None;
        var s=new TextureImporterSettings();i.ReadTextureSettings(s);s.spriteAlignment=9;s.spritePivot=pivot;s.spriteMeshType=SpriteMeshType.FullRect;s.spriteGenerateFallbackPhysicsShape=false;i.SetTextureSettings(s);i.SaveAndReimport();
    }
    static TMP_FontAsset CreateFont()
    {
        string path=Folder+"/Courtyard Cinzel SDF.asset";var a=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);if(a!=null)return a;
        a=TMP_FontAsset.CreateFontAsset(AssetDatabase.LoadAssetAtPath<Font>(Shared+"/Fonts/Cinzel.ttf"),90,9,UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA,1024,1024);a.name="Courtyard Cinzel SDF";
        if(!a.TryAddCharacters("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789 /?.!+-"))throw new InvalidOperationException("Hint font is missing glyphs.");
        a.atlasPopulationMode=AtlasPopulationMode.Static;AssetDatabase.CreateAsset(a,path);AssetDatabase.AddObjectToAsset(a.material,a);foreach(var tex in a.atlasTextures)AssetDatabase.AddObjectToAsset(tex,a);EditorUtility.SetDirty(a);AssetDatabase.SaveAssets();return a;
    }
    static string GeometrySnapshot()=>string.Join("\n",Object.FindObjectsByType<Collider2D>(FindObjectsSortMode.None).OrderBy(c=>c.GetInstanceID()).Select(c=>c.GetInstanceID()+" "+c.transform.position.ToString("R")+" "+c.transform.lossyScale.ToString("R")+" "+c.transform.rotation+" "+c.offset.ToString("R")+" "+c.enabled+" "+c.isTrigger+(c is BoxCollider2D b?b.size.ToString("R"):c is CircleCollider2D d?d.radius.ToString("R"):"")));
}
