using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// Navigation input/contact and completion-boundary fixtures; does not solve the full Level 2 puzzles.
[InitializeOnLoad]
public static class Level03EntryVerification
{
    const string Key = "Level03.EntryVerification";
    const string LogPath = "/private/tmp/level03-entry-test.txt";
    static IEnumerator routine;
    static double next, deadline;
    static Level03EntryVerification() { EditorApplication.playModeStateChanged += Changed; }

    [MenuItem("StarFormer/Level03/Verify Navigation and Level 2 Links")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode ||
            !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        File.WriteAllText(LogPath, "Level 3 entry integration\n");
        EditorSceneManager.OpenScene("Assets/Scenes/Navigation.unity");
        SessionState.SetBool(Key, true);
        EditorApplication.EnterPlaymode();
    }

    static void Changed(PlayModeStateChange state)
    {
        if (!SessionState.GetBool(Key, false)) return;
        if (state == PlayModeStateChange.EnteredPlayMode)
        {
            routine = Verify(); next = 0; deadline = EditorApplication.timeSinceStartup + 150;
            var driver = new GameObject("Entry Verification");
            Object.DontDestroyOnLoad(driver);
            driver.AddComponent<Level03HomeMenuTestDriver>().Step = Tick;
        }
        if (state == PlayModeStateChange.EnteredEditMode)
        {
            EditorApplication.update -= Tick;
            SessionState.SetBool(Key, false);
            routine = null;
        }
    }

    public static void Tick()
    {
        if (routine == null || !EditorApplication.isPlaying || EditorApplication.timeSinceStartup < next) return;
        EditorApplication.QueuePlayerLoopUpdate();
        try
        {
            if (EditorApplication.timeSinceStartup > deadline) throw new Exception("Timed out");
            if (!routine.MoveNext()) { File.AppendAllText(LogPath, "PASS ALL\n"); routine = null; EditorApplication.ExitPlaymode(); return; }
            next = EditorApplication.timeSinceStartup + Convert.ToDouble(routine.Current ?? 0);
        }
        catch (Exception e)
        {
            File.AppendAllText(LogPath, "FAIL " + e + "\n");
            routine = null;
            Time.timeScale = 1;
            EditorApplication.ExitPlaymode();
        }
    }

