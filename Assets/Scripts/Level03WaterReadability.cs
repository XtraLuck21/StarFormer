using TMPro;
using UnityEngine;

/// <summary>Presentation only: no colliders, possession rules or task prerequisites.</summary>
[RequireComponent(typeof(Level03WaterRoom))]
public sealed class Level03WaterReadability : MonoBehaviour
{
    [SerializeField] Shader waterSurfaceShader;
    [SerializeField] Shader waterPipeShader;
    Level03WaterRoom room;
    TMP_Text objective, rightLock, rightTask;
    Material material;
    Transform visuals;
    void Start()
    {
        room = GetComponent<Level03WaterRoom>();
        material = room.sourcePipe.sharedMaterial;
        visuals = new GameObject("Water readability visuals").transform;
        visuals.SetParent(transform, false);
        // Bright upper lips belong exclusively to actual solid surfaces.
        foreach (var box in FindObjectsByType<BoxCollider2D>(FindObjectsSortMode.None))
        {
            if (box.isTrigger || box.attachedRigidbody != null || !box.enabled) continue;
            Bounds b = box.bounds;
            if (b.size.x < 1 || b.size.y > b.size.x * 2) continue;
            Line("Solid top edge", new[]{new Vector3(b.min.x,b.max.y),new Vector3(b.max.x,b.max.y)}, .045f, new Color(.82f,.86f,.88f), 3);
        }
        Dotted(room.rightLink);
        var exitHint = GameObject.Find("Exit hint");
        if (exitHint != null) exitHint.transform.position = new Vector3(-12.6f,5.3f,-1);
        objective = Text("Release both locks",new Vector2(-.5f,10.95f),new Vector2(24,.8f),4);
        rightLock = Text("C",new Vector2(-12.6f,7.2f),new Vector2(2.7f,.7f),2.8f);
        rightTask = Text("C",new Vector2(9.5f,2f),new Vector2(2,.7f),3.5f);
        Ring(new Vector3(9.5f,2f),.4f,true,Color.white,5);
        Ring(new Vector3(-12.6f,7.2f),.65f,true,new Color(.5f,.6f,.65f),4);
        gameObject.AddComponent<Level03WaterVisualSample>().Initialize(room,waterSurfaceShader,waterPipeShader);
    }
    void LateUpdate()
    {
        if (room == null || objective == null) return;
        int count = (room.LeftComplete ? 1 : 0) + (room.RightComplete ? 1 : 0);
        objective.text = count == 2 ? "Both locks released / EXIT OPEN" : "Release both locks / " + count + " of 2";
        rightLock.text = room.RightComplete ? "C +" : "C";
        rightTask.text = room.RightComplete ? "C +" : "C";
    }
    void Dotted(LineRenderer original)
    {
        original.enabled = false;
        for(int i=1;i<original.positionCount;i++)
        {
            Vector3 a=original.GetPosition(i-1),b=original.GetPosition(i);
            float length=Vector3.Distance(a,b);
            for(float d=0;d<length;d+=.28f)
                Line("Background signal link",new[]{Vector3.Lerp(a,b,d/length),Vector3.Lerp(a,b,Mathf.Min(d+.09f,length)/length)},.035f,new Color(.29f,.34f,.38f),-3);
        }
    }
    void Ring(Vector3 center,float radius,bool diamond,Color color,int order)
    {
        int n=diamond?4:24; var points=new Vector3[n+1];
        for(int i=0;i<=n;i++){float angle=2*Mathf.PI*i/n;points[i]=center+new Vector3(Mathf.Cos(angle),Mathf.Sin(angle))*radius;}
        Line(diamond?"Diamond task marker":"Round task marker",points,.035f,color,order);
    }
    void Line(string name,Vector3[] points,float width,Color color,int order)
    {
        var l=new GameObject(name,typeof(LineRenderer)).GetComponent<LineRenderer>();l.transform.SetParent(visuals);
        l.sharedMaterial=material;l.useWorldSpace=true;l.positionCount=points.Length;l.SetPositions(points);
        l.startWidth=l.endWidth=width;l.startColor=l.endColor=color;l.sortingOrder=order;
    }
    TMP_Text Text(string content,Vector2 position,Vector2 size,float fontSize)
    {
        var t=new GameObject(content,typeof(TextMeshPro)).GetComponent<TextMeshPro>();t.transform.SetParent(visuals);
        t.transform.position=new Vector3(position.x,position.y,-1);t.text=content;t.fontSize=fontSize;
        t.alignment=TextAlignmentOptions.Center;t.rectTransform.sizeDelta=size;t.GetComponent<MeshRenderer>().sortingOrder=8;return t;
    }
}
