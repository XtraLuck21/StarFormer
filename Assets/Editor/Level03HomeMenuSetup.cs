using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class Level03HomeMenuSetup
{
    public static readonly string[] Scenes = {
        Level03ChapterFlow.StartScene, Level03ChapterFlow.WaterScene,
        Level03ChapterFlow.CarrierScene, Level03ChapterFlow.UCLAScene
    };

    [MenuItem("StarFormer/Level03/Add Shared Home Menus")]
    public static void Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode ||
            !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var previous = SceneManager.GetActiveScene().path;
        foreach (var name in Scenes)
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/" + name + ".unity");
            var player = Object.FindFirstObjectByType<PlayerPossessionController>();
            var menu = Object.FindFirstObjectByType<MainMenuButtonUI>();
            if (menu == null) menu = new GameObject("Home Menu").AddComponent<MainMenuButtonUI>();
            var settings = new SerializedObject(menu);
            settings.FindProperty("player").objectReferenceValue = player;
            settings.FindProperty("menuSceneName").stringValue = "Navigation";
            settings.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
        if (!string.IsNullOrEmpty(previous)) EditorSceneManager.OpenScene(previous);
        Debug.Log("Level 3: added the shared Home HUD to all four playable scenes.");
    }
}
