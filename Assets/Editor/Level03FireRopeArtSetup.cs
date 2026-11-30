using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>Repeatable scene-local art pass. Never recreates the puzzle or its collision geometry.</summary>
public static class Level03FireRopeArtSetup
{
    const string Folder = "Assets/Art/Level03FireRope";
    const string ScenePath = "Assets/Scenes/Level03-fire-rope.unity";
    static Sprite white;
    static Material material;
    static Transform root;
    static readonly Color Cream = new Color(1f,.90f,.69f);

    [MenuItem("StarFormer/Level03/Apply Fire Rope Twilight Art")]
    public static void Apply()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stop Play Mode before applying art.");
        if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        var scene = EditorSceneManager.OpenScene(ScenePath);
        var room = Object.FindFirstObjectByType<Level03FireRopeRoom>();
        string before = CollisionSnapshot();
        var old = GameObject.Find("Fire Rope Twilight Art");if(old!=null)Object.DestroyImmediate(old);
        var oldBridge = room.bridge.Find("Twilight bridge decoration");if(oldBridge!=null)Object.DestroyImmediate(oldBridge.gameObject);
        var oldPanel = GameObject.Find("Notice reading panel");if(oldPanel!=null)Object.DestroyImmediate(oldPanel);
        Directory.CreateDirectory(Folder);
        MakeTextures(); AssetDatabase.Refresh();
        Import("TwilightBackground.png",new Vector2(.5f,.5f));
        Import("CastleGate.png",new Vector2(.5f,.059f));
        Import("WelcomeBoard.png",new Vector2(.5f,.5f));
        Import("StoneTile.png",new Vector2(.5f,.5f));
        Import("WoodTile.png",new Vector2(.5f,.5f));
        Import("SoftGlow.png",new Vector2(.5f,.5f));
        material=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/Presentation.mat");
        if(material==null){material=new Material(Shader.Find("Sprites/Default"));AssetDatabase.CreateAsset(material,Folder+"/Presentation.mat");}
        white=GameObject.Find("Left bank").GetComponent<SpriteRenderer>().sprite;
        root=new GameObject("Fire Rope Twilight Art").transform;
        var art=root.gameObject.AddComponent<Level03FireRopeArt>();
        room.roomCamera.backgroundColor=new Color(.10f,.12f,.19f);
        Art("Twilight woodland",Load("TwilightBackground.png"),new Vector2(-3,3.2f),new Vector2(44,24.75f),-30).color=new Color(.72f,.78f,.9f);
        Ground("Left bank"); Ground("Right bank");
        foreach(string name in new[]{"Left wall","Right wall"})
        {
            var wall=GameObject.Find(name).GetComponent<SpriteRenderer>();var bounds=wall.bounds;wall.enabled=false;
            var size=new Vector2(2f,bounds.size.y);
            var center=new Vector2(name=="Left wall" ? bounds.max.x-1f : bounds.min.x+1f,bounds.center.y);
            var pillar=Art(name+" stone pillar",Load("StoneTile.png"),center,size,-5);pillar.drawMode=SpriteDrawMode.Tiled;pillar.transform.localScale=Vector3.one;pillar.size=size;
        }
        var bridge=GameObject.Find("Drawbridge").GetComponent<SpriteRenderer>();
        bridge.enabled=false;
        var bridgeDecor=new GameObject("Twilight bridge decoration").transform;bridgeDecor.SetParent(room.bridge,false);
        // Child inherits the real hinge, but compensates for the authored sprite scale.
        var deck=Art("Wooden drawbridge",Load("WoodTile.png"),Vector2.zero,new Vector2(6,.24f),2);
        deck.transform.SetParent(bridgeDecor,false);deck.transform.localPosition=new Vector3(3,-.12f,0);
        var rim=Rect("Bridge walkable edge",new Vector2(3,-.02f),new Vector2(6,.045f),Cream,3);
        rim.transform.SetParent(bridgeDecor,false);
        // World -> local parenting above is explicit, so the hinge rotation is not baked into the art.
        var hinge=Art("Bridge hinge",Load("SoftGlow.png"),Vector2.zero,new Vector2(.37f,.37f),4);hinge.color=new Color(.85f,.66f,.38f);
        for(int i=0;i<11;i++)
        {
            var seam=Rect("Bridge plank join",new Vector2(.5f+i*.5f,-.14f),new Vector2(.018f,.19f),new Color(.27f,.16f,.10f),3);
            seam.transform.SetParent(bridgeDecor,false);
        }
        // Static decorated supports remain visual only.
        var hearth=GameObject.Find("Hearth base").GetComponent<SpriteRenderer>();hearth.enabled=false;
        room.hearth.GetComponent<SpriteRenderer>().enabled=false; // Hide the original orange source placeholder.
        Art("Hearth stone",Load("StoneTile.png"),new Vector2(-3,.20f),new Vector2(1.1f,.4f),2);
        Rect("Hearth cap",new Vector2(-3,.40f),new Vector2(1.14f,.09f),Cream,3);
        var pulley=GameObject.Find("Pulley").GetComponent<SpriteRenderer>();pulley.color=new Color(.61f,.59f,.61f);
        room.rope.startColor=room.rope.endColor=new Color(.78f,.55f,.29f);room.rope.startWidth=room.rope.endWidth=.085f;
        room.ropeTarget.color=new Color(.86f,.65f,.36f);
        room.exitLight.enabled=false; // Preserve its sensor and completion reference.
        var gate=Art("USC castle gate",Load("CastleGate.png"),new Vector2(11,0),new Vector2(5.65f,4.71f),-3);
        Text("USC gate lettering","USC",new Vector2(11,2.78f),new Vector2(1.6f,.7f),5.5f,1);
        var glow=Art("Gate threshold light",Load("SoftGlow.png"),new Vector2(11,.06f),new Vector2(2.1f,.28f),2);glow.color=new Color(1f,.66f,.18f,.25f);

