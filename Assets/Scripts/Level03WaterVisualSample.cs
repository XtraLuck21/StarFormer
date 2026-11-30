using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>Water and round-lock presentation. Owns no colliders or gameplay state.</summary>
[DefaultExecutionOrder(100)]
public sealed class Level03WaterVisualSample : MonoBehaviour
{
    Level03WaterRoom room;
    Transform root;
    Material lineMaterial;
    Sprite square;
    readonly List<Material> ownedMaterials = new List<Material>();
    readonly List<SpriteRenderer> pools = new List<SpriteRenderer>();
    readonly List<Material> poolMaterials = new List<Material>();
    readonly List<Material> pipeMaterials = new List<Material>();
    readonly float[] phases = new float[4];
    LineRenderer pulse, stationRing, boltRing, check;
    SpriteRenderer stationPlate, boltRenderer;
    TMP_Text lockCaption;
    Vector3[] cablePoints;
    float feedbackAge = 10;
    float visualTime;
    bool subscribed;
    public int FeedbackCount { get; private set; }
    public bool PulseVisible => pulse != null && pulse.enabled;
    public float VisualTime => visualTime;
    public bool MaterialsReady => poolMaterials.Count == 4 && pipeMaterials.Count == 4;

    public void Initialize(Level03WaterRoom owner, Shader surfaceShader, Shader pipeShader, bool decorateRoundLock = true)
    {
        room = owner;
        root = new GameObject("Water and round-lock sample").transform;
        root.SetParent(transform, false);
        lineMaterial = room.sourcePipe.sharedMaterial;
        square = room.leftWater.GetComponent<SpriteRenderer>().sprite;
        Subscribe();
        if (surfaceShader == null || pipeShader == null)
        {
            Debug.LogError("Water sample shaders are not assigned on Level03WaterReadability.", this);
            return;
        }
        AddPool(room.leftWater.GetComponent<SpriteRenderer>(), surfaceShader);
        AddPool(room.rightWater.GetComponent<SpriteRenderer>(), surfaceShader);
        AddPool(room.catchWater.GetComponent<SpriteRenderer>(), surfaceShader);
        AddPool(GameObject.Find("Header water").GetComponent<SpriteRenderer>(), surfaceShader);
        var pipes = new[] { room.sourcePipe, room.leftPipe, room.rightPipe, room.drainPipe };
        foreach (var pipe in pipes)
        {
            var points = new Vector3[pipe.positionCount]; pipe.GetPositions(points);
            // The old right outlet doubles back over itself, making a spike with a thick casing.
            // Trim only that decorative terminal bend; no water zone or collision geometry changes.
            if (pipe == room.rightPipe && points.Length == 5)
            {
                points = new[] { points[0], points[1], points[2], points[4] };
                pipe.positionCount = points.Length; pipe.SetPositions(points);
            }
            // Show the recessed plumbing through the platform cutaway and over basin water.
            // Its outlined casing distinguishes it from the bright, solid platform lips.
            Line("Pipe metal casing", points, .34f, new Color(.67f,.47f,.23f), 1);
            Line("Pipe recessed channel", points, .26f, new Color(.035f,.075f,.10f), 2);
            pipe.sharedMaterial = Own(pipeShader);
            pipeMaterials.Add(pipe.sharedMaterial);
            pipe.startWidth = pipe.endWidth = .19f;
            pipe.textureMode = LineTextureMode.Tile;
            pipe.sortingOrder = 3;
            foreach (var point in points)
                Ring("Pipe joint", point, .17f, new Color(.90f,.72f,.39f), 4);
        }
        // Keep the whole plug above the plumbing without changing its internal order.
        // StarVisual rebuilds at order 10 when possessed; offsetting each renderer
        // made the box tie with (and sometimes hide) that newly enabled star.
        var plugRenderer = room.plugBox.GetComponent<SpriteRenderer>();
        var plugSorting = room.plugBox.GetComponent<UnityEngine.Rendering.SortingGroup>();
        if (plugSorting == null)
            plugSorting = room.plugBox.gameObject.AddComponent<UnityEngine.Rendering.SortingGroup>();
        plugSorting.sortingLayerID = plugRenderer.sortingLayerID;
        plugSorting.sortingOrder = plugRenderer.sortingOrder + 10;
        // New water textures replace the old square flow dots, without changing their state logic.
        foreach (var dot in room.flowDots) dot.GetComponent<SpriteRenderer>().enabled = false;
        if (decorateRoundLock) BuildRoundStation();
        SyncWater();
    }

