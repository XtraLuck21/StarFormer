using System;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

public static class Level03SchemeASetup
{
    static Transform root;
    static Sprite sprite;
    static Material material;
    [MenuItem("StarFormer/Level03/Apply Scheme A")]
    public static void Apply()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play Mode first.");
        if(!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene=EditorSceneManager.OpenScene(Level03WhiteboxSetup.ScenePath);
        var room=Object.FindFirstObjectByType<Level03WaterRoom>();
        if(GameObject.Find("Scheme A visual mechanisms")) throw new InvalidOperationException("Scheme A is already applied; edit existing objects.");
        var source=GameObject.Find("Floor").GetComponent<SpriteRenderer>(); sprite=source.sprite; material=source.sharedMaterial;
        root=new GameObject("Scheme A visual mechanisms").transform;
        foreach(var text in Object.FindObjectsByType<TMP_Text>(FindObjectsSortMode.None))
            if(text.name!="Controls" && text.name!="Exit hint") text.gameObject.SetActive(false);
        GameObject.Find("Exit hint").GetComponent<TMP_Text>().text="EXIT";
        GameObject.Find("Controls").transform.position=new Vector3(-.5f,-2.35f,-1);
        room.status=null;
        MoveRecoveryBubble();
        // Remove the floor-pad metaphor; orange outline is the actual pipe mouth.
        room.inletLight.gameObject.SetActive(false);
        Rect("Pipe aperture rim",new Vector2(-2.2f,4.8f),new Vector2(1.65f,1.65f),new Color(1,.65f,.15f),-3);
        var mouth=Rect("Pipe aperture - must be covered",new Vector2(-2.2f,4.8f),new Vector2(1.45f,1.45f),new Color(.08f,.15f,.23f),-3);
        room.pipeMouth=mouth.AddComponent<BoxCollider2D>(); room.pipeMouth.size=Vector2.one; room.pipeMouth.isTrigger=true;
        room.inletLight=mouth.GetComponent<SpriteRenderer>();
        // Tiny flow streaks in the opening remain visible around an undersized box.
        room.sourcePipe=Pipe("Source to socket",new Color(.12f,.75f,1),.14f,new Vector2(-2.2f,9),new Vector2(-2.2f,6.8f),new Vector2(-3.1f,6.8f),new Vector2(-3.1f,4.8f),new Vector2(-2.2f,4.8f));
        room.leftPipe=Pipe("Overflow to left basin",Color.gray,.15f,new Vector2(-3.1f,6.8f),new Vector2(-5.6f,6.8f),new Vector2(-5.6f,5.1f));
        room.rightPipe=Pipe("Socket to right basin",Color.cyan,.15f,new Vector2(-2.2f,4.8f),new Vector2(-2.2f,3.4f),new Vector2(6.4f,3.4f),new Vector2(6.4f,4.7f),new Vector2(6.4f,4.4f));
        room.drainPipe=Pipe("Right drain to catch tank",Color.cyan,.15f,new Vector2(10.7f,.05f),new Vector2(10.7f,-.7f),new Vector2(9,-.7f),new Vector2(9,-1.4f));
        Rect("Header tank",new Vector2(-2.2f,9),new Vector2(2,1),new Color(.35f,.4f,.45f),0);
        Rect("Header water",new Vector2(-2.2f,8.95f),new Vector2(1.8f,.7f),Color.cyan,1);
        Rect("Catch tank outline",new Vector2(9,-1.3f),new Vector2(3.25f,1),new Color(.35f,.4f,.45f),0);
        room.catchWater=Rect("Collected drainage",new Vector2(9,-1.65f),new Vector2(3,.1f),Color.cyan,1).transform;
        room.leftTask.transform.position=new Vector3(-9.4f,2.9f,0);
        room.leftTask.transform.localScale=new Vector3(.65f,.65f,1);
        room.leftTask.GetComponent<SpriteRenderer>().enabled=false;
        room.leftHandle=Rect("Underwater handle",new Vector2(-9.4f,2.9f),new Vector2(.18f,.8f),new Color(.6f,.95f,.6f),5).transform;
        room.leftLight=room.leftHandle.GetComponent<SpriteRenderer>();
        Pipe("Handle mounting",Color.gray,.06f,new Vector2(-9.4f,3.25f),new Vector2(-9.4f,3.7f),new Vector2(-10.6f,3.7f));
        room.rightLight.gameObject.SetActive(false);
        room.rightPaddle=Rect("Underside paddle",new Vector2(9.5f,2.87f),new Vector2(2.7f,.2f),new Color(.8f,.5f,1),5).transform;
        room.rightLight=room.rightPaddle.GetComponent<SpriteRenderer>();
        room.rightTask=room.rightPaddle.gameObject.AddComponent<BoxCollider2D>(); room.rightTask.size=Vector2.one; room.rightTask.isTrigger=true;
        Pipe("Paddle left hinge",Color.gray,.07f,new Vector2(8.4f,3.02f),new Vector2(8.4f,2.87f));
        Pipe("Paddle right hinge",Color.gray,.07f,new Vector2(10.6f,3.02f),new Vector2(10.6f,2.87f));
        room.leftBolt=Rect("Left mechanism bolt",new Vector2(-11.2f,6.2f),new Vector2(1.1f,.22f),new Color(.6f,.95f,.6f),6).transform;
        room.rightBolt=Rect("Right mechanism bolt",new Vector2(-11.2f,7.2f),new Vector2(1.1f,.22f),new Color(.8f,.5f,1),6).transform;
        room.leftLink=Pipe("Left handle linkage",Color.green,.08f,new Vector2(-9.4f,2.9f),new Vector2(-10.6f,2.9f),new Vector2(-10.6f,6.2f),new Vector2(-11.2f,6.2f));
        room.rightLink=Pipe("Right paddle linkage",Color.magenta,.08f,new Vector2(9.5f,3.05f),new Vector2(10.2f,3.8f),new Vector2(10.2f,9.4f),new Vector2(-10.4f,9.4f),new Vector2(-10.4f,7.2f),new Vector2(-11.2f,7.2f));
        room.flowDots=new Transform[12];
        for(int i=0;i<12;i++) room.flowDots[i]=Rect("Flow droplet "+i,Vector2.zero,new Vector2(.16f,.16f),Color.white,7).transform;
        room.roomCamera.transform.position=new Vector3(-.5f,4.3f,-10);
        EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
        Debug.Log("SCHEME A APPLIED: aperture seal, visible water routing, generic contact mechanisms, two linked bolts, no instruction labels.");
    }
    public static void TuneRecovery()
    {
        var scene=EditorSceneManager.OpenScene(Level03WhiteboxSetup.ScenePath);
        MoveRecoveryBubble(); EditorSceneManager.SaveScene(scene);
    }
    static void MoveRecoveryBubble()
    {
        var bubble=GameObject.Find("Right recovery Bubble").transform;
        bubble.position=new Vector3(11.4f,1.8f,0);
        PrefabUtility.RecordPrefabInstancePropertyModifications(bubble);
    }
    static GameObject Rect(string name,Vector2 pos,Vector2 size,Color color,int order)
    {
        var go=new GameObject(name,typeof(SpriteRenderer)); go.transform.SetParent(root); go.transform.position=pos; go.transform.localScale=new Vector3(size.x,size.y,1);
        var sr=go.GetComponent<SpriteRenderer>(); sr.sprite=sprite; sr.sharedMaterial=material; sr.color=color; sr.sortingOrder=order; return go;
    }
    static LineRenderer Pipe(string name,Color color,float width,params Vector2[] points)
    {
        var line=new GameObject(name,typeof(LineRenderer)).GetComponent<LineRenderer>(); line.transform.SetParent(root);
        line.sharedMaterial=material; line.useWorldSpace=true; line.startWidth=line.endWidth=width; line.startColor=line.endColor=color; line.sortingOrder=2;
        line.positionCount=points.Length; for(int i=0;i<points.Length;i++) line.SetPosition(i,new Vector3(points[i].x,points[i].y,0));
        return line;
    }
}
