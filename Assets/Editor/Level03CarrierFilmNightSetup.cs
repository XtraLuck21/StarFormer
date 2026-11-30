using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>Install the approved A art / B layout in Carrier only. All added artwork has no colliders.</summary>
public static class Level03CarrierFilmNightSetup
{
    const string Folder = "Assets/Art/Level03CarrierFilmNight";
    const string Shared = "Assets/Art/Level03FireRope";
    static Transform root;
    static Sprite square;
    static Material material;
    static TMP_FontAsset font;
    static readonly Color Gold = new Color(1f, .76f, .35f);
    static readonly Color Cream = new Color(1f, .88f, .65f);
    static readonly Color Brass = new Color(.54f, .36f, .19f);

    [MenuItem("StarFormer/Level03/Apply Carrier Film Night")]
    public static void Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play Mode first.");
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        ImportProps();
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/Level03-carrier.unity");
        var room = Object.FindFirstObjectByType<Level03CarrierRoom>();
        var floor = GameObject.Find("Floor").GetComponent<SpriteRenderer>();
        square = floor.sprite;
        material = AssetDatabase.LoadAssetAtPath<Material>(Shared + "/Presentation.mat");
        font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Art/Level03WaterCourtyard/Courtyard Cinzel SDF.asset");
        Remove("Carrier Film Night Art"); Remove("Carrier Film Night Bounds");
        // The single approved route change: remove the optional middle silk island.
        Remove("First overhead island");
        var oldFeedback = room.GetComponent<Level03CarrierReadability>();
        if (oldFeedback != null) Object.DestroyImmediate(oldFeedback);
        foreach (var t in room.GetComponentsInChildren<Transform>(true).ToArray())
            if (t != null && t.name == "Cart readability") Object.DestroyImmediate(t.gameObject);
        // Clear obsolete world-space objectives, bay labels and the bottom control strip.
        foreach (var text in Object.FindObjectsByType<TextMeshPro>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            Object.DestroyImmediate(text.gameObject);
        room.status = null;
        root = new GameObject("Carrier Film Night Art").transform;
        var art = root.gameObject.AddComponent<Level03CarrierFilmNight>();
        var feedback = room.gameObject.AddComponent<Level03CarrierReadability>(); feedback.room = room;
        Set(art, "cartFeedback", feedback);
        var hud = room.player.GetComponent<FormControlsHUD>();
        if (hud == null) hud = room.player.gameObject.AddComponent<FormControlsHUD>();
        Set(hud, "formBook", AssetDatabase.LoadAssetAtPath<HelpBookContent>("Assets/UI/HelpBook/CollectionContent.asset"));
        room.roomCamera.backgroundColor = new Color(.07f, .09f, .18f);
        Art("Twilight campus", AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Level03WaterCourtyard/CourtyardBackground.png"),
            new Vector2(1, 4), new Vector2(31, 17.44f), -40).color = new Color(.66f, .7f, .84f);
        Surface("Floor", SharedSprite("StoneTile.png"), new Color(.72f,.65f,.67f));
        Surface("Spider overhead bypass", SharedSprite("WoodTile.png"), Color.white);
        Surface("Exit island", SharedSprite("WoodTile.png"), Color.white);
        // Only existing playable silhouettes receive bright rims. Railings and props are recessed scenery.
        GameObject.Find("Spider bypass climb pier").GetComponent<SpriteRenderer>().enabled = false;
        Truss(root, -9.4f, 0, 3.6f, .6f);
        var pierBounds = GameObject.Find("Spider bypass climb pier").GetComponent<Collider2D>().bounds;
        Line(root, "Climbable left edge", new[]{new Vector3(pierBounds.min.x,0),new Vector3(pierBounds.min.x,3.6f)}, Gold,.035f,3);
        var bounds = new GameObject("Carrier Film Night Bounds").transform;
        foreach (string name in new[]{"Left wall", "Right wall"})
        {
            var wall = GameObject.Find(name); wall.transform.position = new Vector3(name == "Left wall" ? -11 : 13, 4.3f, 0);
            wall.transform.localScale = new Vector3(.4f, 10.2f, 1);
            wall.layer = 0; // Silk sees and stops at the wall; the marker explicitly rejects attachment.
            if (wall.GetComponent<NonClimbableSurface>() == null) wall.AddComponent<NonClimbableSurface>();
            wall.GetComponent<SpriteRenderer>().enabled = false;
            float x = name == "Left wall" ? -11.3f : 13.3f;
            var pillar = Art(name + " smooth stone pillar",SharedSprite("StoneTile.png"),new Vector2(x,3.7f),new Vector2(1,7.4f),-2);
            pillar.color = new Color(.58f,.56f,.69f);
            Rect(root,"Pillar cap",new Vector2(x,7.4f),new Vector2(1.2f,.18f),Brass,-1);
        }
        Barrier(bounds,"Top limit",new Vector2(1,9.6f),new Vector2(24.4f,.4f));
        Barrier(bounds,"Floor underside limit",new Vector2(1,-.9f),new Vector2(24.4f,.4f));
        // Restyle the real moving body: decoration is parented at unit scale, colliders unchanged.
        var moving = new GameObject("Film night cart artwork").transform;
        var previous = room.carrier.transform.Find(moving.name); if(previous != null) Object.DestroyImmediate(previous.gameObject);
        moving.SetParent(room.carrier.transform,false);
        GameObject.Find("Climbable carrier tower").GetComponent<SpriteRenderer>().enabled = false;
        GameObject.Find("Carrier crown").GetComponent<SpriteRenderer>().enabled = false;
        Truss(moving,0,.18f,3.4f,.8f);
        var deck = Art("Moving wooden deck",SharedSprite("WoodTile.png"),new Vector2(0,3.35f),new Vector2(2,.25f),2,moving);
        Rect(moving,"Cart walkable rim",new Vector2(0,3.475f),new Vector2(2,.045f),Cream,4);
        Rect(moving,"Axle",new Vector2(0,.3f),new Vector2(1.55f,.1f),Brass,3);
        feedback.wheels = new[]{Wheel(moving,-.62f),Wheel(moving,.62f)};
        var rail = GameObject.Find("Rail"); if(rail!=null)rail.GetComponent<SpriteRenderer>().enabled=false;
        for (int i=0;i<2;i++) Rect(root,"Parking tape",new Vector2(i==0?6.4f:8.4f,.035f),new Vector2(.25f,.07f),Gold,4);
        // No entrance doorway. Exit retains its original sensor, location and chapter handoff.
        room.exitLight.enabled=false;
        Rect(root,"Exit panel",new Vector2(10.8f,6.62f),new Vector2(1.2f,.44f),new Color(.31f,.025f,.07f),2);
        Text("Exit sign","EXIT",new Vector2(10.8f,6.62f),new Vector2(1.15f,.4f),2.7f);
        var exitGlow=Art("Exit light",SharedSprite("SoftGlow.png"),new Vector2(10.8f,5.75f),new Vector2(1.4f,1.4f),-1);
        Set(art,"exitGlow",exitGlow);
        // Blank screen and dim scenery explain the destination without creating more climbable surfaces.
        var screen=Art("Projection screen",Prop("Screen"),new Vector2(10.4f,2.05f),new Vector2(4.4f,3.72f),-12);
        Set(art,"screen",screen);
        var projectedIcon=Art("Projected film symbol",Prop("Projector"),new Vector2(10.4f,2.35f),new Vector2(.73f,1.34f),-10);
        projectedIcon.color=new Color(.32f,.16f,.055f,0);Set(art,"projectedIcon",projectedIcon);
        var lens=Art("Projector lens light",SharedSprite("SoftGlow.png"),new Vector2(4.85f,1.45f),new Vector2(.75f,.75f),-11);
        lens.color=new Color(1f,.83f,.40f,0);Set(art,"projectorLens",lens);Set(art,"presentationMaterial",material);
        Art("Film projector",Prop("Projector"),new Vector2(4.3f,1.12f),new Vector2(1.17f,2.2f),-13).color=new Color(.52f,.50f,.63f);
        Art("Backstage cases",Prop("Cases"),new Vector2(-7.9f,4.15f),new Vector2(1.35f,1.06f),-4).color=new Color(.68f,.62f,.61f);
        var glows=new SpriteRenderer[3];
        float[] lightX={-8.5f,-3.5f,10.1f};
        for(int i=0;i<3;i++)
        {
            float y=i==2?5.53f:4.08f;
            Art("Stage spotlight",Prop("Lamp"),new Vector2(lightX[i],y),new Vector2(.64f,.77f),-3);
            glows[i]=Art("Warm stage light",SharedSprite("SoftGlow.png"),new Vector2(lightX[i],y),new Vector2(2.3f,1.9f),-5);
        }
        SetArray(art,"stageGlows",glows);
        // Cardinal and gold welcome banner, native typography stays sharp at game resolution.
        Rect(root,"Banner gold border",new Vector2(1,7.75f),new Vector2(9.25f,.93f),Brass,-1);
        Rect(root,"Film club banner",new Vector2(1,7.75f),new Vector2(9.1f,.79f),new Color(.32f,.018f,.07f),0);
        Text("Film club title","USC FILM CLUB",new Vector2(1,7.76f),new Vector2(8.8f,.74f),5f);
        Text("Film night subtitle","SET THE STAGE",new Vector2(1,6.97f),new Vector2(8,.5f),2.65f);
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
        File.WriteAllText("/private/tmp/carrier-film-setup.txt","PASS Carrier film night saved; optional island removed; sealed non-climbable bounds; hints removed.\n");
        Debug.Log("Carrier film night installed.");
    }
    static void ImportProps()
    {
        string path=Folder+"/FilmProps.png";
        var importer=(TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType=TextureImporterType.Sprite; importer.spriteImportMode=SpriteImportMode.Multiple;
        importer.spritePixelsPerUnit=100; importer.alphaIsTransparency=true; importer.mipmapEnabled=false;
        importer.filterMode=FilterMode.Bilinear; importer.textureCompression=TextureImporterCompression.Uncompressed; importer.maxTextureSize=2048;
#pragma warning disable CS0618
        importer.spritesheet=new[]{
            Slice("Screen",new Rect(55,685,544,462)),Slice("Projector",new Rect(793,660,298,548)),
            Slice("Lamp",new Rect(179,129,314,377)),Slice("Cases",new Rect(681,112,486,383))};
#pragma warning restore CS0618
        importer.SaveAndReimport();
    }
    static SpriteMetaData Slice(string name,Rect rect)=>new SpriteMetaData{name=name,rect=rect,alignment=0,pivot=new Vector2(.5f,.5f)};
    static Sprite Prop(string name)=>AssetDatabase.LoadAllAssetsAtPath(Folder+"/FilmProps.png").OfType<Sprite>().First(s=>s.name==name);
    static Sprite SharedSprite(string name)=>AssetDatabase.LoadAssetAtPath<Sprite>(Shared+"/"+name);
    static void Remove(string name){var go=GameObject.Find(name);if(go!=null)Object.DestroyImmediate(go);}
    static void Set(Object o,string name,Object value){var so=new SerializedObject(o);so.FindProperty(name).objectReferenceValue=value;so.ApplyModifiedPropertiesWithoutUndo();}
    static void SetArray(Object o,string name,SpriteRenderer[] values){var so=new SerializedObject(o);var a=so.FindProperty(name);a.arraySize=values.Length;for(int i=0;i<values.Length;i++)a.GetArrayElementAtIndex(i).objectReferenceValue=values[i];so.ApplyModifiedPropertiesWithoutUndo();}
    static void Barrier(Transform parent,string name,Vector2 pos,Vector2 size)
    {
        var go=new GameObject(name,typeof(BoxCollider2D),typeof(NonClimbableSurface));go.transform.SetParent(parent,false);go.transform.position=pos;go.GetComponent<BoxCollider2D>().size=size;
    }
    static void Surface(string name,Sprite sprite,Color color)
    {
        var go=GameObject.Find(name);var b=go.GetComponent<Collider2D>().bounds;go.GetComponent<SpriteRenderer>().enabled=false;
        var s=Art(name+" finish",sprite,b.center,b.size,1);s.color=color;s.drawMode=SpriteDrawMode.Tiled;s.transform.localScale=Vector3.one;s.size=b.size;
        Rect(root,name+" walkable edge",new Vector2(b.center.x,b.max.y-.025f),new Vector2(b.size.x,.05f),Cream,3);
    }
    static void Truss(Transform parent,float x,float bottom,float top,float width)
    {
        Rect(parent,"Truss left",new Vector2(x-width*.5f+.045f,(bottom+top)*.5f),new Vector2(.09f,top-bottom),Brass,2);
        Rect(parent,"Truss right",new Vector2(x+width*.5f-.045f,(bottom+top)*.5f),new Vector2(.09f,top-bottom),Brass,2);
        for(float y=bottom;y<top-.2f;y+=.65f)
        {
            float end=Mathf.Min(top,y+.65f);
            Line(parent,"Cross brace",new[]{new Vector3(x-width*.5f+.08f,y),new Vector3(x+width*.5f-.08f,end)},Gold,.045f,2);
            Line(parent,"Cross brace",new[]{new Vector3(x+width*.5f-.08f,y),new Vector3(x-width*.5f+.08f,end)},Brass,.055f,2);
        }
    }
    static Transform Wheel(Transform parent,float x)
    {
        var t=new GameObject("Film cart wheel").transform;t.SetParent(parent,false);t.localPosition=new Vector3(x,.31f,0);
        var points=new Vector3[40];for(int i=0;i<40;i++){float a=i*Mathf.PI*2/40;points[i]=new Vector3(Mathf.Cos(a)*.3f,Mathf.Sin(a)*.3f);}
        Line(t,"Tire",points,Brass,.10f,3,true);
        Line(t,"Gold rim",points,Gold,.035f,4,true);
        Line(t,"Spoke",new[]{new Vector3(-.25f,0),new Vector3(.25f,0)},Gold,.045f,4);
        Line(t,"Spoke",new[]{new Vector3(0,-.25f),new Vector3(0,.25f)},Gold,.045f,4);return t;
    }
    static SpriteRenderer Art(string name,Sprite sprite,Vector2 pos,Vector2 size,int order,Transform parent=null)
    {
        var s=new GameObject(name,typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();s.transform.SetParent(parent==null?root:parent,false);s.transform.localPosition=pos;
        s.sprite=sprite;s.sharedMaterial=material;s.sortingOrder=order;s.transform.localScale=new Vector3(size.x/sprite.bounds.size.x,size.y/sprite.bounds.size.y,1);return s;
    }
    static SpriteRenderer Rect(Transform parent,string name,Vector2 pos,Vector2 size,Color color,int order)
    {var s=Art(name,square,pos,size,order,parent);s.color=color;return s;}
    static void Line(Transform parent,string name,Vector3[] points,Color color,float width,int order,bool loop=false)
    {
        var l=new GameObject(name,typeof(LineRenderer)).GetComponent<LineRenderer>();l.transform.SetParent(parent,false);l.useWorldSpace=false;l.sharedMaterial=material;l.positionCount=points.Length;l.SetPositions(points);l.loop=loop;l.startColor=l.endColor=color;l.startWidth=l.endWidth=width;l.sortingOrder=order;l.numCapVertices=2;l.numCornerVertices=2;
    }
    static void Text(string name,string text,Vector2 pos,Vector2 bounds,float size)
    {
        var t=new GameObject(name,typeof(TextMeshPro)).GetComponent<TextMeshPro>();t.transform.SetParent(root,false);t.transform.localPosition=pos;t.text=text;t.font=font;t.color=Cream;t.fontSize=size;t.alignment=TextAlignmentOptions.Center;t.rectTransform.sizeDelta=bounds;t.GetComponent<MeshRenderer>().sortingOrder=5;
    }
}
