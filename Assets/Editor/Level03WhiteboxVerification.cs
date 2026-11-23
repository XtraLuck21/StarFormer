using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Object = UnityEngine.Object;

// Runs the actual controller with keyboard input, not calls to puzzle completion methods.
[InitializeOnLoad]
public static class Level03WhiteboxVerification
{
    const string Running = "Level03.Verify";
    const string Output = "/private/tmp/level03-verification.txt";
    static Keyboard keyboard;
    static Level03WaterRoom room;
    static int step;
    static float since;
    static double deadline, nextReport;
    static bool leftFirst, passed;
    static int completedRoomId;
    static Key[] held = Array.Empty<Key>();

    static Level03WhiteboxVerification()
    {
        EditorApplication.playModeStateChanged += state =>
        {
            if (!SessionState.GetBool(Running, false)) return;
            if (state == PlayModeStateChange.EnteredPlayMode)
            {
                keyboard = InputSystem.AddDevice<Keyboard>();
                InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                Application.runInBackground = true;
                leftFirst = SessionState.GetBool(Running + ".LeftFirst", true);
                step = 0; since = Time.time; deadline = EditorApplication.timeSinceStartup + 160;
                EditorApplication.update += Tick;
            }
            if (state == PlayModeStateChange.EnteredEditMode)
            {
                EditorApplication.update -= Tick;
                if (keyboard != null && keyboard.added) InputSystem.RemoveDevice(keyboard);
                SessionState.SetBool(Running, false);
                InputSystem.settings.editorInputBehaviorInPlayMode = (InputSettings.EditorInputBehaviorInPlayMode)SessionState.GetInt(Running + ".Input", 0);
                InputSystem.settings.backgroundBehavior = (InputSettings.BackgroundBehavior)SessionState.GetInt(Running + ".Background", 0);
                Application.runInBackground = SessionState.GetBool(Running + ".RunBackground", false);
                if (Application.isBatchMode) EditorApplication.Exit(passed ? 0 : 1);
            }
        };
    }

