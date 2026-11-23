using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class Level03UCLASetup
{
    const string Path = "Assets/Scenes/Level03-UCLA.unity";
    static Sprite sprite, ballSprite; static Material material; static Transform root;
    static Color grey = new Color(.4f,.45f,.52f), blue = new Color(.22f,.52f,.85f), red = new Color(.65f,.1f,.17f), gold = new Color(1,.75f,.2f);
    [MenuItem("StarFormer/Level03/Create UCLA Whitebox")]
    public static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play Mode first.");
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(Path)) throw new InvalidOperationException("Level03-UCLA exists; refusing to overwrite.");
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        EditorSceneManager.OpenScene("Assets/Scenes/WaterPlayground.unity");
        var source = GameObject.Find("PoolBottom").GetComponent<SpriteRenderer>(); sprite=source.sprite; material=source.sharedMaterial;
        ballSprite=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Form/BouncyBall.prefab")?.GetComponentInChildren<SpriteRenderer>(true)?.sprite;
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        root = new GameObject("Level03-UCLA").transform;
        var camera = new GameObject("Main Camera",typeof(Camera),typeof(AudioListener)).GetComponent<Camera>(); camera.tag="MainCamera"; camera.orthographic=true; camera.orthographicSize=5; camera.transform.position=new Vector3(-6.2f,3,-10);camera.backgroundColor=new Color(.07f,.09f,.13f);camera.clearFlags=CameraClearFlags.SolidColor;
        var star=Host("StarPlayer","Star",new Vector2(-11,2.7f));
        var player=new GameObject("Player Controller").AddComponent<PlayerPossessionController>();Set(player,"initialBody",star);Set(player,"enableBouncyBallCheckpoints",false);Set(player,"quickRespawn",true);Set(player,"useHeightLimit",true);Set(player,"minimumHeight",-3f);Set(player,"maximumHeight",12f);
        var room=root.gameObject.AddComponent<Level03UCLARoom>();room.player=player;room.roomCamera=camera;
        Block("Floor",new Vector2(5,-.4f),new Vector2(36,.8f),grey);
        Block("Entry runway",new Vector2(-8.1f,1),new Vector2(9.2f,2),grey);
        Block("Left wall",new Vector2(-12.6f,3),new Vector2(.4f,7),grey);
        Block("Stage right wall",new Vector2(22.6f,3),new Vector2(.4f,7),grey);
        Block("Stage ceiling",new Vector2(11.5f,7),new Vector2(23,.4f),grey);
        Block("Door header",new Vector2(0,5.2f),new Vector2(.5f,4.4f),grey);
        var fan=Host("FanBody","Fan",new Vector2(-9,2.65f));room.fan=fan.GetComponent<FanBlower>();Set(room.fan,"maxRange",6f);Set(room.fan,"airflowWidth",1.7f);
        room.cargo=new Rigidbody2D[3];
        for(int i=0;i<3;i++){
            var g=Visual("Weight ball "+(i+1),new Vector2(-6.6f+i*.8f,2.35f),new Vector2(.55f,.55f),blue);if(ballSprite)g.GetComponent<SpriteRenderer>().sprite=ballSprite;
            g.AddComponent<CircleCollider2D>().radius=.5f;var rb=g.AddComponent<Rigidbody2D>();rb.mass=1;rb.gravityScale=1;rb.collisionDetectionMode=CollisionDetectionMode2D.Continuous;room.cargo[i]=rb;
        }
        room.ballBackstop=Block("Ball cage backstop",new Vector2(-1.3f,2.6f),new Vector2(.15f,1.8f),grey).GetComponent<Collider2D>();
        room.bucket=new GameObject("Counterweight bucket").transform;room.bucket.SetParent(root);room.bucket.position=new Vector3(-2.4f,1.05f,0);
        foreach(var spec in new[]{new Vector4(0,0,2,.15f),new Vector4(-1,.45f,.15f,.9f),new Vector4(1,.45f,.15f,.9f)}){var v=Visual("Bucket rim",(Vector2)room.bucket.position+new Vector2(spec.x,spec.y),new Vector2(spec.z,spec.w),gold);v.transform.SetParent(room.bucket,true);}
        var door=Block("Counterweighted entrance",new Vector2(0,1.5f),new Vector2(.45f,3),gold);room.entranceDoor=door.AddComponent<Rigidbody2D>();room.entranceDoor.bodyType=RigidbodyType2D.Kinematic;
        room.cable=Line("Bucket to door cable",new[]{Vector3.zero,Vector3.zero,Vector3.zero,Vector3.zero},gold,.045f);
        foreach(float x in new[]{-2.4f,0})Visual("Pulley",new Vector2(x,5.7f),new Vector2(.3f,.3f),grey);
        Label("USC  vs  UCLA",new Vector2(-9.5f,4.7f),3.4f);
        Label("A / D  move     F  wind     Q  leave Fan",new Vector2(-6, -.9f),2.5f);
        Stage(room);
        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(),Path);
        var scenes=EditorBuildSettings.scenes.ToList();if(!scenes.Any(s=>s.path==Path))scenes.Add(new EditorBuildSettingsScene(Path,true));EditorBuildSettings.scenes=scenes.ToArray();AssetDatabase.SaveAssets();Debug.Log("UCLA WHITEBOX CREATED");
    }
    [MenuItem("StarFormer/Level03/Update UCLA - Twin Bubble and Ball Stage")]
    public static void UpdateStage()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play Mode first.");
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene = EditorSceneManager.OpenScene(Path);
        var room = UnityEngine.Object.FindFirstObjectByType<Level03UCLARoom>();
        root = room.transform;
        var source = GameObject.Find("Floor").GetComponent<SpriteRenderer>(); sprite=source.sprite; material=source.sharedMaterial;
        // Replace only the prototype stage, preserving the entrance room and scene GUID.
        foreach (var body in UnityEngine.Object.FindObjectsByType<PossessableBody>(FindObjectsSortMode.None))
            if (body.Form == BodyForm.Box || body.Form == BodyForm.BouncyBall || body.Form == BodyForm.Bubble) UnityEngine.Object.DestroyImmediate(body.gameObject);
        foreach (Transform child in root.Cast<Transform>().ToArray())
            if ((child.position.x > .5f && child.name != "Floor" && child.name != "Stage ceiling" && child.name != "Stage right wall") ||
                child.name == "Revealed USC ribbons" || child.name == "Trojan whitebox completion marker" || child.name == "UCLA stage puzzles")
                UnityEngine.Object.DestroyImmediate(child.gameObject);
        Stage(room);
        EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
        Debug.Log("UCLA STAGE UPDATED: twin Bubble routes, four-hit Ball sign.");
    }
    static void Stage(Level03UCLARoom room)
    {
        var parent = root;
        root = new GameObject("UCLA stage puzzles").transform; root.SetParent(parent);
        Visual("USC plaque",new Vector2(10,2.3f),new Vector2(6.8f,2.4f),red,-2);
        Label("USC",new Vector2(10,2.3f),7,-1);
        var panel=Block("Liftable UCLA cover",new Vector2(10,2.3f),new Vector2(7,2.4f),blue);panel.GetComponent<SpriteRenderer>().sortingOrder=3;
        room.panel=panel.AddComponent<RatchetingCeiling>();Set(room.panel,"maximumRise",2.8f);Set(room.panel,"ballLiftStep",.7f);Set(room.panel,"liftSpeed",2.3f);Set(room.panel,"minimumBallHitInterval",.8f);
        room.panelCover=panel;var pl=Label("UCLA",new Vector2(10,2.3f),7,4);pl.transform.SetParent(panel.transform,true);
        Block("Sign storage housing",new Vector2(10,6.5f),new Vector2(7.4f,.35f),grey);
        foreach(float x in new[]{6.35f,13.65f}) Visual("Sign guide rail",new Vector2(x,3.7f),new Vector2(.07f,5.8f),grey);
        room.signTicks=new SpriteRenderer[4];
        for(int i=0;i<4;i++){
            float y=1.1f+(i+1)*.7f;
            room.signTicks[i]=Visual("Lift step "+(i+1),new Vector2(13.8f,y),new Vector2(.25f,.12f),grey).GetComponent<SpriteRenderer>();
            Visual("Rail notch "+(i+1),new Vector2(6.25f,y),new Vector2(.2f,.08f),gold);
        }
        Host("BouncyBall","Bouncy Ball",new Vector2(10,.6f)).gameObject.AddComponent<ReturnToSpawnOnLeave>();
        Bubble(new Vector2(4,.6f));Bubble(new Vector2(15.5f,.6f));
        // A visible canopy asks Bubble to move sideways, rise, then return above it.
        Block("Left Bubble canopy",new Vector2(4,3),new Vector2(2.6f,.25f),grey);
        Block("Right Bubble canopy",new Vector2(17.7f,3),new Vector2(2.6f,.25f),grey);
        room.leftButton=Button("Left ribbon button",new Vector2(4,6.5f),out room.leftButtonLight);
        room.highButton=Button("Right ribbon button",new Vector2(17.7f,6.5f),out room.buttonLight);
        room.leftChargeBar=Visual("Left ceiling press progress",new Vector2(4,6.28f),new Vector2(.01f,.07f),Color.green,6).transform;
        room.rightChargeBar=Visual("Right ceiling press progress",new Vector2(17.7f,6.28f),new Vector2(.01f,.07f),Color.green,6).transform;
        room.leftCover=Cover("Left UCLA ribbon cover",1.1f,false,room.player);
        room.spikeAssembly=Cover("Right UCLA spikes",20.5f,true,room.player);
        room.leftRibbons=Ribbons("Left USC ribbons",1.1f);
        room.ribbons=Ribbons("Right USC ribbons",20.5f);
        foreach(var pair in new[]{new Vector2(4,1.1f),new Vector2(17.7f,20.5f)})
            Line("Local ribbon linkage",new[]{new Vector3(pair.x,6.5f,0),new Vector3(pair.x,6.65f,0),new Vector3(pair.y,6.65f,0),new Vector3(pair.y,5.5f,0)},gold,.035f);
        room.trojan=new GameObject("Trojan whitebox completion marker");room.trojan.transform.SetParent(root);
        var finalStar=Visual("Final star",new Vector2(10,4.7f),Vector2.one,gold);finalStar.AddComponent<StarVisual>();finalStar.transform.SetParent(room.trojan.transform,true);
        var helm=Visual("Helmet placeholder",new Vector2(10,5.15f),new Vector2(.9f,.25f),gold);helm.transform.SetParent(room.trojan.transform,true);
        var crest=Visual("Crest placeholder",new Vector2(10,5.4f),new Vector2(.55f,.3f),red);crest.transform.SetParent(room.trojan.transform,true);room.trojan.SetActive(false);
        room.status=Label("",new Vector2(10,5.95f),3.6f);
        Label("A / D  move    SPACE  Star jump    Q  pop Bubble    R  retry room    Shift + R  restart",new Vector2(11,-.9f),2.5f);
        root=parent;
    }
    static Collider2D Button(string name,Vector2 pos,out SpriteRenderer light)
    {
        var g=Block(name,pos,new Vector2(1,.3f),gold);var c=g.GetComponent<Collider2D>();c.isTrigger=true;light=g.GetComponent<SpriteRenderer>();return c;
    }
    static GameObject Cover(string name,float x,bool spikes,PlayerPossessionController player)
    {
        var g=new GameObject(name);g.transform.SetParent(root);g.transform.position=new Vector3(x,2,0);
        var strip=Visual("UCLA side cover",new Vector2(x,3),new Vector2(.8f,4.8f),blue);strip.transform.SetParent(g.transform,true);
        var text=Label("UCLA",new Vector2(x,5.7f),2.8f);text.transform.SetParent(g.transform,true);
        if(spikes)for(int i=0;i<5;i++){var spike=Block("Spike",new Vector2(x-.5f,1+i*.85f),new Vector2(.45f,.45f),blue);spike.transform.rotation=Quaternion.Euler(0,0,45);Set(spike.AddComponent<SpikeHazard>(),"playerController",player);spike.transform.SetParent(g.transform,true);}
        return g;
    }
    static GameObject Ribbons(string name,float x)
    {
        var g=new GameObject(name);g.transform.SetParent(root);
        for(int i=0;i<3;i++){var v=Visual("Ribbon",new Vector2(x-.3f+i*.3f,3),new Vector2(.23f,4.8f),i%2==0?red:gold);v.transform.SetParent(g.transform,true);}g.SetActive(false);return g;
    }
    static void Bubble(Vector2 p){var b=Host("Level01WaterBubble","Renewable Bubble",p);var r=b.gameObject.AddComponent<BubbleRespawnOnPop>();Set(r,"bubblePrefab",AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Form/Level01WaterBubble.prefab"));}
    static PossessableBody Host(string prefab,string name,Vector2 p){var asset=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Form/"+prefab+".prefab");if(!asset)throw new Exception("Missing prefab "+prefab);var g=(GameObject)PrefabUtility.InstantiatePrefab(asset);g.name=name;g.transform.position=p;return g.GetComponent<PossessableBody>();}
    static GameObject Visual(string name,Vector2 p,Vector2 size,Color color,int order=0){var g=new GameObject(name,typeof(SpriteRenderer));g.transform.SetParent(root);g.transform.position=p;g.transform.localScale=new Vector3(size.x,size.y,1);var s=g.GetComponent<SpriteRenderer>();s.sprite=sprite;s.sharedMaterial=material;s.color=color;s.sortingOrder=order;return g;}
    static GameObject Block(string n,Vector2 p,Vector2 s,Color c){var g=Visual(n,p,s,c);g.AddComponent<BoxCollider2D>();return g;}
    static TMP_Text Label(string text,Vector2 p,float size,int order=5){var t=new GameObject("Label "+text,typeof(TextMeshPro)).GetComponent<TextMeshPro>();t.transform.SetParent(root);t.transform.position=new Vector3(p.x,p.y,-1);t.text=text;t.fontSize=size;t.alignment=TextAlignmentOptions.Center;t.rectTransform.sizeDelta=new Vector2(22,1);t.GetComponent<MeshRenderer>().sortingOrder=order;return t;}
    static LineRenderer Line(string n,Vector3[] pts,Color c,float width){var l=new GameObject(n,typeof(LineRenderer)).GetComponent<LineRenderer>();l.transform.SetParent(root);l.sharedMaterial=material;l.positionCount=pts.Length;l.SetPositions(pts);l.startColor=l.endColor=c;l.startWidth=l.endWidth=width;l.sortingOrder=-1;return l;}
    static void Set(UnityEngine.Object o,string n,UnityEngine.Object v){var s=new SerializedObject(o);s.FindProperty(n).objectReferenceValue=v;s.ApplyModifiedPropertiesWithoutUndo();}
    static void Set(UnityEngine.Object o,string n,bool v){var s=new SerializedObject(o);s.FindProperty(n).boolValue=v;s.ApplyModifiedPropertiesWithoutUndo();}
    static void Set(UnityEngine.Object o,string n,float v){var s=new SerializedObject(o);s.FindProperty(n).floatValue=v;s.ApplyModifiedPropertiesWithoutUndo();}
}
