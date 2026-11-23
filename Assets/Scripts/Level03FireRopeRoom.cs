using TMPro;
using UnityEngine;

/// <summary>A bounded hearth flame, one consumable rope, and a bridge that locks open.</summary>
public sealed class Level03FireRopeRoom : MonoBehaviour
{
    public PlayerPossessionController player;
    public FanBlower fan;
    public Transform hearth, bridge;
    public LineRenderer flame, rope;
    public SpriteRenderer ropeTarget, exitLight;
    public Collider2D exitSensor;
    public Camera roomCamera;
    public TMP_Text status;
    public float BurnProgress { get; private set; }
    public bool RopeBurned { get; private set; }
    public bool BridgeDown { get; private set; }
    public bool Completed { get; private set; }
    public bool WindReachesHearth { get; private set; }
    void Awake() { if (player.GetComponent<Level03ChapterFlow>() == null) PlayerPossessionController.ResetCheckpointSession(); }
    void Update()
    {
        roomCamera.orthographicSize = Mathf.Max(5.8f, 17.5f / roomCamera.aspect);
        Vector2 source = hearth.position;
        Vector2 delta = source - (Vector2)fan.transform.position;
        WindReachesHearth = fan.IsBlowing && delta.x * fan.Facing > 0 && Mathf.Abs(delta.x) < fan.MaxRange && Mathf.Abs(delta.y) < fan.AirflowWidth * .5f;
        var end = source + (WindReachesHearth ? new Vector2(2.9f * fan.Facing, .15f) : new Vector2(0, 1.5f));
        flame.SetPosition(0, source); flame.SetPosition(1, Vector2.Lerp(source, end, .55f) + Vector2.up * .25f); flame.SetPosition(2, end);
        if (!RopeBurned && WindReachesHearth && fan.Facing > 0 && Vector2.Distance(end, ropeTarget.transform.position) < .7f)
        {
            BurnProgress = Mathf.Min(1, BurnProgress + Time.deltaTime / 2f);
            ropeTarget.color = Color.Lerp(new Color(.85f,.67f,.32f), Color.red, BurnProgress);
            ropeTarget.transform.localScale = new Vector3(.16f * (1f - .8f * BurnProgress), .8f, 1);
            if (BurnProgress >= 1) { RopeBurned = true; rope.enabled = false; ropeTarget.enabled = false; }
        }
        if (RopeBurned)
        {
            float angle = Mathf.MoveTowardsAngle(bridge.eulerAngles.z, 0, 55 * Time.deltaTime);
            bridge.rotation = Quaternion.Euler(0, 0, angle);
            BridgeDown = Mathf.Abs(Mathf.DeltaAngle(angle, 0)) < .1f;
        }
        else
        {
            rope.SetPosition(0, bridge.TransformPoint(new Vector3(5.8f,0,0)));
            rope.SetPosition(1, new Vector3(0,6.4f,0));
            rope.SetPosition(2, ropeTarget.transform.position);
        }
        if (!Completed && player.isActiveAndEnabled && !player.IsDead && !player.IsRestarting &&
            Time.timeScale > 0 && player.CurrentBody != null && BridgeDown &&
            exitSensor.IsTouching(player.CurrentBody.BodyCollider))
        {
            var flow = player.GetComponent<Level03ChapterFlow>();
            if (flow == null || flow.TryEnterWater())
            { Completed = true; exitLight.color = Color.green; status.text = "SAVED / ENTERING WATER"; }
        }
    }
}
