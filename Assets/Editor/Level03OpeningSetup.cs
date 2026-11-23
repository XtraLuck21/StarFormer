using System;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

public static class Level03OpeningSetup
{
    [MenuItem("StarFormer/Level03/Apply Fire Rope Opening")]
    public static void Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play Mode first.");
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/Level03-fire-rope.unity");
        var room = Object.FindFirstObjectByType<Level03FireRopeRoom>();
        var player = room.player;
        if (player.GetComponent<Level03ChapterFlow>() == null) player.gameObject.AddComponent<Level03ChapterFlow>();
        var initial = new SerializedObject(player).FindProperty("initialBody").objectReferenceValue as PossessableBody;
        initial.transform.position = new Vector3(-17, .7f, 0);
        var bank = GameObject.Find("Left bank");
        bank.transform.position = new Vector3(-9.5f, -.5f, 0);
        bank.transform.localScale = new Vector3(19, 1, 1);
        GameObject.Find("Left wall").transform.position = new Vector3(-19.2f, 3, 0);
        room.roomCamera.transform.position = new Vector3(-3, 3.2f, -10);
        room.roomCamera.orthographicSize = 10;
        foreach (var text in room.GetComponentsInChildren<TMP_Text>())
        {
            if (text.text.StartsWith("A / D:"))
            {
                text.text = "A / D: move    SPACE: jump    F: wind    Q: leave Fan    R: retry menu";
                text.fontSize = 4; text.rectTransform.sizeDelta = new Vector2(32,1.2f);
                text.transform.position = new Vector3(-3,-1.4f,-1);
            }
            if (text.text == "Level03-fire-rope") text.text = "LEVEL 3 / USC EVENT";
        }
        var old = GameObject.Find("Opening placeholders");
        if (old != null) Object.DestroyImmediate(old);
        var root = new GameObject("Opening placeholders");
        root.transform.SetParent(room.transform);
        var sign = new GameObject("USC event notice");
        sign.transform.SetParent(root.transform); sign.transform.position = new Vector3(-13, 0, 0);
        var source = bank.GetComponent<SpriteRenderer>();
        Visual(sign.transform, source, "Board", new Vector2(-13, 1.65f), new Vector2(2.8f, 1.3f));
        Visual(sign.transform, source, "Post", new Vector2(-13, .5f), new Vector2(.12f, 1));
        Label(sign.transform, "USC EVENT\nTHIS WAY >", new Vector2(-13,1.65f), new Vector2(2.7f,1.2f), 3.4f);
        var message = Label(root.transform, "The USC event is across the bridge.\nFind a way to lower it.", new Vector2(-13,3.6f), new Vector2(8,1.6f), 4f);
        var notice = sign.AddComponent<Level03OpeningNotice>();
        var serialized = new SerializedObject(notice);
        serialized.FindProperty("player").objectReferenceValue = player;
        serialized.FindProperty("message").objectReferenceValue = message;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        Label(root.transform, "Wind > Fire > Rope > Bridge", new Vector2(-3,7.1f), new Vector2(10,1), 4f);
        Label(root.transform, "SAVE + ENTER\nWATER", new Vector2(10.8f,3.7f), new Vector2(4,1.5f), 4f);
        room.exitLight.color = new Color(.3f,.85f,.55f,.45f);
        EditorSceneManager.SaveScene(scene);
        scene = EditorSceneManager.OpenScene("Assets/Scenes/Level03-water.unity");
        player = Object.FindFirstObjectByType<PlayerPossessionController>();
        if (player.GetComponent<Level03ChapterFlow>() == null) player.gameObject.AddComponent<Level03ChapterFlow>();
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("FIRE OPENING SETUP PASS");
    }
    static void Visual(Transform parent, SpriteRenderer source, string name, Vector2 position, Vector2 size)
    {
        var obj = new GameObject(name, typeof(SpriteRenderer)); obj.transform.SetParent(parent);
        obj.transform.position = position; obj.transform.localScale = new Vector3(size.x,size.y,1);
        var sprite = obj.GetComponent<SpriteRenderer>(); sprite.sprite = source.sprite;
        sprite.sharedMaterial = source.sharedMaterial; sprite.color = new Color(.3f,.34f,.39f);
    }
    static TMP_Text Label(Transform parent, string text, Vector2 position, Vector2 size, float fontSize)
    {
        var label = new GameObject(text, typeof(TextMeshPro)).GetComponent<TextMeshPro>();
        label.transform.SetParent(parent); label.transform.position = new Vector3(position.x,position.y,-1);
        label.text = text; label.fontSize = fontSize; label.alignment = TextAlignmentOptions.Center;
        label.rectTransform.sizeDelta = size; return label;
    }
}
