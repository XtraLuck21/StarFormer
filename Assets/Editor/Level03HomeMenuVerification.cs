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

// Exercises the real shared menu buttons and reload lifecycle; does not solve puzzles.
[InitializeOnLoad]
public static class Level03HomeMenuVerification
{
    const string Key = "Level03.HomeMenuVerification";
    const string LogPath = "/private/tmp/level03-home-menu-test.txt";
    static IEnumerator routine;
    static double next, deadline;
    static Level03HomeMenuVerification() { EditorApplication.playModeStateChanged += Changed; }

    [MenuItem("StarFormer/Level03/Verify Shared Home Menus")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode ||
            !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        File.WriteAllText(LogPath, "Level 3 Home menu integration\n");
        EditorSceneManager.OpenScene("Assets/Scenes/" + Level03ChapterFlow.StartScene + ".unity");
        SessionState.SetBool(Key, true);
        EditorApplication.EnterPlaymode();
    }

    static void Changed(PlayModeStateChange state)
    {
        if (!SessionState.GetBool(Key, false)) return;
        if (state == PlayModeStateChange.EnteredPlayMode)
        {
            routine = Verify(); next = 0; deadline = EditorApplication.timeSinceStartup + 150;
            var driver = new GameObject("Home Menu Verification");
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
        foreach (var name in Level03HomeMenuSetup.Scenes)
        {
            PlayerPossessionController.ResetCheckpointSession();
            SceneManager.LoadScene(name);
            yield return 1f;
            var menu = Object.FindFirstObjectByType<MainMenuButtonUI>();
            var player = Object.FindFirstObjectByType<PlayerPossessionController>();
            Check(menu != null && player.CurrentBody != null, name + " has a live player and Home menu");
            Check(Object.FindObjectsByType<MainMenuButtonUI>(FindObjectsSortMode.None).Length == 1 &&
                Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None).Length == 1, name + " has no duplicate HUD or EventSystem");
            var home = Field<Button>(menu, "home");
            var rect = (RectTransform)home.transform;
            Check(rect.anchorMax == Vector2.one && rect.anchoredPosition == new Vector2(-24, -24) &&
                home.targetGraphic is HomeButtonGraphic, name + " uses the existing top-right house format");
            Canvas.ForceUpdateCanvases();
            var pointer = new PointerEventData(EventSystem.current) {
                position = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center))
            };
            var hits = new System.Collections.Generic.List<RaycastResult>();
            EventSystem.current.RaycastAll(pointer, hits);
            Check(hits.Count > 0 && hits[0].gameObject == home.gameObject, name + " house is reachable by pointer; point=" + pointer.position + "; screen=" + Screen.width + "x" + Screen.height + "; hits=" + string.Join(",", hits.Select(h => h.gameObject.name)));
            home.onClick.Invoke();
            Check(menu.IsOpen && !player.enabled && Time.timeScale == 0, name + " pauses via house");
            var bodies = Object.FindObjectsByType<Rigidbody2D>(FindObjectsSortMode.None);
            var positions = bodies.Select(b => b.position).ToArray();
            yield return .3f;
            Check(bodies.Select((b, i) => b == null || Vector2.Distance(b.position, positions[i]) < .001f).All(x => x), name + " physics stays paused");
            ScreenCapture.CaptureScreenshot("/private/tmp/home-" + name + ".png");
            Choice("Main Menu").onClick.Invoke();
            yield return .1f;
            Choice("Cancel").onClick.Invoke();
            yield return .1f;
            Check(menu.IsOpen && Time.timeScale == 0, name + " cancelling exit keeps pause");
            Choice("Continue Playing").onClick.Invoke();
            Check(!menu.IsOpen && player.enabled && Time.timeScale == 1, name + " Continue restores control and time");
            yield return .1f;
            // Existing R dialog and Home cannot own the pause at the same time.
            var restart = player.GetComponent<RestartMenuUI>();
            if (restart != null)
            {
                restart.Show(player);
                yield return .1f;
                Check(!home.interactable && !menu.IsOpen, name + " Home respects the R dialog");
                Choice("Cancel").onClick.Invoke();
                yield return .1f;
            }
            home.onClick.Invoke();
            if (name != Level03ChapterFlow.StartScene)
            {
                int previous = player.GetInstanceID();
                Choice("Return to Checkpoint").onClick.Invoke();
                yield return 1.5f;
                player = Object.FindFirstObjectByType<PlayerPossessionController>();
                menu = Object.FindFirstObjectByType<MainMenuButtonUI>();
                Check(player.GetInstanceID() != previous && SceneManager.GetActiveScene().name == name &&
                    player.CurrentBody.Form == BodyForm.Star && Time.timeScale == 1, name + " checkpoint reload restores Star and one usable HUD");
                Check(Object.FindObjectsByType<MainMenuButtonUI>(FindObjectsSortMode.None).Length == 1, name + " reload does not retain old Home HUD");
                Field<Button>(menu, "home").onClick.Invoke();
            }
            else Check(!Choice("Return to Checkpoint").interactable, "Fire Rope correctly has no saved checkpoint yet");
            Choice("Main Menu").onClick.Invoke();
            yield return .1f;
            Choice("Main Menu").onClick.Invoke();
            yield return 1f;
            Check(SceneManager.GetActiveScene().name == "Navigation" && Time.timeScale == 1 &&
                !Level03ChapterFlow.HasCheckpoint && Object.FindFirstObjectByType<MainMenuButtonUI>() == null,
                name + " returns to existing main menu, clears chapter progress and removes old HUD");
        }
        SceneManager.LoadScene(Level03ChapterFlow.StartScene);
        yield return 1f;
        Check(!Level03ChapterFlow.HasCheckpoint && Object.FindFirstObjectByType<MainMenuButtonUI>() != null,
            "Reentry starts a fresh Level 3 with Home available");
        SceneManager.LoadScene(Level03ChapterFlow.UCLAScene);
        yield return 1f;
        Field<Button>(Object.FindFirstObjectByType<MainMenuButtonUI>(), "home").onClick.Invoke();
        Choice("Restart Level").onClick.Invoke();
        yield return .1f;
        Choice("Restart Level").onClick.Invoke();
        yield return 1.5f;
        Check(SceneManager.GetActiveScene().name == Level03ChapterFlow.StartScene &&
            !Level03ChapterFlow.HasCheckpoint && Time.timeScale == 1, "Home Restart Level returns to Fire Rope and clears progress");
    }

    static T Field<T>(object owner, string name) => (T)owner.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(owner);
    static Button Choice(string name) => Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Single(x => x.gameObject.name == name && x.gameObject.activeInHierarchy);
    static void Check(bool value, string label)
    {
        if (!value) throw new Exception(label);
        File.AppendAllText(LogPath, "PASS " + label + "\n");
    }
}
