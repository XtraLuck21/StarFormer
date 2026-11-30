using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class PlayerPossessionController : MonoBehaviour
{
    [SerializeField] private PossessableBody initialBody;
    [Tooltip("Optional host controlled at a fresh scene start. Keep Initial Body assigned to the Star.")]
    [SerializeField] private PossessableBody startingHost;

    [Header("Height Limit")]
    [Tooltip("When enabled, leaving the Y range below restarts the level. " +
             "Turn this off for large maps that have no ceiling/floor kill.")]
    [SerializeField] private bool useHeightLimit = true;

    [Tooltip("Falling below this Y restarts (only if Height Limit is on).")]
    [SerializeField] private float minimumHeight = -10f;

    [Tooltip("Rising above this Y restarts (only if Height Limit is on).")]
    [SerializeField] private float maximumHeight = 8f;
    [SerializeField] private float maximumRiseSpeed = 3f;
    [SerializeField] private float deathDelay = 2f;
    [SerializeField] private bool quickRespawn;
    [SerializeField, Min(.05f)] private float quickRespawnSeconds = .18f;

    private readonly List<RaycastResult> mouseHits = new List<RaycastResult>();
    private MobileFormControls mobileControls;
    private SpiderSilkAimControl silkControls;
    private bool mouseGrowHeld;
    private bool mouseShrinkHeld;
    private RestartMenuUI restartMenu;
    private CheckpointFeedbackUI checkpointFeedback;
    public bool HasSavedCheckpoint => HasCheckpointInCurrentScene || HasBouncyBallCheckpointInCurrentScene;

    public CheckpointFeedbackUI CheckpointFeedback
    {
        get
        {
            if (checkpointFeedback == null)
            {
                checkpointFeedback = GetComponent<CheckpointFeedbackUI>();
                if (checkpointFeedback == null)
                    checkpointFeedback = gameObject.AddComponent<CheckpointFeedbackUI>();
                checkpointFeedback.Initialize(this);
            }
            return checkpointFeedback;
        }
    }

    [Header("Fan Repossess Cooldown")]
    [Tooltip("Seconds after leaving a fan before the star can possess a fan again.")]
    [SerializeField] private float fanRepossessCooldown = 2f;

    [Header("Water Movement")]
    [SerializeField, Min(0f)] private float starWaterSpeedMultiplier = 0.3f;
    [SerializeField, Min(0f)] private float boxWaterSpeedMultiplier = 0.7f;
    [SerializeField, Min(0f)] private float bubbleWaterSpeedMultiplier = 1.3f;
    [SerializeField, Min(0.01f)] private float swimAcceleration = 12f;
    [SerializeField, Min(0.01f)] private float swimBraking = 10f;
    [SerializeField, Range(0f, 1f)] private float starWaterJumpMultiplier = 0.75f;

    [Header("Bouncy Ball Checkpoints")]
    [Tooltip("Opt in to respawning as the last possessed Bouncy Ball after death. Enabled in Level01 only.")]
    [SerializeField] private bool enableBouncyBallCheckpoints;

    [Header("Bouncy Ball Movement")]
    [SerializeField, Min(0.01f)] private float ballAcceleration = 35f;
    [SerializeField, Min(0.01f)] private float ballBraking = 28f;
    [SerializeField, Range(0f, 1f)] private float ballWaterSpeedMultiplier = 0.75f;
    [SerializeField] private float ballMaximumHeight = 40f;

    [Header("Possession Stability")]
    [SerializeField, Min(0f)] private float possessionSeparationDistance = 0.35f;
    [SerializeField, Min(1)] private int possessionSeparationFrames = 3;

    [Tooltip("Spider hovers slightly off surfaces, so allow a small gap to " +
             "still count as touching when completing a possession.")]
    [SerializeField, Min(0f)] private float possessionTouchTolerance = 0.1f;

    private bool isDead;
    private float deathRestartTime;

    public bool IsDead => isDead;
    public static int IntroSpiderDeathCount { get; private set; }
    public bool IsFirstIntroSpiderDeath { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetIntroSpiderDeaths() => IntroSpiderDeathCount = 0;
    public AnalyticsDeathCause LastDeathCause { get; private set; } = AnalyticsDeathCause.Unknown;
    public bool IsRestarting => restartRequested;
    public PossessableBody CurrentBody => currentBody;
    public event System.Action<PossessableBody, PossessableBody> PossessionTransferred;

    /// <summary>
    /// This frame's vertical input (-1 to 1): J/K or mouse buttons for Box resizing, W/S otherwise,
    /// combined with the swimming joystick or the Box resize buttons.
    /// Box resizing reads this value instead of polling the keyboard separately.
    /// </summary>
    public float VerticalInput => verticalInput;

    /// <summary>
    /// This frame's horizontal input (-1 to 1), combining A/D and the horizontal joystick axis.
    /// Fan facing reads this value instead of polling the keyboard separately.
    /// </summary>
    public float HorizontalInput => horizontalInput;

    private PossessableBody currentBody;
    private PossessableBody pendingSource;
    private PossessableBody pendingTarget;

    private readonly HashSet<PossessableBody> blockedTargets =
        new HashSet<PossessableBody>();
    private readonly Dictionary<PossessableBody, int> separationFrames =
        new Dictionary<PossessableBody, int>();
    private readonly List<PossessableBody> blockedTargetBuffer =
        new List<PossessableBody>();

    private readonly Dictionary<PossessableBody, Vector3> bouncyBallSpawnPositions =
        new Dictionary<PossessableBody, Vector3>();
    private BouncyBallCheckpointSession checkpointSession;

    private bool HasBouncyBallCheckpointInCurrentScene =>
        enableBouncyBallCheckpoints && checkpointSession != null &&
        checkpointSession.HasCheckpoint &&
        checkpointSession.ScenePath == gameObject.scene.path;

    private sealed class BoxHandoffCollision
    {
        public Collider2D Box;
        public Collider2D Recipient;
        public int SeparatedFrames;
    }

    // Independent of possession locks: a later transfer must not leave an old
    // box/recipient pair permanently ignoring each other.
    private readonly List<BoxHandoffCollision> boxHandoffCollisions =
        new List<BoxHandoffCollision>();

    private float horizontalInput;
    private float verticalInput;
    private bool actionRequested;
    // Q pops Bubble or leaves Fan. Spider cannot manually return to Star.
    private bool releaseRequested;
    // Queue hazard-triggered bubble pops separately from player input.
    private bool bubblePopRequested;
    private float fanRepossessBlockedUntil;
    private bool restartRequested;

    private static bool hasCheckpoint;
    private static string checkpointScene;
    private static string checkpointId;
    private static Vector3 checkpointPosition;

    public bool HasCheckpointInCurrentScene =>
        hasCheckpoint &&
        checkpointScene == gameObject.scene.path;

    public bool IsCurrentCheckpoint(string id)
    {
        return HasCheckpointInCurrentScene && checkpointId == id;
    }

    public bool IsCurrentBouncyBallCheckpoint(string ballName)
    {
        return !HasCheckpointInCurrentScene && HasBouncyBallCheckpointInCurrentScene &&
            checkpointSession.BallName == ballName;
    }

    // Public so main-menu level entry can also clear the session for a fresh run.
    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void ResetCheckpointSession()
    {
        Level03ChapterFlow.ClearSession();
        hasCheckpoint = false;
        checkpointScene = null;
        checkpointId = null;
        checkpointPosition = Vector3.zero;
        BouncyBallCheckpointSession.ClearCurrent();
        AdvancedCheckpointController.ClearSession();
        SmileFaceFinalRoute.ClearSession();
        SeesawRoomSupplies.ClearDemonstrationSession();
    }

    public void SetCheckpoint(string id, Vector3 position, bool showFeedback = true)
    {
        if (isDead || restartRequested || string.IsNullOrWhiteSpace(id))
        {
            return;
        }

        hasCheckpoint = true;
        checkpointScene = gameObject.scene.path;
        checkpointId = id;
        checkpointPosition = position;

        Debug.Log($"check point activated:{id}", this);
        AnalyticsManager.Instance?.TrackCheckpoint(id, currentBody);
        if (showFeedback) CheckpointFeedback.ShowSaved();
    }

    // ===================================================================
    // Touch input API: UI buttons use these methods without changing physics logic.
    // ===================================================================

    /// <summary>Space: Star jump / SpikeWall fire. Requests an active ability only.</summary>
    public void PressTouchAction()
    {
        if (!isActiveAndEnabled || isDead || restartRequested || Time.timeScale <= 0f)
        {
            return;
        }

        actionRequested = true;
    }

    /// <summary>
    /// Q / Release: leave the current form.
    /// Bubble uses PopBubble to restore Star; Fan uses LeaveFan. Spider cannot release.
    /// </summary>
    public void RequestRelease()
    {
        if (currentBody != null && currentBody.Form == BodyForm.Spider) return;
        if (!isActiveAndEnabled ||
            isDead ||
            restartRequested ||
            Time.timeScale == 0f)
        {
            return;
        }

        releaseRequested = true;
    }

    /// <summary>
    /// Toggle the Fan's wind (F on the keyboard): press once for on, again for off.
    /// Only applies while possessing Fan, matching the form-specific firing behavior.
    /// </summary>
    public void PressTouchBlow() => ToggleFanWind();

    private void ToggleFanWind()
    {
        if (!isActiveAndEnabled ||
            isDead ||
            restartRequested ||
            Time.timeScale == 0f ||
            currentBody == null ||
            currentBody.Form != BodyForm.Fan)
        {
            return;
        }

        if (currentBody.TryGetComponent(out FanBlower blower))
        {
            blower.ToggleBlow();
        }
    }

    /// <summary>Open the same restart choices as the R key.</summary>
    private void OpenRestartMenu()
    {
        if (!isActiveAndEnabled || restartRequested || (!isDead && Time.timeScale <= 0f)) return;
        if (restartMenu == null) restartMenu = gameObject.AddComponent<RestartMenuUI>();
        restartMenu.Show(this);
    }

    public bool ConfirmManualRestart(bool clearCheckpoint)
    {
        if (!isActiveAndEnabled || restartRequested) return false;
        if (gameObject.scene.buildIndex < 0)
        {
            Debug.LogError("Add the current scene to the enabled build scene list before restarting.", this);
            return false;
        }
        if (!clearCheckpoint && !HasSavedCheckpoint && GetComponent<Level03ChapterFlow>() == null) return false;
        AnalyticsManager.Instance?.TrackManualRestart(clearCheckpoint ? "restart_level" : "retry_checkpoint");
        if (clearCheckpoint) ResetCheckpointSession();
        RequestRestart();
        return true;
    }

    public void ClearInputForRestartMenu()
    {
        horizontalInput = verticalInput = 0f;
        actionRequested = releaseRequested = false;
    }

    // A scene's fall-recovery zone can return to its saved Star checkpoint
    // without recording a death, a manual retry, or reloading solved mechanisms.
    public bool TryReturnToStarCheckpoint(string expectedCheckpoint)
    {
        if (!isActiveAndEnabled || isDead || restartRequested || Time.timeScale <= 0f ||
            !IsCurrentCheckpoint(expectedCheckpoint) || currentBody == null ||
            initialBody == null || !initialBody.IsReady || initialBody.Form != BodyForm.Star ||
            (currentBody.Form != BodyForm.Star && currentBody.Form != BodyForm.Bubble &&
             currentBody.Form != BodyForm.Spider)) return false;
        if (currentBody.Form != BodyForm.Star)
        {
            if (currentBody.TryGetComponent(out HexagonSurfaceMovement climbing)) climbing.Release();
            PopBubble();
        }
        ClearPossessionContacts();
        ClearInputForRestartMenu();
        bubblePopRequested = false;
        currentBody.transform.position = checkpointPosition;
        currentBody.Body.position = checkpointPosition;
        currentBody.Body.linearVelocity = Vector2.zero;
        currentBody.Body.angularVelocity = 0f;
        Physics2D.SyncTransforms();
        BlockCurrentContacts();
        return true;
    }

    public void ResumeAfterRestartMenu(float pausedDuration)
    {
        // Death recovery also uses unscaled time; browsing the menu must not consume its delay.
        if (isDead) deathRestartTime += pausedDuration;
        ClearInputForRestartMenu();
    }

    private void Start()
    {
        mobileControls = GetComponent<MobileFormControls>();
        silkControls = SpiderSilkAimControl.Create(this);
        if (initialBody == null ||
            !initialBody.isActiveAndEnabled ||
            !initialBody.IsReady)
        {
            Debug.LogError(
                "Assign a configured, active initial body.",
                this
            );

            enabled = false;
            return;
        }

        if (gameObject.scene.name != "Mainmenu")
        {
            CheckpointFeedback.Initialize(this);
        }

        // Advanced checkpoints choose a fixed host and restore completed mechanisms.
        // All scene Awakes have finished before this startup-only ownership handoff.
        if (TryGetComponent(out AdvancedCheckpointController advancedCheckpoints) &&
            advancedCheckpoints.TryRestore(out PossessableBody checkpointBody))
        {
            initialBody.SetOwner(null);
            if (checkpointBody != initialBody) initialBody.gameObject.SetActive(false);
            currentBody = checkpointBody;
            currentBody.SetOwner(this);
            BlockCurrentContacts();
            BeginAnalyticsForCurrentBody();
            return;
        }

        if (enableBouncyBallCheckpoints)
        {
            checkpointSession = BouncyBallCheckpointSession.Instance;
            CacheBouncyBallSpawnPositions();
            // Existing positional checkpoints retain priority over ball respawns.
            if (!HasCheckpointInCurrentScene && TryRestoreBouncyBallCheckpoint())
            {
                BeginAnalyticsForCurrentBody();
                return;
            }
        }

        if (HasCheckpointInCurrentScene)
        {
            initialBody.transform.position = checkpointPosition;
            initialBody.Body.position = (Vector2)checkpointPosition;
            initialBody.Body.linearVelocity = Vector2.zero;
            initialBody.Body.angularVelocity = 0f;

            Physics2D.SyncTransforms();
        }

        if (IntroSceneExit.TryRestoreReturn(this, out PossessableBody returnHost))
        {
            initialBody.SetOwner(null);
            if (returnHost != initialBody) initialBody.gameObject.SetActive(false);
            currentBody = returnHost;
            currentBody.SetOwner(this);
            BlockCurrentContacts();
            BeginAnalyticsForCurrentBody();
            return;
        }

        // Existing checkpoint respawns keep their original Star behavior.
        bool enterStartingHost = !HasCheckpointInCurrentScene && startingHost != null;
        if (enterStartingHost &&
            (initialBody.Form != BodyForm.Star || startingHost == initialBody ||
             startingHost.Form == BodyForm.Star || !startingHost.isActiveAndEnabled ||
             !startingHost.IsReady || startingHost.gameObject.scene != gameObject.scene))
        {
            Debug.LogError("Starting Host must be an active, configured non-Star body in this scene, with Initial Body set to the Star.", this);
            enabled = false;
            return;
        }

        currentBody = initialBody;
        currentBody.SetOwner(this);
        if (enterStartingHost)
        {
            TransferTo(startingHost);
        }

        BeginAnalyticsForCurrentBody();
    }

    private void Update()
    {
        if (restartRequested)
        {
            Time.timeScale = 1f;
            var chapter = GetComponent<Level03ChapterFlow>();
            if (chapter != null) SceneManager.LoadScene(chapter.RetryScene);
            else SceneManager.LoadScene(gameObject.scene.buildIndex);
            return;
        }

        horizontalInput = 0f;
        verticalInput = 0f;
        Keyboard keyboard = Keyboard.current;

        bool isBox = currentBody != null && currentBody.Form == BodyForm.Box;
        bool touchMode = mobileControls != null && mobileControls.MobileMode;
        UpdateBoxMouseInput(isBox && !touchMode);

        if (restartMenu != null && restartMenu.IsOpen)
        {
            if (MenuEscapeInput.TryConsume() || (keyboard != null && keyboard.rKey.wasPressedThisFrame))
                restartMenu.Close();
            return;
        }

        if (keyboard != null && keyboard.rKey.wasPressedThisFrame)
        {
            OpenRestartMenu();
            return;
        }

        if (isDead)
        {
            actionRequested = false;

            if (Time.unscaledTime >= deathRestartTime)
            {
                RequestRestart();
            }

            return;
        }

        // An inactive host can still display restart choices (for example, a finale).
        if (currentBody == null || !currentBody.isActiveAndEnabled) return;

        if (currentBody != null &&
            currentBody.Form == BodyForm.gravityBall)
        {
            horizontalInput = 0f;
            verticalInput = 0f;
            actionRequested = false;
            releaseRequested = false;
            return;
        }

        // ---- Keyboard input (skip this block when no keyboard is available) ----
        // Do not return and clear actionRequested when keyboard is null:
        // that would discard a jump requested by a touch button on the next frame.
        if (keyboard != null)
        {
            if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed)
            {
                horizontalInput -= 1f;
            }

            if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed)
            {
                horizontalInput += 1f;
            }

            if (keyboard.qKey.wasPressedThisFrame)
            {
                // Q pops Bubble or leaves Fan; Spider ignores this request.
                RequestRelease();
            }

            if (keyboard.spaceKey.wasPressedThisFrame)
            {
                // Space requests active abilities only: Star jump or SpikeWall fire.
                actionRequested = true;
            }
        }

        Mouse mouse = touchMode ? null : Mouse.current;
        bool isFan = currentBody != null && currentBody.Form == BodyForm.Fan;
        if (isFan && ((keyboard != null && keyboard.fKey.wasPressedThisFrame) ||
            (mouse != null && mouse.leftButton.wasPressedThisFrame && IsGameplayMousePress(mouse))))
        {
            ToggleFanWind();
        }

        if (currentBody != null && (isFan || currentBody.Form == BodyForm.Bubble) &&
            mouse != null && mouse.rightButton.wasPressedThisFrame && IsGameplayMousePress(mouse))
        {
            RequestRelease();
        }

        bool upHeld = keyboard != null && (isBox ? keyboard.jKey : keyboard.wKey).isPressed;
        bool downHeld = keyboard != null && (isBox ? keyboard.kKey : keyboard.sKey).isPressed;

        // Combine equivalent bindings before subtracting opposing directions.
        if (touchMode)
        {
            horizontalInput += mobileControls.Movement.x;
            if (currentBody != null && currentBody.Form == BodyForm.Bubble && currentBody.IsInWater)
                verticalInput += mobileControls.Movement.y;
            upHeld |= isBox && mobileControls.GrowHeld;
            downHeld |= isBox && mobileControls.ShrinkHeld;
        }

        if (upHeld || mouseGrowHeld)
        {
            verticalInput += 1f;
        }

        if (downHeld || mouseShrinkHeld)
        {
            verticalInput -= 1f;
        }

        // Opposing directions cancel; combined keyboard/touch input stays within [-1, 1].
        horizontalInput = Mathf.Clamp(horizontalInput, -1f, 1f);
        verticalInput = Mathf.Clamp(verticalInput, -1f, 1f);

        if (silkControls != null)
            silkControls.ProcessDesktopInput(mouse, keyboard, mouse != null && IsGameplayMousePress(mouse));
    }

    private void UpdateBoxMouseInput(bool isBox)
    {
        Mouse mouse = Mouse.current;
        if (!isBox || mouse == null || isDead || Time.timeScale == 0f ||
            (restartMenu != null && restartMenu.IsOpen))
        {
            mouseGrowHeld = mouseShrinkHeld = false;
            return;
        }

        // Only accept presses that begin in gameplay. Dragging off a HUD button
        // while still holding the mouse must not start resizing the Box.
        bool leftPressed = mouse.leftButton.wasPressedThisFrame;
        bool rightPressed = mouse.rightButton.wasPressedThisFrame;
        if (leftPressed || rightPressed)
        {
            bool inGameplay = IsGameplayMousePress(mouse);
            if (leftPressed) mouseGrowHeld = inGameplay;
            if (rightPressed) mouseShrinkHeld = inGameplay;
        }

        mouseGrowHeld &= mouse.leftButton.isPressed;
        mouseShrinkHeld &= mouse.rightButton.isPressed;
    }

    private bool IsGameplayMousePress(Mouse mouse)
    {
        EventSystem events = EventSystem.current;
        if (events == null)
            return true;

        mouseHits.Clear();
        events.RaycastAll(new PointerEventData(events) { position = mouse.position.ReadValue() }, mouseHits);
        return mouseHits.Count == 0;
    }

    private void FixedUpdate()
    {
        UpdateBoxHandoffCollisions();
        if (currentBody == null || !currentBody.isActiveAndEnabled || restartRequested || isDead)
        {
            return;
        }

        Bounds bodyBounds = currentBody.BodyCollider.bounds;

        if (useHeightLimit)
        {
            float activeMaximumHeight =
                currentBody.Form == BodyForm.BouncyBall
                    ? ballMaximumHeight
                    : maximumHeight;

            if (bodyBounds.max.y < minimumHeight)
            {
                KillControlledBody(
                    currentBody,
                    AnalyticsDeathCause.OutOfBoundsLow
                );
                return;
            }

            if (bodyBounds.min.y > activeMaximumHeight)
            {
                KillControlledBody(
                    currentBody,
                    AnalyticsDeathCause.OutOfBoundsHigh
                );
                return;
            }
        }

        // Keep keyboard exits and hazard pops ahead of pending possession.
        bool shouldPopBubble =
            bubblePopRequested && currentBody.Form == BodyForm.Bubble;
        bubblePopRequested = false;

        bool shouldRelease = releaseRequested;
        releaseRequested = false;

        // Only Bubble can pop back to Star.
        bool releaseToStar =
            shouldRelease &&
            currentBody.Form == BodyForm.Bubble;

        if (shouldPopBubble || releaseToStar)
        {
            PopBubble();
            return;
        }

        if (shouldRelease && currentBody.Form == BodyForm.Fan)
        {
            LeaveFan();
            return;
        }

        UpdateContactLocks();

        if (pendingTarget != null)
        {
            PossessableBody source = pendingSource;
            PossessableBody target = pendingTarget;
            pendingSource = null;
            pendingTarget = null;

            if (CanCompletePossession(source, target))
            {
                TransferTo(target);
            }
        }

        if (currentBody.Form == BodyForm.Spider)
        {
            bool pulling = currentBody.TryGetComponent(out SpiderSilkAbility silk) && silk.TickPhysics();
            if (!pulling && currentBody.TryGetComponent(
                out HexagonSurfaceMovement hexagon))
            {
                hexagon.Tick(horizontalInput);
            }

            actionRequested = false;
            return;
        }

        Rigidbody2D body = currentBody.Body;
        Vector2 velocity = body.linearVelocity;
        bool inWater = currentBody.IsInWater;

        switch (currentBody.Form)
        {
            case BodyForm.Star:
                {
                    float speed = currentBody.MoveSpeed;

                    if (inWater)
                    {
                        speed *= starWaterSpeedMultiplier;
                    }

                    velocity.x = horizontalInput * speed;

                    if (actionRequested &&
                        velocity.y <= 0.1f &&
                        currentBody.IsGrounded())
                    {
                        velocity.y = currentBody.JumpSpeed *
                            (inWater ? starWaterJumpMultiplier : 1f);
                    }

                    break;
                }

            case BodyForm.Box:
                {
                    // Scaling rebuilds physics contacts. Read grounding first
                    // so holding J/K cannot cancel this step's movement input.
                    bool isGrounded = currentBody.IsGrounded();
                    if (currentBody.TryGetComponent(out BoxResizeAbility resize))
                    {
                        resize.Tick(isGrounded);
                    }

                    if (isGrounded)
                    {
                        float speed = currentBody.MoveSpeed;

                        if (inWater)
                        {
                            speed *= boxWaterSpeedMultiplier;
                        }

                        velocity.x = horizontalInput * speed;
                    }

                    break;
                }

            case BodyForm.Bubble:
                {
                    if (inWater)
                    {
                        Vector2 swimInput = Vector2.ClampMagnitude(
                            new Vector2(horizontalInput, verticalInput),
                            1f
                        );

                        Vector2 targetVelocity =
                            swimInput *
                            currentBody.MoveSpeed *
                            bubbleWaterSpeedMultiplier;

                        targetVelocity = currentBody.RemoveBubbleWallPush(
                            targetVelocity
                        );

                        float acceleration = swimInput.sqrMagnitude > 0f
                            ? swimAcceleration
                            : swimBraking;

                        velocity = Vector2.MoveTowards(
                            velocity,
                            targetVelocity,
                            acceleration * Time.fixedDeltaTime
                        );
                    }
                    else
                    {
                        velocity.x = horizontalInput * currentBody.MoveSpeed;
                        velocity.y = Mathf.Min(velocity.y, maximumRiseSpeed);
                    }

                    velocity = currentBody.RemoveBubbleWallPush(velocity);
                    break;
                }

            case BodyForm.SpikeWall:
                {
                    bool hasShooter = currentBody.TryGetComponent(
                        out SpikeShooterAbility shooter);

                    // Pressing left or right turns the spikes to that side.
                    if (hasShooter && horizontalInput != 0f)
                    {
                        shooter.SetFacing(horizontalInput > 0f);
                    }

                    if (currentBody.IsGrounded())
                    {
                        velocity.x = horizontalInput * currentBody.MoveSpeed;
                    }

                    if (hasShooter && actionRequested)
                    {
                        shooter.TryFire();
                    }

                    break;
                }

            case BodyForm.gravityBall:
                {
                    // keep the small ball rolling/player don control
                    actionRequested = false;
                    releaseRequested = false;
                    return;
                }

            case BodyForm.Fan:
                {
                    if (currentBody.IsGrounded())
                    {
                        velocity.x = horizontalInput * currentBody.MoveSpeed;
                    }

                    break;
                }

            case BodyForm.BouncyBall:
                {
                    float targetSpeed =
                        horizontalInput *
                        currentBody.MoveSpeed *
                        (inWater ? ballWaterSpeedMultiplier : 1f);

                    float acceleration = Mathf.Abs(horizontalInput) > 0f
                        ? ballAcceleration
                        : ballBraking;

                    velocity.x = Mathf.MoveTowards(
                        velocity.x,
                        targetSpeed,
                        acceleration * Time.fixedDeltaTime
                    );

                    break;
                }
        }

        if (currentBody.Form == BodyForm.Box)
        {
            velocity = RemoveLockedBoxPush(velocity);
        }

        body.linearVelocity = velocity;
        actionRequested = false;
    }

    public void RequestRestart()
    {
        if (restartRequested)
        {
            return;
        }

        if (gameObject.scene.buildIndex < 0)
        {
            Debug.LogError(
                "Add the current scene to the enabled build scene list before restarting.",
                this
            );
            return;
        }

        restartRequested = true;
        bubblePopRequested = false;
        pendingSource = null;
        pendingTarget = null;
        horizontalInput = 0f;
        actionRequested = false;
    }

    public void KillControlledBody(
        PossessableBody hitBody,
        AnalyticsDeathCause deathCause = AnalyticsDeathCause.Unknown,
        float restartDelayOverride = -1f)
    {
        if (!isActiveAndEnabled ||
            isDead ||
            restartRequested ||
            hitBody == null ||
            hitBody != currentBody ||
            Time.timeScale == 0f)
        {
            return;
        }

        AnalyticsManager.Instance?.TrackDeath(hitBody, deathCause);

        LastDeathCause = deathCause;
        if (gameObject.scene.name == "IntroSpider")
        {
            IntroSpiderDeathCount++;
            IsFirstIntroSpiderDeath = IntroSpiderDeathCount == 1;
        }
        isDead = true;
        bubblePopRequested = false;
        pendingSource = null;
        pendingTarget = null;
        horizontalInput = 0f;
        actionRequested = false;

        float activeDeathDelay = restartDelayOverride >= 0f
            ? restartDelayOverride
            : deathDelay;
        if (quickRespawn)
        {
            activeDeathDelay = quickRespawnSeconds;
            CheckpointFeedback.ShowRespawning();
        }
        deathRestartTime = Time.unscaledTime + activeDeathDelay;
        Time.timeScale = 0f;
    }

    public void RequestPossession(
        PossessableBody source,
        PossessableBody target)
    {
        if (!isActiveAndEnabled ||
            restartRequested ||
            isDead ||
            source != currentBody ||
            target == currentBody ||
            blockedTargets.Contains(target) ||
            pendingTarget != null ||
            !target.isActiveAndEnabled ||
            !target.IsReady)
        {
            return;
        }

        // Block re-entering a fan right after leaving one.
        if (target.Form == BodyForm.Fan &&
            Time.time < fanRepossessBlockedUntil)
        {
            return;
        }

        pendingSource = source;
        pendingTarget = target;
    }

    private void OnDisable()
    {
        if (silkControls != null) silkControls.CancelGesture();
        if (currentBody != null && currentBody.TryGetComponent(out SpiderSilkAbility silk)) silk.Cancel();
        mouseGrowHeld = mouseShrinkHeld = false;
        if (restartMenu != null) restartMenu.Close();
        RestoreBoxHandoffCollisions();
        bubblePopRequested = false;
        ClearPossessionContacts();

        if (isDead)
        {
            Time.timeScale = 1f;
        }
    }

    public void RequestBubblePop(PossessableBody hitBody)
    {
        if (!isActiveAndEnabled ||
            isDead ||
            restartRequested ||
            Time.timeScale == 0f ||
            hitBody == null ||
            hitBody != currentBody ||
            hitBody.Form != BodyForm.Bubble)
        {
            return;
        }

        // E and bubble hazards share this queue, independently of Space actions.
        // FixedUpdate processes it before a pending possession.
        bubblePopRequested = true;
    }

    private void PopBubble()
    {
        actionRequested = false;
        releaseRequested = false;
        bubblePopRequested = false;

        if (initialBody == null ||
            !initialBody.IsReady ||
            initialBody.Form != BodyForm.Star)
        {
            Debug.LogError(
                "Popping a bubble requires a valid initial star body.",
                this
            );

            return;
        }

        PossessableBody bubble = currentBody;
        Vector2 releasePosition = bubble.Body.position;
        Vector2 releaseVelocity = bubble.Body.linearVelocity;

        ClearPossessionContacts();

        // Remove upward momentum so the released star starts falling.
        releaseVelocity.y = Mathf.Min(releaseVelocity.y, 0f);

        pendingTarget = null;

        bubble.SetOwner(null);

        // Existing loaned bodies return first; never also clone the same body.
        bool spawnedReplacement = false;
        if (bubble.TryGetComponent(out ReturnToSpawnOnLeave respawner))
        {
            respawner.ReturnToSpawn();
        }
        else
        {
            spawnedReplacement = bubble.Form == BodyForm.Bubble &&
                bubble.TryGetComponent(out BubbleRespawnOnPop popRespawner) &&
                popRespawner.TrySpawnReplacement();
            bubble.gameObject.SetActive(false);
        }

        // Position the inactive star before restoring its physics and visuals.
        Transform starTransform = initialBody.transform;
        starTransform.position = new Vector3(
            releasePosition.x,
            releasePosition.y,
            starTransform.position.z
        );

        initialBody.gameObject.SetActive(true);
        initialBody.Body.position = releasePosition;
        initialBody.Body.linearVelocity = releaseVelocity;
        initialBody.Body.angularVelocity = 0f;

        currentBody = initialBody;
        currentBody.SetOwner(this);
        AnalyticsManager.Instance?.ChangeControlledForm(
            bubble.Form,
            currentBody.Form,
            currentBody.Body.position,
            bubble.Form == BodyForm.Bubble ? "bubble_pop" : "leave_form"
        );
        BlockCurrentContacts();

        if (spawnedReplacement)
        {
            Destroy(bubble.gameObject);
        }

        Debug.Log("Bubble popped. Returned to star form.", currentBody);
    }

    public bool RestoreStarAfterFanPuzzle(Vector2 fallbackPosition)
    {
        if (initialBody == null || !initialBody.IsReady || initialBody.Form != BodyForm.Star ||
            isDead || restartRequested) return false;
        if (currentBody != null && currentBody.Form != BodyForm.Fan) return false;
        if (currentBody != null && currentBody.isActiveAndEnabled)
        {
            LeaveFan();
            releaseRequested = false;
            return currentBody == initialBody;
        }
        initialBody.gameObject.SetActive(true);
        initialBody.Body.position = fallbackPosition;
        initialBody.Body.linearVelocity = Vector2.zero;
        initialBody.Body.angularVelocity = 0f;
        return TryRecoverMissingHost(initialBody);
    }

    // The elevator owns movement while the spent ball shell opens. This handoff
    // also works while this controller is temporarily disabled for the ride.
    public bool ReleaseBouncyShellForElevator(PossessableBody expectedBall, out PossessableBody star)
    {
        star = null;
        if (isDead || restartRequested || currentBody != expectedBall || expectedBall == null ||
            expectedBall.Form != BodyForm.BouncyBall || initialBody == null || !initialBody.IsReady ||
            initialBody.Form != BodyForm.Star) return false;

        Vector2 position = expectedBall.Body.position;
        ClearPossessionContacts();
        pendingSource = pendingTarget = null;
        bubblePopRequested = releaseRequested = actionRequested = false;
        horizontalInput = verticalInput = 0f;
        expectedBall.SetOwner(null);
        initialBody.transform.position = new Vector3(position.x, position.y, initialBody.transform.position.z);
        initialBody.gameObject.SetActive(true);
        initialBody.Body.position = position;
        initialBody.Body.linearVelocity = Vector2.zero;
        initialBody.Body.angularVelocity = 0f;
        currentBody = initialBody;
        currentBody.SetOwner(this);
        expectedBall.gameObject.SetActive(false);
        BlockCurrentContacts();
        AnalyticsManager.Instance?.ChangeControlledForm(expectedBall.Form, currentBody.Form, position, "leave_form");
        PossessionTransferred?.Invoke(expectedBall, currentBody);
        star = currentBody;
        return true;
    }

    private void LeaveFan()
    {
        if (initialBody == null ||
            !initialBody.IsReady ||
            initialBody.Form != BodyForm.Star)
        {
            Debug.LogError(
                "Leaving a fan requires a valid initial star body.",
                this
            );

            return;
        }

        PossessableBody fan = currentBody;
        Vector2 releasePosition = fan.Body.position;
        Vector2 releaseVelocity = fan.Body.linearVelocity;

        pendingTarget = null;

        if (fan.TryGetComponent(out HexagonSurfaceMovement hexagon))
        {
            hexagon.Release();
        }

        // Fan stays in the world and keeps blowing its last direction.
        fan.SetOwner(null);

        if (fanRepossessCooldown > 0f)
        {
            fanRepossessBlockedUntil = Time.time + fanRepossessCooldown;
        }

        Transform starTransform = initialBody.transform;
        starTransform.position = new Vector3(
            releasePosition.x,
            releasePosition.y,
            starTransform.position.z
        );

        initialBody.gameObject.SetActive(true);
        initialBody.Body.position = releasePosition;
        initialBody.Body.linearVelocity = releaseVelocity;
        initialBody.Body.angularVelocity = 0f;

        currentBody = initialBody;
        currentBody.SetOwner(this);
        AnalyticsManager.Instance?.ChangeControlledForm(
            fan.Form,
            currentBody.Form,
            currentBody.Body.position,
            "leave_form"
        );
        BlockTarget(fan);
        actionRequested = false;
    }

    // A room supply can replace a host that was destroyed or disabled, without
    // leaving the controller pointing at a destroyed object and the Star inactive.
    public bool TryRecoverMissingHost(PossessableBody replacement)
    {
        if (!isActiveAndEnabled || isDead || restartRequested || (currentBody != null && currentBody.isActiveAndEnabled) ||
            replacement == null || !replacement.isActiveAndEnabled || !replacement.IsReady)
            return false;
        ClearPossessionContacts();
        pendingSource = pendingTarget = null;
        bubblePopRequested = releaseRequested = actionRequested = false;
        horizontalInput = verticalInput = 0f;
        if (currentBody != null) currentBody.SetOwner(null);
        currentBody = replacement;
        currentBody.SetOwner(this);
        BlockCurrentContacts();
        return true;
    }

    public bool TryEnterSpiderAtGate(PossessableBody spider)
    {
        if (!isActiveAndEnabled || isDead || restartRequested || Time.timeScale <= 0f ||
            currentBody == null || spider == null || spider.Form != BodyForm.Spider ||
            spider.gameObject.scene != gameObject.scene) return false;
        if (currentBody == spider) return true;
        spider.gameObject.SetActive(true);
        if (!spider.IsReady) return false;
        PossessableBody previous = currentBody;
        Vector2 position = previous.Body.position;
        spider.GetComponent<HexagonSurfaceMovement>().Release();
        spider.transform.position = new Vector3(position.x, position.y, spider.transform.position.z);
        spider.Body.position = position;
        spider.Body.linearVelocity = Vector2.zero;
        spider.Body.angularVelocity = 0f;
        Physics2D.SyncTransforms();
        TransferTo(spider);
        if (previous != null && previous.Form != BodyForm.Star) previous.gameObject.SetActive(false);
        ClearInputForRestartMenu();
        return true;
    }

    private void TransferTo(PossessableBody target)
    {
        bubblePopRequested = false;
        PossessableBody previousBody = currentBody;

        if (previousBody.Form == BodyForm.Box)
        {
            // Leaving a host ends its horizontal drive, including during J + move.
            Vector2 previousVelocity = previousBody.Body.linearVelocity;
            previousVelocity.x = 0f;
            previousBody.Body.linearVelocity = previousVelocity;
        }

        if (previousBody.TryGetComponent(
            out HexagonSurfaceMovement previousHexagon))
        {
            previousHexagon.Release();
        }

        previousBody.SetOwner(null);

        // Transfer ownership successfully first.
        currentBody = target;
        currentBody.SetOwner(this);
        HelpBookUnlocks.RecordPossession(currentBody.Form);
        BeginBoxHandoff(previousBody, currentBody);
        AnalyticsManager.Instance?.ChangeControlledForm(
            previousBody.Form,
            currentBody.Form,
            currentBody.Body.position,
            "possession"
        );
        ActivateBouncyBallCheckpoint(currentBody);

        horizontalInput = 0f;
        verticalInput = 0f;
        actionRequested = false;
        releaseRequested = false;

        bool starEnteredHost = previousBody == initialBody;
        bool destroyedPreviousBody = false;

        if (starEnteredHost)
        {
            // Keep Star available so it can be restored when Bubble pops.
            previousBody.gameObject.SetActive(false);
        }
        else if (previousBody.Form == BodyForm.gravityBall ||
            previousBody.Form == BodyForm.Spider)
        {
            // Loaned spider/ball with ReturnToSpawnOnLeave goes back to spawn.
            if (previousBody.TryGetComponent(out ReturnToSpawnOnLeave respawner))
            {
                respawner.ReturnToSpawn();
            }
            else
            {
                UnblockTarget(previousBody);
                previousBody.gameObject.SetActive(false);
                Destroy(previousBody.gameObject);
                destroyedPreviousBody = true;
            }
        }

        if (!starEnteredHost && !destroyedPreviousBody)
        {
            BlockTarget(previousBody);
        }

        // A newly possessed body can already be touching several forms. Those
        // contacts must end before any of them can start another transfer.
        BlockCurrentContacts();

        // Do not carry a jump press into a newly possessed body.
        actionRequested = false;

        // Non-star hosts remain in the world. Their own ability/physics decides
        // how they behave while unpossessed.

        Debug.Log($"Possessed {currentBody.Form}.", currentBody);
        PossessionTransferred?.Invoke(previousBody, currentBody);
    }

    private void BeginBoxHandoff(PossessableBody previous, PossessableBody next)
    {
        if (previous.Form != BodyForm.Box ||
            (next.Form != BodyForm.Bubble && next.Form != BodyForm.BouncyBall))
        {
            return;
        }

        Collider2D box = previous.BodyCollider;
        Collider2D recipient = next.BodyCollider;
        if (!IsActiveCollider(box) || !IsActiveCollider(recipient) ||
            Physics2D.GetIgnoreCollision(box, recipient))
        {
            // Do not take ownership of an exclusion configured by another system.
            return;
        }

        // Release only the old host's pressure. Terrain and other bodies remain solid.
        Physics2D.IgnoreCollision(box, recipient, true);
        boxHandoffCollisions.Add(new BoxHandoffCollision
        {
            Box = box,
            Recipient = recipient
        });
    }

    private void UpdateBoxHandoffCollisions()
    {
        for (int i = boxHandoffCollisions.Count - 1; i >= 0; i--)
        {
            BoxHandoffCollision pair = boxHandoffCollisions[i];
            if (!IsActiveCollider(pair.Box) || !IsActiveCollider(pair.Recipient))
            {
                // Disabling just a collider can retain the exclusion when it is re-enabled.
                if (pair.Box != null && pair.Recipient != null)
                    Physics2D.IgnoreCollision(pair.Box, pair.Recipient, false);
                boxHandoffCollisions.RemoveAt(i);
                continue;
            }

            Bounds clearance = pair.Recipient.bounds;
            clearance.Expand(possessionSeparationDistance * 2f);
            if (clearance.Intersects(pair.Box.bounds))
            {
                pair.SeparatedFrames = 0;
                continue;
            }

            pair.SeparatedFrames++;
            if (pair.SeparatedFrames < possessionSeparationFrames)
            {
                continue;
            }

            Physics2D.IgnoreCollision(pair.Box, pair.Recipient, false);
            boxHandoffCollisions.RemoveAt(i);
        }
    }

    private void RestoreBoxHandoffCollisions()
    {
        foreach (BoxHandoffCollision pair in boxHandoffCollisions)
        {
            if (pair.Box != null && pair.Recipient != null)
            {
                Physics2D.IgnoreCollision(pair.Box, pair.Recipient, false);
            }
        }

        boxHandoffCollisions.Clear();
    }

    private static bool IsActiveCollider(Collider2D collider)
    {
        return collider != null && collider.enabled &&
            collider.gameObject.activeInHierarchy;
    }

    private void CacheBouncyBallSpawnPositions()
    {
        bouncyBallSpawnPositions.Clear();

        PossessableBody[] bodies = FindObjectsByType<PossessableBody>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None
        );

        foreach (PossessableBody body in bodies)
        {
            if (body != null &&
                body.gameObject.scene == gameObject.scene &&
                body.Form == BodyForm.BouncyBall)
            {
                bouncyBallSpawnPositions[body] = body.transform.position;
                CheckpointFeedback.RegisterMarker(body.transform, body.name, true);
            }
        }
    }

    private void ActivateBouncyBallCheckpoint(PossessableBody ball)
    {
        if (!enableBouncyBallCheckpoints ||
            ball == null ||
            ball.Form != BodyForm.BouncyBall ||
            isDead ||
            restartRequested)
        {
            return;
        }

        if (!bouncyBallSpawnPositions.TryGetValue(
            ball,
            out Vector3 spawnPosition))
        {
            spawnPosition = ball.transform.position;
        }

        checkpointSession = BouncyBallCheckpointSession.GetOrCreate();
        bool isNewCheckpoint = !checkpointSession.HasCheckpoint ||
            checkpointSession.ScenePath != gameObject.scene.path ||
            checkpointSession.BallName != ball.name;
        checkpointSession.Save(
            gameObject.scene.path,
            ball.name,
            spawnPosition
        );

        if (isNewCheckpoint)
        {
            AnalyticsManager.Instance?.TrackCheckpoint(ball.name, ball);
            CheckpointFeedback.ShowSaved();
        }

        Debug.Log($"Bouncy Ball checkpoint activated: {ball.name}.", ball);
    }

    private bool TryRestoreBouncyBallCheckpoint()
    {
        if (!HasBouncyBallCheckpointInCurrentScene ||
            string.IsNullOrWhiteSpace(checkpointSession.BallName))
        {
            return false;
        }

        PossessableBody checkpointBall = null;

        foreach (PossessableBody ball in bouncyBallSpawnPositions.Keys)
        {
            if (ball != null &&
                ball.name == checkpointSession.BallName &&
                ball.isActiveAndEnabled &&
                ball.IsReady)
            {
                checkpointBall = ball;
                break;
            }
        }

        if (checkpointBall == null)
        {
            Debug.LogWarning(
                $"Checkpoint ball '{checkpointSession.BallName}' was not found. " +
                "Restarting from the beginning.",
                this
            );

            BouncyBallCheckpointSession.ClearCurrent();
            return false;
        }

        checkpointBall.transform.position = checkpointSession.Position;
        checkpointBall.Body.position = (Vector2)checkpointSession.Position;
        checkpointBall.Body.linearVelocity = Vector2.zero;
        checkpointBall.Body.angularVelocity = 0f;

        initialBody.SetOwner(null);
        initialBody.gameObject.SetActive(false);

        currentBody = checkpointBall;
        currentBody.SetOwner(this);

        Physics2D.SyncTransforms();
        BlockCurrentContacts();

        Debug.Log(
            $"Respawned as Bouncy Ball at checkpoint: {checkpointBall.name}.",
            checkpointBall
        );

        return true;
    }

    private void BeginAnalyticsForCurrentBody()
    {
        if (currentBody == null)
        {
            return;
        }

        // Starting hosts, checkpoint recovery and intro-return paths may give
        // control without a contact transfer. Count the actual controlled form
        // independently of whether analytics collection is enabled.
        HelpBookUnlocks.RecordPossession(currentBody.Form);

        string activeCheckpoint = AnalyticsValueNames.StartCheckpoint;
        if (HasCheckpointInCurrentScene)
        {
            activeCheckpoint = checkpointId;
        }
        else if (HasBouncyBallCheckpointInCurrentScene)
        {
            activeCheckpoint = checkpointSession.BallName;
        }

        AnalyticsManager.Instance?.BeginLevel(currentBody, activeCheckpoint);
    }

    // IntroBox's short carrying retry restores existing scene bodies after a
    // dropped cargo. It must re-lock contacts exactly like an ordinary handoff.
    public bool TryRestoreLessonBody(PossessableBody body)
    {
        if (gameObject.scene.name != "IntroBox" || !isActiveAndEnabled || isDead || restartRequested ||
            body == null || body.Form != BodyForm.Box || !body.IsReady || !body.isActiveAndEnabled ||
            body.gameObject.scene != gameObject.scene) return false;
        var previous = currentBody;
        if (previous != null) previous.SetOwner(null);
        RestoreBoxHandoffCollisions();
        ClearPossessionContacts();
        ClearInputForRestartMenu();
        bubblePopRequested = false;
        currentBody = body;
        currentBody.SetOwner(this);
        if (initialBody != null && initialBody != body) initialBody.gameObject.SetActive(false);
        BlockCurrentContacts();
        PossessionTransferred?.Invoke(previous, currentBody);
        return true;
    }

    private bool CanCompletePossession(
        PossessableBody source,
        PossessableBody target)
    {
        return source != null &&
            target != null &&
            source == currentBody &&
            source.isActiveAndEnabled &&
            source.IsReady &&
            target.isActiveAndEnabled &&
            target.IsReady &&
            !blockedTargets.Contains(target) &&
            AreCollidersClose(source.BodyCollider, target.BodyCollider);
    }

    // Spider hovers a small gap off every surface, so a strict IsTouching
    // check would never pass for it. Allow a small measured gap as well.
    private bool AreCollidersClose(Collider2D a, Collider2D b)
    {
        if (a == null || b == null)
        {
            return false;
        }

        if (a.IsTouching(b))
        {
            return true;
        }

        ColliderDistance2D separation = Physics2D.Distance(a, b);

        return separation.isValid &&
            separation.distance <= possessionTouchTolerance;
    }

    private void BlockCurrentContacts()
    {
        if (currentBody == null ||
            !currentBody.isActiveAndEnabled ||
            currentBody.BodyCollider == null)
        {
            return;
        }

        Bounds contactBounds = currentBody.BodyCollider.bounds;
        contactBounds.Expand(possessionSeparationDistance * 2f);

        Collider2D[] nearbyColliders = Physics2D.OverlapBoxAll(
            contactBounds.center,
            contactBounds.size,
            0f
        );

        foreach (Collider2D contactCollider in nearbyColliders)
        {
            if (contactCollider == null ||
                !contactCollider.TryGetComponent(
                    out PossessableBody touchingBody) ||
                touchingBody == currentBody)
            {
                continue;
            }

            BlockTarget(touchingBody);
        }
    }

    private void BlockTarget(PossessableBody target)
    {
        if (target == null || target == currentBody)
        {
            return;
        }

        blockedTargets.Add(target);
        separationFrames[target] = 0;
    }

    private Vector2 RemoveLockedBoxPush(Vector2 velocity)
    {
        // A continuously touching old host stays locked to prevent ping pong.
        // Do not turn movement input into a force that shoves that host away.
        foreach (PossessableBody target in blockedTargets)
        {
            if (target == null || target.Form != BodyForm.Box || !target.isActiveAndEnabled ||
                target.BodyCollider == null || !target.BodyCollider.enabled ||
                Physics2D.GetIgnoreCollision(currentBody.BodyCollider, target.BodyCollider))
            {
                continue;
            }

            ColliderDistance2D separation = Physics2D.Distance(currentBody.BodyCollider, target.BodyCollider);
            float towardTarget = target.BodyCollider.bounds.center.x - currentBody.BodyCollider.bounds.center.x;
            if (!separation.isValid || Mathf.Abs(separation.normal.x) < 0.65f ||
                velocity.x * towardTarget <= 0f)
            {
                continue;
            }

            float nextStepDistance = Mathf.Abs(velocity.x * separation.normal.x) * Time.fixedDeltaTime;
            if (separation.distance <= nextStepDistance + Physics2D.defaultContactOffset)
            {
                velocity.x = 0f;
            }
        }

        return velocity;
    }

    private void UpdateContactLocks()
    {
        if (blockedTargets.Count == 0 || currentBody == null)
        {
            return;
        }

        blockedTargetBuffer.Clear();
        blockedTargetBuffer.AddRange(blockedTargets);

        foreach (PossessableBody target in blockedTargetBuffer)
        {
            if (target == null ||
                !target.gameObject.activeInHierarchy ||
                target.BodyCollider == null ||
                !target.BodyCollider.enabled)
            {
                UnblockTarget(target);
                continue;
            }

            bool stillClose;
            if (currentBody.Form == BodyForm.Box && target.Form == BodyForm.Box)
            {
                // Resizing changes the AABB every step. Rearm a box after real
                // surface separation instead of requiring a 0.35-unit AABB gap.
                ColliderDistance2D separation = Physics2D.Distance(
                    currentBody.BodyCollider, target.BodyCollider);
                float clearance = Mathf.Min(possessionSeparationDistance,
                    Physics2D.defaultContactOffset * 2f);
                stillClose = !separation.isValid || separation.distance <= clearance;
            }
            else
            {
                Bounds separationBounds = currentBody.BodyCollider.bounds;
                separationBounds.Expand(possessionSeparationDistance * 2f);
                stillClose = separationBounds.Intersects(target.BodyCollider.bounds);
            }

            if (stillClose)
            {
                separationFrames[target] = 0;
                continue;
            }

            int frames = separationFrames[target] + 1;

            if (frames >= possessionSeparationFrames)
            {
                UnblockTarget(target);
            }
            else
            {
                separationFrames[target] = frames;
            }
        }
    }

    private void UnblockTarget(PossessableBody target)
    {
        blockedTargets.Remove(target);
        separationFrames.Remove(target);
    }

    private void ClearPossessionContacts()
    {
        pendingSource = null;
        pendingTarget = null;
        blockedTargets.Clear();
        separationFrames.Clear();
        blockedTargetBuffer.Clear();
    }
}
