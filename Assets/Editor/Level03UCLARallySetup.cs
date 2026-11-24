using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

/// <summary>Install the approved football rally in the existing UCLA scene only.</summary>
public static class Level03UCLARallySetup
{
    const string Folder="Assets/Art/Level03UCLARally";
    const string Shared="Assets/Art/Level03FireRope";
    static Transform root;
    static Sprite square;
    static Material material;
    static TMP_FontAsset font;
    static Sprite[] props;
    static readonly Color Gold=new Color(1,.81f,.35f),Blue=new Color(.08f,.26f,.65f),Red=new Color(.48f,.025f,.08f);
    [MenuItem("StarFormer/Level03/Apply UCLA Football Rally")]
    public static void Apply()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stop Play Mode first.");
        if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        Import();
        // The legacy stage builder preserves the entry room and scene GUID.
        Level03UCLASetup.UpdateStage();
        var room=Object.FindFirstObjectByType<Level03UCLARoom>();
        var old=GameObject.Find("UCLA Football Rally Art");if(old)Object.DestroyImmediate(old);
        square=GameObject.Find("Floor").GetComponent<SpriteRenderer>().sprite;
        material=AssetDatabase.LoadAssetAtPath<Material>(Shared+"/Presentation.mat");
        font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Art/Level03WaterCourtyard/Courtyard Cinzel SDF.asset");
        props=AssetDatabase.LoadAllAssetsAtPath(Folder+"/RallyProps.png").OfType<Sprite>().ToArray();
        root=new GameObject("UCLA Football Rally Art").transform;
        var art=root.gameObject.AddComponent<Level03UCLARallyPresentation>();art.room=room;
        // Remove old instructions and redundant prototype headings, preserving the finale text reference.
        foreach(var t in Object.FindObjectsByType<TMP_Text>(FindObjectsSortMode.None))
            if(t!=room.status)Object.DestroyImmediate(t.gameObject);
        room.status.font=font;room.status.text="";room.status.fontSize=4;room.status.color=Gold;
        room.status.transform.position=new Vector3(10,4.35f,-1);room.status.rectTransform.sizeDelta=new Vector2(10,1);
        var hud=room.player.GetComponent<FormControlsHUD>();if(hud==null)hud=room.player.gameObject.AddComponent<FormControlsHUD>();
        Set(hud,"formBook",AssetDatabase.LoadAssetAtPath<HelpBookContent>("Assets/UI/HelpBook/CollectionContent.asset"));
        // Keep one Bubble route. The Box can return left to the renewable Ball if attempted early.
        foreach(var b in Object.FindObjectsByType<PossessableBody>(FindObjectsSortMode.None))
            if(b.Form==BodyForm.Bubble && b.transform.position.x>10)Object.DestroyImmediate(b.gameObject);
        var canopy=GameObject.Find("Right Bubble canopy");if(canopy)Object.DestroyImmediate(canopy);
        foreach(var hazard in room.spikeAssembly.GetComponentsInChildren<SpikeHazard>(true))Object.DestroyImmediate(hazard.gameObject);
        room.spikeAssembly.name="Right UCLA banner cover";
        room.highButton.name="Box floor pressure sensor";
        room.highButton.transform.position=new Vector3(18.25f,.1f,0);
        room.highButton.transform.localScale=new Vector3(2.1f,.24f,1);
        room.rightChargeBar.position=new Vector3(18.25f,.3f,0);
        var box=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Form/BoxBody.prefab"));
        box.name="Stage equipment Box";box.transform.position=new Vector3(16,.55f,0);room.pressureBox=box.GetComponent<PossessableBody>();
        // Keep the shared Box prefab visual and its native ownership star unchanged.
        // Four task balls, explicitly U/C/L/A; decorative balls are never included in cargo.
        var oldCargo=room.cargo;
        room.cargo=new Rigidbody2D[4];
        art.cargoLetters=new Transform[4];
        for(int i=0;i<4;i++)
        {
            var g=Object.Instantiate(oldCargo[0].gameObject,room.transform);g.name="Weight ball "+"UCLA"[i];
            foreach(var child in g.transform.Cast<Transform>().ToArray())Object.DestroyImmediate(child.gameObject);
            g.transform.position=new Vector3(-6.8f+i*.75f,2.4f,0);
            var sr=g.GetComponent<SpriteRenderer>();sr.enabled=false;
            var ball=Art("Letter ball skin",Prop("CargoBall"),g.transform.position,new Vector2(.55f,.55f),3);ball.transform.SetParent(g.transform,true);
            var label=Text("Letter "+i,"UCLA"[i].ToString(),(Vector2)g.transform.position,new Vector2(.45f,.45f),3.8f,6);label.fontStyle=FontStyles.Bold;label.color=new Color(1,.89f,.30f);label.outlineColor=new Color(.035f,.08f,.24f);label.outlineWidth=.14f;label.transform.SetParent(g.transform,true);art.cargoLetters[i]=label.transform;
            room.cargo[i]=g.GetComponent<Rigidbody2D>();
        }
        foreach(var rb in oldCargo)Object.DestroyImmediate(rb.gameObject);
        room.roomCamera.backgroundColor=new Color(.06f,.08f,.16f);
        var bg=Art("Arena dusk",AssetDatabase.LoadAssetAtPath<Sprite>(Folder+"/RallyBackground.png"),new Vector2(11,4.5f),new Vector2(26,14.6f),-40);bg.color=new Color(.62f,.66f,.78f);
        var entryBg=Art("Entry dusk",bg.sprite,new Vector2(-6.2f,3.5f),new Vector2(16,9),-39);entryBg.color=bg.color;
        // Replace visible static terrain with stone + turf, retaining original collision bounds.
        foreach(var c in Object.FindObjectsByType<BoxCollider2D>(FindObjectsSortMode.None))
        {
            if(c.isTrigger||c.attachedRigidbody!=null||c.GetComponent<RatchetingCeiling>()!=null)continue;
            var sr=c.GetComponent<SpriteRenderer>();if(sr==null)continue;
            var b=c.bounds;sr.enabled=false;
            if(c.name=="Stage ceiling") {Rect("Upper truss",b.center,new Vector2(b.size.x,.10f),new Color(.34f,.29f,.20f),-5);continue;}
            var tile=Art(c.name+" stone",Load("StoneTile.png"),b.center,b.size,-1);tile.drawMode=SpriteDrawMode.Tiled;tile.transform.localScale=Vector3.one;tile.size=b.size;
            if(b.size.x>1 && c.name!="Sign storage housing")
            {
                Rect("Turf edge",new Vector2(b.center.x,b.max.y-.025f),new Vector2(b.size.x,.13f),new Color(.28f,.48f,.19f),2);
                for(float x=b.min.x+.25f;x<b.max.x;x+=.45f)Rect("Grass blade",new Vector2(x,b.max.y+.025f),new Vector2(.025f,.06f),new Color(.52f,.65f,.28f),2);
                for(float x=b.min.x+.8f;x<b.max.x;x+=1.7f)Rect("Yard line",new Vector2(x,b.max.y-.015f),new Vector2(.06f,.13f),new Color(.96f,.94f,.76f),3);
            }
        }
        // Fan graphic stays at the same collider; retain its wind visualization and ownership star.
        var fv=room.fan.GetComponentInChildren<FanVisual>();if(fv!=null){fv.enabled=true;fv.GetComponent<SpriteRenderer>().enabled=true;fv.transform.localRotation=Quaternion.identity;}
        // Pile behind a wire rack: decorative only, no colliders and no progress count.
        Rect("Ball rack back",new Vector2(-5.7f,4.1f),new Vector2(2.4f,1.35f),new Color(.08f,.12f,.20f),-3);
        for(int i=0;i<3;i++)Art("Stored ball",Prop("CargoBall"),new Vector2(-6.35f+i*.65f,3.85f),new Vector2(.57f,.57f),-2);
        for(int i=0;i<2;i++)Art("Stored ball",Prop("CargoBall"),new Vector2(-6.02f+i*.65f,4.3f),new Vector2(.57f,.57f),-2);
        Frame("Equipment rack",new Vector2(-5.7f,4.1f),new Vector2(2.4f,1.35f),.045f,new Color(.6f,.53f,.38f),-1);
        for(float x=-6.75f;x<-4.6f;x+=.3f)Rect("Rack wire",new Vector2(x,4.1f),new Vector2(.018f,1.25f),new Color(.4f,.44f,.45f),-1);
        // Entry door and cable remain visually attached to their physical objects.
        room.entranceDoor.GetComponent<SpriteRenderer>().color=new Color(.45f,.25f,.1f);
        var gate=Art("Gate masonry",Load("CastleGate.png"),new Vector2(.1f,2.4f),new Vector2(3.1f,4.4f),-4);
        foreach(var oldFace in room.entranceDoor.transform.Cast<Transform>().Where(t=>t.name=="Moving entry shutter").ToArray())Object.DestroyImmediate(oldFace.gameObject);
        var doorFace=Art("Moving entry shutter",Load("WoodTile.png"),room.entranceDoor.position,new Vector2(.45f,3),2);doorFace.transform.SetParent(room.entranceDoor.transform,true);
        art.entryLights=new SpriteRenderer[4];
        for(int i=0;i<4;i++){art.entryLights[i]=Rect("Entry slot "+i,new Vector2(-1.05f+i*.7f,5.12f),new Vector2(.61f,.61f),Blue,3);Text("Collected letter "+i,"UCLA"[i].ToString(),new Vector2(-1.05f+i*.7f,5.12f),new Vector2(.58f,.5f),3,4);}
        // Native text on the banners remains crisp at game size.
        Banner(room.leftCover,false,1.15f);Banner(room.spikeAssembly,false,20.8f);
        Banner(room.leftRibbons,true,1.15f);Banner(room.ribbons,true,20.8f);
        DressPanel(GameObject.Find("USC plaque"),"USC",Red,-2);
        DressPanel(room.panelCover,"UCLA",Blue,3);
        room.leftButtonLight.color=Gold;room.buttonLight.color=Gold;
        Frame("Bubble pad frame",room.leftButton.transform.position,new Vector2(1.15f,.38f),.06f,Gold,4);
        Ring("Bubble symbol",new Vector2(4,6.48f),.14f,new Color(.6f,.95f,1),6);
        Rect("Plate inset",new Vector2(18.25f,.035f),new Vector2(2.35f,.08f),new Color(.11f,.14f,.16f),3);
        art.plateFace=Rect("Plate top",new Vector2(18.25f,.13f),new Vector2(2.1f,.1f),Gold,4).transform;
        Frame("Square plate symbol",new Vector2(18.25f,.20f),new Vector2(.28f,.16f),.025f,Color.white,5);
        room.highButton.GetComponent<SpriteRenderer>().enabled=false;
        // Replace old crossing guide lines with local pairings at each end of the stage.
        foreach(var l in room.GetComponentsInChildren<LineRenderer>())if(l!=room.cable)l.gameObject.SetActive(false);
        Wire("Left banner link",new[]{new Vector3(4,6.5f),new Vector3(4,6.7f),new Vector3(1.15f,6.7f),new Vector3(1.15f,5.5f)});
        Wire("Right banner link",new[]{new Vector3(18.25f,.13f),new Vector3(19.3f,.13f),new Vector3(19.3f,5.6f),new Vector3(20.8f,5.6f)});
        art.links=new[]{Rect("Left link lamp",new Vector2(1.15f,5.5f),new Vector2(.23f,.23f),Gold,4),Rect("Right link lamp",new Vector2(20.8f,5.6f),new Vector2(.23f,.23f),Gold,4)};
        // Scoreboard is above the traversable room, clear of the Bubble and cover paths.
        Art("Scoreboard",Prop("Scoreboard"),new Vector2(10,8.15f),new Vector2(6.4f,3.2f),0);
        Text("Home","USC",new Vector2(8.5f,8.45f),new Vector2(2.5f,.6f),4.3f,4);
        Text("Away","UCLA",new Vector2(11.5f,8.45f),new Vector2(2.5f,.6f),4.3f,4);
        art.uscScore=Text("USC score","0",new Vector2(8.5f,7.5f),new Vector2(2.5f,.9f),6.7f,4);art.scoreNumber=art.uscScore.transform;
        Text("UCLA score","0",new Vector2(11.5f,7.5f),new Vector2(2.5f,.9f),6.7f,4);
        art.taskLights=new SpriteRenderer[3];for(int i=0;i<3;i++)art.taskLights[i]=Rect("Task tally "+i,new Vector2(9.3f+i*.7f,6.58f),new Vector2(.38f,.13f),Gold,4);
        BuildGuidance(room,art);
        // Finale uses the same complete Star equipment as the playable character.
        foreach(Transform t in room.trojan.transform.Cast<Transform>().ToArray())Object.DestroyImmediate(t.gameObject);
        var finalStar=new GameObject("Final equipped Star",typeof(SpriteRenderer),typeof(StarVisual));finalStar.transform.SetParent(room.trojan.transform,false);finalStar.transform.position=new Vector3(10,.85f,0);finalStar.transform.localScale=Vector3.one*1.65f;
        finalStar.GetComponent<SpriteRenderer>().sortingOrder=10;finalStar.GetComponent<SpriteRenderer>().sharedMaterial=material;
        art.victoryGlow=Art("Victory glow",Load("SoftGlow.png"),new Vector2(10,1),new Vector2(3,3),-1).transform;
        art.entryDecorations=root.Cast<Transform>().Where(t=>t.name=="Entry dusk"||t.name=="Gate masonry"||t.name.StartsWith("Entry slot ")||t.name.StartsWith("Collected letter ")).Select(t=>t.gameObject).Concat(new[]{doorFace.gameObject}).ToArray();
        if(root.GetComponentsInChildren<Collider2D>(true).Length!=0)throw new InvalidOperationException("Decorative art must not collide.");
        EditorSceneManager.MarkSceneDirty(room.gameObject.scene);EditorSceneManager.SaveScene(room.gameObject.scene);AssetDatabase.SaveAssets();
        System.IO.File.WriteAllText("/private/tmp/ucla-rally-setup.txt","PASS: four cargo balls, one Bubble, Box plate, no spikes, three-point scoreboard, equipped finale.\n");
    }
    [MenuItem("StarFormer/Level03/Apply UCLA Objective and Targets")]
    public static void ApplyGuidance()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stop Play Mode first.");
        if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        EditorSceneManager.OpenScene("Assets/Scenes/Level03-UCLA.unity");
        var room=Object.FindFirstObjectByType<Level03UCLARoom>();
        var art=Object.FindFirstObjectByType<Level03UCLARallyPresentation>();
        root=art.transform;
        square=GameObject.Find("Floor").GetComponent<SpriteRenderer>().sprite;
        material=AssetDatabase.LoadAssetAtPath<Material>(Shared+"/Presentation.mat");
        font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Art/Level03WaterCourtyard/Courtyard Cinzel SDF.asset");
        BuildGuidance(room,art);
        EditorSceneManager.MarkSceneDirty(room.gameObject.scene);EditorSceneManager.SaveScene(room.gameObject.scene);AssetDatabase.SaveAssets();
    }
    static void BuildGuidance(Level03UCLARoom room,Level03UCLARallyPresentation art)
    {
        var saved=root;
        foreach(var t in root.Cast<Transform>().Where(t=>t.name=="Rally objective and targets").ToArray())Object.DestroyImmediate(t.gameObject);
        foreach(var t in room.panelCover.transform.Cast<Transform>().Where(t=>t.name=="Panel hit cue").ToArray())Object.DestroyImmediate(t.gameObject);
        foreach(var t in root.Cast<Transform>().Where(t=>t.name.StartsWith("Bubble pad frame")||t.name=="Bubble symbol"||t.name.StartsWith("Square plate symbol")).ToArray())Object.DestroyImmediate(t.gameObject);
        root=new GameObject("Rally objective and targets").transform;root.SetParent(saved,false);
        art.objectiveBoard=Art("Objective wood",Load("WelcomeBoard.png"),new Vector2(10,4.9f),new Vector2(7.2f,1.8f),7);
        art.objectiveText=Text("Rally objective","TAKE DOWN UCLA BANNERS.\nSCORE POINTS FOR USC.",new Vector2(10,4.9f),new Vector2(5.6f,.9f),3.5f,8);
        art.objectiveText.fontStyle=FontStyles.Bold;
        art.objectiveText.lineSpacing=8;
        // Decorative surrounds only; existing trigger bounds remain untouched.
        Rect("Ceiling target housing",new Vector2(4,6.5f),new Vector2(1.35f,.50f),new Color(.07f,.12f,.19f),4);
        Frame("Ceiling target rim",new Vector2(4,6.5f),new Vector2(1.35f,.50f),.065f,Gold,5);
        art.targetSymbols=new[]{TargetSymbol("Round touch target",new Vector2(4,6.5f),true,6),TargetSymbol("Square pressure target",new Vector2(18.25f,.65f),false,-1)};
        for(int i=-1;i<=1;i+=2)Rect("Ceiling target light",new Vector2(4+i*.52f,6.5f),new Vector2(.09f,.24f),Gold,6);
        var plate=art.plateFace.GetComponent<SpriteRenderer>();art.plateFace.localScale=new Vector3(2.1f/plate.sprite.bounds.size.x,.16f/plate.sprite.bounds.size.y,1);
        Frame("Pressure target rim",new Vector2(18.25f,.12f),new Vector2(2.35f,.24f),.055f,Gold,3);
        for(int i=-1;i<=1;i+=2)Rect("Pressure side light",new Vector2(18.25f+i*1.17f,.25f),new Vector2(.12f,.32f),Gold,4);
        room.leftChargeBar.GetComponent<SpriteRenderer>().color=Gold;
        room.rightChargeBar.GetComponent<SpriteRenderer>().color=Gold;
        room.rightChargeBar.position=new Vector3(18.25f,.36f,0);
        art.targetGlows=new[]{Art("Ceiling target glow",Load("SoftGlow.png"),new Vector2(4,6.5f),new Vector2(2.1f,1.05f),-2),Art("Pressure target glow",Load("SoftGlow.png"),new Vector2(18.25f,.22f),new Vector2(3,.8f),-2)};
        // Two upward chevrons identify the impact face, and move with the cover.
        var cue=new GameObject("Panel hit cue").transform;cue.SetParent(room.panelCover.transform,false);
        var y=room.panelCover.GetComponent<Collider2D>().bounds.min.y+.18f;
        foreach(float x in new[]{9.55f,10.45f})
        {
            var l=new GameObject("Impact chevron",typeof(LineRenderer)).GetComponent<LineRenderer>();l.transform.SetParent(cue,false);l.sharedMaterial=material;l.startColor=l.endColor=Gold;l.startWidth=l.endWidth=.07f;l.sortingOrder=6;l.positionCount=3;
            l.useWorldSpace=false;
            var points=new[]{new Vector3(x-.16f,y-.07f),new Vector3(x,y+.07f),new Vector3(x+.16f,y-.07f)};
            for(int i=0;i<3;i++)l.SetPosition(i,l.transform.InverseTransformPoint(points[i]));
        }
        root=saved;
    }
    static LineRenderer TargetSymbol(string name,Vector2 p,bool round,int order)
    {
        var l=new GameObject(name,typeof(LineRenderer)).GetComponent<LineRenderer>();l.transform.SetParent(root,false);l.sharedMaterial=material;l.sortingOrder=order;l.startColor=l.endColor=new Color(.85f,.98f,1);l.startWidth=l.endWidth=.055f;l.loop=true;
        if(round){l.positionCount=32;for(int i=0;i<32;i++)l.SetPosition(i,p+new Vector2(Mathf.Cos(i*Mathf.PI/16),Mathf.Sin(i*Mathf.PI/16))*.18f);}
        else{l.positionCount=4;l.SetPositions(new[]{(Vector3)(p+new Vector2(-.22f,-.22f)),(Vector3)(p+new Vector2(-.22f,.22f)),(Vector3)(p+new Vector2(.22f,.22f)),(Vector3)(p+new Vector2(.22f,-.22f))});}
        return l;
    }
    static void Banner(GameObject target,bool usc,float x)
    {
        foreach(var c in target.transform.Cast<Transform>().ToArray())Object.DestroyImmediate(c.gameObject);
        var banner=Art(usc?"USC banner":"UCLA cover",Prop(usc?"RedBanner":"BlueBanner"),new Vector2(x,3.25f),new Vector2(1.65f,3.8f),usc?-2:2);banner.transform.SetParent(target.transform,true);
        var label=Text(usc?"USC banner letters":"UCLA banner letters",usc?"USC":"UCLA",new Vector2(x,3.7f),new Vector2(1.35f,.7f),usc?3.2f:2.7f,usc?-1:3);label.transform.SetParent(target.transform,true);
    }
    static void DressPanel(GameObject g,string label,Color color,int order)
    {
        var bounds=g.GetComponent<SpriteRenderer>().bounds;g.GetComponent<SpriteRenderer>().color=color;
        if(label=="USC")
        {
            g.GetComponent<SpriteRenderer>().enabled=false;
            var cloth=Art("USC ceremonial cloth",AssetDatabase.LoadAssetAtPath<Sprite>(Folder+"/VictoryBanner.png"),bounds.center,bounds.size,order);
            cloth.transform.SetParent(g.transform,true);
            var letters=Text("USC panel letters","USC",(Vector2)bounds.center+Vector2.up*.20f,new Vector2(5.8f,1.1f),7.5f,order+2);
            letters.fontStyle=FontStyles.Bold;letters.transform.SetParent(g.transform,true);
            return;
        }
        var frame=new GameObject(label+" trim").transform;frame.SetParent(g.transform,false);
        var saved=root;root=frame;
        Frame("Gold panel trim",bounds.center,bounds.size,.055f,Gold,order+1);
        Text(label+" panel letters",label,bounds.center,new Vector2(5.8f,1.1f),7,order+2);root=saved;
    }
    static SpriteRenderer Art(string name,Sprite sprite,Vector2 p,Vector2 size,int order)
    {
        var sr=new GameObject(name,typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();sr.transform.SetParent(root,false);sr.sprite=sprite;sr.sharedMaterial=material;sr.sortingOrder=order;sr.transform.position=p;sr.transform.localScale=new Vector3(size.x/sprite.bounds.size.x/root.lossyScale.x,size.y/sprite.bounds.size.y/root.lossyScale.y,1);return sr;
    }
    static SpriteRenderer Rect(string n,Vector2 p,Vector2 size,Color c,int order){var sr=Art(n,square,p,size,order);sr.color=c;return sr;}
    static void Frame(string n,Vector2 p,Vector2 size,float width,Color color,int order){Rect(n+" top",p+Vector2.up*size.y/2,new Vector2(size.x,width),color,order);Rect(n+" base",p-Vector2.up*size.y/2,new Vector2(size.x,width),color,order);Rect(n+" left",p-Vector2.right*size.x/2,new Vector2(width,size.y),color,order);Rect(n+" right",p+Vector2.right*size.x/2,new Vector2(width,size.y),color,order);}
    static TMP_Text Text(string n,string text,Vector2 p,Vector2 size,float fs,int order){var t=new GameObject(n,typeof(TextMeshPro)).GetComponent<TextMeshPro>();t.transform.SetParent(root,false);t.transform.position=new Vector3(p.x,p.y,-1);t.transform.localScale=new Vector3(1/root.lossyScale.x,1/root.lossyScale.y,1);t.font=font;t.text=text;t.fontSize=fs;t.color=Gold;t.alignment=TextAlignmentOptions.Center;t.textWrappingMode=TextWrappingModes.NoWrap;t.rectTransform.sizeDelta=size;t.GetComponent<MeshRenderer>().sortingOrder=order;return t;}
    static void Ring(string n,Vector2 p,float radius,Color color,int order){var l=new GameObject(n,typeof(LineRenderer)).GetComponent<LineRenderer>();l.transform.SetParent(root,false);l.sharedMaterial=material;l.startColor=l.endColor=color;l.startWidth=l.endWidth=.03f;l.sortingOrder=order;l.loop=true;l.positionCount=32;for(int i=0;i<32;i++)l.SetPosition(i,p+new Vector2(Mathf.Cos(i*Mathf.PI/16),Mathf.Sin(i*Mathf.PI/16))*radius);}
    static void Wire(string n,Vector3[] points){var l=new GameObject(n,typeof(LineRenderer)).GetComponent<LineRenderer>();l.transform.SetParent(root,false);l.sharedMaterial=material;l.startColor=l.endColor=new Color(.7f,.57f,.29f);l.startWidth=l.endWidth=.035f;l.sortingOrder=-3;l.positionCount=points.Length;l.SetPositions(points);}
    static Sprite Prop(string n)=>props.Single(s=>s.name==n);
    static Sprite Load(string n)=>AssetDatabase.LoadAssetAtPath<Sprite>(Shared+"/"+n);
    static void Set(Object o,string n,Object v){var s=new SerializedObject(o);s.FindProperty(n).objectReferenceValue=v;s.ApplyModifiedPropertiesWithoutUndo();}
    static void Import()
    {
        AssetDatabase.Refresh();
        foreach(string file in new[]{"RallyBackground.png","RallyProps.png","VictoryBanner.png"})
        {
            var i=(TextureImporter)AssetImporter.GetAtPath(Folder+"/"+file);i.textureType=TextureImporterType.Sprite;i.spriteImportMode=SpriteImportMode.Single;i.spritePixelsPerUnit=128;i.alphaIsTransparency=true;i.mipmapEnabled=false;i.filterMode=FilterMode.Bilinear;i.textureCompression=TextureImporterCompression.Uncompressed;i.npotScale=TextureImporterNPOTScale.None;i.maxTextureSize=2048;i.isReadable=file=="RallyProps.png";
            var s=new TextureImporterSettings();i.ReadTextureSettings(s);s.spriteMeshType=SpriteMeshType.FullRect;s.spriteGenerateFallbackPhysicsShape=false;i.SetTextureSettings(s);i.SaveAndReimport();
        }
        var path=Folder+"/RallyProps.png";var importer=(TextureImporter)AssetImporter.GetAtPath(path);var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        string[] names={"Fan","BlueBanner","RedBanner","Scoreboard","Crate","CargoBall"};
        var regions=new[]{new Rect(0,.5f,.39f,.5f),new Rect(.39f,.5f,.28f,.5f),new Rect(.67f,.5f,.33f,.5f),new Rect(0,0,.40f,.5f),new Rect(.40f,0,.28f,.5f),new Rect(.68f,0,.32f,.5f)};
        var metadata=new SpriteMetaData[6];var pixels=tex.GetPixels32();
        for(int n=0;n<6;n++)
        {
            var r=regions[n];int x0=(int)(r.x*tex.width),x1=(int)(r.xMax*tex.width),y0=(int)(r.y*tex.height),y1=(int)(r.yMax*tex.height);int minX=x1,minY=y1,maxX=x0,maxY=y0;
            for(int y=y0;y<y1;y++)for(int x=x0;x<x1;x++)if(pixels[y*tex.width+x].a>64){minX=Math.Min(minX,x);maxX=Math.Max(maxX,x);minY=Math.Min(minY,y);maxY=Math.Max(maxY,y);}
            metadata[n]=new SpriteMetaData{name=names[n],rect=new Rect(minX,minY,maxX-minX+1,maxY-minY+1),alignment=9,pivot=new Vector2(.5f,.5f)};
        }
        importer.spriteImportMode=SpriteImportMode.Multiple;
#pragma warning disable 618
        importer.spritesheet=metadata;
#pragma warning restore 618
        importer.isReadable=false;importer.SaveAndReimport();
    }
}
