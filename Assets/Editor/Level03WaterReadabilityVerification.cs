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
public static class Level03WaterReadabilityVerification
{
    const string Running = "Level03.Readability.Verify";
    const string Output = "/private/tmp/water-readability-test.txt";
    static Keyboard keyboard;
    static Level03WaterRoom room;
    static int step;
    static float since;
    static double deadline, nextReport;
    static bool leftFirst, passed, pulseSeen;
    static Level03WaterVisualSample sample;
    static float sampledTime;
    static int leftEvents, rightEvents;
    static Key[] held = Array.Empty<Key>();

    static Level03WaterReadabilityVerification()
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
                passed=false; pulseSeen=false; sample=null; leftEvents=rightEvents=0;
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

    [MenuItem("StarFormer/Level03/Verify Water Readability")]
    public static void Run() => Begin(true);
    [MenuItem("StarFormer/Level03/Verify Water Readability Reverse")]
    public static void RunReverse() => Begin(false);
    static void Begin(bool first)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        EditorSceneManager.OpenScene(Level03WhiteboxSetup.ScenePath);
        File.WriteAllText(Output, first ? "A THEN C\n" : "C THEN A\n");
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
            if (sample != null && sample.PulseVisible && !pulseSeen)
            {
                pulseSeen=true; Capture("round-signal");
            }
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
                    Check(!room.flowDots[9].gameObject.activeSelf,"No idle drainage");
                    // Standalone mechanism fixture. The separate WaterCarrier test covers the real exit.
                    Object.Destroy(room.player.GetComponent<Level03ChapterFlow>());
                    sample=room.GetComponent<Level03WaterVisualSample>();
                    Check(sample!=null && sample.MaterialsReady,"Sample materials ready");
                    Check(!ShaderUtil.ShaderHasError(room.leftWater.GetComponent<SpriteRenderer>().sharedMaterial.shader),"Surface shader compiled");
                    Check(!ShaderUtil.ShaderHasError(room.sourcePipe.sharedMaterial.shader),"Pipe shader compiled");
                    room.TaskLatched += left => { if(left) leftEvents++; else rightEvents++; };
                    sampledTime=sample.VisualTime;
                    Check(room.sourcePipe.sharedMaterial.GetFloat("_Flow")>0 && room.rightPipe.sharedMaterial.GetFloat("_Flow")>0,"Initial supply animates continuously");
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
                    Check(sample.VisualTime>sampledTime,"Water animation advances");
                    Check(room.sourcePipe.sharedMaterial.GetFloat("_Flow")>0 && room.leftPipe.sharedMaterial.GetFloat("_Flow")>0,"Diverted supply animates at settled water level");
                    Capture("diverted"); Go(leftFirst ? 10 : 20); break;
                // Approach the left station as Star, then swim under the baffle.
                case 10:
                    held = new[] { Key.A };
                    if (pos.x <= -5.85f) Go(11, Key.Q);
                    break;
                case 11:
                    if (body.Form == BodyForm.Star) Go(12);
                    break;
                case 12:
                    // Pop away from the supply so Star misses it and sinks all the way down.
                    Check(body.Form == BodyForm.Star,"Fall bypasses the recovery bubble");
                    if (pos.y < .5f && body.IsGrounded())
                    {
                        Check(body.IsInWater,"Recovery starts with Star on the submerged floor");
                        Capture("recovery-grounded"); Go(40,Key.D);
                    }
                    break;
                case 40:
                    if(pos.x >= -5.25f) Go(41,Key.D,Key.Space);
                    break;
                case 41:
                    if(body.Form == BodyForm.Bubble)
                    {
                        File.AppendAllText(Output,"PASS: Star missed supply, sank to floor, then jumped into the lowered Bubble with real input\n");
                        Capture("recovery-possessed"); Go(13,Key.S); break;
                    }
                    Check(Time.time-since<2,"Underwater jump reaches the lowered recovery bubble");
                    // One jump press; horizontal steering uses the normal controller.
                    if(Time.time-since>.1f) held=pos.x < -4.7f?new[]{Key.D}:Array.Empty<Key>();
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
                    Check(leftEvents==1 && rightEvents==1 && sample.FeedbackCount==1,"Exactly one feedback per latch despite sustained contact");
                    Check(pulseSeen && !sample.PulseVisible,"Signal pulse was visible and returns to rest");
                    Capture("completed");
                    File.AppendAllText(Output, "PASS: real-input route, both latches, retained Box, handoffs and exit\n");
                    // Isolated feedback fixture after the real-input route: move the plug away.
                    room.plugBox.Body.position = new Vector2(2.2f,4.55f);
                    room.plugBox.transform.position = room.plugBox.Body.position;
                    Physics2D.SyncTransforms(); Go(34); break;
                case 34:
                    if (Time.time-since < .5f) break;
                    Check(room.WaterMotion < 0 && !room.flowDots[9].gameObject.activeSelf,"Refill is not shown as drainage");
                    Check(room.LeftComplete && room.RightComplete && !room.exitGate.activeSelf,"Water reversal retains both task latches");
                    Go(35);break;
                case 35:
                    if(Time.time-since<3.5f)break;
                    Check(room.WaterProgress == 0 && room.WaterMotion == 0 && !room.flowDots[6].gameObject.activeSelf,"Settled water has no moving flow dots");
                    Check(room.sourcePipe.sharedMaterial.GetFloat("_Flow")>0 && room.rightPipe.sharedMaterial.GetFloat("_Flow")>0,"Settled water retains ambient supply motion");
                    Check(room.drainPipe.sharedMaterial.GetFloat("_Flow")==0,"Settled drain has no false outflow");
                    File.AppendAllText(Output,"PASS: actual-input route; compiled shaders; continuous water; drain/refill states; one feedback per lock; feedback settles\n");
                    passed=true;EditorApplication.ExitPlaymode();return;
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