        var notice=Object.FindFirstObjectByType<Level03OpeningNotice>();
        var noticeData=new SerializedObject(notice);
        var message=(TMP_Text)noticeData.FindProperty("message").objectReferenceValue;
        foreach(var s in notice.GetComponentsInChildren<SpriteRenderer>())s.enabled=false;
        foreach(var t in notice.GetComponentsInChildren<TMP_Text>())t.gameObject.SetActive(false);
        // The board is now a permanent preview, with no proximity popup or possession response.
        notice.enabled=false;
        message.text="";message.gameObject.SetActive(false);
        var collegeFont=CollegeFont();
        Rect("Welcome board post",new Vector2(-13,.8f),new Vector2(.25f,1.6f),new Color(.38f,.25f,.18f),0);
        Art("Welcome board",Load("WelcomeBoard.png"),new Vector2(-13,3.25f),new Vector2(7.3f,5.4f),1);
        CarvedText("Challenge board title","THE TROJAN PATH",new Vector2(-13,4.48f),new Vector2(6f,.85f),4.4f,collegeFont,TextAlignmentOptions.Center);
        Rect("Board title groove",new Vector2(-13,4.02f),new Vector2(5.5f,.025f),new Color(.20f,.10f,.05f),3);
        Rect("Board title groove edge",new Vector2(-13,4f),new Vector2(5.5f,.014f),new Color(.65f,.47f,.29f),3);
        string[] activities={"MASTER THE WATER","BUILD THE STAGE","BEAT UCLA"};
        for(int i=0;i<activities.Length;i++)
        {
            float y=3.50f-i*.78f;
            CarvedText("Challenge bullet "+i,"•",new Vector2(-15.35f,y),new Vector2(.4f,.7f),3.7f,collegeFont,TextAlignmentOptions.Center);
            CarvedText("Challenge preview "+i,activities[i],new Vector2(-12.55f,y),new Vector2(4.75f,.7f),3.25f,collegeFont,TextAlignmentOptions.MidlineLeft);
        }
        var wine=new Color(.39f,.045f,.105f);
        var gold=new Color(.91f,.69f,.31f);
        Rect("Banner left tail",new Vector2(-10,8.4f),new Vector2(2,2.25f),new Color(.25f,.025f,.06f),0);
        Rect("Banner right tail",new Vector2(4,8.4f),new Vector2(2,2.25f),new Color(.25f,.025f,.06f),0);
        Rect("Welcome banner gold trim",new Vector2(-3,8.8f),new Vector2(13.4f,3.15f),gold,1);
        Rect("Welcome banner velvet",new Vector2(-3,8.8f),new Vector2(13.28f,3.03f),wine,2);
        Rect("Welcome banner upper stitch",new Vector2(-3,10.13f),new Vector2(12.85f,.018f),gold,3);
        Rect("Welcome banner lower stitch",new Vector2(-3,7.47f),new Vector2(12.85f,.018f),gold,3);
        var heading=Text("Welcome chapter heading","WELCOME",new Vector2(-3,9.35f),new Vector2(12.4f,2f),9.7f,4);
        heading.font=collegeFont;heading.fontStyle=FontStyles.Bold;heading.characterSpacing=6;
        var invitation=Text("Welcome chapter invitation","READY TO BE A TROJAN?",new Vector2(-3,8.15f),new Vector2(12.4f,.85f),4.9f,4);
        invitation.font=collegeFont;invitation.characterSpacing=2;
        foreach(var t in room.GetComponentsInChildren<TMP_Text>(true))
        {
            if(t.text=="Wind > Fire > Rope > Bridge" || t.text.StartsWith("SAVE + ENTER") || t.text=="LEVEL 3 / USC EVENT")t.gameObject.SetActive(false);
            if(t.text.StartsWith("A / D"))t.gameObject.SetActive(false);
        }
        room.status.fontSize=3.2f;room.status.color=Cream;room.status.transform.position=new Vector3(11,5.1f,-1);
        // Reuse the exact form-aware top-left card from the earlier levels.
        var controls=room.player.GetComponent<FormControlsHUD>();
        if(controls==null)controls=room.player.gameObject.AddComponent<FormControlsHUD>();
        controls.enabled=true;
        var hudSettings=new SerializedObject(controls);
        hudSettings.FindProperty("formBook").objectReferenceValue=AssetDatabase.LoadAssetAtPath<HelpBookContent>("Assets/UI/HelpBook/CollectionContent.asset");
        hudSettings.ApplyModifiedPropertiesWithoutUndo();
        var settings=new SerializedObject(art);
        settings.FindProperty("room").objectReferenceValue=room;
        settings.FindProperty("softGlow").objectReferenceValue=Load("SoftGlow.png");
        settings.FindProperty("effectMaterial").objectReferenceValue=material;
        settings.FindProperty("welcomeHeading").objectReferenceValue=heading;
        settings.FindProperty("welcomeInvitation").objectReferenceValue=invitation;
        settings.ApplyModifiedPropertiesWithoutUndo();
        if(before!=CollisionSnapshot())throw new InvalidOperationException("Art pass changed original collision or body geometry.");
        if(root.GetComponentsInChildren<Collider2D>(true).Length!=0)throw new InvalidOperationException("Art must not add colliders.");
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
        File.WriteAllText("/private/tmp/fire-rope-art-setup.txt","PASS: existing collider/body geometry unchanged; decorative root has no colliders; Fire Rope saved.\n");
        Debug.Log("FIRE ROPE TWILIGHT ART APPLIED — gameplay geometry preserved");
    }

    [MenuItem("StarFormer/Level03/Verify Fire Rope Twilight Route")]
    public static void Verify(){Level03OpeningVerification.Run();}

    static TMP_Text CarvedText(string name,string value,Vector2 position,Vector2 size,float fontSize,TMP_FontAsset font,TextAlignmentOptions alignment)
    {
        // A narrow dark upper edge and warm wood-colored face suggest a shallow cut.
        var edge=Text(name+" cut edge",value,position+new Vector2(.018f,.025f),size,fontSize,3);
        var face=Text(name,value,position,size,fontSize,4);
        foreach(var text in new[]{edge,face})
        {
            text.font=font;text.fontStyle=FontStyles.Bold;text.characterSpacing=.5f;
            text.alignment=alignment;text.textWrappingMode=TextWrappingModes.NoWrap;
        }
        edge.color=new Color(.16f,.075f,.035f);
        face.color=new Color(.88f,.75f,.54f);
        return face;
    }

    static TMP_FontAsset CollegeFont()
    {
        const string path=Folder+"/Fonts/Cinzel SDF.asset";
        var asset=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
        if(asset!=null)
        {
            if(!asset.HasCharacter('•'))
            {
                asset.atlasPopulationMode=AtlasPopulationMode.Dynamic;
                if(!asset.TryAddCharacters("•"))throw new InvalidOperationException("Missing board bullet glyph.");
                asset.atlasPopulationMode=AtlasPopulationMode.Static;
                EditorUtility.SetDirty(asset);
                foreach(var atlas in asset.atlasTextures)EditorUtility.SetDirty(atlas);
                AssetDatabase.SaveAssets();
            }
            return asset;
        }
        var source=AssetDatabase.LoadAssetAtPath<Font>(Folder+"/Fonts/Cinzel.ttf");
        asset=TMP_FontAsset.CreateFontAsset(source,90,9,UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA,1024,1024);
        asset.name="Cinzel SDF";
        if(!asset.TryAddCharacters("ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789 ?.!-•"))throw new InvalidOperationException("College font glyph import failed.");
        asset.atlasPopulationMode=AtlasPopulationMode.Static;
        AssetDatabase.CreateAsset(asset,path);
        AssetDatabase.AddObjectToAsset(asset.material,asset);
        foreach(var atlas in asset.atlasTextures)AssetDatabase.AddObjectToAsset(atlas,asset);
        EditorUtility.SetDirty(asset);AssetDatabase.SaveAssets();return asset;
    }

    static string CollisionSnapshot()
    {
        return string.Join("\n",Object.FindObjectsByType<Collider2D>(FindObjectsSortMode.None).OrderBy(c=>c.GetInstanceID()).Select(c=>
            c.GetInstanceID()+" "+c.transform.position.ToString("R")+" "+c.transform.lossyScale.ToString("R")+" "+c.transform.rotation+" "+c.offset.ToString("R")+" "+c.enabled+" "+c.isTrigger+
            (c is BoxCollider2D b ? b.size.ToString("R") : c is CircleCollider2D circle ? circle.radius.ToString("R") : "")));
    }
    static void Ground(string name)
    {
        var source=GameObject.Find(name).GetComponent<SpriteRenderer>();var bounds=source.bounds;source.enabled=false;
        var r=Art(name+" stone face",Load("StoneTile.png"),new Vector2(bounds.center.x,-5f),new Vector2(bounds.size.x,10f),0);
        r.drawMode=SpriteDrawMode.Tiled;r.transform.localScale=Vector3.one;r.size=new Vector2(bounds.size.x,10f);
        Rect(name+" walkable edge",new Vector2(bounds.center.x,-.055f),new Vector2(bounds.size.x,.11f),Cream,2);
        for(float x=bounds.min.x+.8f;x<bounds.max.x;x+=.8f)Rect("Stone coping joint",new Vector2(x,-.055f),new Vector2(.018f,.11f),new Color(.42f,.38f,.35f),3);
    }
    static Sprite Load(string name)=>AssetDatabase.LoadAssetAtPath<Sprite>(Folder+"/"+name);
    static SpriteRenderer Art(string name,Sprite sprite,Vector2 position,Vector2 size,int order)
    {
        var r=new GameObject(name,typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();r.transform.SetParent(root,false);r.transform.position=position;
        r.sprite=sprite;r.sharedMaterial=material;r.sortingOrder=order;
        r.transform.localScale=new Vector3(size.x/sprite.bounds.size.x,size.y/sprite.bounds.size.y,1);return r;
    }
    static SpriteRenderer Rect(string name,Vector2 position,Vector2 size,Color color,int order)
    {var r=Art(name,white,position,size,order);r.color=color;return r;}
    static TMP_Text Text(string name,string value,Vector2 position,Vector2 size,float fontSize,int order)
    {
        var t=new GameObject(name,typeof(TextMeshPro)).GetComponent<TextMeshPro>();t.transform.SetParent(root,false);t.transform.position=new Vector3(position.x,position.y,-1);
        t.text=value;t.fontSize=fontSize;t.color=Cream;t.alignment=TextAlignmentOptions.Center;t.rectTransform.sizeDelta=size;
        t.GetComponent<MeshRenderer>().sortingOrder=order;return t;
    }
    static void Import(string name,Vector2 pivot)
    {
        string path=Folder+"/"+name;
        var importer=(TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.spritePixelsPerUnit=128;
        importer.spritePivot=pivot;importer.alphaIsTransparency=true;importer.mipmapEnabled=false;
        importer.filterMode=FilterMode.Bilinear;importer.textureCompression=TextureImporterCompression.Uncompressed;
        importer.maxTextureSize=2048;importer.npotScale=TextureImporterNPOTScale.None;importer.wrapMode=TextureWrapMode.Clamp;
        var settings=new TextureImporterSettings();importer.ReadTextureSettings(settings);settings.spriteAlignment=9;settings.spritePivot=pivot;settings.spriteMeshType=SpriteMeshType.FullRect;settings.spriteGenerateFallbackPhysicsShape=false;importer.SetTextureSettings(settings);
        importer.SaveAndReimport();
    }
    static void MakeTextures()
    {
        Texture("StoneTile.png",256,128,(x,y)=>{
            int row=y/64;int xx=(x+(row%2)*64)%128;int yy=y%64;
            float grain=Mathf.Sin(x*.52f+y*.83f)*.002f+Mathf.Sin(x*.11f-y*.3f)*.004f;
            Color c=new Color(.32f+grain,.34f+grain,.44f+grain);
            if(yy<2||xx<2)c*=.79f;else if(yy>61)c*=1.12f;return c;
        });
        Texture("WoodTile.png",512,64,(x,y)=>{
            float grain=Mathf.Sin(x*.06f+Mathf.Sin(y*.31f))*Mathf.Sin(y*.42f)*.045f;
            Color c=new Color(.53f+grain,.31f+grain,.16f+grain);
            if(y<5)c*=.65f;if(y>56)c=new Color(.77f,.51f,.27f);return c;
        });
        Texture("SoftGlow.png",128,128,(x,y)=>{
            float r=new Vector2((x+.5f)/64f-1,(y+.5f)/64f-1).magnitude;
            float a=Mathf.Pow(Mathf.Clamp01(1-r),2.6f);return new Color(1,1,1,a);
        });
    }
    static void Texture(string name,int w,int h,Func<int,int,Color> pixel)
    {
        var t=new Texture2D(w,h,TextureFormat.RGBA32,false);var pixels=new Color[w*h];
        for(int y=0;y<h;y++)for(int x=0;x<w;x++)pixels[y*w+x]=pixel(x,y);
        t.SetPixels(pixels);t.Apply();File.WriteAllBytes(Folder+"/"+name,t.EncodeToPNG());Object.DestroyImmediate(t);
    }
}
