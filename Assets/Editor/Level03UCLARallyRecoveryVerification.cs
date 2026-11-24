using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Object = UnityEngine.Object;

/// <summary>Focused pressure/checkpoint probes. Test placements are not a full route playthrough.</summary>
[InitializeOnLoad]
public static class Level03UCLARallyRecoveryVerification
{
    const string RunKey="UCLA.Rally.Recovery", Output="/private/tmp/ucla-rally-recovery.txt";
    static int step, oldPlayer, scoreEvents;
    static double deadline, next;
    static Keyboard keyboard;
    static Key[] held=Array.Empty<Key>();
    static Level03UCLARallyRecoveryVerification(){EditorApplication.playModeStateChanged+=Changed;}
    [MenuItem("StarFormer/Level03/Verify UCLA Rally Pressure and Recovery")]
    public static void Run()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)return;
        if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        EditorSceneManager.OpenScene("Assets/Scenes/Level03-UCLA.unity");
        SessionState.SetInt(RunKey+"input",(int)InputSystem.settings.editorInputBehaviorInPlayMode);
        SessionState.SetInt(RunKey+"background",(int)InputSystem.settings.backgroundBehavior);
        SessionState.SetBool(RunKey,true);
        File.WriteAllText(Output,"START: fixture placements test pressure rules and recovery, not the full route.\n");
        EditorApplication.EnterPlaymode();
    }
    static void Changed(PlayModeStateChange s)
    {
        if(!SessionState.GetBool(RunKey,false))return;
        if(s==PlayModeStateChange.EnteredPlayMode)
        {
            keyboard=InputSystem.AddDevice<Keyboard>();held=Array.Empty<Key>();
            InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            step=scoreEvents=0;deadline=EditorApplication.timeSinceStartup+60;Go(0,1);EditorApplication.update+=Tick;
        }
        if(s==PlayModeStateChange.ExitingPlayMode)EditorApplication.update-=Tick;
        if(s==PlayModeStateChange.EnteredEditMode)
        {
            if(keyboard!=null&&keyboard.added)InputSystem.RemoveDevice(keyboard);
            InputSystem.settings.editorInputBehaviorInPlayMode=(InputSettings.EditorInputBehaviorInPlayMode)SessionState.GetInt(RunKey+"input",0);
            InputSystem.settings.backgroundBehavior=(InputSettings.BackgroundBehavior)SessionState.GetInt(RunKey+"background",0);
            SessionState.SetBool(RunKey,false);
        }
    }
    static void Tick()
    {
        EditorApplication.QueuePlayerLoopUpdate();
        try
        {
            if(EditorApplication.timeSinceStartup>deadline)throw new Exception("Timeout at step "+step);
            if(keyboard!=null)InputSystem.QueueStateEvent(keyboard,new KeyboardState(held));
            if(EditorApplication.timeSinceStartup<next)return;
            var r=Object.FindFirstObjectByType<Level03UCLARoom>();if(r==null||r.player.CurrentBody==null)return;
            var p=r.player;var body=p.CurrentBody;
            switch(step)
            {
                case 0:for(int i=0;i<r.cargo.Length;i++)Place(r.cargo[i],new Vector2(-2.4f,1));Go(1,.5);break;
                case 1:if(!r.DoorOpen)return;Place(body.Body,new Vector2(2.2f,.5f));Go(2,.5);break;
                case 2:
                    Check(r.StageEntered&&p.IsCurrentCheckpoint("UCLA-stage"),"Stage checkpoint established");
                    r.ScoreChanged+=CountScore;Place(body.Body,new Vector2(18.25f,.5f));Go(3,1.7);break;
                case 3:
                    Check(r.RightCharge==0&&r.Score==0,"Star standing on plate cannot score");
                    Place(body.Body,new Vector2(2.2f,.5f));Place(r.pressureBox.Body,new Vector2(18.25f,.55f));Go(4,.5);break;
                case 4:
                    Check(r.RightCharge>0&&r.RightCharge<1&&!r.RightCleared,"Box pressure charges progressively");
                    Place(r.pressureBox.Body,new Vector2(16,.55f));Go(5,.8);break;
                case 5:
                    Check(r.RightCharge==0&&!r.RightCleared,"Removing Box before completion resets pressure");
                    Place(r.pressureBox.Body,new Vector2(18.25f,.55f));Go(6,2);break;
                case 6:
                    Check(!r.pressureBox.IsControlled&&r.RightCleared&&r.Score==1&&scoreEvents==1,"Abandoned Box scores once; right-first is allowed");
                    Check(!r.Completed,"Right task alone cannot finish the room");
                    oldPlayer=p.GetInstanceID();p.KillControlledBody(body);Go(7,2);break;
                case 7:
                    if(p.GetInstanceID()==oldPlayer)return;
                    Check(r.Score==1&&r.RightCleared&&!r.LeftCleared&&!r.PanelCleared,"Death retains completed right task without duplicate points");
                    Check(p.IsCurrentCheckpoint("UCLA-stage")&&body.Form==BodyForm.Star&&Time.timeScale==1,"Death returns Star to stage checkpoint with time restored");
                    Check(Mathf.Abs(r.pressureBox.Body.position.x-16)<.05f,"Retry resets movable Box position");
                    Place(body.Body,r.pressureBox.Body.position);p.RequestPossession(body,r.pressureBox);Go(8,.6);break;
                case 8:
                    Check(body.Form==BodyForm.Box,"Box can be occupied after retry");held=new[]{Key.A};Go(9,0);break;
                case 9:
                    if(body.Form!=BodyForm.BouncyBall)return;
                    Check(true,"Occupied Box can move left and transfer to Bouncy Ball after right-first route");
                    File.AppendAllText(Output,"PASS all focused rally recovery checks\n");EditorApplication.ExitPlaymode();break;
            }
        }
        catch(Exception ex){File.AppendAllText(Output,"FAIL "+ex+"\n");EditorApplication.ExitPlaymode();}
    }
    static void CountScore(int score){scoreEvents++;}
    static void Place(Rigidbody2D rb,Vector2 p){rb.position=p;rb.linearVelocity=Vector2.zero;Physics2D.SyncTransforms();}
    static void Go(int value,double delay){step=value;next=EditorApplication.timeSinceStartup+delay;}
    static void Check(bool value,string label){if(!value)throw new Exception(label);File.AppendAllText(Output,"PASS "+label+"\n");}
}
