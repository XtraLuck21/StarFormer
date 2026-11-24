using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Scene-local progression and final-completion overlays; never persist into another scene.
public class LevelTransitionUI : MonoBehaviour
{
    private static LevelTransitionUI activeTransition;
    private PlayerPossessionController controller;
    private bool controllerWasEnabled;
    private float previousTimeScale;
    private GameObject previousSelection;
    private bool ownsPause;
    private bool isLoadingScene;
    private MainMenuButtonUI completionHome;

    public static void ShowAndLoad(string sceneName, string levelLabel,
        PlayerPossessionController playerController, float duration)
    {
        LevelTransitionUI transition = Begin(playerController);
        if (transition == null) return;
        transition.BuildOverlay(levelLabel);
        transition.StartCoroutine(transition.LoadAfterDelay(sceneName, duration));
    }

    public static void ShowFinalResult(string menuSceneName,
        PlayerPossessionController playerController)
    {
        LevelTransitionUI transition = Begin(playerController);
        if (transition == null) return;
        transition.BuildOverlay(null, true);
        transition.AddMenuButton(menuSceneName, -180f);
    }

    /// <summary>Final result with an illustration loaded from Resources, popped in above the message.</summary>
    public static void ShowFinalResult(string menuSceneName, PlayerPossessionController playerController,
        string illustrationResource, string title, string message)
    {
        Texture2D picture = Resources.Load<Texture2D>(illustrationResource);
        if (picture == null)
        {
            Debug.LogWarning($"Completion illustration '{illustrationResource}' is missing; showing the plain result.");
            ShowFinalResult(menuSceneName, playerController);
            return;
        }
        LevelTransitionUI transition = Begin(playerController);
        if (transition == null) return;
        transition.BuildIllustratedOverlay(picture, title, message);
        transition.AddMenuButton(menuSceneName, -435f);
    }

    public static void ShowKindergartenGraduation(string sceneName,
        PlayerPossessionController playerController, Sprite graduateStar)
    {
        LevelTransitionUI transition = Begin(playerController);
        if (transition == null) return;
        var graduation = transition.gameObject.AddComponent<KindergartenGraduationUI>();
        graduation.Initialize(graduateStar, () => transition.ContinueToScene(sceneName));
        transition.BindCompletionHome(graduation.NextLevelButton);
    }

    public static void ShowElementaryAdmission(string sceneName,
        PlayerPossessionController playerController, Sprite studentStar)
    {
        LevelTransitionUI transition = Begin(playerController);
        if (transition == null) return;
        var admission = transition.gameObject.AddComponent<ElementaryAdmissionUI>();
        admission.Initialize(studentStar, () => transition.ContinueToScene(sceneName));
        transition.BindCompletionHome(admission.NextLevelButton);
    }

    public static void ShowElementaryCompletion(string sceneName,
        PlayerPossessionController playerController, Sprite cleverStar)
    {
        LevelTransitionUI transition = Begin(playerController);
        if (transition == null) return;
        var completion = transition.gameObject.AddComponent<ElementaryCompletionUI>();
        completion.Initialize(cleverStar, () => transition.ContinueToScene(sceneName));
        transition.BindCompletionHome(completion.NextLevelButton);
    }

    public static void ShowLevel2Completion(string nextSceneName, PlayerPossessionController playerController, Sprite starWithExam)
    {
        // Keep the same Next Level / Home destinations even if the scene's illustration reference is missing.
        if (starWithExam == null) starWithExam = Resources.Load<Sprite>("Level2Complete/StarWithExam");
        LevelTransitionUI transition = Begin(playerController);
        if (transition == null) return;
        var completion = transition.gameObject.AddComponent<Level2CompletionUI>();
        completion.Initialize(starWithExam, () => transition.ContinueToScene(nextSceneName));
        transition.BindCompletionHome(completion.NextLevelButton);
    }

    private void BindCompletionHome(Button nextLevel)
    {
        completionHome = Object.FindFirstObjectByType<MainMenuButtonUI>();
        if (completionHome != null)
            completionHome.SetCompletionExit(ContinueToScene, nextLevel);
    }