    [MenuItem("StarFormer/Level03/Verify A then B")]
    public static void Run() => Begin(true);
    [MenuItem("StarFormer/Level03/Verify B then A")]
    public static void RunReverse() => Begin(false);
    static void Begin(bool first)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        EditorSceneManager.OpenScene(Level03WhiteboxSetup.ScenePath);
        File.WriteAllText(Output, first ? "A THEN B\n" : "B THEN A\n");
        SessionState.SetInt(Running + ".Input", (int)InputSystem.settings.editorInputBehaviorInPlayMode);
        SessionState.SetInt(Running + ".Background", (int)InputSystem.settings.backgroundBehavior);
        SessionState.SetBool(Running + ".RunBackground", Application.runInBackground);
        SessionState.SetBool(Running + ".LeftFirst", first);
        SessionState.SetBool(Running, true); EditorApplication.EnterPlaymode();
    }

    static void Tick()
    {
        if (!EditorApplication.isPlaying) return;
        EditorApplication.QueuePlayerLoopUpdate();
        try
        {
            if (EditorApplication.timeSinceStartup > deadline) throw new Exception("Route timeout");
            if (room == null) room = Object.FindFirstObjectByType<Level03WaterRoom>();
            if (room == null || room.player.CurrentBody == null) return;
            var body = room.player.CurrentBody; Vector2 pos = body.Body.position;
            Check(!room.player.IsDead, "No deaths");
            if (EditorApplication.timeSinceStartup > nextReport)
            {
                nextReport = EditorApplication.timeSinceStartup + 2;
                File.AppendAllText(Output, $"step={step} form={body.Form} pos={pos} water={room.WaterProgress:F5} inWater={body.IsInWater} gravity={body.Body.gravityScale} velocity={body.Body.linearVelocity} A={room.LeftComplete} B={room.RightComplete}\n");
            }
            switch (step)
            {
                case 0:
                    if (Time.time - since < 1) break;
                    Capture("initial"); Check(!room.LeftComplete && !room.RightComplete && room.exitGate.activeSelf, "Initially locked");
                    Go(1, Key.D); break;
                case 1:
                    if (pos.x >= 2.15f) held = Array.Empty<Key>();
                    if (body.Form == BodyForm.Box) Go(2, Key.K);
                    break;
                case 2:
                    if (Time.time - since > .8f) Go(3, Key.A, Key.K);
                    break;
                case 3:
                    if (pos.x < -2.15f) Go(4, Key.J);
                    break;
                case 4:
                    if (body.Form == BodyForm.Bubble) Go(5);
                    break;
                case 5:
                    if (room.WaterProgress < .999f || pos.y < 7f) break;
                    Check(room.InletBlocked && room.plugBox.BodyCollider.bounds.size.x >= 1.5f, "Box stays in socket after handoff");
                    Capture("diverted"); Go(leftFirst ? 10 : 20); break;
                // Approach the left station as Star, then swim under the baffle.
                case 10:
                    held = new[] { Key.A };
                    if (pos.x <= -4.65f) Go(11, Key.Q);
                    break;
                case 11:
                    if (body.Form == BodyForm.Star) Go(12);
                    break;
                case 12:
                    if (body.Form == BodyForm.Bubble) Go(13, Key.S);
                    break;
                case 13:
                    held = pos.x > -5.5f ? new[] { Key.A, Key.S } : new[] { Key.S };
                    if (pos.y < .85f) Go(14, Key.A, Key.S);
                    break;
                case 14:
                    if (pos.x < -9.1f)
                    { Go(17, Key.W); break; }
                    break;
                case 17:
                    if (room.LeftComplete)
                    {
                        if (room.RightComplete) Go(30, Key.W);
                        else Go(18, Key.S);
                    }
                    break;
                case 18:
                    if (pos.y < .85f) Go(15, Key.D, Key.S);
                    break;
                case 15:
                    if (pos.x > -5.1f) Go(16, Key.W);
                    break;
                case 16:
                    if (pos.y > 7f) Go(20);
                    break;
                // Pop over the waiting Ball, drop beside the roof, then steer beneath it.
                case 20:
                    held = new[] { Key.D };
                    if (pos.x >= 5f) Go(21, Key.Q);
                    break;
                case 21:
                    if (body.Form == BodyForm.Star) Go(22);
                    break;
                case 22:
                    if (body.Form == BodyForm.BouncyBall) Go(23, Key.D);
                    break;
                case 23:
                    if (pos.x > 6.8f) Go(24);
                    break;
                case 24:
                    if (pos.y < 1.6f) Go(25, Key.D);
                    break;
                case 25:
                    if (pos.x > 9f) held = Array.Empty<Key>();
                    if (room.RightComplete) Go(26, Key.D);
                    break;
                case 26:
                    if (pos.x >= 11.4f) held = Array.Empty<Key>();
                    if (body.Form == BodyForm.Bubble) Go(27);
                    break;
                case 27:
                    if (pos.y > 7f) Go(10);
                    break;
                // Exit on the left side of the baffle, as Star.
                case 30:
                    if (pos.y > 5.5f) Go(31, Key.A);
                    break;
                case 31:
                    if (pos.x < -12.55f) Go(32, Key.Q);
                    break;
                case 32:
                    if (body.Form == BodyForm.Star) Go(33);
                    break;
                case 33:
                    if (!room.Completed) break;
                    Check(!room.exitGate.activeSelf && room.InletBlocked, "Door stays open and Box remains");
                    Capture("completed");
                    File.AppendAllText(Output, "PASS: real-input route, both latches, retained Box, handoffs and exit\n");
                    completedRoomId = room.GetInstanceID();
                    Check(room.player.ConfirmManualRestart(true), "Whole-room restart accepted");
                    Go(34); break;
                case 34:
                    if (room.GetInstanceID() == completedRoomId) break;
                    Check(!room.LeftComplete && !room.RightComplete && !room.Completed && room.WaterProgress == 0f && room.exitGate.activeSelf,
                        "Restart restores water, tasks and gate together");
                    Check(body.Form == BodyForm.Star && room.plugBox.BodyCollider.bounds.size.x < 1.1f, "Restart restores bodies");
                    File.AppendAllText(Output, "PASS: full-room restart resets solved state and all bodies\n");
                    // Contact fixture: teleport only for this isolated no-form-whitelist test.
                    body.Body.position=room.leftTask.bounds.center; body.transform.position=body.Body.position;
                    body.Body.linearVelocity=Vector2.zero; body.Body.gravityScale=0; Physics2D.SyncTransforms();
                    Go(35); break;
                case 35:
                    if(Time.time-since<.3f) break;
                    Check(room.LeftComplete, "Star can operate left mechanism");
                    body.Body.position=room.rightTask.bounds.center; body.transform.position=body.Body.position;
                    body.Body.linearVelocity=Vector2.zero; Physics2D.SyncTransforms(); Go(36); break;
                case 36:
                    if(Time.time-since<.3f) break;
                    Check(room.RightComplete, "Star can operate right mechanism while water remains");
                    File.AppendAllText(Output,"PASS: Star contact activates BOTH mechanisms without water or form prerequisites (isolated contact fixture)\n");
                    passed = true; EditorApplication.ExitPlaymode(); return;
            }
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(held));
        }
        catch (Exception e)
        {
            Capture("failure"); File.AppendAllText(Output, "FAIL step=" + step + " " + e + "\n");
            EditorApplication.ExitPlaymode();
        }
    }
    static void Go(int next, params Key[] keys) { step = next; since = Time.time; held = keys; }
    static void Check(bool condition, string message) { if (!condition) throw new Exception(message); }
    static void Capture(string name)
    {
        if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) return;
        var camera = Camera.main; if (camera == null) return;
        var old = RenderTexture.active; var target = camera.targetTexture;
        var rt = new RenderTexture(1600, 900, 24); var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false);
        camera.targetTexture = rt; camera.Render(); RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); tex.Apply();
        File.WriteAllBytes("/private/tmp/level03-" + name + ".png", tex.EncodeToPNG());
        camera.targetTexture = target; RenderTexture.active = old; Object.DestroyImmediate(tex); rt.Release(); Object.DestroyImmediate(rt);
    }
}