    static IEnumerator Verify()
    {
        yield return 1f;
        var entrances = Object.FindObjectsByType<NavigationEntrance>(FindObjectsSortMode.None);
        Check(entrances.Length == 5, "Navigation has five playable entrances");
        foreach (var destination in new[] { "IntroBox", "Level01", "IntroSpider", "Level02", Level03ChapterFlow.StartScene })
            Check(entrances.Count(e => Field<string>(e, "destinationScene") == destination) == 1, "Unique entrance: " + destination);
        Check(!Object.FindObjectsByType<TMPro.TMP_Text>(FindObjectsSortMode.None).Any(t => t.text == "Coming Soon"), "Coming Soon replaced by USC");
        Check(Physics2D.OverlapPointAll(Entry().transform.position).Count(c => !c.isTrigger) == 1, "Level 3 has one unambiguous contact surface");
        var title = Entry().transform.parent.GetComponentsInChildren<TMPro.TMP_Text>().Single(t => t.text == "USC");
        Check(Vector2.Distance(title.transform.position, Entry().transform.position) < .1f, "USC label is centered on the entrance");
        ScreenCapture.CaptureScreenshot("/private/tmp/level03-navigation-entry.png");
        yield return .2f;

        // Carry an existing chapter checkpoint through Navigation, then enter through its real pointer handler.
        SceneManager.LoadScene(Level03ChapterFlow.WaterScene);
        yield return 1f;
        Check(Level03ChapterFlow.HasCheckpoint, "Fixture establishes old Water checkpoint");
        SceneManager.LoadScene("Navigation");
        yield return 1f;
        var entrance = Entry();
        var star = Object.FindFirstObjectByType<NavigationStarController>();
        Vector2 point = Camera.main.WorldToScreenPoint(entrance.transform.position);
        star.GetType().GetMethod("ActivateEntranceAt", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(star, new object[] { point });
        File.AppendAllText(LogPath, $"Pointer diagnostic: screen={point}, world={Camera.main.ScreenToWorldPoint(point)}, entrance={entrance.transform.position}, blocked={star.ControlsBlocked}, available={Application.CanStreamedLevelBeLoaded(Level03ChapterFlow.StartScene)}, hits={string.Join(",", Physics2D.OverlapPointAll(Camera.main.ScreenToWorldPoint(point)).Select(c => c.name))}\n");
        Check(entrance.IsAnimating && star.IsPreviewing, "Pointer hit starts the existing entrance animation");
        Check(!entrance.ActivateFromPointer(star, entrance.transform.position), "Repeated entrance activation is ignored");
        yield return 2.6f;
        CheckFire("Navigation pointer");

        SceneManager.LoadScene("Navigation");
        yield return 1f;
        star = Object.FindFirstObjectByType<NavigationStarController>();
        star.Body.position = new Vector2(28.1f, 10.75f);
        star.Body.linearVelocity = Vector2.zero;
        Physics2D.SyncTransforms();
        yield return .7f;
        Check(star.IsGrounded, "Star can stand beneath Level 3 sign");
        star.GetType().GetMethod("RequestJump", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(star, null);
        yield return .35f;
        Check(Entry().IsAnimating && star.IsPreviewing, "Real upward jump contact activates Level 3");
        yield return 2.5f;
        CheckFire("Navigation jump");

        // Start at the final flag as a boundary fixture; this is not a full Level 2 puzzle playthrough.
        SceneManager.LoadScene("Level02");
        yield return 1f;
        var player = Object.FindFirstObjectByType<PlayerPossessionController>();
        var flag = Object.FindFirstObjectByType<SmileGoalFlag>();
        flag.Raise(true);
        flag.GetType().GetMethod("Touch", BindingFlags.Instance | BindingFlags.NonPublic)
            .Invoke(flag, new object[] { player.CurrentBody.BodyCollider });
        Check(flag.HasWon && Time.timeScale == 0 && !player.enabled, "Level 2 final flag opens paused completion card");
        var card = Object.FindFirstObjectByType<Level2CompletionUI>();
        Check(card != null && !card.NextLevelButton.interactable, "Exam animation still gates Next Level");
        Check(card.GetComponentsInChildren<TMPro.TMP_Text>().Any(t => t.text == "Level 2 Complete!"), "Existing completion title preserved");
        yield return 4f;
        Check(card.NextLevelButton.interactable && card.NextLevelButton.GetComponentInChildren<TMPro.TMP_Text>().text == "Next Level  \u2192", "Next Level appears after exam and stamp animation");
        ScreenCapture.CaptureScreenshot("/private/tmp/level2-next-level.png");
        yield return .2f;
        var home = Object.FindFirstObjectByType<MainMenuButtonUI>();
        CheckHomeHit(home);
        var nextButton = card.NextLevelButton;
        nextButton.onClick.Invoke();
        nextButton.onClick.Invoke();
        yield return 1f;
        CheckFire("Level 2 Next Level and repeated click");

        SceneManager.LoadScene("Level02");
        yield return 1f;
        player = Object.FindFirstObjectByType<PlayerPossessionController>();
        // Missing serialized illustration still gets the same result destinations.
        LevelTransitionUI.ShowLevel2Completion(Level03ChapterFlow.StartScene, player, null);
        yield return 4f;
        card = Object.FindFirstObjectByType<Level2CompletionUI>();
        Check(card != null && card.NextLevelButton.interactable, "Missing illustration reference retains Next Level card");
        card.NextLevelButton.onClick.Invoke();
        yield return 1f;
        CheckFire("Fallback illustration Next Level");

        SceneManager.LoadScene("Level02");
        yield return 1f;
        player = Object.FindFirstObjectByType<PlayerPossessionController>();
        LevelTransitionUI.ShowLevel2Completion(Level03ChapterFlow.StartScene, player, null);
        yield return .3f;
        home = Object.FindFirstObjectByType<MainMenuButtonUI>();
        CheckHomeHit(home);
        Field<Button>(home, "home").onClick.Invoke();
        yield return 1f;
        Check(SceneManager.GetActiveScene().name == "Navigation" && Time.timeScale == 1 &&
            Object.FindFirstObjectByType<LevelTransitionUI>() == null, "Completion Home returns to Navigation with no retained pause or overlay");
        Entry().ActivateFromPointer(Object.FindFirstObjectByType<NavigationStarController>(), Entry().transform.position);
        yield return 2.6f;
        CheckFire("Navigation reentry after completion Home");
    }

    static NavigationEntrance Entry() => Object.FindObjectsByType<NavigationEntrance>(FindObjectsSortMode.None)
        .Single(e => Field<string>(e, "destinationScene") == Level03ChapterFlow.StartScene);

    static void CheckFire(string source)
    {
        var player = Object.FindFirstObjectByType<PlayerPossessionController>();
        Check(SceneManager.GetActiveScene().name == Level03ChapterFlow.StartScene && Time.timeScale == 1 &&
            player != null && player.enabled && player.CurrentBody.Form == BodyForm.Star &&
            !player.HasSavedCheckpoint && !Level03ChapterFlow.HasCheckpoint &&
            Object.FindFirstObjectByType<LevelTransitionUI>() == null && !Object.FindFirstObjectByType<Level03FireRopeRoom>().RopeBurned,
            source + " enters fresh Fire Rope with Star, clean checkpoints and resumed time");
    }

    static void CheckHomeHit(MainMenuButtonUI menu)
    {
        var button = Field<Button>(menu, "home");
        Canvas.ForceUpdateCanvases();
        var rect = (RectTransform)button.transform;
        var pointer = new PointerEventData(EventSystem.current) {
            position = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center))
        };
        var hits = new System.Collections.Generic.List<RaycastResult>();
        EventSystem.current.RaycastAll(pointer, hits);
        Check(button.interactable && hits.Count > 0 && hits[0].gameObject == button.gameObject,
            "Completion Home stays clickable above the result card");
    }

    static T Field<T>(object owner, string name) => (T)owner.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(owner);
    static void Check(bool value, string label)
    {
        if (!value) throw new Exception(label);
        File.AppendAllText(LogPath, "PASS " + label + "\n");
    }
}
