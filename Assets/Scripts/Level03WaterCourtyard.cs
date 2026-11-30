using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>Presentation driven by the existing latched tasks; never writes puzzle or physics state.</summary>
[DisallowMultipleComponent, DefaultExecutionOrder(200)]
public sealed class Level03WaterCourtyard : MonoBehaviour
{
    [SerializeField] private Level03WaterRoom room;
    [SerializeField] private Shader surfaceShader, pipeShader;
    [SerializeField] private Sprite trojanEmblem;
    [SerializeField] private Material presentationMaterial;
    [SerializeField] private TMP_FontAsset collegeFont;
    [SerializeField] private TMP_Text objective;
    [SerializeField] private GameObject hintBoard;
    [SerializeField] private SpriteRenderer exitArch;
    [SerializeField] private Sprite exitGlowSprite;
    private SpriteRenderer exitHalo;
    private Material exitHaloMaterial, exitArchMaterial, exitOriginalMaterial;
    private Color exitBaseColor;
    private float exitGlowAge;
    public bool ExitGlowActive { get; private set; }
    public float ExitGlowStrength { get; private set; }
    [SerializeField] private Rect hintDismissArea=new Rect(1.7f,5.9f,9.3f,4.2f);
    private SpriteRenderer[] hintSprites;
    private TMP_Text[] hintText;
    private Color[] hintSpriteColors,hintTextColors;
    private float hintOpacity=1;
    public bool HintDismissed { get; private set; }
    public bool HintVisible => hintBoard != null && hintBoard.activeSelf;
    public bool SealFeedbackVisible => sealFrame != null && sealFrame.enabled;
    private Transform runtime;
    private readonly List<Mesh> meshes = new List<Mesh>();
    private readonly List<LineRenderer>[] links = { new List<LineRenderer>(), new List<LineRenderer>() };
    private readonly LineRenderer[] pulses = new LineRenderer[2];
    private readonly float[] pulseAge = { 10, 10 };
    private readonly Transform[] lockIcons=new Transform[2];
    private readonly Vector3[] lockRestPositions=new Vector3[2];
    private readonly LineRenderer[][] lockParts=new LineRenderer[2][];
    private readonly Color[][] lockColors=new Color[2][];
    private readonly bool[] feedbackTriggered=new bool[2];
    private const float SignalDuration=.85f, LockShakeDuration=.60f, LockFadeDuration=.30f;
    private const float UnlockDuration=SignalDuration+LockShakeDuration+LockFadeDuration;
    private LineRenderer sealFrame;
    public bool LockIconVisible(int index) => lockIcons[index]!=null && lockIcons[index].gameObject.activeSelf;
    private Vector3[][] routes;
    private readonly Color gold = new Color(1,.79f,.30f), purple = new Color(.82f,.60f,1);
    private bool subscribed;
    public int FeedbackCount { get; private set; }
    public bool SignalPulseVisible => pulses[0] != null && (pulses[0].enabled || pulses[1].enabled);
    public TMP_Text Objective => objective;

