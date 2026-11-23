using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class Level03CarrierSinglePushSetup
{
    static Sprite sprite;
    static Material material;
    static readonly Color Steel = new Color(.40f,.52f,.59f);
    static readonly Color Gold = new Color(1f,.73f,.28f);
    [MenuItem("StarFormer/Level03/Apply Carrier Single Push")]
    public static void Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/Level03-carrier.unity");
        var room = Object.FindFirstObjectByType<Level03CarrierRoom>();
        var floor = GameObject.Find("Floor").GetComponent<SpriteRenderer>();
        sprite = floor.sprite; material = floor.sharedMaterial;
        foreach (var t in room.GetComponentsInChildren<Transform>().ToArray())
            if (t != null && (t.name == "Dock marker" || t.name == "Wheel" || t.name == "Cart readability")) Object.DestroyImmediate(t.gameObject);
        var existing = room.GetComponent<Level03CarrierReadability>();
        if (existing != null) Object.DestroyImmediate(existing);
        var visual = new GameObject("Cart readability").transform; visual.SetParent(room.transform, false);
        var moving = new GameObject("Cart readability").transform; moving.SetParent(room.carrier.transform, false);
        GameObject.Find("Climbable carrier tower").GetComponent<SpriteRenderer>().color = Steel;
        GameObject.Find("Carrier crown").GetComponent<SpriteRenderer>().color = Gold;
        // All additions are decorative. The original tower/deck colliders remain the climbable route.
        Rect(moving,"Axle",new Vector2(0,.32f),new Vector2(1.5f,.12f),Steel);
        var wheels = new Transform[2];
        for (int i=0;i<2;i++)
        {
            var wheel = new GameObject("Rolling wheel").transform; wheel.SetParent(moving,false);
            wheel.localPosition=new Vector3(i==0?-.62f:.62f,.32f,0); wheels[i]=wheel;
            var points=new Vector3[32];
            for(int n=0;n<32;n++){float a=n*Mathf.PI*2/32;points[n]=new Vector3(Mathf.Cos(a)*.3f,Mathf.Sin(a)*.3f,0);}
            Line(wheel,"Round tire",points,Steel,.12f,true);
            Line(wheel,"Spoke",new[]{new Vector3(-.24f,0),new Vector3(.24f,0)},Gold,.055f);
            Line(wheel,"Spoke",new[]{new Vector3(0,-.24f),new Vector3(0,.24f)},Gold,.055f);
        }
        for(int i=0;i<5;i++) Rect(moving,"Climbing band",new Vector2(0,.9f+i*.46f),new Vector2(.7f,.07f),new Color(.7f,.79f,.81f));
        Rect(moving,"Deck edge",new Vector2(0,3.48f),new Vector2(2,.045f),Color.white);
        Line(moving,"Push arrow",new[]{new Vector3(-.26f,.65f),new Vector3(.26f,.65f),new Vector3(.10f,.80f),new Vector3(.26f,.65f),new Vector3(.10f,.50f)},Gold,.06f);
        Line(visual,"Single parking bay",new[]{new Vector3(6.3f,.3f),new Vector3(6.3f,.14f),new Vector3(9.1f,.14f),new Vector3(9.1f,.3f)},Gold,.07f);
        var bay=Label(visual,"Cart bay label","CART BAY",new Vector2(7.7f,-.65f),2f,new Vector2(3,.5f));
        TMP_Text objective=null;
        foreach(var text in room.GetComponentsInChildren<TMP_Text>())
        {
            if(text.text=="Level03-carrier") { objective=text; text.text="Move the cart beneath the gap"; }
            if(text.text.StartsWith("A / D:")) text.transform.position = new Vector3(1,-1.35f,-1);
        }
        if(objective==null) objective=Label(visual,"Carrier objective","Move the cart beneath the gap",new Vector2(1,8.1f),3.5f,new Vector2(24,1));
        var feedback=room.gameObject.AddComponent<Level03CarrierReadability>();
        feedback.room=room;feedback.wheels=wheels;feedback.objective=objective;feedback.bayLabel=bay;
        EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
        Debug.Log("Carrier single-push presentation applied; collision layout and abilities preserved.");
    }
    static void Rect(Transform parent,string name,Vector2 pos,Vector2 size,Color color)
    {
        var s=new GameObject(name,typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();s.transform.SetParent(parent,false);
        s.transform.localPosition=pos;s.transform.localScale=new Vector3(size.x,size.y,1);s.sprite=sprite;s.sharedMaterial=material;s.color=color;s.sortingOrder=2;
    }
    static void Line(Transform parent,string name,Vector3[] points,Color color,float width,bool loop=false)
    {
        var l=new GameObject(name,typeof(LineRenderer)).GetComponent<LineRenderer>();l.transform.SetParent(parent,false);
        l.useWorldSpace=false;l.sharedMaterial=material;l.positionCount=points.Length;l.SetPositions(points);l.loop=loop;
        l.startColor=l.endColor=color;l.startWidth=l.endWidth=width;l.sortingOrder=3;l.numCornerVertices=2;l.numCapVertices=2;
    }
    static TMP_Text Label(Transform parent,string name,string value,Vector2 pos,float size,Vector2 bounds)
    {
        var t=new GameObject(name,typeof(TextMeshPro)).GetComponent<TextMeshPro>();t.transform.SetParent(parent,false);t.transform.localPosition=pos;
        t.text=value;t.fontSize=size;t.alignment=TextAlignmentOptions.Center;t.rectTransform.sizeDelta=bounds;t.GetComponent<MeshRenderer>().sortingOrder=4;return t;
    }
}
