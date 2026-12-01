using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Focused analytics integration through authored room exits and shared death retries.
// Editor transport only writes logs. Runtime placements never save scene assets.
[InitializeOnLoad]
public static class AnalyticsLevel3SceneVerification
{
    const string Key = "StarFormer.AnalyticsLevel3SceneCheck";
    const string Output = "/private/tmp/starformer-gold-level3-analytics-check.json";
    static readonly string[] Scenes = { "Level03-fire-rope", "Level03-water", "Level03-carrier", "Level03-UCLA" };
    static readonly List<AnalyticsEvent> Events = new List<AnalyticsEvent>();
    static int index, step, deadController;
    static string run;
    static double deadline;
    static readonly BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

    static AnalyticsLevel3SceneVerification()
    {
        Application.logMessageReceived += Collect;
        EditorApplication.playModeStateChanged += Changed;
    }
    public static void Run()
    {
        SessionState.SetBool(Key, true);
        EditorSceneManager.OpenScene("Assets/Scenes/" + Scenes[0] + ".unity");
        EditorApplication.EnterPlaymode();
    }
    static void Collect(string message, string stack, LogType type)
    {
        if (SessionState.GetBool(Key, false) && message.StartsWith("[Analytics] "))
            Events.Add(JsonUtility.FromJson<AnalyticsEvent>(message.Substring(12)));
    }
    static void Changed(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(Key, false))
        {
            index = step = 0; deadline = EditorApplication.timeSinceStartup + 100;
            EditorApplication.update += Tick;
        }
    }
    static void Tick()
    {
        EditorApplication.QueuePlayerLoopUpdate();
        try
        {
            Require(EditorApplication.timeSinceStartup < deadline, "Timeout in " + Scenes[index] + " step " + step);
            if (step != 2 && SceneManager.GetActiveScene().name != Scenes[index]) return;
            var player = UnityEngine.Object.FindFirstObjectByType<PlayerPossessionController>();
            if (player == null || player.CurrentBody == null || AnalyticsManager.Instance == null) return;
            var manager = AnalyticsManager.Instance;
            string name = Scenes[index];
            if (step == 0)
            {
                var start = Events.LastOrDefault(e => e.event_type == "level_start" && e.level_name == name);
                if (start == null) return;
                Require(start.map_version.StartsWith("map-"), "Real room start has no exported map");
                run = start.level_run_id; deadController = player.GetInstanceID();
                typeof(AnalyticsManager).GetField("levelActiveSeconds", Private).SetValue(manager, 12f);
                Vector2 position = player.CurrentBody.Body.position;
                player.KillControlledBody(player.CurrentBody, AnalyticsDeathCause.Other, 0f);
                player.KillControlledBody(player.CurrentBody, AnalyticsDeathCause.Other, 0f);
                var deaths = Events.Where(e => e.event_type == "death" && e.level_run_id == run).ToArray();
                Require(deaths.Length == 1 && deaths[0].has_position &&
                    Vector2.Distance(position, new Vector2(deaths[0].position_x, deaths[0].position_y)) < .001f,
                    "Shared room death must report actual coordinates exactly once");
                step = 1; return;
            }
            if (step == 1)
            {
                if (player.GetInstanceID() == deadController || player.IsDead || player.IsRestarting) return;
                var retry = Events.LastOrDefault(e => e.event_type == "attempt_start" && e.level_run_id == run && e.start_reason == "death_respawn");
                if (retry == null) return;
                Require(retry.level_active_seconds >= 12, "Room retry lost cumulative active time");
                if (index == 0)
                {
                    var room = UnityEngine.Object.FindFirstObjectByType<Level03FireRopeRoom>();
                    SetProperty(room, "RopeBurned", true); room.bridge.rotation = Quaternion.identity;
                    Place(player, room.exitSensor.bounds.center);
                }
                else if (index == 1)
                {
                    var room = UnityEngine.Object.FindFirstObjectByType<Level03WaterRoom>();
                    SetProperty(room, "LeftComplete", true); SetProperty(room, "RightComplete", true);
                    Place(player, room.exitSensor.bounds.center);
                }
                else if (index == 2)
                {
                    var room = UnityEngine.Object.FindFirstObjectByType<Level03CarrierRoom>();
                    Place(player, room.exitSensor.bounds.center);
                }
                else
                {
                    var room = UnityEngine.Object.FindFirstObjectByType<Level03UCLARoom>();
                    foreach (string field in new[] { "stageEntered", "panelCleared", "spikesCleared", "leftCleared" })
                        typeof(Level03UCLARoom).GetField(field, BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, true);
                    room.leftCover.SetActive(false); room.spikeAssembly.SetActive(false); room.panelCover.SetActive(false);
                    Place(player, new Vector3(2.2f, .7f, 0));
                }
                step = 2; return;
            }
            if (step == 2)
            {
                // Room scripts, not the test, must emit the completion.
                var completes = Events.Where(e => e.event_type == "level_complete" && e.level_run_id == run).ToArray();
                if (completes.Length == 0) return;
                Require(completes.Length == 1 && completes[0].level_active_seconds >= 12, "Room completion missing or duplicated");
                Debug.Log("[Analytics actual rooms] PASS " + name + ": start, real death position, one retry, cumulative time and authored exit/ending completion.");
                if (++index == Scenes.Length) { Finish(true, "All four actual rooms passed focused analytics integration."); return; }
                step = 0;
            }
        }
        catch (Exception error) { Finish(false, error.ToString()); }
    }
    static void SetProperty(object target, string name, bool value) => target.GetType().GetProperty(name).SetValue(target, value);
    static void Place(PlayerPossessionController player, Vector3 position)
    {
        player.CurrentBody.Body.position = position;
        player.CurrentBody.Body.linearVelocity = Vector2.zero;
        player.CurrentBody.Body.constraints = RigidbodyConstraints2D.FreezeAll;
        Physics2D.SyncTransforms();
    }
    static void Require(bool condition, string message) { if (!condition) throw new Exception(message); }
    static void Finish(bool ok, string message)
    {
        EditorApplication.update -= Tick; SessionState.SetBool(Key, false);
        File.WriteAllText(Output, JsonUtility.ToJson(new Result { passed = ok, message = message, events = Events.ToArray() }, true));
        Debug.Log("[Analytics actual rooms] " + (ok ? "PASS " : "FAIL ") + message);
        EditorApplication.Exit(ok ? 0 : 1);
    }
    [Serializable] class Result { public bool passed; public string message; public AnalyticsEvent[] events; }
}
