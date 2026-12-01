using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Scene-local handoff; only the latest entry checkpoint survives scene loads.</summary>
[DefaultExecutionOrder(-100)]
public sealed class Level03ChapterFlow : MonoBehaviour
{
    public const string StartScene = "Level03-fire-rope";
    public const string WaterScene = "Level03-water";
    public const string CarrierScene = "Level03-carrier";
    public const string UCLAScene = "Level03-UCLA";
    public const string WaterCheckpoint = "Level03-water-entry";
    public const string CarrierCheckpoint = "Level03-carrier-entry";
    public const string UCLACheckpoint = "Level03-ucla-entry";
    public static readonly Vector3 WaterSpawn = new Vector3(.2f, 7.1f, 0);
    public static readonly Vector3 CarrierSpawn = new Vector3(-6, .7f, 0);
    public static readonly Vector3 UCLASpawn = new Vector3(-11, 2.7f, 0);
    enum Entry { None, Water, Carrier, UCLA }
    static Entry latestEntry;
    static string pendingArrivalScene;
    public static bool HasCheckpoint => latestEntry != Entry.None;
    public static bool HasWaterCheckpoint => latestEntry == Entry.Water;
    public static bool HasCarrierCheckpoint => latestEntry == Entry.Carrier;
    public static bool HasUCLACheckpoint => latestEntry == Entry.UCLA;
    public bool IsTransitioning { get; private set; }
    public string RetryScene => gameObject.scene.name == UCLAScene && player.HasCheckpointInCurrentScene ? UCLAScene : latestEntry == Entry.UCLA ? UCLAScene : latestEntry == Entry.Carrier ? CarrierScene : latestEntry == Entry.Water ? WaterScene : StartScene;
    PlayerPossessionController player;
    Rigidbody2D frozenBody;
    bool wasSimulated, arrival;
    Image fade;
    const float FadeSeconds = .3f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void ClearSession() { latestEntry = Entry.None; pendingArrivalScene = null; }

    void Awake()
    {
        player = GetComponent<PlayerPossessionController>();
        // Opening a linked scene directly also gives it a safe retry entry.
        if (gameObject.scene.name == WaterScene)
        {
            latestEntry = Entry.Water;
            player.SetCheckpoint(WaterCheckpoint, WaterSpawn, false);
        }
        else if (gameObject.scene.name == CarrierScene)
        {
            latestEntry = Entry.Carrier;
            player.SetCheckpoint(CarrierCheckpoint, CarrierSpawn, false);
        }
        else if (gameObject.scene.name == UCLAScene)
        {
            latestEntry = Entry.UCLA;
            // Retain the later stage checkpoint when reloading UCLA.
            if (!player.HasCheckpointInCurrentScene)
                player.SetCheckpoint(UCLACheckpoint, UCLASpawn, false);
        }
        arrival = pendingArrivalScene == gameObject.scene.name;
        if (arrival)
        {
            pendingArrivalScene = null;
            IsTransitioning = true; MakeFade(1);
        }
    }

    IEnumerator Start()
    {
        if (gameObject.scene.name == WaterScene && FindFirstObjectByType<Level03WaterCourtyard>() == null)
            gameObject.AddComponent<Level03PassageMarkers>().Initialize(gameObject.scene.name);
        if (!arrival) yield break;
        // Allow the new controller's Start to initialize its own Star before freezing it.
        while (player.CurrentBody == null) yield return null;
        FreezePlayer();
        yield return Fade(1, 0);
        RestorePlayer();
        IsTransitioning = false;
        // Scene teardown can destroy the Canvas before its Image.
        if (fade != null && fade.canvas != null) Destroy(fade.canvas.gameObject);
        fade = null;
        if (gameObject.scene.name == CarrierScene || gameObject.scene.name == UCLAScene)
            player.CheckpointFeedback.ShowSaved();
    }

    public bool TryEnterWater()
    {
        if (gameObject.scene.name != StartScene) return false;
        return BeginTransition(WaterScene, Entry.Water, false);
    }

