using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Opt-in session checkpoint for the linked Level 3 rooms. No disk save.</summary>
[DefaultExecutionOrder(-100)]
public sealed class Level03ChapterFlow : MonoBehaviour
{
    public const string StartScene = "Level03-fire-rope";
    public const string WaterScene = "Level03-water";
    public const string WaterCheckpoint = "Level03-water-entry";
    public static readonly Vector3 WaterSpawn = new Vector3(.2f, 7.1f, 0);
    public static bool HasWaterCheckpoint { get; private set; }
    public bool IsTransitioning { get; private set; }
    public string RetryScene => HasWaterCheckpoint ? WaterScene : StartScene;
    PlayerPossessionController player;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void ClearSession() { HasWaterCheckpoint = false; }

    void Awake()
    {
        player = GetComponent<PlayerPossessionController>();
        if (gameObject.scene.name == WaterScene && HasWaterCheckpoint)
            player.SetCheckpoint(WaterCheckpoint, WaterSpawn, false);
    }

    public bool TryEnterWater()
    {
        if (IsTransitioning || player == null || !player.isActiveAndEnabled ||
            player.IsDead || player.IsRestarting || Time.timeScale <= 0 ||
            gameObject.scene.name != StartScene) return false;
        if (!Application.CanStreamedLevelBeLoaded(WaterScene))
        {
            Debug.LogError("Enable Level03-water in the build scene list before leaving Fire Rope.", this);
            return false;
        }
        IsTransitioning = true;
        PlayerPossessionController.ResetCheckpointSession();
        HasWaterCheckpoint = true;
        player.ClearInputForRestartMenu();
        var body = player.CurrentBody;
        if (body != null)
        {
            body.Body.linearVelocity = Vector2.zero;
            body.Body.angularVelocity = 0;
            var fan = body.GetComponent<FanBlower>();
            if (fan != null) fan.StopBlowing();
            body.Body.simulated = false;
        }
        player.enabled = false;
        StartCoroutine(LoadWater());
        return true;
    }

    IEnumerator LoadWater()
    {
        yield return new WaitForSecondsRealtime(.35f);
        Time.timeScale = 1;
        SceneManager.LoadScene(WaterScene);
    }
}