    void Start()
    {
        runtime = new GameObject("Courtyard mechanism feedback").transform; runtime.SetParent(transform,false);
        var sample = room.GetComponent<Level03WaterVisualSample>();
        if (sample == null) sample = room.gameObject.AddComponent<Level03WaterVisualSample>();
        sample.Initialize(room, surfaceShader, pipeShader, false);
        room.leftLink.enabled = room.rightLink.enabled = false;
        room.leftLight.enabled = false;
        var mounting = GameObject.Find("Handle mounting"); if (mounting != null) mounting.GetComponent<LineRenderer>().enabled = false;
        var left = room.leftHandle.position;
        var goldLock = new Vector3(-12.05f,6.2f);
        var right = new Vector3(9.5f,2f);
        var purpleLock = new Vector3(-12.6f,7.35f);
        Shield("USC switch emblem",left,.85f); Shield("USC door emblem",goldLock,.85f);
        Medallion("Trojan switch emblem",right); Medallion("Trojan door emblem",purpleLock);
        routes = new[] {
            new[]{left,new Vector3(-10.6f,left.y),new Vector3(-10.6f,6.2f),goldLock},
            new[]{right,new Vector3(11.75f,2),new Vector3(11.75f,9.78f),new Vector3(-12.6f,9.78f),purpleLock}
        };
        for(int i=0;i<2;i++)
        {
            var points=routes[i]; var color=i==0?gold:purple;
            for(int p=1;p<points.Length;p++)
            {
                float length=Vector3.Distance(points[p-1],points[p]);
                for(float d=0;d<length;d+=.30f)
                {
                    var a=Vector3.Lerp(points[p-1],points[p],d/length);
                    var b=Vector3.Lerp(points[p-1],points[p],Mathf.Min(d+.16f,length)/length);
                    Line("Signal dash shadow",new[]{a,b},.09f,new Color(.08f,.09f,.15f),4);
                    links[i].Add(Line("Signal dash",new[]{a,b},.048f,color,5));
                }
            }
            pulses[i]=Line("One-shot unlock signal",new[]{points[0],points[0]},.11f,Color.white,8); pulses[i].enabled=false;
            var pos=i==0?goldLock:purpleLock;
            lockIcons[i]=Padlock(i==0?"USC door lock":"Trojan door lock",pos+Vector3.down*.08f);
            lockRestPositions[i]=lockIcons[i].localPosition;
            lockParts[i]=lockIcons[i].GetComponentsInChildren<LineRenderer>();
            lockColors[i]=new Color[lockParts[i].Length];
            for(int j=0;j<lockParts[i].Length;j++)lockColors[i][j]=lockParts[i][j].startColor;
        }
        var aperture=room.pipeMouth.bounds;
        float x0=aperture.min.x-.10f,x1=aperture.max.x+.10f,y0=aperture.min.y-.08f,y1=aperture.max.y+.10f;
        sealFrame=Line("Inlet seal outline",new[]{new Vector3(x0,y0),new Vector3(x0,y1),new Vector3(x1,y1),new Vector3(x1,y0),new Vector3(x0,y0)},.055f,gold,20);
        if(exitArch!=null && exitGlowSprite!=null) {
            exitBaseColor=exitArch.color;
            exitOriginalMaterial=exitArch.sharedMaterial;
            exitArchMaterial=new Material(exitOriginalMaterial){name="Water exit brightness material"};
            exitArchMaterial.mainTexture=exitArch.sprite.texture;exitArch.sharedMaterial=exitArchMaterial;
            exitHalo=new GameObject("Open exit warm glow",typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
            exitHalo.transform.SetParent(runtime,false);exitHalo.sprite=exitGlowSprite;
            exitHaloMaterial=new Material(presentationMaterial){name="Water exit glow material"};exitHaloMaterial.mainTexture=exitGlowSprite.texture;
            exitHalo.sharedMaterial=exitHaloMaterial;exitHalo.sortingOrder=exitArch.sortingOrder-1;
            exitHalo.transform.position=exitArch.bounds.center;
            exitHalo.transform.localScale=new Vector3(exitArch.bounds.size.x*1.55f/exitGlowSprite.bounds.size.x,exitArch.bounds.size.y*1.4f/exitGlowSprite.bounds.size.y,1);
            exitHalo.enabled=false;
        }
        if(hintBoard!=null) {
            hintSprites=hintBoard.GetComponentsInChildren<SpriteRenderer>();hintText=hintBoard.GetComponentsInChildren<TMP_Text>();
            hintSpriteColors=new Color[hintSprites.Length];hintTextColors=new Color[hintText.Length];
            for(int i=0;i<hintSprites.Length;i++)hintSpriteColors[i]=hintSprites[i].color;
            for(int i=0;i<hintText.Length;i++)hintTextColors[i]=hintText[i].color;
        }
        Subscribe(); SyncState();
    }
    void Subscribe(){if(room!=null&&!subscribed){room.TaskLatched+=Latched;subscribed=true;}}
    void OnEnable(){if(runtime!=null){runtime.gameObject.SetActive(true);Subscribe();SyncState();}}
    void OnDisable(){if(subscribed&&room!=null)room.TaskLatched-=Latched;subscribed=false;if(runtime!=null){runtime.gameObject.SetActive(false);if(exitArch!=null){exitArch.color=exitBaseColor;if(exitArchMaterial!=null)exitArchMaterial.color=Color.white;}}}
    void OnDestroy(){foreach(var mesh in meshes)if(mesh!=null)Destroy(mesh);if(exitHaloMaterial!=null)Destroy(exitHaloMaterial);if(exitArch!=null)exitArch.sharedMaterial=exitOriginalMaterial;if(exitArchMaterial!=null)Destroy(exitArchMaterial);}
    void Latched(bool left)
    {
        int i=left?0:1;if(feedbackTriggered[i])return;
        feedbackTriggered[i]=true;pulseAge[i]=0;FeedbackCount++;SyncState();
    }
    void SyncState()
    {
        bool a=room.LeftComplete,b=room.RightComplete;
        ExitGlowActive=a&&b;
        objective.text=a&&b?"BOTH LOCKS RELEASED / EXIT OPEN":"RELEASE BOTH LOCKS / "+((a?1:0)+(b?1:0))+" OF 2";
        for(int i=0;i<2;i++)
        {
            bool done=i==0?a:b;
            lockIcons[i].gameObject.SetActive(!done || pulseAge[i]<UnlockDuration);
        }
    }
    void LateUpdate()
    {
        if(runtime==null)return;
        UpdateHint();
        sealFrame.enabled=room.InletBlocked;
        UpdateExitGlow();
        // Group colors persist; disappearing padlocks and retracting bolts communicate completion.
        room.rightLight.color=purple;room.rightBolt.GetComponent<SpriteRenderer>().color=purple;
        room.leftBolt.GetComponent<SpriteRenderer>().color=gold;
        for(int i=0;i<2;i++)
        {
            pulseAge[i]+=Time.deltaTime;pulses[i].enabled=pulseAge[i]<SignalDuration;
            UpdatePadlock(i);
            if(pulses[i].enabled)
            {
                float t=pulseAge[i]/SignalDuration;
                pulses[i].SetPosition(0,Along(routes[i],Mathf.Max(0,t-.05f)));
                pulses[i].SetPosition(1,Along(routes[i],t));
            }
        }
    }
    Transform Padlock(string name,Vector3 p)
    {
        var root=new GameObject(name).transform;root.SetParent(runtime,false);root.position=p;
        var parts=new List<LineRenderer>();
        parts.Add(Line("Lock body",new[]{p+new Vector3(-.14f,0),p+new Vector3(.14f,0)},.27f,new Color(.12f,.14f,.19f),12));
        parts.Add(Line("Lock rim",new[]{p+new Vector3(-.19f,-.14f),p+new Vector3(-.19f,.14f),p+new Vector3(.19f,.14f),p+new Vector3(.19f,-.14f),p+new Vector3(-.19f,-.14f)},.045f,new Color(1,.91f,.65f),13));
        var shackle=new Vector3[13];
        for(int i=0;i<13;i++){float angle=Mathf.PI*i/12;shackle[i]=p+new Vector3(Mathf.Cos(angle)*.125f,.14f+Mathf.Sin(angle)*.16f);}
        parts.Add(Line("Lock shackle",shackle,.055f,new Color(1,.91f,.65f),13));
        parts.Add(Line("Lock keyhole",new[]{p+new Vector3(0,.045f),p+new Vector3(0,-.055f)},.045f,new Color(1,.91f,.65f),14));
        foreach(var part in parts)
        {
            var points=new Vector3[part.positionCount];part.GetPositions(points);
            for(int i=0;i<points.Length;i++)points[i]-=p;
            part.transform.SetParent(root,false);part.useWorldSpace=false;part.SetPositions(points);
        }
        return root;
    }
    void UpdatePadlock(int index)
    {
        float age=pulseAge[index];
        bool done=index==0?room.LeftComplete:room.RightComplete;
        var icon=lockIcons[index];icon.gameObject.SetActive(!done || age<UnlockDuration);
        float shakeTime=Mathf.Clamp01((age-SignalDuration)/LockShakeDuration);
        // Two gentle left/right cycles, followed by a separate fade. No physics transform moves.
        float shake=done && age>=SignalDuration && age<SignalDuration+LockShakeDuration
            ? Mathf.Sin(shakeTime*Mathf.PI*4)*Mathf.Sin(shakeTime*Mathf.PI) : 0;
        icon.localPosition=lockRestPositions[index]+Vector3.right*(shake*.075f);
        icon.localRotation=Quaternion.Euler(0,0,shake*9);
        float alpha=done?1-Mathf.SmoothStep(0,1,Mathf.Clamp01((age-SignalDuration-LockShakeDuration)/LockFadeDuration)):1;
        for(int j=0;j<lockParts[index].Length;j++)
        {
            var c=lockColors[index][j];c.a*=alpha;
            lockParts[index][j].startColor=lockParts[index][j].endColor=c;
        }
    }
    void UpdateExitGlow()
    {
        if(exitArch==null || exitHalo==null)return;
        exitHalo.enabled=ExitGlowActive;
        if(!ExitGlowActive){exitGlowAge=0;ExitGlowStrength=0;exitArchMaterial.color=Color.white;return;}
        // A gentle 1.8-second whole-building brightness pulse, paused with gameplay.
        exitGlowAge+=Time.deltaTime;
        ExitGlowStrength=.5f-.5f*Mathf.Cos(exitGlowAge*Mathf.PI*2/1.8f);
        float gain=1+.65f*ExitGlowStrength;
        // Material tint retains values above one; SpriteRenderer vertex colors clamp them.
        exitArchMaterial.color=new Color(gain,gain,gain,1);
        exitHalo.color=new Color(1,.75f,.32f,.12f+.35f*ExitGlowStrength);
    }
    void UpdateHint()
    {
        if(hintBoard==null || !hintBoard.activeSelf)return;
        var body=room.player.CurrentBody;
        if(!HintDismissed && Time.timeScale>0 && !room.player.IsDead && body!=null && body.Form==BodyForm.Bubble && hintDismissArea.Contains(body.Body.position))
            HintDismissed=true;
        if(!HintDismissed)return;
        hintOpacity=Mathf.MoveTowards(hintOpacity,0,Time.deltaTime*4);
        for(int i=0;i<hintSprites.Length;i++){var c=hintSpriteColors[i];c.a*=hintOpacity;hintSprites[i].color=c;}
        for(int i=0;i<hintText.Length;i++){var c=hintTextColors[i];c.a*=hintOpacity;hintText[i].color=c;}
        if(hintOpacity<=0)hintBoard.SetActive(false);
    }
    void Medallion(string name,Vector3 pos)
    {
        var sr=new GameObject(name,typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();sr.transform.SetParent(runtime,false);
        sr.sprite=trojanEmblem;sr.sharedMaterial=presentationMaterial;sr.sortingOrder=8;sr.transform.position=pos;
        sr.transform.localScale=Vector3.one*(1.5f/trojanEmblem.bounds.size.x);
    }
    void Shield(string name,Vector3 pos,float size)
    {
        var shape=new[]{new Vector3(-.45f,.5f),new Vector3(.45f,.5f),new Vector3(.45f,-.17f),new Vector3(0,-.53f),new Vector3(-.45f,-.17f)};
        var mesh=new Mesh{name=name};mesh.vertices=shape;mesh.triangles=new[]{0,1,2,0,2,3,0,3,4};
        mesh.colors=new[]{new Color(.40f,.025f,.09f),new Color(.40f,.025f,.09f),new Color(.40f,.025f,.09f),new Color(.40f,.025f,.09f),new Color(.40f,.025f,.09f)};mesh.RecalculateBounds();meshes.Add(mesh);
        var go=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));go.transform.SetParent(runtime,false);go.transform.position=pos;go.transform.localScale=Vector3.one*size;
        go.GetComponent<MeshFilter>().sharedMesh=mesh;go.GetComponent<MeshRenderer>().sharedMaterial=presentationMaterial;go.GetComponent<MeshRenderer>().sortingOrder=8;
        var outline=new Vector3[6];for(int i=0;i<6;i++)outline[i]=pos+shape[i%5]*size;
        Line(name+" border",outline,.045f,gold,9);
        Text(name+" letters","USC",pos+Vector3.up*.06f,new Vector2(size*.85f,size*.55f),2.8f);
    }
    TMP_Text Text(string name,string value,Vector3 pos,Vector2 size,float fontSize)
    {
        var t=new GameObject(name,typeof(TextMeshPro)).GetComponent<TextMeshPro>();t.transform.SetParent(runtime,false);t.transform.position=pos;
        t.font=collegeFont;t.fontSize=fontSize;t.text=value;t.color=new Color(1,.91f,.69f);t.alignment=TextAlignmentOptions.Center;
        t.rectTransform.sizeDelta=size;t.textWrappingMode=TextWrappingModes.NoWrap;t.GetComponent<MeshRenderer>().sortingOrder=10;return t;
    }
    LineRenderer Line(string name,Vector3[] points,float width,Color color,int order)
    {
        var l=new GameObject(name,typeof(LineRenderer)).GetComponent<LineRenderer>();l.transform.SetParent(runtime,false);
        l.sharedMaterial=presentationMaterial;l.useWorldSpace=true;l.positionCount=points.Length;l.SetPositions(points);
        l.startWidth=l.endWidth=width;l.startColor=l.endColor=color;l.sortingOrder=order;l.numCapVertices=2;l.numCornerVertices=2;return l;
    }
    static Vector3 Along(Vector3[] points,float t)
    {
        float total=0;for(int i=1;i<points.Length;i++)total+=Vector3.Distance(points[i-1],points[i]);
        float d=t*total;for(int i=1;i<points.Length;i++){float len=Vector3.Distance(points[i-1],points[i]);if(d<=len)return Vector3.Lerp(points[i-1],points[i],d/len);d-=len;}return points[points.Length-1];
    }
}
