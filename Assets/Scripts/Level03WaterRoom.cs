using TMPro;
using UnityEngine;

// Scene-local authored water states; the visible pipe mouth defines the seal.
public sealed class Level03WaterRoom : MonoBehaviour
{
    public PlayerPossessionController player;
    public PossessableBody plugBox;
    public BouncyBallAbility ball;
    public Transform leftWater, rightWater;
    public BoxCollider2D leftTask, ballRoof, exitSensor, pipeMouth, rightTask;
    public GameObject exitGate;
    public SpriteRenderer inletLight, leftLight, rightLight;
    public TMP_Text status;
    public Camera roomCamera;
    public float transferSeconds = 3f;
    public LineRenderer sourcePipe, leftPipe, rightPipe, drainPipe, leftLink, rightLink;
    public Transform leftBolt, rightBolt, leftHandle, rightPaddle, catchWater;
    public Transform[] flowDots;
    // A near-aligned, full-size plug can touch its handoff Bubble before sealing.
    // Seat it once at that handoff, without widening the actual aperture test.
    const float SeatingReach = .35f;
    bool seatAfterHandoff;
    readonly System.Collections.Generic.List<Collider2D> seatingObstacles = new System.Collections.Generic.List<Collider2D>();
    void OnEnable() { if (player != null) player.PossessionTransferred += OnTransfer; }
    void OnDisable() { if (player != null) player.PossessionTransferred -= OnTransfer; seatAfterHandoff = false; }
    void OnTransfer(PossessableBody previous, PossessableBody next)
    { seatAfterHandoff = previous == plugBox && next != null && next.Form == BodyForm.Bubble; }
    void SeatPlugAfterHandoff()
    {
        Physics2D.SyncTransforms();
        Bounds box=plugBox.BodyCollider.bounds, mouth=pipeMouth.bounds;
        float dx=mouth.center.x-box.center.x;
        if (Mathf.Abs(dx)>SeatingReach || box.size.x<mouth.size.x ||
            box.min.y>mouth.min.y+.025f || box.max.y<mouth.max.y-.025f) return;
        // Ignore mere support contact, but never move the plug into another solid.
        var filter=new ContactFilter2D();filter.SetLayerMask(Physics2D.GetLayerCollisionMask(plugBox.gameObject.layer));filter.useTriggers=false;
        Vector2 size=(Vector2)box.size-Vector2.one*.03f;
        Physics2D.OverlapBox((Vector2)box.center+Vector2.right*dx,size,0,filter,seatingObstacles);
        foreach(var other in seatingObstacles)
            if(other.attachedRigidbody!=plugBox.Body && !Physics2D.GetIgnoreCollision(plugBox.BodyCollider,other)) return;
        plugBox.Body.position += Vector2.right*dx;
        var velocity=plugBox.Body.linearVelocity;velocity.x=0;plugBox.Body.linearVelocity=velocity;
        Physics2D.SyncTransforms();
    }
    Vector3 leftBoltRest, rightBoltRest, paddleRest;
    float leftTravel, rightTravel;
    public int WaterMotion { get; private set; }
    public event System.Action<bool> TaskLatched;
    public bool LeftComplete { get; private set; }
    public bool RightComplete { get; private set; }
    public bool Completed { get; private set; }
    public bool InletBlocked { get; private set; }
    public float WaterProgress { get; private set; }
    static readonly Color Water = new Color(.12f,.75f,1f);
    static readonly Color Off = new Color(.25f,.29f,.34f);
    void Awake()
    {
        if (player.GetComponent<Level03ChapterFlow>() == null) PlayerPossessionController.ResetCheckpointSession();
        leftBoltRest = leftBolt != null ? leftBolt.position : Vector3.zero;
        rightBoltRest = rightBolt != null ? rightBolt.position : Vector3.zero;
        paddleRest = rightPaddle != null ? rightPaddle.position : Vector3.zero;
        ApplyWater();
    }
    void FixedUpdate()
    {
        if (player == null || !player.isActiveAndEnabled || player.IsDead || player.IsRestarting) return;
        if (seatAfterHandoff) { seatAfterHandoff=false; SeatPlugAfterHandoff(); }
        Bounds box = plugBox.BodyCollider.bounds;
        Bounds mouth = pipeMouth.bounds;
        // Cover the whole visible aperture, not an invisible size/position button.
        InletBlocked = plugBox.isActiveAndEnabled && box.min.x <= mouth.min.x + .025f &&
            box.max.x >= mouth.max.x - .025f && box.min.y <= mouth.min.y + .025f && box.max.y >= mouth.max.y - .025f;
        float previousWater = WaterProgress;
        WaterProgress = Mathf.MoveTowards(WaterProgress, InletBlocked ? 1f : 0f,
            Time.fixedDeltaTime / Mathf.Max(.1f, transferSeconds));
        WaterMotion = WaterProgress > previousWater ? 1 : WaterProgress < previousWater ? -1 : 0;
        ApplyWater();
        var current = player.CurrentBody;
        if (current == null || !current.IsReady) return;
        // Every controlled form operates either mechanism by actual contact.
        // Water and room geometry suggest solutions, not a form whitelist.
        if (!LeftComplete && leftTask.IsTouching(current.BodyCollider))
        { LeftComplete = true; TaskLatched?.Invoke(true); }
        if (!RightComplete && rightTask.IsTouching(current.BodyCollider))
        { RightComplete = true; TaskLatched?.Invoke(false); }
        exitGate.SetActive(!(LeftComplete && RightComplete));
        if (!Completed && LeftComplete && RightComplete && exitSensor.IsTouching(current.BodyCollider))
        {
            var flow = player.GetComponent<Level03ChapterFlow>();
            if (flow == null || flow.TryEnterCarrier()) Completed = true;
        }
    }
    void ApplyWater()
    {
        SetWater(leftWater, -7.5f, 7f, Mathf.Lerp(1.2f, 5f, WaterProgress));
        float height = Mathf.Lerp(4.4f, 0f, WaterProgress);
        rightWater.gameObject.SetActive(height > .005f);
        SetWater(rightWater, 8f, 8f, Mathf.Max(.005f, height));
        if(catchWater != null) { catchWater.localScale = new Vector3(3f, .08f + .72f * WaterProgress,1); catchWater.position = new Vector3(9,-1.7f+catchWater.localScale.y/2,0); }
        Physics2D.SyncTransforms();
    }
    static void SetWater(Transform water, float x, float width, float height)
    { water.localScale = new Vector3(width,height,1); water.position = new Vector3(x,height*.5f,0); }
    void LateUpdate()
    {
        inletLight.color = InletBlocked ? new Color(1,.65f,.15f) : Water;
        leftLight.color = LeftComplete ? Color.green : new Color(.6f,.95f,.6f);
        rightLight.color = RightComplete ? Color.green : new Color(.8f,.5f,1);
        leftTravel = Mathf.MoveTowards(leftTravel,LeftComplete?1:0,Time.deltaTime*2);
        rightTravel = Mathf.MoveTowards(rightTravel,RightComplete?1:0,Time.deltaTime*2);
        if(leftBolt) leftBolt.position=leftBoltRest+Vector3.left*leftTravel*.75f;
        if(rightBolt) rightBolt.position=rightBoltRest+Vector3.left*rightTravel*.75f;
        if(leftHandle) leftHandle.localRotation=Quaternion.Euler(0,0,-45*leftTravel);
        if(rightPaddle) rightPaddle.position=paddleRest+Vector3.up*rightTravel*.18f;
        Paint(sourcePipe,Water); Paint(leftPipe,InletBlocked?Water:Off); Paint(rightPipe,InletBlocked?Off:Water);
        Paint(drainPipe,WaterMotion > 0 ? Water : Off);
        Paint(leftLink, new Color(.32f,.38f,.42f));
        Paint(rightLink, new Color(.32f,.38f,.42f));
        if(flowDots != null && flowDots.Length >= 12)
        {
            Flow(sourcePipe,0,WaterMotion != 0); Flow(leftPipe,3,WaterMotion != 0, WaterMotion < 0);
            Flow(rightPipe,6,WaterMotion < 0); Flow(drainPipe,9,WaterMotion > 0);
        }
        if(roomCamera) roomCamera.orthographicSize=Mathf.Max(7.2f,15.5f/Mathf.Max(.6f,roomCamera.aspect));
        if(status) status.text=Completed?"✓":"";
    }
    static void Paint(LineRenderer line,Color color) { if(line) line.startColor=line.endColor=color; }
    void Flow(LineRenderer line,int offset,bool active, bool reverse = false)
    {
        if(!line) return;
        for(int i=0;i<3;i++)
        {
            var dot=flowDots[offset+i]; dot.gameObject.SetActive(active);
            float t=Mathf.Repeat(Time.time*.28f+i/3f,1);
            float length=0; for(int p=1;p<line.positionCount;p++) length+=Vector3.Distance(line.GetPosition(p-1),line.GetPosition(p));
            if (reverse) t = 1f - t;
            float distance=t*length;
            for(int p=1;p<line.positionCount;p++)
            {
                Vector3 a=line.GetPosition(p-1),b=line.GetPosition(p); float d=Vector3.Distance(a,b);
                if(distance<=d || p==line.positionCount-1) { dot.position=Vector3.Lerp(a,b,distance/Mathf.Max(.001f,d))+Vector3.back*.1f; break; }
                distance-=d;
            }
        }
    }
}
