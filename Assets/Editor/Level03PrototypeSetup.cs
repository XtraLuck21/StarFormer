using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class Level03PrototypeSetup
{
    static Sprite sprite; static Material material; static Transform root; static Camera camera;
    static Color grey = new Color(.38f,.43f,.5f), cyan = new Color(.2f,.8f,.9f), gold = new Color(1,.7f,.2f);
    [MenuItem("StarFormer/Level03/Create Carrier and Fire Rope Whiteboxes")]
    public static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play Mode first.");
        foreach (string n in new[]{"Level03-carrier","Level03-fire-rope"})
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/"+n+".unity") != null) throw new InvalidOperationException(n+" already exists; refusing to overwrite.");
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        EditorSceneManager.OpenScene("Assets/Scenes/WaterPlayground.unity");
        var source = GameObject.Find("PoolBottom").GetComponent<SpriteRenderer>(); sprite=source.sprite; material=source.sharedMaterial;
        Carrier(); Fire(); AssetDatabase.SaveAssets(); Debug.Log("TWO LEVEL03 PROTOTYPES CREATED");
    }
    static PlayerPossessionController Start(string name, Vector2 start)
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        root=new GameObject(name).transform;
        camera=new GameObject("Main Camera",typeof(Camera),typeof(AudioListener)).GetComponent<Camera>(); camera.tag="MainCamera"; camera.orthographic=true; camera.orthographicSize=7.8f; camera.transform.position=new Vector3(1,3,-10); camera.clearFlags=CameraClearFlags.SolidColor; camera.backgroundColor=new Color(.08f,.11f,.16f);
        var star=Host("StarPlayer","Star",start);
        var p=new GameObject("Player Controller").AddComponent<PlayerPossessionController>(); Set(p,"initialBody",star); Set(p,"useHeightLimit",true); Set(p,"minimumHeight",-4f); Set(p,"maximumHeight",15f); Set(p,"enableBouncyBallCheckpoints",false); Set(p,"quickRespawn",true);
        Label(name,new Vector2(1,8.1f),3.5f);
        return p;
    }
    static void Carrier()
    {
        var p=Start("Level03-carrier",new Vector2(-6,.7f));
        Block("Floor",new Vector2(1,-.4f),new Vector2(24,.8f),grey);
        Block("Left wall",new Vector2(-11,3),new Vector2(.4f,7),grey,2); Block("Right wall",new Vector2(13,3),new Vector2(.4f,7),grey,2);
        Host("BoxBody","Box",new Vector2(-4,.55f));
        var spider=Host("Spider","Reusable Spider",new Vector2(-8,.6f)); spider.gameObject.AddComponent<ReturnToSpawnOnLeave>();
        var cart=new GameObject("Carrier - horizontal rail"); cart.transform.position=new Vector3(-1,0,0); cart.transform.SetParent(root);
        var rb=cart.AddComponent<Rigidbody2D>(); rb.mass=2; rb.gravityScale=0; rb.constraints=RigidbodyConstraints2D.FreezePositionY|RigidbodyConstraints2D.FreezeRotation; rb.linearDamping=4; rb.collisionDetectionMode=CollisionDetectionMode2D.Continuous;
        var stem=Block("Climbable carrier tower",new Vector2(-1,1.7f),new Vector2(.8f,3.4f),cyan); stem.transform.SetParent(cart.transform,true);
        var deck=Block("Carrier crown",new Vector2(-1,3.35f),new Vector2(2,.25f),cyan); deck.transform.SetParent(cart.transform,true);
        foreach(float x in new[]{-1.6f,-.4f}) { var w=Visual("Wheel",new Vector2(x,.22f),new Vector2(.45f,.4f),grey); w.transform.SetParent(cart.transform,true); }
        Visual("Rail",new Vector2(3.6f,.08f),new Vector2(11.5f,.08f),new Color(.2f,.3f,.4f));
        foreach(float x in new[]{2f,8.2f}) Visual("Dock marker",new Vector2(x,.13f),new Vector2(1.4f,.1f),gold);
        Block("First overhead island",new Vector2(4.3f,5),new Vector2(1.6f,.4f),grey);
        Block("Exit island",new Vector2(10.5f,5),new Vector2(2.3f,.4f),grey);
        var exit=Sensor("Exit",new Vector2(10.8f,5.8f),new Vector2(.6f,1.2f),cyan);
        var r=root.gameObject.AddComponent<Level03CarrierRoom>(); r.player=p;r.carrier=rb;r.exitSensor=exit.GetComponent<Collider2D>();r.exitLight=exit.GetComponent<SpriteRenderer>();r.roomCamera=camera;r.status=Label("",new Vector2(10.5f,7),3);
        Label("A / D: move     Mouse drag: Spider silk     J / K: Box size     R: restart",new Vector2(1,-1.1f),2.5f);
        AddCarrierBypass();
        Save("Level03-carrier");
    }
    // The overhead lane clears a fully enlarged Box while staying within silk range of the floor.
    static void AddCarrierBypass()
    {
        Block("Spider bypass climb pier",new Vector2(-9.4f,1.8f),new Vector2(.6f,3.6f),grey);
        Block("Spider overhead bypass",new Vector2(-6f,3.6f),new Vector2(7.4f,.3f),grey);
    }

    [MenuItem("StarFormer/Level03/Update Carrier - Free Route")]
    public static void UpdateCarrierFreeRoute()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play Mode first.");
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/Level03-carrier.unity");
        var room = UnityEngine.Object.FindFirstObjectByType<Level03CarrierRoom>();
        if (room == null) throw new InvalidOperationException("Carrier room component is missing.");
        root = room.transform;
        var source = GameObject.Find("Floor").GetComponent<SpriteRenderer>();
        sprite = source.sprite; material = source.sharedMaterial;
        foreach (string name in new[] { "Rail release", "Visible retracting rail stop", "Mechanical linkage", "Spider bypass climb pier", "Spider overhead bypass" })
        {
            var obj = GameObject.Find(name);
            if (obj != null) UnityEngine.Object.DestroyImmediate(obj);
        }
        AddCarrierBypass();
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("CARRIER FREE ROUTE UPDATED: overhead Box bypass; no release switch or intermediate stop.");
    }

    static void Fire()
    {
        var p=Start("Level03-fire-rope",new Vector2(-9,.7f));
        Block("Left bank",new Vector2(-5,-.5f),new Vector2(10,1),grey); Block("Right bank",new Vector2(9.5f,-.5f),new Vector2(7,1),grey);
        Block("Left wall",new Vector2(-10.2f,3),new Vector2(.4f,7),grey,2);Block("Right wall",new Vector2(13,3),new Vector2(.4f,7),grey,2);
        var fan=Host("FanBody","Fan",new Vector2(-6,.65f)).GetComponent<FanBlower>(); Set(fan,"maxRange",4f); Set(fan,"airflowWidth",1.6f);
        var hearth=Visual("Hearth flame source",new Vector2(-3,.65f),new Vector2(.3f,.3f),gold);
        Visual("Hearth base",new Vector2(-3,.2f),new Vector2(1.1f,.4f),grey);
        var hinge=new GameObject("Drawbridge hinge").transform;hinge.SetParent(root);hinge.position=Vector3.zero;
        var bridge=Block("Drawbridge",new Vector2(3,-.12f),new Vector2(6,.24f),new Color(.65f,.48f,.27f));bridge.transform.SetParent(hinge,true);hinge.rotation=Quaternion.Euler(0,0,78);
        var ropeTarget=Visual("Burnable rope end",new Vector2(-.1f,.8f),new Vector2(.16f,.8f),gold).GetComponent<SpriteRenderer>();
        var rope=Line("Load bearing rope",new[]{hinge.TransformPoint(new Vector3(5.8f,0,0)),new Vector3(0,6.4f,0),ropeTarget.transform.position},gold,.07f,2);
        Visual("Pulley",new Vector2(0,6.4f),new Vector2(.35f,.35f),grey);
        var flame=Line("Flame - wind visibly bends it",new[]{new Vector3(-3,.65f,0),new Vector3(-3,1.3f,0),new Vector3(-3,2.1f,0)},new Color(1,.35f,.06f),.35f,5); flame.endWidth=.08f;
        Visual("Bridge landing stop",new Vector2(6,-.2f),new Vector2(.45f,.4f),gold);
        var exit=Sensor("Exit",new Vector2(11,.9f),new Vector2(.7f,1.6f),cyan);
        var r=root.gameObject.AddComponent<Level03FireRopeRoom>();r.player=p;r.fan=fan;r.hearth=hearth.transform;r.bridge=hinge;r.flame=flame;r.rope=rope;r.ropeTarget=ropeTarget;r.exitSensor=exit.GetComponent<Collider2D>();r.exitLight=exit.GetComponent<SpriteRenderer>();r.roomCamera=camera;r.status=Label("",new Vector2(11,2.5f),3);
        Label("A / D: move     F: wind on / off     Q: leave Fan     SPACE: Star jump     R: restart",new Vector2(1,-1.25f),2.5f);
        Save("Level03-fire-rope");
    }
    static void Save(string name) { var path="Assets/Scenes/"+name+".unity";EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(),path); var scenes=EditorBuildSettings.scenes.ToList();if(!scenes.Any(s=>s.path==path))scenes.Add(new EditorBuildSettingsScene(path,true));EditorBuildSettings.scenes=scenes.ToArray(); }
    static GameObject Visual(string name,Vector2 pos,Vector2 size,Color c) { var g=new GameObject(name,typeof(SpriteRenderer));g.transform.SetParent(root);g.transform.position=pos;g.transform.localScale=new Vector3(size.x,size.y,1);var sr=g.GetComponent<SpriteRenderer>();sr.sprite=sprite;sr.sharedMaterial=material;sr.color=c;return g; }
    static GameObject Block(string name,Vector2 pos,Vector2 size,Color c,int layer=0){var g=Visual(name,pos,size,c);g.layer=layer;g.AddComponent<BoxCollider2D>().size=Vector2.one;return g;}
    static GameObject Sensor(string name,Vector2 pos,Vector2 size,Color c){var g=Block(name,pos,size,c);g.GetComponent<Collider2D>().isTrigger=true;return g;}
    static LineRenderer Line(string name,Vector3[] points,Color c,float width,int order) { var l=new GameObject(name,typeof(LineRenderer)).GetComponent<LineRenderer>();l.transform.SetParent(root);l.sharedMaterial=material;l.useWorldSpace=true;l.positionCount=points.Length;l.SetPositions(points);l.startColor=l.endColor=c;l.startWidth=l.endWidth=width;l.sortingOrder=order;return l; }
    static PossessableBody Host(string prefab,string name,Vector2 pos){var g=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Form/"+prefab+".prefab"));g.name=name;g.transform.position=pos;return g.GetComponent<PossessableBody>();}
    static TMP_Text Label(string content,Vector2 pos,float size){var t=new GameObject("Label",typeof(TextMeshPro)).GetComponent<TextMeshPro>();t.transform.SetParent(root);t.transform.position=new Vector3(pos.x,pos.y,-1);t.text=content;t.fontSize=size;t.alignment=TextAlignmentOptions.Center;t.rectTransform.sizeDelta=new Vector2(24,1);return t;}
    static void Set(UnityEngine.Object obj,string name,UnityEngine.Object value){var so=new SerializedObject(obj);so.FindProperty(name).objectReferenceValue=value;so.ApplyModifiedPropertiesWithoutUndo();}
    static void Set(UnityEngine.Object obj,string name,bool value){var so=new SerializedObject(obj);so.FindProperty(name).boolValue=value;so.ApplyModifiedPropertiesWithoutUndo();}
    static void Set(UnityEngine.Object obj,string name,float value){var so=new SerializedObject(obj);so.FindProperty(name).floatValue=value;so.ApplyModifiedPropertiesWithoutUndo();}
}