    public bool TryEnterCarrier()
    {
        if (gameObject.scene.name != WaterScene) return false;
        var room = FindFirstObjectByType<Level03WaterRoom>();
        if (room == null || !room.LeftComplete || !room.RightComplete || player.CurrentBody == null ||
            !room.exitSensor.IsTouching(player.CurrentBody.BodyCollider)) return false;
        return BeginTransition(CarrierScene, Entry.Carrier, true);
    }

    public bool TryEnterUCLA()
    {
        if (gameObject.scene.name != CarrierScene) return false;
        var room = FindFirstObjectByType<Level03CarrierRoom>();
        if (room == null || player.CurrentBody == null ||
            !room.exitSensor.IsTouching(player.CurrentBody.BodyCollider)) return false;
        return BeginTransition(UCLAScene, Entry.UCLA, true);
    }

    bool BeginTransition(string destination, Entry checkpoint, bool useFade)
    {
        if (!isActiveAndEnabled || IsTransitioning || player == null || !player.isActiveAndEnabled ||
            player.IsDead || player.IsRestarting || Time.timeScale <= 0) return false;
        if (!Application.CanStreamedLevelBeLoaded(destination))
        {
            Debug.LogError("Enable " + destination + " in the build scene list before using this doorway.", this);
            return false;
        }
        AnalyticsManager.Instance?.TrackLevelComplete(player.CurrentBody);
        IsTransitioning = true;
        FreezePlayer();
        StartCoroutine(LoadDestination(destination, checkpoint, useFade));
        return true;
    }

    IEnumerator LoadDestination(string destination, Entry checkpoint, bool useFade)
    {
        if (useFade) { MakeFade(0); yield return Fade(0, 1); }
        else yield return new WaitForSecondsRealtime(.35f);
        // Reset transient checkpoint systems before writing the destination entry.
        PlayerPossessionController.ResetCheckpointSession();
        latestEntry = checkpoint;
        pendingArrivalScene = useFade ? destination : null;
        Time.timeScale = 1;
        SceneManager.LoadScene(destination, LoadSceneMode.Single);
    }

    void FreezePlayer()
    {
        player.ClearInputForRestartMenu();
        var body = player.CurrentBody;
        if (body != null)
        {
            frozenBody = body.Body; wasSimulated = frozenBody.simulated;
            frozenBody.linearVelocity = Vector2.zero; frozenBody.angularVelocity = 0;
            if (body.TryGetComponent(out FanBlower fan)) fan.StopBlowing();
            frozenBody.simulated = false;
        }
        player.enabled = false;
    }

    void RestorePlayer()
    {
        if (frozenBody != null) frozenBody.simulated = wasSimulated;
        frozenBody = null;
        if (player != null) { player.ClearInputForRestartMenu(); player.enabled = true; }
    }

    void MakeFade(float alpha)
    {
        var canvas = new GameObject("Chapter doorway fade", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
        canvas.transform.SetParent(transform, false);
        var c = canvas.GetComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = 32760;
        var image = new GameObject("Black", typeof(RectTransform), typeof(Image)); image.transform.SetParent(canvas.transform, false);
        var rect = image.GetComponent<RectTransform>(); rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        fade = image.GetComponent<Image>(); fade.color = new Color(0, 0, 0, alpha); fade.raycastTarget = true;
    }

    IEnumerator Fade(float from, float to)
    {
        float elapsed = 0;
        while (elapsed < FadeSeconds)
        {
            elapsed += Time.unscaledDeltaTime;
            fade.color = new Color(0, 0, 0, Mathf.Lerp(from, to, Mathf.SmoothStep(0, 1, elapsed / FadeSeconds)));
            yield return null;
        }
        fade.color = new Color(0, 0, 0, to);
    }

    void OnDisable()
    {
        StopAllCoroutines();
        if (IsTransitioning) RestorePlayer();
        IsTransitioning = false;
        // Scene teardown can destroy the Canvas before its Image.
        if (fade != null && fade.canvas != null) Destroy(fade.canvas.gameObject);
        fade = null;
    }
}
