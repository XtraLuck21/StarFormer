using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class Level03EntrySetup
{
    [MenuItem("StarFormer/Level03/Connect Navigation Entrance")]
    public static void Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode ||
            !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/Navigation.unity");
        var root = GameObject.Find("07_FutureStop") ?? GameObject.Find("07_Level3");
        if (root == null) throw new InvalidOperationException("Navigation future stop is missing.");
        root.name = "07_Level3";
        var label = root.GetComponentsInChildren<TMP_Text>(true).Single(t => t.name == "Destination name");
        label.text = "USC";
        var plaque = root.GetComponentsInChildren<MeshRenderer>(true).Single(r => r.name == "Entrance plaque");
        var outline = root.GetComponentsInChildren<MeshRenderer>(true).Single(r => r.name == "Entrance plaque outline");
        var art = root.transform.Find("Entrance artwork");
        if (art == null)
        {
            art = new GameObject("Entrance artwork").transform;
            art.SetParent(root.transform, false);
            art.position = plaque.transform.position;
            plaque.transform.SetParent(art, true);
            outline.transform.SetParent(art, true);
            // TMP uses RectTransform anchored coordinates in this world-space scene.
            label.transform.SetParent(art, false);
        }
        label.rectTransform.anchoredPosition3D = new Vector3(0, 0, -.5f);
        var entrance = root.GetComponentInChildren<NavigationEntrance>();
        var landing = root.transform.Find("Future landing surface");
        if (landing != null && entrance != null && entrance.transform != landing)
        {
            UnityEngine.Object.DestroyImmediate(entrance.gameObject);
            entrance = null;
        }
        if (entrance == null)
        {
            var obj = landing != null ? landing.gameObject :
                new GameObject("Entrance contact surface", typeof(BoxCollider2D));
            obj.name = "Entrance contact surface";
            obj.transform.SetParent(root.transform, false);
            obj.transform.position = art.position;
            obj.GetComponent<BoxCollider2D>().size = new Vector2(4.7f, 1.3f);
            entrance = obj.AddComponent<NavigationEntrance>();
        }
        var existing = UnityEngine.Object.FindObjectsByType<NavigationEntrance>(FindObjectsSortMode.None)
            .First(e => e != entrance);
        var settings = new SerializedObject(entrance);
        settings.FindProperty("destinationLabel").stringValue = "USC";
        settings.FindProperty("destinationScene").stringValue = Level03ChapterFlow.StartScene;
        settings.FindProperty("hitFromBelow").boolValue = true;
        settings.FindProperty("artwork").objectReferenceValue = art;
        settings.FindProperty("plaqueFace").objectReferenceValue = plaque;
        settings.FindProperty("sparkleMaterial").objectReferenceValue =
            new SerializedObject(existing).FindProperty("sparkleMaterial").objectReferenceValue;
        settings.FindProperty("previewReturnPosition").vector2Value = new Vector2(28.1f, 10.75f);
        settings.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("Navigation Level 3 now enters Fire Rope by click or upward contact.");
    }
}
