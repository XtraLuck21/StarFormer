using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Two-room finale prototype. Persistent reveals are scoped to this scene's retry session.</summary>
public sealed class Level03UCLARoom : MonoBehaviour
{
    public PlayerPossessionController player;
    public Camera roomCamera;
    public FanBlower fan;
    public Rigidbody2D[] cargo;
    public Transform bucket;
    public Rigidbody2D entranceDoor;
    public LineRenderer cable;
    public RatchetingCeiling panel;
    public GameObject panelCover, spikeAssembly, ribbons, trojan;
    public Collider2D highButton, leftButton;
    public GameObject leftCover, leftRibbons;
    public SpriteRenderer leftButtonLight;
    public Transform leftChargeBar, rightChargeBar;
    public float LeftCharge { get; private set; }
    public float RightCharge { get; private set; }
    public SpriteRenderer[] signTicks;
    public SpriteRenderer buttonLight;
    public TMP_Text status;
    public Collider2D ballBackstop;
    public bool DoorOpen { get; private set; }
    public bool StageEntered => stageEntered;
    public bool PanelCleared => panelCleared;
    public bool SpikesCleared => spikesCleared;
    public bool LeftCleared => leftCleared;
    public int SignSteps => signSteps;
    public bool Completed { get; private set; }
    public int BallCount { get; private set; }
    static bool stageEntered, panelCleared, spikesCleared, leftCleared;
    static int signSteps;
    readonly bool[] caught = new bool[3];
    Vector3 bucketStart, spikeStart, leftStart;
    float doorStart, revealTime;
    Collider2D[] spikeColliders;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetSession() { stageEntered = panelCleared = spikesCleared = leftCleared = false; signSteps = 0; }
    void Awake()
    {
        if (!player.HasCheckpointInCurrentScene) ResetSession();
        if (!stageEntered && player.GetComponent<Level03ChapterFlow>() == null) PlayerPossessionController.ResetCheckpointSession();
        bucketStart = bucket.position; doorStart = entranceDoor.position.y;
        spikeStart = spikeAssembly.transform.position; leftStart = leftCover.transform.position;
        spikeColliders = spikeAssembly.GetComponentsInChildren<Collider2D>();
    }
    void OnEnable() { player.PossessionTransferred += RefillBubble; }
    void OnDisable() { if (player != null) player.PossessionTransferred -= RefillBubble; }
    void RefillBubble(PossessableBody previous, PossessableBody next)
    {
        if (previous != null && previous.Form == BodyForm.Bubble && previous.TryGetComponent(out BubbleRespawnOnPop supply) && supply.TrySpawnReplacement())
            Destroy(previous.gameObject);
    }
    void Start()
    {
        if (stageEntered)
        {
            BallCount = 3; DoorOpen = true;
            for (int i = 0; i < cargo.Length; i++) Capture(i);
            entranceDoor.position = new Vector2(0, doorStart + 3.8f);
        }
        if (!panelCleared && signSteps > 0) panel.LiftForBox(panel.CurrentBottom + signSteps * .7f);
        if (leftCleared) { leftCover.SetActive(false); leftRibbons.SetActive(true); leftButtonLight.color = Color.green; }
        RefreshTicks();
        if (panelCleared) { panel.enabled = false; panelCover.SetActive(false); }
        if (spikesCleared) { spikeAssembly.SetActive(false); ribbons.SetActive(true); buttonLight.color = Color.green; }
        LeftCharge = leftCleared ? 1 : 0; RightCharge = spikesCleared ? 1 : 0;
        UpdateChargeBars();
        trojan.SetActive(false);
    }
    void FixedUpdate()
    {
        if (!player.isActiveAndEnabled || player.IsDead || player.IsRestarting) return;
        for (int i = 0; i < cargo.Length; i++)
        {
            if (!caught[i] && cargo[i].position.x > -3.35f && cargo[i].position.x < -1.2f && cargo[i].position.y < 1.65f)
            { Capture(i); BallCount++; }
            // A missed shot is reusable, never a consumed key.
            if (!caught[i] && cargo[i].position.y < .35f)
            { cargo[i].position = new Vector2(-6.6f + i * .8f, 2.4f); cargo[i].linearVelocity = Vector2.zero; }
        }
        DoorOpen |= BallCount >= 3;
        bucket.position = Vector3.MoveTowards(bucket.position, bucketStart + Vector3.down * (.3f * BallCount), Time.fixedDeltaTime);
        if (DoorOpen) entranceDoor.MovePosition(Vector2.MoveTowards(entranceDoor.position, new Vector2(0, doorStart + 3.8f), 2 * Time.fixedDeltaTime));
        if (!panelCleared)
        {
            int reached = Mathf.Clamp(Mathf.FloorToInt((panel.CurrentRise + .015f) / .7f), 0, 4);
            if (reached > signSteps) { signSteps = reached; RefreshTicks(); }
            if (panel.CurrentRise >= panel.MaximumRise - .01f)
            { panelCleared = true; panel.enabled = false; panelCover.SetActive(false); }
        }
        var body = player.CurrentBody;
        if (!Completed && body != null && !player.IsDead)
        {
            if (!stageEntered && DoorOpen && body.Body.position.x > 1.1f)
            { stageEntered = true; player.SetCheckpoint("UCLA-stage", new Vector3(2.2f,.7f,0)); }
            if (stageEntered)
            {
                LeftCharge = Charge(LeftCharge, leftCleared, leftButton.bounds.Intersects(body.BodyCollider.bounds));
                RightCharge = Charge(RightCharge, spikesCleared, highButton.bounds.Intersects(body.BodyCollider.bounds));
                UpdateChargeBars();
            }
            if (stageEntered && !leftCleared && LeftCharge >= 1)
            { leftCleared = true; leftButtonLight.color = Color.green; leftRibbons.SetActive(true); }
            if (stageEntered && !spikesCleared && RightCharge >= 1)
            {
                spikesCleared = true; buttonLight.color = Color.green;
                foreach (var c in spikeColliders) c.enabled = false;
                ribbons.SetActive(true);
            }
        }
        if (spikesCleared && spikeAssembly.activeSelf)
        {
            spikeAssembly.transform.position = Vector3.MoveTowards(spikeAssembly.transform.position, spikeStart + Vector3.right * 2.5f, 3 * Time.fixedDeltaTime);
            if (spikeAssembly.transform.position.x >= spikeStart.x + 2.49f) spikeAssembly.SetActive(false);
        }
        if (leftCleared && leftCover.activeSelf)
        {
            leftCover.transform.position = Vector3.MoveTowards(leftCover.transform.position, leftStart + Vector3.left * 2.5f, 3 * Time.fixedDeltaTime);
            if (leftCover.transform.position.x <= leftStart.x - 2.49f) leftCover.SetActive(false);
        }
        if (stageEntered && panelCleared && leftCleared && spikesCleared && !leftCover.activeSelf && !spikeAssembly.activeSelf && !Completed)
        {
            revealTime += Time.fixedDeltaTime;
            if (revealTime > .6f) Complete();
        }
    }
    // Continuous physical pressure, with visible progress; no form whitelist.
    static float Charge(float value, bool latched, bool touching)
    {
        return latched ? 1 : Mathf.MoveTowards(value, touching ? 1 : 0, Time.fixedDeltaTime * (touching ? 1 / 1.2f : 2));
    }
    void UpdateChargeBars()
    {
        leftChargeBar.localScale = new Vector3(Mathf.Max(.01f, LeftCharge), .07f, 1);
        rightChargeBar.localScale = new Vector3(Mathf.Max(.01f, RightCharge), .07f, 1);
    }
    void RefreshTicks()
    {
        for (int i = 0; i < signTicks.Length; i++) signTicks[i].color = i < signSteps ? Color.green : new Color(.4f,.45f,.52f);
    }
    void Capture(int i)
    {
        caught[i] = true;
        cargo[i].simulated = false;
        cargo[i].transform.SetParent(bucket, true);
        cargo[i].transform.localPosition = new Vector3(-.65f + i * .65f, .25f, -.1f);
    }
    void Update()
    {
        roomCamera.orthographicSize = Mathf.Max(4.4f, (stageEntered ? 11.7f : 7.2f) / roomCamera.aspect);
        var target = new Vector3(stageEntered ? 11 : -6.2f, 3, -10);
        roomCamera.transform.position = Vector3.Lerp(roomCamera.transform.position, target, 6 * Time.deltaTime);
        cable.SetPosition(0, bucket.position + Vector3.up * .85f);
        cable.SetPosition(1, new Vector3(-2.4f,5.7f,0)); cable.SetPosition(2, new Vector3(0,5.7f,0));
        cable.SetPosition(3, entranceDoor.position + Vector2.up * 1.5f);
        // Linked gameplay uses the shared retry menu. The existing finale shortcut remains available.
        if (!Completed && player.GetComponent<Level03ChapterFlow>() != null) return;
        var k = Keyboard.current;
        if (k != null && k.rKey.wasPressedThisFrame && !player.IsRestarting)
        {
            bool full = k.leftShiftKey.isPressed || k.rightShiftKey.isPressed || !stageEntered;
            if (full) ResetSession();
            player.enabled = true;
            player.ConfirmManualRestart(full);
        }
    }
    void Complete()
    {
        Completed = true;
        // A local finale presentation, not a new global release ability or playable form.
        player.ClearInputForRestartMenu();
        if (player.CurrentBody != null) { player.CurrentBody.SetOwner(null); player.CurrentBody.gameObject.SetActive(false); }
        player.enabled = false;
        fan.StopBlowing();
        trojan.SetActive(true); status.text = "TROJAN  /  CLEAR";
    }
}