    void OnEnable() { Subscribe(); }
    void Subscribe()
    {
        if (room == null || subscribed) return;
        room.TaskLatched += OnTaskLatched; subscribed = true;
    }
    void OnDisable()
    {
        if (room != null && subscribed) room.TaskLatched -= OnTaskLatched;
        subscribed = false;
        feedbackAge = 10;
        if (pulse != null) pulse.enabled = false;
    }
    void OnDestroy()
    {
        foreach (var mat in ownedMaterials) if (mat != null) Destroy(mat);
        if (root != null) Destroy(root.gameObject);
    }
    Material Own(Shader shader)
    {
        var mat = new Material(shader) { name = "Water sample (scene instance)" };
        ownedMaterials.Add(mat); return mat;
    }
    void AddPool(SpriteRenderer renderer, Shader shader)
    {
        var mat = Own(shader);
        renderer.sharedMaterial = mat; renderer.color = Color.white;
        pools.Add(renderer); poolMaterials.Add(mat);
    }

    void BuildRoundStation()
    {
        Vector3 station = room.leftHandle.position;
        var oldMounting = GameObject.Find("Handle mounting");
        if (oldMounting != null) oldMounting.GetComponent<LineRenderer>().enabled = false;
        stationPlate = Rect("Round station housing",station,new Vector2(.98f,.98f),new Color(.20f,.25f,.28f),4);
        stationRing = Ring("Round station emblem",station,.36f,new Color(.96f,.85f,.57f),6);
        // The existing handle rotates inside the emblem. It remains the exact same interaction.
        room.leftLight.color = new Color(.96f,.85f,.57f);
        cablePoints = new Vector3[room.leftLink.positionCount]; room.leftLink.GetPositions(cablePoints);
        room.leftLink.enabled = false;
        Line("Round cable sheath",cablePoints,.115f,new Color(.09f,.13f,.16f),1);
        Line("Round signal cable",cablePoints,.047f,new Color(.63f,.60f,.47f),2);
        foreach(var point in cablePoints) Rect("Cable terminal",point,new Vector2(.15f,.15f),new Color(.72f,.69f,.55f),3);
        pulse = Line("Round signal travelling pulse",new[]{station,station},.09f,new Color(1,.92f,.66f),7);
        pulse.enabled = false;
        // Frame and slats are visual children only, so the existing gate hides them on completion.
        var gate = room.exitGate.transform;
        room.exitGate.GetComponent<SpriteRenderer>().color = new Color(.31f,.36f,.40f);
        var border = Line("Gate edge",new[]{new Vector3(-11.31f,0),new Vector3(-11.31f,10)},.045f,new Color(.66f,.73f,.76f),4);
        border.transform.SetParent(gate,true);
        for(float y=.5f;y<10;y+=.65f)
        {
            var slat=Line("Gate panel seam",new[]{new Vector3(-11.29f,y),new Vector3(-11.01f,y)},.035f,new Color(.12f,.18f,.21f),4);
            slat.transform.SetParent(gate,true);
        }
        Rect("Round lock housing",new Vector3(-11.82f,6.2f),new Vector2(1.5f,.84f),new Color(.17f,.22f,.26f),5);
        Line("Round bolt track",new[]{new Vector3(-12.4f,6.2f),new Vector3(-10.7f,6.2f)},.11f,new Color(.09f,.13f,.16f),6);
        boltRenderer = room.leftBolt.GetComponent<SpriteRenderer>(); boltRenderer.sortingOrder = 7;
        boltRing = Ring("Round lock emblem",room.leftBolt.position,.29f,new Color(.96f,.85f,.57f),8);
        lockCaption = new GameObject("Round lock state",typeof(TextMeshPro)).GetComponent<TextMeshPro>();
        lockCaption.transform.SetParent(root,false); lockCaption.transform.position=new Vector3(-11.85f,5.57f,-1);
        lockCaption.fontSize=2.1f; lockCaption.alignment=TextAlignmentOptions.Center;
        lockCaption.rectTransform.sizeDelta=new Vector2(2.5f,.5f); lockCaption.GetComponent<MeshRenderer>().sortingOrder=8;
        check=Line("Round station latched mark",new[]{station+new Vector3(-.14f,-.02f),station+new Vector3(-.03f,-.13f),station+new Vector3(.18f,.13f)},.065f,Color.white,8);
        check.enabled=room.LeftComplete;
    }
    void OnTaskLatched(bool left)
    {
        if (!left) return;
        feedbackAge=0; FeedbackCount++;
    }
    void LateUpdate()
    {
        if (!MaterialsReady) return;
        visualTime += Time.deltaTime;
        SyncWater();
        feedbackAge += Time.deltaTime;
        if (stationRing == null) return;
        float pop = feedbackAge < .35f ? Mathf.Sin(feedbackAge/.35f*Mathf.PI) * .055f : 0;
        SetRing(stationRing,room.leftHandle.position,.36f+pop);
        SetRing(boltRing,room.leftBolt.position,.29f);
        room.leftLight.color = room.LeftComplete ? new Color(.81f,.87f,.80f) : new Color(.96f,.85f,.57f);
        boltRenderer.color=room.leftLight.color;
        stationPlate.color=room.LeftComplete?new Color(.27f,.34f,.34f):new Color(.20f,.25f,.28f);
        check.enabled=room.LeftComplete;
        lockCaption.text=room.LeftComplete?"RELEASED":"LOCKED";
        // A single low-intensity pulse, no camera shake, time scaling or flashing.
        pulse.enabled=feedbackAge<.32f;
        if(pulse.enabled)
        {
            float t=Mathf.Clamp01(feedbackAge/.32f);
            pulse.SetPosition(0,Along(cablePoints,Mathf.Max(0,t-.15f)));
            pulse.SetPosition(1,Along(cablePoints,t));
        }
    }
    void SyncWater()
    {
        for(int i=0;i<pools.Count;i++)
        {
            var bounds=pools[i].bounds; var mat=poolMaterials[i];
            mat.SetFloat("_SurfaceY",bounds.max.y); mat.SetFloat("_Depth",bounds.size.y);
            mat.SetFloat("_Motion",Mathf.Abs(room.WaterMotion)); mat.SetFloat("_VisualTime",visualTime);
        }
        // Source and selected supply branch stay alive even when levels are settled.
        // Closed branches only shimmer; the drain carries a directional stream only during drainage.
        for(int i=0;i<pipeMaterials.Count;i++)
        {
            float speed = i==0 ? .65f : i==1 ? (room.WaterMotion<0?-.85f:room.InletBlocked?.65f:0)
                : i==2 ? (room.InletBlocked?0:.65f) : room.WaterMotion>0?.95f:0;
            phases[i]+=speed*Time.deltaTime;
            var mat=pipeMaterials[i];mat.SetFloat("_Flow",speed);mat.SetFloat("_Phase",phases[i]);
            mat.SetFloat("_Wet",i==3?(room.WaterMotion>0?1:.15f):speed==0?.35f:1);
            mat.SetFloat("_VisualTime",visualTime);
        }
    }
    static Vector3 Along(Vector3[] points,float t)
    {
        float total=0;for(int i=1;i<points.Length;i++)total+=Vector3.Distance(points[i-1],points[i]);
        float d=t*total;
        for(int i=1;i<points.Length;i++)
        {
            float length=Vector3.Distance(points[i-1],points[i]);
            if(d<=length)return Vector3.Lerp(points[i-1],points[i],d/Mathf.Max(.001f,length));
            d-=length;
        }
        return points[points.Length-1];
    }
    LineRenderer Line(string name,Vector3[] points,float width,Color color,int order)
    {
        var line=new GameObject(name,typeof(LineRenderer)).GetComponent<LineRenderer>();line.transform.SetParent(root,false);
        line.sharedMaterial=lineMaterial;line.useWorldSpace=true;line.positionCount=points.Length;line.SetPositions(points);
        line.startWidth=line.endWidth=width;line.startColor=line.endColor=color;line.sortingOrder=order;
        line.numCornerVertices=3;line.numCapVertices=3;return line;
    }
    LineRenderer Ring(string name,Vector3 center,float radius,Color color,int order)
    { var line=Line(name,new Vector3[33],.047f,color,order);SetRing(line,center,radius);return line; }
    static void SetRing(LineRenderer line,Vector3 center,float radius)
    {
        for(int i=0;i<=32;i++){float a=i*Mathf.PI*2/32;line.SetPosition(i,center+new Vector3(Mathf.Cos(a),Mathf.Sin(a))*radius);}
    }
    SpriteRenderer Rect(string name,Vector3 position,Vector2 size,Color color,int order)
    {
        var renderer=new GameObject(name,typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();renderer.transform.SetParent(root,false);
        renderer.sprite=square;renderer.sharedMaterial=lineMaterial;renderer.color=color;renderer.sortingOrder=order;
        renderer.transform.position=position;renderer.transform.localScale=new Vector3(size.x,size.y,1);return renderer;
    }
}
