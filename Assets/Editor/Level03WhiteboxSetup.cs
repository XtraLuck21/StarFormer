using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class Level03WhiteboxSetup
{
    public const string ScenePath = "Assets/Scenes/Level03-water.unity";
    static Sprite square;
    static Material material;
    static Transform root;
    static Color solid = new Color(.38f, .42f, .47f);

    [MenuItem("StarFormer/Level03/Create Whitebox Room")]
    public static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play Mode first.");
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
            throw new InvalidOperationException("Level03-water already exists. Edit the scene instead of overwriting it.");
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        EditorSceneManager.OpenScene("Assets/Scenes/WaterPlayground.unity");
        var source = GameObject.Find("PoolBottom").GetComponent<SpriteRenderer>();
        square = source.sprite; material = source.sharedMaterial;
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        root = new GameObject("Level03 - Water Room Whitebox").transform;
        var camera = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>();
        camera.tag = "MainCamera"; camera.orthographic = true; camera.orthographicSize = 8.8f;
        camera.transform.position = new Vector3(-.5f, 4.7f, -10);
        camera.backgroundColor = new Color(.10f, .13f, .18f); camera.clearFlags = CameraClearFlags.SolidColor;
        var star = Host("StarPlayer", "Star", new Vector2(.2f, 7.1f));
        var player = new GameObject("Player Controller").AddComponent<PlayerPossessionController>();
        Set(player, "initialBody", star); Set(player, "useHeightLimit", true);
        Set(player, "minimumHeight", -3f); Set(player, "maximumHeight", 15f);
        Set(player, "enableBouncyBallCheckpoints", false); Set(player, "quickRespawn", true);
        var box = Host("BoxBody", "Box 1 - inlet plug", new Vector2(2.2f, 4.55f));
        var ball = Host("BouncyBall", "Ball - right basin", new Vector2(5f, 4.85f));
        Set(ball.GetComponent<BouncyBallAbility>(), "defaultBounceHeight", 3.2f);
        Set(ball.GetComponent<BouncyBallAbility>(), "defaultSecondsToApex", .8f);
        // Generic whitebox geometry, authored in world units.
        Block("Floor", new Vector2(-.5f, -.3f), new Vector2(28, .6f));
        Block("Left boundary", new Vector2(-14.2f, 5), new Vector2(.4f, 10.6f));
        Block("Right boundary", new Vector2(12.2f, 5), new Vector2(.4f, 10.6f));
        Block("Ceiling", new Vector2(-1f, 10.2f), new Vector2(26.8f, .4f));
        Block("Shared hub", new Vector2(0, 2), new Vector2(8, 4));
        Block("Service tunnel - 0.65 clearance", new Vector2(0, 5.575f), new Vector2(2, 1.85f));
        Block("Socket backstop", new Vector2(-3.45f, 5.15f), new Vector2(.3f, 2.3f));
        Block("Left underwater baffle", new Vector2(-7.5f, 5.75f), new Vector2(.4f, 8.5f));
        // Untouched bubbles already stay in place. No shelf under this one:
        // it would obstruct both the dive and the return ascent.
        Block("Ball launch shelf", new Vector2(5f, 3.85f), new Vector2(1.3f, .3f));
        var roof = Block("B - strike underside", new Vector2(9.5f, 3.2f), new Vector2(3, .35f));
        Block("Exit landing", new Vector2(-12.6f, 2f), new Vector2(2.8f, 4));
        var gate = Block("A + B exit gate", new Vector2(-11.15f, 5), new Vector2(.3f, 10));
        gate.GetComponent<SpriteRenderer>().color = new Color(.9f, .3f, .35f);
        var left = Water("Left basin", -7.5f, 7, 1.2f);
        var right = Water("Right basin", 8, 8, 4.4f);
        Bubble("Socket handoff Bubble", new Vector2(-2.2f, 6.15f));
        Bubble("Left inlet Bubble", new Vector2(-4.65f, 1.35f));
        Bubble("Right recovery Bubble", new Vector2(11.4f, .65f));
        var a = Marker("A - Bubble switch", new Vector2(-9.4f, .75f), new Vector2(.65f, .65f), Color.cyan);
        var b = Marker("B - Ball target", new Vector2(9.5f, 2.98f), new Vector2(.65f, .15f), new Color(.8f, .5f, 1));
        var inlet = Marker("Right inlet socket", new Vector2(-2.2f, 4.12f), new Vector2(1.7f, .2f), Color.yellow);
        var exit = Marker("Exit flag", new Vector2(-12.6f, 4.8f), new Vector2(.6f, 1.5f), Color.green);
        var room = root.gameObject.AddComponent<Level03WaterRoom>();
        room.player = player; room.plugBox = box; room.ball = ball.GetComponent<BouncyBallAbility>();
        room.leftWater = left.transform; room.rightWater = right.transform;
        room.leftTask = a.GetComponent<BoxCollider2D>(); room.ballRoof = roof.GetComponent<BoxCollider2D>();
        room.exitSensor = exit.GetComponent<BoxCollider2D>(); room.exitGate = gate;
        room.inletLight = inlet.GetComponent<SpriteRenderer>(); room.leftLight = a.GetComponent<SpriteRenderer>();
        room.rightLight = b.GetComponent<SpriteRenderer>(); room.roomCamera = camera;
        room.status = Label("Puzzle status", "LEFT --  +  RIGHT --", new Vector2(-.5f, 11.05f), new Vector2(28, .7f), 3.3f);
        Label("Controls", "A/D: move   SPACE: Star jump   J/K or mouse: Box grow/shrink   W/A/S/D: Bubble swim   Q: Bubble to Star   R: restart", new Vector2(-.5f, -1.05f), new Vector2(28, .9f), 2.7f);
        Label("Left task", "A / FILL\nBubble swims under the wall", new Vector2(-9.35f, 8.6f), new Vector2(3, 1.4f), 3f);
        Label("Right task", "B / DRAIN\nBall bounces into the roof", new Vector2(8.7f, 7.5f), new Vector2(5, 1.3f), 3f);
        Label("Socket hint", "INLET\nGrow here", new Vector2(-2.25f, 7.65f), new Vector2(2, 1f), 2.6f);
        Label("Tunnel hint", "<- SHRINK", new Vector2(1.8f, 5.6f), new Vector2(2, .7f), 2.5f);
        Label("Exit hint", "EXIT\nA + B", new Vector2(-12.6f, 6.1f), new Vector2(2.5f, 1.2f), 3f);
        Label("Recovery hint", "Bubble -> Q\nReturn above the pools", new Vector2(8.7f, 9.1f), new Vector2(5, 1f), 2.6f);
        Physics2D.SyncTransforms();
        EditorSceneManager.SaveScene(scene, ScenePath);
        var scenes = EditorBuildSettings.scenes.ToList();
        if (!scenes.Any(s => s.path == ScenePath)) scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
        AssetDatabase.SaveAssets();
        Level03SchemeASetup.Apply();
        Debug.Log("LEVEL03 WHITEBOX CREATED: scene, repeatable supplies, two water states, A/B exit and full-room restart.");
    }

    static PossessableBody Host(string prefab, string name, Vector2 position)
    {
        var obj = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Form/" + prefab + ".prefab"));
        obj.name = name; obj.transform.position = position;
        return obj.GetComponent<PossessableBody>();
    }
    static void Bubble(string name, Vector2 position)
    {
        var body = Host("Level01WaterBubble", name, position);
        var supply = body.gameObject.AddComponent<BubbleRespawnOnPop>();
        Set(supply, "bubblePrefab", AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Form/Level01WaterBubble.prefab"));
    }
    static GameObject Block(string name, Vector2 position, Vector2 size)
    {
        var obj = new GameObject(name, typeof(SpriteRenderer), typeof(BoxCollider2D));
        obj.transform.SetParent(root); obj.transform.position = position; obj.transform.localScale = new Vector3(size.x, size.y, 1);
        var sr = obj.GetComponent<SpriteRenderer>(); sr.sprite = square; sr.sharedMaterial = material; sr.color = solid;
        obj.GetComponent<BoxCollider2D>().size = Vector2.one;
        return obj;
    }
    static GameObject Marker(string name, Vector2 pos, Vector2 size, Color color)
    {
        var obj = Block(name, pos, size); obj.GetComponent<BoxCollider2D>().isTrigger = true;
        var sr = obj.GetComponent<SpriteRenderer>(); sr.color = color; sr.sortingOrder = 4; return obj;
    }
    static GameObject Water(string name, float x, float width, float height)
    {
        var obj = Marker(name, new Vector2(x, height / 2), new Vector2(width, height), new Color(.15f, .65f, .9f, .45f));
        obj.GetComponent<SpriteRenderer>().sortingOrder = -2; obj.AddComponent<WaterZone>(); return obj;
    }
    static TMP_Text Label(string name, string content, Vector2 pos, Vector2 size, float font)
    {
        var text = new GameObject(name, typeof(TextMeshPro)).GetComponent<TextMeshPro>();
        text.transform.SetParent(root); text.transform.position = new Vector3(pos.x, pos.y, -1);
        text.text = content; text.fontSize = font; text.color = Color.white;
        text.alignment = TextAlignmentOptions.Center; text.rectTransform.sizeDelta = size;
        text.GetComponent<MeshRenderer>().sortingOrder = 30; return text;
    }
    public static void Set(Object component, string property, Object value)
    { var so = new SerializedObject(component); so.FindProperty(property).objectReferenceValue = value; so.ApplyModifiedPropertiesWithoutUndo(); }
    public static void Set(Object component, string property, float value)
    { var so = new SerializedObject(component); so.FindProperty(property).floatValue = value; so.ApplyModifiedPropertiesWithoutUndo(); }
    public static void Set(Object component, string property, bool value)
    { var so = new SerializedObject(component); so.FindProperty(property).boolValue = value; so.ApplyModifiedPropertiesWithoutUndo(); }
}
