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
public static class Level03WaterCarrierVerification
{
    const string Running = "Level03.WaterCarrier.Verify";
    const string Output = "/private/tmp/water-carrier-test.txt";
    static Keyboard keyboard;
    static Level03WaterRoom room;
    static int step;
    static float since;
    static double deadline, nextReport;
    static bool leftFirst, passed, pulseSeen;
    static Level03WaterVisualSample sample;
    static float sampledTime;
    static int leftEvents, rightEvents;
    static bool bubbleExit;
    static float socketApproachX;
    static bool brightExitSeen,dimExitSeen;
    static double menuAt;
    static int previousPlayer;
    static Key[] held = Array.Empty<Key>();

    static Level03WaterCarrierVerification()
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
                leftFirst = true; bubbleExit = !SessionState.GetBool(Running + ".LeftFirst", true);
                passed=false; pulseSeen=false; brightExitSeen=dimExitSeen=false; sample=null; leftEvents=rightEvents=0;
                socketApproachX=SessionState.GetFloat(Running+".SocketX",-2.15f);
                step = 0; since = Time.time; deadline = EditorApplication.timeSinceStartup + 360;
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

    [MenuItem("StarFormer/Level03/Verify Water to Carrier to UCLA")]
    public static void Run() => Begin(true);
    [MenuItem("StarFormer/Level03/Verify Water to Carrier to UCLA - Bubble Exit")]
    public static void RunReverse() => Begin(false);
    [MenuItem("StarFormer/Level03/Verify Water Offset Socket Handoff")]
    public static void RunOffset() => Begin(true,-1.9f);
    static void Begin(bool first,float socketX=-2.15f)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        EditorSceneManager.OpenScene(Level03WhiteboxSetup.ScenePath);
        File.WriteAllText(Output, first ? "WATER TO CARRIER / STAR EXIT\n" : "WATER TO CARRIER / BUBBLE EXIT\n");
        SessionState.SetInt(Running + ".Input", (int)InputSystem.settings.editorInputBehaviorInPlayMode);
        SessionState.SetInt(Running + ".Background", (int)InputSystem.settings.backgroundBehavior);
        SessionState.SetBool(Running + ".RunBackground", Application.runInBackground);
        SessionState.SetBool(Running + ".LeftFirst", first);
        SessionState.SetFloat(Running+".SocketX",socketX);
        SessionState.SetBool(Running, true); EditorApplication.EnterPlaymode();
    }

    static void Tick()
    {
        if (!EditorApplication.isPlaying) return;
        EditorApplication.QueuePlayerLoopUpdate();
        try
        {
            if (EditorApplication.timeSinceStartup > deadline) throw new Exception("Route timeout");
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == Level03ChapterFlow.CarrierScene || step >= 100)
            { TickCarrier(); return; }
            if (room == null) room = Object.FindFirstObjectByType<Level03WaterRoom>();
            if (room == null || room.player.CurrentBody == null) return;
            if (sample != null && (sample.PulseVisible || (Object.FindFirstObjectByType<Level03WaterCourtyard>() != null && Object.FindFirstObjectByType<Level03WaterCourtyard>().SignalPulseVisible)) && !pulseSeen)
            {
                pulseSeen=true; Capture("round-signal");
            }
            var body = room.player.CurrentBody; Vector2 pos = body.Body.position;
            var flow = room.player.GetComponent<Level03ChapterFlow>();
            if(flow.IsTransitioning)
            {
                Check(body.Form == (bubbleExit ? BodyForm.Bubble : BodyForm.Star),"Expected departing form");
                Check(!flow.TryEnterCarrier(),"Repeated exit cannot start another load");
                Check(!room.player.enabled && !body.Body.simulated,"Departure freezes control and body");
                InputSystem.QueueStateEvent(keyboard,new KeyboardState()); return;
            }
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
                    sample=room.GetComponent<Level03WaterVisualSample>();
                    Check(sample!=null && sample.MaterialsReady,"Sample materials ready");
                    Check(!ShaderUtil.ShaderHasError(room.leftWater.GetComponent<SpriteRenderer>().sharedMaterial.shader),"Surface shader compiled");
                    Check(!ShaderUtil.ShaderHasError(room.sourcePipe.sharedMaterial.shader),"Pipe shader compiled");
                    room.TaskLatched += left => { if(left) leftEvents++; else rightEvents++; };
                    sampledTime=sample.VisualTime;
                    Check(room.sourcePipe.sharedMaterial.GetFloat("_Flow")>0 && room.rightPipe.sharedMaterial.GetFloat("_Flow")>0,"Initial supply animates continuously");
                    Check(!room.player.GetComponent<Level03StarEquipment>().HasArmor,"Water has no premature armor");
                    var initialArt=Object.FindFirstObjectByType<Level03WaterCourtyard>();
                    if(initialArt!=null)Check(!initialArt.ExitGlowActive && initialArt.HintVisible && !initialArt.HintDismissed && initialArt.LockIconVisible(0) && initialArt.LockIconVisible(1),"Fresh room shows two small locks and no exit glow");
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
                    if (pos.x < socketApproachX) Go(4, Key.J);
                    break;
                case 4:
                    if (body.Form == BodyForm.Bubble) { Capture("socket-handoff"); File.AppendAllText(Output,"HANDOFF box="+room.plugBox.BodyCollider.bounds+" mouth="+room.pipeMouth.bounds+" blocked="+room.InletBlocked+"\n"); Go(5); }
                    break;
                case 5:
                    Check(Time.time-since<7,"Socket handoff must leave the enlarged Box sealing the inlet");
                    if (room.WaterProgress < .999f || pos.y < 7f) break;
                    Check(room.InletBlocked && room.plugBox.BodyCollider.bounds.size.x >= 1.5f, "Box stays in socket after handoff");
                    Check(sample.VisualTime>sampledTime,"Water animation advances");
                    Check(room.sourcePipe.sharedMaterial.GetFloat("_Flow")>0 && room.leftPipe.sharedMaterial.GetFloat("_Flow")>0,"Diverted supply animates at settled water level");
                    var sealedArt=Object.FindFirstObjectByType<Level03WaterCourtyard>();
                    if(sealedArt!=null)Check(sealedArt.SealFeedbackVisible,"Sealed inlet has visible feedback");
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
                    if (body.Form == BodyForm.Star) {
                        var traversedArt=Object.FindFirstObjectByType<Level03WaterCourtyard>();
                        if(traversedArt!=null)Check(!traversedArt.ExitGlowActive && traversedArt.HintDismissed && !traversedArt.HintVisible,"Bubble crossing dismisses the entire hint board");
                        Capture("hint-dismissed");Go(22);
                    }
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
                    var courtyard=Object.FindFirstObjectByType<Level03WaterCourtyard>();
                    if(courtyard!=null) {
                        Check(courtyard.ExitGlowActive,"Exit glow starts after both tasks");
                        if(courtyard.ExitGlowStrength>.90f && !brightExitSeen){brightExitSeen=true;Capture("exit-bright");}
                        if(courtyard.ExitGlowStrength<.10f && !dimExitSeen){dimExitSeen=true;Capture("exit-dim");}
                        Check(!courtyard.LockIconVisible(0) && !courtyard.LockIconVisible(1),"Both padlocks disappear");
                        Check(courtyard.FeedbackCount==2 && leftEvents==1 && rightEvents==1,"Each courtyard lock gives exactly one feedback event");
                        Check(courtyard.Objective.text=="BOTH LOCKS RELEASED / EXIT OPEN" && pulseSeen,"Both-lock objective and unlock pulse displayed");
                    }
                    if (pos.y > (bubbleExit ? 4.1f : 5.5f))
                    {
                        if(courtyard!=null && (!brightExitSeen || !dimExitSeen)) { held=Array.Empty<Key>();break; }
                        Capture("locks-released");
                        var menu=room.player.gameObject.AddComponent<RestartMenuUI>();menu.Show(room.player);
                        Check(Time.timeScale==0 && !flow.TryEnterCarrier(),"Paused exit cannot transition");
                        menu.Close();Check(Time.timeScale==1,"Cancel restores time");Go(31,Key.A);
                    }
                    break;
                case 31:
                    if (pos.x < -12.55f) { if(bubbleExit) Go(33); else Go(32,Key.Q); }
                    break;
                case 32:
                    if (body.Form == BodyForm.Star) Go(33);
                    break;
                case 33:
                    // Completion now crosses the real scene boundary; TickCarrier continues the same run.
                    break;
            }
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(held));
        }
        catch (Exception e)
        {
            Capture("failure"); File.AppendAllText(Output, "FAIL step=" + step + " " + e + "\n");
            EditorApplication.ExitPlaymode();
        }
    }
    [MenuItem("StarFormer/Level03/Verify Fire Rope to Water Regression")]
    public static void VerifyOpening() => Level03OpeningVerification.Run();

    static void TickCarrier()
    {
        var p=Object.FindFirstObjectByType<PlayerPossessionController>();
        if(p==null || p.CurrentBody==null)return;
        var body=p.CurrentBody;Vector2 pos=body.Body.position;
        if(step==121)
        {
            var fire=Object.FindFirstObjectByType<Level03FireRopeRoom>();
            if(fire==null)return;
            Check(!p.GetComponent<Level03StarEquipment>().HasHelmet && !p.GetComponent<Level03StarEquipment>().HasArmor,"Chapter restart clears helmet and armor");
            Check(!Level03ChapterFlow.HasCheckpoint && !fire.RopeBurned && pos.x < -16,"Full Level 3 restart returns to original opening");
            Check(Time.timeScale==1 && body.Form==BodyForm.Star,"Chapter restart restores Star and time");
            File.AppendAllText(Output,"PASS: continuous Water -> Carrier -> UCLA; UCLA entry death/menu recovery, stage checkpoint and full chapter restart\n");
            passed=true;EditorApplication.ExitPlaymode();return;
        }
        var ucla=Object.FindFirstObjectByType<Level03UCLARoom>();
        if(ucla!=null) { TickUCLA(p,ucla);return; }
        var carrier=Object.FindFirstObjectByType<Level03CarrierRoom>();
        if(carrier==null)return;
        var flow=p.GetComponent<Level03ChapterFlow>();
        if(step<100)
        {
            Check(Level03ChapterFlow.HasCarrierCheckpoint && p.IsCurrentCheckpoint(Level03ChapterFlow.CarrierCheckpoint),"Destination entry checkpoint committed");
            Check(body.Form==BodyForm.Star && Vector2.Distance(pos,Level03ChapterFlow.CarrierSpawn)<.5f,"Any exiting form arrives as safe Star");
            Check(p.GetComponent<Level03StarEquipment>().HasHelmet && p.GetComponent<Level03StarEquipment>().HasArmor,"Carrier entry grants helmet and armor");
            Check(Object.FindObjectsByType<PlayerPossessionController>(FindObjectsSortMode.None).Length==1,"One player after handoff");
            Check(Object.FindObjectsByType<Level03WaterRoom>(FindObjectsSortMode.None).Length==0,"Old Water room unloaded");
            Check(Object.FindObjectsByType<Level03ChapterFlow>(FindObjectsSortMode.None).Length==1,"One chapter controller");
            File.AppendAllText(Output,"PASS: actual Water exit, duplicate protection, single-scene handoff, safe Star and Carrier checkpoint\n");
            Go(100);
        }
        if(flow.IsTransitioning)
        {
            Check(!flow.TryEnterUCLA(),"Repeated Carrier exit cannot load twice");
            if(step>100) Check(body.Form==BodyForm.Spider && !p.enabled && !body.Body.simulated,"Spider exit freezes for handoff");
            InputSystem.QueueStateEvent(keyboard,new KeyboardState());return;
        }
        if(step!=119 && step!=124)Check(!p.IsDead,"No unexpected Carrier deaths");
        if(EditorApplication.timeSinceStartup>nextReport)
        {
            nextReport=EditorApplication.timeSinceStartup+2;
            File.AppendAllText(Output,$"carrier step={step} form={body.Form} pos={pos} cart={carrier.carrier.position.x:F2}\n");
        }
        if(step>=106 && step<=113) Check(body.Form==BodyForm.Spider,"No return to Box after Spider handoff");
        switch(step)
        {
            case 100:
                if(Time.time-since<.7f)break;
                Check(p.enabled && body.Body.simulated && Time.timeScale==1,"Fade returns control and simulation");
                Check(GameObject.Find("Chapter doorway fade")==null,"Fade overlay removed");
                CheckArmoredStar(p,"Carrier arrival");Capture("carrier-entry");
                Go(122,Key.R);break;
            case 122:
                held=Array.Empty<Key>();
                if(p.GetComponent<RestartMenuUI>()==null || !p.GetComponent<RestartMenuUI>().IsOpen)break;
                previousPlayer=p.GetInstanceID();Button("Return to Checkpoint").onClick.Invoke();Go(123);break;
            case 123:
                if(p.GetInstanceID()==previousPlayer || Time.time-since<.25f)break;
                CheckCarrierReset(p,carrier);CheckArmoredStar(p,"Carrier checkpoint retry");
                previousPlayer=p.GetInstanceID();p.KillControlledBody(body);Go(124);break;
            case 124:
                if(p.GetInstanceID()==previousPlayer || Time.time-since<.25f)break;
                CheckCarrierReset(p,carrier);CheckArmoredStar(p,"Carrier death recovery");
                File.AppendAllText(Output,"PASS: Carrier armor visible on arrival, checkpoint retry and death recovery\n");
                menuAt=EditorApplication.timeSinceStartup;Go(101,Key.R);break;
            case 101:
                held=Array.Empty<Key>();
                var menu=p.GetComponent<RestartMenuUI>();
                if(menu==null || !menu.IsOpen)break;
                if(EditorApplication.timeSinceStartup-menuAt<.2)break;
                Check(Time.timeScale==0 && !p.IsRestarting,"R pauses in choices instead of clearing progress");
                Check(Button("Return to Checkpoint")!=null && Button("Restart Level")!=null,"Unified chapter choices");
                Button("Cancel").onClick.Invoke();Check(Time.timeScale==1,"Cancel resumes Carrier");Go(102,Key.D);break;
            case 102:
                if(carrier.carrier.position.x>7.5f)Go(103,Key.A);break;
            case 103:
                if(Time.time-since>.1f)Check(!p.GetComponent<Level03StarEquipment>().ArmorVisible && !p.GetComponent<Level03StarEquipment>().HelmetVisible,"Possessed Box hides chapter equipment");
                if(Time.time-since>.6f)Go(105,Key.A);break;
            case 105:if(body.Form==BodyForm.Spider)Go(106,Key.A);break;
            case 106:
                Check(body.Form==BodyForm.Spider,"Spider keeps control on bypass");
                if(pos.y>2.8f && pos.x>-7.2f)Go(107);break;
            case 107:if(Time.time-since>.8f)Go(108,Key.D);break;
            case 108:
                Check(body.Form==BodyForm.Spider,"Pause and reverse do not possess abandoned Box");
                Check(!p.GetComponent<Level03StarEquipment>().ArmorVisible,"Spider hides chapter armor");
                if(Time.time-since>.25f)Go(109,Key.A);break;
            case 109:
                Check(body.Form==BodyForm.Spider,"Cross bypass as Spider");
                if(pos.x>-3.1f && pos.y<3.1f){Go(110);Cast(body,new Vector2(pos.x,0));}break;
            case 110:if(Time.time-since>1.3f)Go(111,Key.D);break;
            case 111:
                Check(body.Form==BodyForm.Spider,"Retain Spider on cart approach");
                if(pos.y>3.8f && pos.x>7.4f){Go(112);Cast(body,new Vector2(10,5));}break;
            case 112:if(Time.time-since>1.3f)Go(113,Key.D);break;
            case 113:
                if(!carrier.Completed)break;
                Capture("carrier-clear");File.AppendAllText(Output,"PASS: Carrier single push, one Box-to-Spider handoff, bypass, climb, actual silk ability and upper exit\n");
                Go(114,Key.R);break;
            case 114:
                held=Array.Empty<Key>();
                if(p.GetComponent<RestartMenuUI>()==null || !p.GetComponent<RestartMenuUI>().IsOpen)break;
                previousPlayer=p.GetInstanceID();Button("Return to Checkpoint").onClick.Invoke();Go(115);break;
            case 115:
                if(p.GetInstanceID()==previousPlayer)break;
                CheckCarrierReset(p,carrier);Go(118,Key.D);break;
            case 118:
                if(body.Form!=BodyForm.Box)break;
                previousPlayer=p.GetInstanceID();p.KillControlledBody(body);Go(119);break;
            case 119:
                if(p.GetInstanceID()==previousPlayer)break;
                CheckCarrierReset(p,carrier);
                File.AppendAllText(Output,"PASS: checkpoint retry and Box death reset cart, bodies, completion and pause state\n");
                Go(120,Key.R);break;
            case 120:
                held=Array.Empty<Key>();
                if(p.GetComponent<RestartMenuUI>()==null || !p.GetComponent<RestartMenuUI>().IsOpen)break;
                Button("Restart Level").onClick.Invoke();Go(121);break;
        }
        InputSystem.QueueStateEvent(keyboard,new KeyboardState(held));
    }
    static void TickUCLA(PlayerPossessionController p,Level03UCLARoom room)
    {
        var flow=p.GetComponent<Level03ChapterFlow>();
        var body=p.CurrentBody;Vector2 pos=body.Body.position;
        if(step<200)
        {
            Check(Level03ChapterFlow.HasUCLACheckpoint && p.IsCurrentCheckpoint(Level03ChapterFlow.UCLACheckpoint),"UCLA arrival commits its safe entry checkpoint");
            Check(body.Form==BodyForm.Star && Vector2.Distance(pos,new Vector2(-11,2.7f))<.6f,"UCLA uses its safe authored Star entry");
            Check(Object.FindObjectsByType<Level03CarrierRoom>(FindObjectsSortMode.None).Length==0,"Carrier objects unloaded");
            Check(Object.FindObjectsByType<PlayerPossessionController>(FindObjectsSortMode.None).Length==1,"Only one UCLA player");
            Check(!room.StageEntered && !room.DoorOpen,"UCLA starts fresh puzzle");
            Check(p.GetComponent<Level03StarEquipment>().HasHelmet && p.GetComponent<Level03StarEquipment>().HasArmor,"Helmet and armor persist into UCLA");
            File.AppendAllText(Output,"PASS: Carrier exit -> UCLA safe Star; UCLA entry checkpoint saved; old room unloaded\n");
            Go(200);
        }
        if(flow.IsTransitioning){InputSystem.QueueStateEvent(keyboard,new KeyboardState());return;}
        if(EditorApplication.timeSinceStartup>nextReport)
        {
            nextReport=EditorApplication.timeSinceStartup+2;
            File.AppendAllText(Output,$"ucla step={step} form={body.Form} pos={pos} balls={room.BallCount} stage={room.StageEntered}\n");
        }
        switch(step)
        {
            case 200:
                if(Time.time-since<.7f)break;
                Check(p.enabled && body.Body.simulated && Time.timeScale==1 && GameObject.Find("Chapter doorway fade")==null,"UCLA fade restores control and removes overlay");
                CheckArmoredStar(p,"UCLA arrival");Capture("ucla-entry");Go(201,Key.R);break;
            case 201:
                held=Array.Empty<Key>();
                var menu=p.GetComponent<RestartMenuUI>();if(menu==null || !menu.IsOpen)break;
                Check(Time.timeScale==0 && !p.IsRestarting,"UCLA R opens shared retry menu");
                Check(Button("Return to Checkpoint")!=null && Button("Restart Level")!=null,"Unified UCLA retry choices");
                Button("Cancel").onClick.Invoke();
                Check(Time.timeScale==1 && p.IsCurrentCheckpoint(Level03ChapterFlow.UCLACheckpoint),"Cancel resumes without changing the entry checkpoint");
                previousPlayer=p.GetInstanceID();p.KillControlledBody(body);Go(203);
                break;
            case 203:
                if(p.GetInstanceID()==previousPlayer)break;
                CheckUCLAEntry(p,room);
                File.AppendAllText(Output,"PASS: UCLA entry death restores UCLA safe Star and fresh fan puzzle\n");
                Go(212,Key.R);break;
            case 212:
                held=Array.Empty<Key>();if(p.GetComponent<RestartMenuUI>()==null || !p.GetComponent<RestartMenuUI>().IsOpen)break;
                previousPlayer=p.GetInstanceID();Button("Return to Checkpoint").onClick.Invoke();Go(213);break;
            case 213:
                if(p.GetInstanceID()==previousPlayer)break;
                CheckUCLAEntry(p,room);
                File.AppendAllText(Output,"PASS: UCLA entry menu retry stays in UCLA and restores time\n");
                Go(204,Key.D);break;
            case 204:if(body.Form==BodyForm.Fan)Go(205,Key.F);break;
            case 205:
                if(Time.time-since>.2f){held=Array.Empty<Key>();Check(!p.GetComponent<Level03StarEquipment>().ArmorVisible,"Fan hides armor");}
                if(room.DoorOpen){Check(room.BallCount==room.cargo.Length,"UCLA entry fan puzzle still opens door");Go(206,Key.Q);}break;
            case 206:if(body.Form==BodyForm.Star)Go(207,Key.D);break;
            case 207:
                if(!room.StageEntered)break;
                Check(p.IsCurrentCheckpoint("UCLA-stage") && flow.RetryScene==Level03ChapterFlow.UCLAScene,"Stage checkpoint supersedes UCLA entry");
                previousPlayer=p.GetInstanceID();p.KillControlledBody(body);Go(208);break;
            case 208:
                if(p.GetInstanceID()==previousPlayer)break;
                Check(room.StageEntered && room.DoorOpen && p.IsCurrentCheckpoint("UCLA-stage"),"Existing stage progress survives death");
                Check(body.Form==BodyForm.Star && Vector2.Distance(pos,new Vector2(2.2f,.7f))<.6f && Time.timeScale==1,"Existing stage checkpoint restores safe Star");
                File.AppendAllText(Output,"PASS: original UCLA fan entry and stage checkpoint death recovery\n");
                Go(209,Key.R);break;
            case 209:
                held=Array.Empty<Key>();if(p.GetComponent<RestartMenuUI>()==null || !p.GetComponent<RestartMenuUI>().IsOpen)break;
                previousPlayer=p.GetInstanceID();Button("Return to Checkpoint").onClick.Invoke();Go(210);break;
            case 210:
                if(p.GetInstanceID()==previousPlayer)break;
                Check(room.StageEntered && p.IsCurrentCheckpoint("UCLA-stage") && Time.timeScale==1,"Menu retry retains existing UCLA checkpoint");
                Go(211,Key.R);break;
            case 211:
                held=Array.Empty<Key>();if(p.GetComponent<RestartMenuUI>()==null || !p.GetComponent<RestartMenuUI>().IsOpen)break;
                Button("Restart Level").onClick.Invoke();Go(121);break;
        }
        InputSystem.QueueStateEvent(keyboard,new KeyboardState(held));
    }
    static void CheckUCLAEntry(PlayerPossessionController p,Level03UCLARoom room)
    {
        Check(p.GetComponent<Level03StarEquipment>().HasArmor,"UCLA retry retains armor milestone");
        Check(p.IsCurrentCheckpoint(Level03ChapterFlow.UCLACheckpoint) && Level03ChapterFlow.HasUCLACheckpoint,"UCLA entry checkpoint survives retry");
        Check(p.CurrentBody.Form==BodyForm.Star && Vector2.Distance(p.CurrentBody.Body.position,Level03ChapterFlow.UCLASpawn)<.6f,"UCLA entry restores safe Star");
        Check(!room.StageEntered && !room.DoorOpen && room.BallCount==0 && room.SignSteps==0,"UCLA entry resets the puzzle");
        Check(Time.timeScale==1 && Object.FindObjectsByType<PlayerPossessionController>(FindObjectsSortMode.None).Length==1,"No stale pause or duplicate player");
    }
    static UnityEngine.UI.Button Button(string name)
    {
        foreach(var b in Object.FindObjectsByType<UnityEngine.UI.Button>(FindObjectsSortMode.None))if(b.name==name)return b;
        throw new Exception("Missing menu button: "+name);
    }
    static void CheckArmoredStar(PlayerPossessionController p,string context)
    {
        var equipment=p.GetComponent<Level03StarEquipment>();
        Check(equipment.HasArmor && equipment.ArmorVisible && equipment.HelmetVisible,context+" shows complete outfit");
        Check(equipment.GetComponentsInChildren<Collider2D>().Length==0,"Equipment adds no player colliders");
    }
    static void CheckCarrierReset(PlayerPossessionController p,Level03CarrierRoom room)
    {
        Check(p.IsCurrentCheckpoint(Level03ChapterFlow.CarrierCheckpoint) && Level03ChapterFlow.HasCarrierCheckpoint,"Retry retains latest Carrier checkpoint");
        Check(p.CurrentBody.Form==BodyForm.Star && Vector2.Distance(p.CurrentBody.Body.position,Level03ChapterFlow.CarrierSpawn)<.5f,"Retry restores safe Star");
        Check(!room.Completed && Mathf.Abs(room.carrier.position.x+1)<.05f,"Retry resets cart and completion");
        Check(Vector2.Distance(GameObject.Find("Box").transform.position,new Vector2(-4,.55f))<.3f,"Box resets");
        Check(Vector2.Distance(GameObject.Find("Reusable Spider").transform.position,new Vector2(-8,.6f))<.3f,"Spider resets");
        Check(Time.timeScale==1 && Object.FindObjectsByType<PlayerPossessionController>(FindObjectsSortMode.None).Length==1,"No stale pause or duplicate player");
    }
    static void Cast(PossessableBody body,Vector2 target)
    { Check(body.GetComponent<SpiderSilkAbility>().TryFire(target-body.Body.position),"Silk fires using existing ability"); }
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
        File.WriteAllBytes("/private/tmp/water-carrier-" + name + ".png", tex.EncodeToPNG());
        camera.targetTexture = target; RenderTexture.active = old; Object.DestroyImmediate(tex); rt.Release(); Object.DestroyImmediate(rt);
    }
}
