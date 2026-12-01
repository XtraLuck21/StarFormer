using System;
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
    Transform victoryStar;
    public Level03EndingPresentation Ending { get; private set; }
    MobileFormControls mobileControls;
    public Vector2 VictoryPosition => victoryStar != null ? (Vector2)victoryStar.position : Vector2.zero;
    bool[] caught;
    Vector2[] cargoSpawns;
    public PossessableBody pressureBox;
    public int Score => (leftCleared ? 1 : 0) + (panelCleared ? 1 : 0) + (spikesCleared ? 1 : 0);
    public bool RightCleared => spikesCleared;
    public event Action<int> ScoreChanged;
    int reportedScore;
    public bool IsCargoCaught(int index) => caught != null && index >= 0 && index < caught.Length && caught[index];
    Vector3 bucketStart, spikeStart, leftStart;
    float doorStart, revealTime;
    Collider2D[] spikeColliders;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetSession() { stageEntered = panelCleared = spikesCleared = leftCleared = false; signSteps = 0; }
    void Awake()
    {
        if (!player.IsCurrentCheckpoint("UCLA-stage")) ResetSession();
        if (!stageEntered && player.GetComponent<Level03ChapterFlow>() == null) PlayerPossessionController.ResetCheckpointSession();
        victoryStar = trojan.GetComponentInChildren<StarVisual>(true).transform;
        mobileControls = player.GetComponent<MobileFormControls>();
        caught = new bool[cargo.Length];
        cargoSpawns = new Vector2[cargo.Length];
        for (int i=0; i<cargo.Length; i++) cargoSpawns[i]=cargo[i].position;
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
            BallCount = cargo.Length; DoorOpen = true;
            for (int i = 0; i < cargo.Length; i++) Capture(i);
            entranceDoor.position = new Vector2(0, doorStart + 3.8f);
        }
        if (!panelCleared && signSteps > 0) panel.LiftForBox(panel.CurrentBottom + signSteps * .7f);
        if (leftCleared) { leftCover.SetActive(false); leftRibbons.SetActive(true); leftButtonLight.color = new Color(1,.81f,.35f); }
        RefreshTicks();
        if (panelCleared) { panel.enabled = false; panelCover.SetActive(false); }
        if (spikesCleared) { spikeAssembly.SetActive(false); ribbons.SetActive(true); buttonLight.color = new Color(1,.81f,.35f); }
        LeftCharge = leftCleared ? 1 : 0; RightCharge = spikesCleared ? 1 : 0;
        UpdateChargeBars();
        trojan.SetActive(false);
        reportedScore = Score;
        ScoreChanged?.Invoke(Score);
    }
    void FixedUpdate()
    {
        if (Completed || !player.isActiveAndEnabled || player.IsDead || player.IsRestarting) return;
        for (int i = 0; i < cargo.Length; i++)
        {
            if (!caught[i] && cargo[i].position.x > -3.35f && cargo[i].position.x < -1.2f && cargo[i].position.y < 1.65f)
            { Capture(i); BallCount++; }
            // A missed shot is reusable, never a consumed key.
            if (!caught[i] && cargo[i].position.y < .35f)
            { cargo[i].position = cargoSpawns[i]; cargo[i].linearVelocity = Vector2.zero; cargo[i].angularVelocity = 0; }
        }
        DoorOpen |= BallCount >= cargo.Length;
        bucket.position = Vector3.MoveTowards(bucket.position, bucketStart + Vector3.down * (.9f * BallCount / Mathf.Max(1, cargo.Length)), Time.fixedDeltaTime);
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
                // The physical box, including its abandoned body, supplies pressure.
                // No Star/Ball/Bubble can satisfy this floor plate by merely passing through it.
                bool boxPress = pressureBox != null && pressureBox.gameObject.activeInHierarchy &&
                    pressureBox.BodyCollider.enabled && pressureBox.IsGrounded() &&
                    highButton.bounds.Intersects(pressureBox.BodyCollider.bounds) &&
                    pressureBox.BodyCollider.bounds.min.y <= highButton.bounds.max.y + .03f;
                RightCharge = Charge(RightCharge, spikesCleared, pressureBox != null ? boxPress : highButton.bounds.Intersects(body.BodyCollider.bounds));
                UpdateChargeBars();
            }
            if (stageEntered && !leftCleared && LeftCharge >= 1)
            { leftCleared = true; leftButtonLight.color = new Color(1,.81f,.35f); leftRibbons.SetActive(true); }
            if (stageEntered && !spikesCleared && RightCharge >= 1)
            {
                spikesCleared = true; buttonLight.color = new Color(1,.81f,.35f);
                foreach (var c in spikeColliders) c.enabled = false;
                ribbons.SetActive(true);
            }
        }
        if (Score != reportedScore) { reportedScore = Score; ScoreChanged?.Invoke(Score); }
        if (spikesCleared && spikeAssembly.activeSelf)
        {
            spikeAssembly.transform.position = Vector3.MoveTowards(spikeAssembly.transform.position, spikeStart + Vector3.up * 5.2f, 4 * Time.fixedDeltaTime);
            if (spikeAssembly.transform.position.y >= spikeStart.y + 5.19f) spikeAssembly.SetActive(false);
        }
        if (leftCleared && leftCover.activeSelf)
        {
            leftCover.transform.position = Vector3.MoveTowards(leftCover.transform.position, leftStart + Vector3.up * 5.2f, 4 * Time.fixedDeltaTime);
            if (leftCover.transform.position.y >= leftStart.y + 5.19f) leftCover.SetActive(false);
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
        for (int i = 0; i < signTicks.Length; i++) signTicks[i].color = i < signSteps ? new Color(1,.81f,.35f) : new Color(.4f,.45f,.52f);
    }
    void Capture(int i)
    {
        caught[i] = true;
        cargo[i].simulated = false;
        cargo[i].transform.SetParent(bucket, true);
        cargo[i].transform.localPosition = new Vector3(-.75f + i * 1.5f / Mathf.Max(1, cargo.Length - 1), .25f, -.1f);
    }
    void Update()
    {
        // Victory is a local walk-only presentation. Inactive gameplay bodies cannot
        // possess, jump, blow, resize or trigger mechanisms; the shared R menu remains live.
        if (Completed && !player.IsRestarting && Time.timeScale > 0f && (Ending == null || !Ending.IsOpen))
        {
            float axis=0;
            if (mobileControls != null && mobileControls.MobileMode) axis=mobileControls.Movement.x;
            else if (Keyboard.current != null)
            {
                var keys=Keyboard.current;
                axis=(keys.dKey.isPressed||keys.rightArrowKey.isPressed?1:0)-(keys.aKey.isPressed||keys.leftArrowKey.isPressed?1:0);
            }
            var position= victoryStar.position;
            position.x=Mathf.Clamp(position.x+Mathf.Clamp(axis,-1,1)*5*Time.deltaTime,2.2f,21.4f);
            victoryStar.position=position;
        }
        roomCamera.orthographicSize = Mathf.Max(4.4f, (stageEntered ? 11.7f : 7.2f) / roomCamera.aspect);
        var target = new Vector3(stageEntered ? 11 : -6.2f, stageEntered ? 4 : 3, -10);
        roomCamera.transform.position = Vector3.Lerp(roomCamera.transform.position, target, 6 * Time.deltaTime);
        cable.SetPosition(0, bucket.position + Vector3.up * .85f);
        cable.SetPosition(1, new Vector3(-2.4f,5.7f,0)); cable.SetPosition(2, new Vector3(0,5.7f,0));
        cable.SetPosition(3, entranceDoor.position + Vector2.up * 1.5f);
    }
    void Complete()
    {
        if (Completed) return;
        AnalyticsManager.Instance?.TrackLevelComplete(player.CurrentBody);
        Completed = true;
        // A local finale presentation, not a new global release ability or playable form.
        player.ClearInputForRestartMenu();
        if (player.CurrentBody != null) { player.CurrentBody.SetOwner(null); player.CurrentBody.gameObject.SetActive(false); }
        // Keep the controller listening for the shared R menu after the finale.
        // Its inactive body prevents gameplay movement while the clear presentation remains.
        fan.StopBlowing();
        // The finale owns the frame; hide remaining shells behind the equipped Star.
        foreach(var shell in FindObjectsByType<PossessableBody>(FindObjectsSortMode.None))shell.gameObject.SetActive(false);
        trojan.SetActive(true); status.text = "TROJAN VICTORY";
        var equipment = player.GetComponent<Level03StarEquipment>();
        if (equipment != null) equipment.ShowFinale(trojan.GetComponentInChildren<StarVisual>());
        Ending = gameObject.AddComponent<Level03EndingPresentation>();
        Ending.Initialize(this, equipment);
    }
}
