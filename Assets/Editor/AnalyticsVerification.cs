using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Offline lifecycle verification: Editor-only logs, never POSTs to Google.
public static class AnalyticsVerification
{
    private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

    public static void RunAllBatch()
    {
        AnalyticsMapExporter.ExportAll();
        VerifyLifecycle();
    }

    // Configuration/lifecycle test only. Real Level 3 scenes and their custom
    // exits still require a separate integration test from the X-MAGIC source.
    public static void VerifyLevel3ConfigurationBatch()
    {
        string[] names = { "Level03-water", "Level03-carrier", "Level03-fire-rope", "Level03-UCLA" };
        AnalyticsSettings settings = UnityEngine.Object.Instantiate(
            Resources.Load<AnalyticsSettings>("AnalyticsSettings"));
        var serialized = new SerializedObject(settings);
        serialized.FindProperty("environment").stringValue = "test";
        serialized.FindProperty("buildVersion").stringValue = "offline-level3-verification";
        serialized.FindProperty("endpointUrl").stringValue = "";
        serialized.FindProperty("logPayloadsInEditor").boolValue = true;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        var events = new List<AnalyticsEvent>();
        Application.LogCallback collect = (message, stack, type) =>
        {
            if (message.StartsWith("[Analytics] "))
                events.Add(JsonUtility.FromJson<AnalyticsEvent>(message.Substring(12)));
        };
        Application.logMessageReceived += collect;
        var managerObject = new GameObject("Offline Level 3 analytics verification");
        AnalyticsManager manager = managerObject.AddComponent<AnalyticsManager>();
        Set(manager, "settings", settings);
        Set(manager, "playerId", "offline-player");
        Set(manager, "sessionId", "offline-session");
        Set(manager, "mapCatalog", new AnalyticsMapCatalog
        {
            maps = names.Select(name => new AnalyticsMapEntry
                { level_name = name, map_version = "offline-map-" + name }).ToArray()
        });
        var scenes = new List<Scene>();
        try
        {
            foreach (string name in names)
            {
                Require(settings.TracksScene(name), "Scene is not configured for collection: " + name);
                Scene scene = EditorSceneManager.NewPreviewScene();
                scene.name = name;
                scenes.Add(scene);
                var bodyObject = new GameObject("Offline test body");
                SceneManager.MoveGameObjectToScene(bodyObject, scene);
                bodyObject.transform.position = new Vector3(12f, 4f, 0f);
                PossessableBody body = bodyObject.AddComponent<PossessableBody>();
                manager.BeginLevel(body, "START");
                AnalyticsEvent start = events.Last(item => item.event_type == "level_start");
                Require(start.level_name == name && start.map_version == "offline-map-" + name,
                    "Level 3 start or map identity was lost.");
                Set(manager, "levelActiveSeconds", 12f);
                Set(manager, "currentFormActiveSeconds", 12f);
                manager.TrackDeath(body, AnalyticsDeathCause.Other);
                AnalyticsEvent death = events.Last(item => item.event_type == "death");
                Require(death.level_name == name && death.has_position && death.position_x == 12f && death.position_y == 4f,
                    "Level 3 death coordinates were lost.");
                manager.BeginLevel(body, "START");
                Require(events.Last().level_run_id == start.level_run_id && events.Last().level_active_seconds == 12f,
                    "Level 3 death retry did not preserve cumulative time.");
                manager.TrackLevelComplete(body);
                manager.TrackLevelComplete(body);
                Require(events.Count(item => item.level_name == name && item.event_type == "level_complete") == 1,
                    "Level 3 completion must be emitted once.");
            }
            Debug.Log("[Analytics verification] PASS: all four Level 3 scene names, starts, death coordinates, retry clocks and one-time completions. Offline only; no network transport.");
        }
        finally
        {
            Application.logMessageReceived -= collect;
            UnityEngine.Object.DestroyImmediate(managerObject);
            UnityEngine.Object.DestroyImmediate(settings);
            foreach (Scene scene in scenes)
                if (scene.IsValid() && scene.isLoaded) EditorSceneManager.ClosePreviewScene(scene);
        }
    }

    private static void Set(AnalyticsManager manager, string field, object value) =>
        typeof(AnalyticsManager).GetField(field, Private).SetValue(manager, value);