    private void ContinueToScene(string sceneName)
    {
        if (isLoadingScene) return;
        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError($"Add and enable scene '{sceneName}' in the Build Profile.", this);
            return;
        }
        isLoadingScene = true;
        PlayerPossessionController.ResetCheckpointSession();
        RestoreState();
        Time.timeScale = 1f;
        SceneManager.LoadScene(sceneName);
    }

    private static LevelTransitionUI Begin(PlayerPossessionController playerController)
    {
        if (activeTransition != null) return null;

        var root = new GameObject("LevelCompletionOverlay", typeof(RectTransform));
        var transition = root.AddComponent<LevelTransitionUI>();
        activeTransition = transition;
        transition.controller = playerController;
        transition.controllerWasEnabled = playerController != null && playerController.enabled;
        transition.previousTimeScale = Time.timeScale;
        transition.ownsPause = true;
        if (playerController != null) playerController.enabled = false;
        Time.timeScale = 0f;

        // Block both pointer clicks and keyboard submission to the old scene's UI.
        if (EventSystem.current != null)
        {
            transition.previousSelection = EventSystem.current.currentSelectedGameObject;
            EventSystem.current.SetSelectedGameObject(null);
        }
        return transition;
    }

    private void BuildOverlay(string levelLabel, bool finalResult = false, bool addTexts = true)
    {
        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32000;
        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        gameObject.AddComponent<GraphicRaycaster>();

        var background = new GameObject("Backdrop", typeof(RectTransform), typeof(Image));
        background.transform.SetParent(transform, false);
        RectTransform rect = background.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        background.GetComponent<Image>().color = new Color(0.04f, 0.07f, 0.1f, 0.88f);

        if (!addTexts) return;
        AddText("Title", finalResult ? "Level Complete" : "Level up!", 64f, 50f);
        AddText("Destination", finalResult ? "You are a super star now!" : "Entering " + levelLabel + "...", 36f, -45f);
    }

    private void BuildIllustratedOverlay(Texture2D picture, string title, string message)
    {
        BuildOverlay(null, true, false);

        var card = new GameObject("CompletionCard", typeof(RectTransform), typeof(Image));
        card.transform.SetParent(transform, false);
        RectTransform cardRect = card.GetComponent<RectTransform>();
        cardRect.anchorMin = cardRect.anchorMax = cardRect.pivot = new Vector2(0.5f, 0.5f);
        cardRect.anchoredPosition = new Vector2(0f, 70f);
        cardRect.sizeDelta = new Vector2(1020f, 700f);
        Image frame = card.GetComponent<Image>();
        frame.color = new Color32(255, 234, 190, 255);
        frame.raycastTarget = false;

        var art = new GameObject("StarStudying", typeof(RectTransform), typeof(RawImage));
        art.transform.SetParent(card.transform, false);
        RectTransform artRect = art.GetComponent<RectTransform>();
        artRect.anchorMin = artRect.anchorMax = artRect.pivot = new Vector2(0.5f, 0.5f);
        float aspect = picture.height > 0 ? (float)picture.width / picture.height : 1.5f;
        artRect.sizeDelta = new Vector2(960f, 960f / aspect);
        artRect.anchoredPosition = Vector2.zero;
        RawImage raw = art.GetComponent<RawImage>();
        raw.texture = picture;
        raw.raycastTarget = false;

        AddText("Title", title, 64f, 470f, new Color32(255, 211, 77, 255));
        AddText("Destination", message, 36f, -330f);
        StartCoroutine(PopIn(cardRect));
    }

    private static IEnumerator PopIn(RectTransform target)
    {
        const float seconds = 0.45f;
        for (float age = 0f; age < seconds; age += Time.unscaledDeltaTime)
        {
            float t = age / seconds;
            // Ease out with a small overshoot so the picture "pops" into view.
            float scale = 1f + 1.7f * Mathf.Pow(t - 1f, 3f) + 0.7f * Mathf.Pow(t - 1f, 2f);
            target.localScale = Vector3.one * Mathf.Max(0.01f, scale);
            yield return null;
        }
        target.localScale = Vector3.one;
    }

    private void AddText(string objectName, string message, float fontSize, float y)
        => AddText(objectName, message, fontSize, y, Color.white);

    private void AddText(string objectName, string message, float fontSize, float y, Color color)
    {
        var label = new GameObject(objectName, typeof(RectTransform), typeof(TextMeshProUGUI));
        label.transform.SetParent(transform, false);
        RectTransform rect = label.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(0f, y);
        rect.sizeDelta = new Vector2(1400f, 100f);
        TextMeshProUGUI text = label.GetComponent<TextMeshProUGUI>();
        text.text = message;
        text.fontSize = fontSize;
        text.alignment = TextAlignmentOptions.Center;
        text.color = color;
        text.raycastTarget = false;
    }

    private void AddMenuButton(string menuSceneName, float y)
    {
        var buttonObject = new GameObject("ReturnToMainMenu", typeof(RectTransform),
            typeof(Image), typeof(Button));
        buttonObject.transform.SetParent(transform, false);
        RectTransform rect = buttonObject.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(0f, y);
        rect.sizeDelta = new Vector2(520f, 90f);
        Image background = buttonObject.GetComponent<Image>();
        background.color = new Color(0.16f, 0.36f, 0.46f, 1f);
        Button button = buttonObject.GetComponent<Button>();
        button.targetGraphic = background;
        // Keep navigation inside the result overlay, away from the old scene's buttons.
        button.navigation = new Navigation { mode = Navigation.Mode.None };

        var label = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        label.transform.SetParent(buttonObject.transform, false);
        RectTransform labelRect = label.GetComponent<RectTransform>();
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = labelRect.offsetMax = Vector2.zero;
        TextMeshProUGUI text = label.GetComponent<TextMeshProUGUI>();
        text.text = "Return to Main Menu";
        text.fontSize = 32f;
        text.alignment = TextAlignmentOptions.Center;
        text.color = Color.white;
        text.raycastTarget = false;

        button.onClick.AddListener(() =>
        {
            if (!Application.CanStreamedLevelBeLoaded(menuSceneName))
            {
                Debug.LogError($"Add and enable scene '{menuSceneName}' in the Build Profile.", this);
                return;
            }
            button.interactable = false;
            PlayerPossessionController.ResetCheckpointSession();
            RestoreState();
            Time.timeScale = 1f;
            SceneManager.LoadScene(menuSceneName);
        });
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(buttonObject);
    }

    private IEnumerator LoadAfterDelay(string sceneName, float duration)
    {
        yield return new WaitForSecondsRealtime(Mathf.Max(0.1f, duration));
        PlayerPossessionController.ResetCheckpointSession();
        RestoreState();
        Time.timeScale = 1f;
        SceneManager.LoadScene(sceneName);
    }

    private void RestoreState()
    {
        if (!ownsPause) return;
        ownsPause = false;
        if (completionHome != null) completionHome.SetCompletionExit(null);
        Time.timeScale = previousTimeScale;
        if (controller != null) controller.enabled = controllerWasEnabled;
        if (EventSystem.current != null && previousSelection != null && previousSelection.activeInHierarchy)
            EventSystem.current.SetSelectedGameObject(previousSelection);
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        RestoreState();
        if (activeTransition == this) activeTransition = null;
    }
}