    private static void VerifyLifecycle()
    {
        AnalyticsSettings settings = Resources.Load<AnalyticsSettings>("AnalyticsSettings");
        AnalyticsMapCatalog maps = JsonUtility.FromJson<AnalyticsMapCatalog>(
            Resources.Load<TextAsset>("AnalyticsMapCatalog").text);
        var events = new List<AnalyticsEvent>();
        Application.LogCallback collect = (message, stack, type) =>
        {
            if (message.StartsWith("[Analytics] "))
                events.Add(JsonUtility.FromJson<AnalyticsEvent>(message.Substring(12)));
        };
        Application.logMessageReceived += collect;
        var managerObject = new GameObject("Offline analytics verification");
        AnalyticsManager manager = managerObject.AddComponent<AnalyticsManager>();
        Set(manager, "settings", settings);
        Set(manager, "playerId", "offline-verification-player");
        Set(manager, "sessionId", "offline-verification-session");
        Set(manager, "mapCatalog", maps);
        var scenes = new List<Scene>();
        try
        {
            foreach (AnalyticsMapEntry map in maps.maps)
            {
                Scene scene = EditorSceneManager.OpenPreviewScene("Assets/Scenes/" + map.level_name + ".unity");
                scenes.Add(scene);
                var bodyObject = new GameObject("Offline test body");
                SceneManager.MoveGameObjectToScene(bodyObject, scene);
                PossessableBody body = bodyObject.AddComponent<PossessableBody>();
                manager.BeginLevel(body, "START");
                string run = events.Last(item => item.event_type == "level_start").level_run_id;
                Set(manager, "levelActiveSeconds", 4f);
                Set(manager, "attemptActiveSeconds", 4f);
                Set(manager, "currentFormActiveSeconds", 4f);
                manager.TrackDeath(body, AnalyticsDeathCause.Other);
                manager.BeginLevel(body, "START");
                AnalyticsEvent respawn = events.Last();
                Require(respawn.event_type == "attempt_start" && respawn.start_reason == "death_respawn" &&
                    respawn.level_run_id == run, "Death respawn did not retain run in " + map.level_name);
                manager.TrackLevelComplete(body);
                manager.TrackLevelComplete(body);
                Require(events.Count(item => item.level_name == map.level_name && item.event_type == "level_complete") == 1,
                    "Completion emitted more than once in " + map.level_name);
                Require(events.Where(item => item.level_name == map.level_name).All(item =>
                    item.schema_version == 2 && item.map_version == map.map_version), "Missing map metadata in " + map.level_name);
            }

            // Checkpoint travel time uses the cumulative level clock across death retries.
            Scene level = scenes.Find(scene => scene.name == "Level01");
            PossessableBody levelBody = level.GetRootGameObjects().First(go => go.name == "Offline test body").GetComponent<PossessableBody>();
            manager.BeginLevel(levelBody, "START");
            Set(manager, "levelActiveSeconds", 10f);
            Set(manager, "attemptActiveSeconds", 10f);
            manager.TrackCheckpoint("offline-CP1", levelBody);
            AnalyticsEvent firstCheckpoint = events.Last(item => item.event_type == "checkpoint_reached");
            Set(manager, "levelActiveSeconds", 25f);
            Set(manager, "attemptActiveSeconds", 15f);
            Set(manager, "currentFormActiveSeconds", 15f);
            manager.TrackDeath(levelBody, AnalyticsDeathCause.Other);
            manager.BeginLevel(levelBody, "offline-CP1");
            Require(events.Last().level_active_seconds == 25f && events.Last().attempt_active_seconds == 0f,
                "Respawn reset the cumulative level clock.");
            Set(manager, "levelActiveSeconds", 40f);
            Set(manager, "attemptActiveSeconds", 15f);
            manager.TrackCheckpoint("offline-CP2", levelBody);
            AnalyticsEvent secondCheckpoint = events.Last(item => item.event_type == "checkpoint_reached");
            Require(secondCheckpoint.level_active_seconds - firstCheckpoint.level_active_seconds == 30f,
                "Checkpoint travel time lost a failed attempt.");
            Set(manager, "currentFormActiveSeconds", 3f);
            typeof(AnalyticsManager).GetMethod("OnApplicationFocus", Private).Invoke(manager, new object[] { false });
            Require(events.Any(item => item.event_type == "form_duration" && item.end_reason == "focus_lost" && item.duration_seconds == 3f),
                "Focus loss did not flush the open form segment.");
            manager.TrackLevelComplete(levelBody);

            // Returning from IntroBubble is not a completion or abandonment.
            Scene bubble = scenes.Find(scene => scene.name == "IntroBubble");
            Scene box = scenes.Find(scene => scene.name == "IntroBox");
            PossessableBody bubbleBody = bubble.GetRootGameObjects().First(go => go.name == "Offline test body").GetComponent<PossessableBody>();
            PossessableBody boxBody = box.GetRootGameObjects().First(go => go.name == "Offline test body").GetComponent<PossessableBody>();
            manager.BeginLevel(bubbleBody, "START");
            manager.TrackSceneReturn("IntroBox");
            Require(events.Last().result == "scene_return", "Return exit was not classified as a scene return.");
            manager.BeginLevel(boxBody, "START");
            Require(events.Last().entry_reason == "return", "Destination did not retain return entry reason.");
            manager.TrackManualRestart("retry_checkpoint");
            Require(events.Last().end_reason == "retry_checkpoint", "Manual restart reason missing.");
            manager.BeginLevel(boxBody, "START");
            Require(events.Last().entry_reason == "normal", "Fresh restart inherited return metadata.");

            File.WriteAllText("Library/AnalyticsVerification.json", "{\"status\":\"passed\",\"scenes\":" + maps.maps.Length + ",\"events\":" + events.Count + "}");
            Debug.Log("[Analytics verification] PASS: all tracked scenes, map metadata, death respawn, once-only completion, return navigation and restart classification.");
        }
        finally
        {
            Application.logMessageReceived -= collect;
            foreach (Scene scene in scenes) EditorSceneManager.ClosePreviewScene(scene);
            UnityEngine.Object.DestroyImmediate(managerObject);
        }
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
