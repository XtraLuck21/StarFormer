using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>Focused ending fixture, not a substitute for playing the puzzle route.</summary>
[InitializeOnLoad]
public static class Level03EndingVerification
{
    const string Key="StarFormer.EndingVerification", Output="/private/tmp/starformer-ending-check.txt";
    static int step, oldRoom;
    static double next, deadline;
    static Vector2 stoppedPosition;
    static Level03EndingVerification() { EditorApplication.playModeStateChanged+=Changed; }
    [MenuItem("StarFormer/Level03/Verify Ending and Leave Preview")]
    public static void Run()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)return;
        if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        EditorSceneManager.OpenScene("Assets/Scenes/Level03-UCLA.unity");
        SessionState.SetBool(Key,true);
        File.WriteAllText(Output,"Focused ending verification using runtime placements; not a full puzzle playthrough.\n");
        EditorApplication.EnterPlaymode();
    }
    static void Changed(PlayModeStateChange state)
    {
        if(state==PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(Key,false))
        {step=0;deadline=EditorApplication.timeSinceStartup+90;Go(0,1);EditorApplication.update+=Tick;}
        if(state==PlayModeStateChange.ExitingPlayMode){EditorApplication.update-=Tick;SessionState.SetBool(Key,false);}
    }
    static void Tick()
    {
        EditorApplication.QueuePlayerLoopUpdate();
        try
        {
            if(EditorApplication.timeSinceStartup>deadline)throw new Exception("Timeout step "+step);
            if(EditorApplication.timeSinceStartup<next)return;
            if(step==9)
            {
                Check(SceneManager.GetActiveScene().name=="Navigation" && Time.timeScale==1,"Back to Menu loads Navigation with time restored");
                Check(Object.FindFirstObjectByType<Level03EndingPresentation>()==null,"Scene exit cleans up ending and fireworks");
                SceneManager.LoadScene(Level03ChapterFlow.UCLAScene);Go(10,1);return;
            }
            var r=Object.FindFirstObjectByType<Level03UCLARoom>();if(r==null||r.player.CurrentBody==null)return;
            switch(step)
            {
                case 0: case 10:
                    Check(!r.Completed && r.Ending==null,"Fresh UCLA entry has no ending overlay");
                    for(int i=0;i<r.cargo.Length;i++)Place(r.cargo[i],new Vector2(-2.4f,1));
                    Go(step==0?1:11,.6);break;
                case 1: case 11:
                    Check(r.DoorOpen,"Cargo opens stage entrance");
                    Place(r.player.CurrentBody.Body,new Vector2(2.2f,.5f));Go(step==1?2:12,.6);break;
                case 2: case 12:
                    Check(r.StageEntered,"Stage checkpoint established");
                    r.panel.LiftForBox(r.panel.CurrentBottom+r.panel.MaximumRise);
                    // Hold a controlled body against the left sensor; score still runs through normal FixedUpdate.
                    Place(r.player.CurrentBody.Body,r.leftButton.bounds.center);
                    r.player.CurrentBody.Body.constraints=RigidbodyConstraints2D.FreezeAll;
                    Place(r.pressureBox.Body,new Vector2(18.25f,.55f));Go(step==2?3:13,4);break;
                case 3: case 13:
                    if(!r.Completed)return;
                    Check(r.Score==3 && r.Ending!=null && r.Ending.IsOpen,"Three tasks trigger the curtain call");
                    Check(Object.FindObjectsByType<Level03EndingPresentation>(FindObjectsSortMode.None).Length==1,"Only one ending is created");
                    Check(Object.FindObjectsByType<PossessableBody>(FindObjectsSortMode.None).Length==0,"Finale keeps gameplay shells inactive");
                    Check(EventSystem.current.currentSelectedGameObject!=null,"Ending opens with button focus");
                    if(step==13)
                    {
                        var burst = Object.FindFirstObjectByType<Level03FinaleFireworks>();
                        var mesh = burst.canvasRenderer.GetMesh();
                        Log("Fireworks: vertices="+mesh.vertexCount+", cull="+burst.canvasRenderer.cull+", rect="+burst.rectTransform.rect+", depth="+burst.canvasRenderer.absoluteDepth);
                        Check(mesh.vertexCount>0,"Fireworks generate a visible burst mesh");
                        ScreenCapture.CaptureScreenshot("/private/tmp/starformer-ending-preview.png");
                        Log("PASS ending checks complete; Play Mode left at the curtain call for review.");
                        SessionState.SetBool(Key,false);EditorApplication.update-=Tick;
                        EditorWindow.GetWindow(Type.GetType("UnityEditor.GameView,UnityEditor")).Focus();return;
                    }
                    ScreenCapture.CaptureScreenshot("/private/tmp/starformer-ending-initial.png");
                    r.Ending.StayAndCelebrate();Check(!r.Ending.IsOpen,"Stay & Celebrate dismisses the card");
                    r.Ending.ShowCard();Check(r.Ending.IsOpen,"Celebration can be opened again");
                    var home=Object.FindFirstObjectByType<MainMenuButtonUI>();home.Show();
                    Check(home.IsOpen && Time.timeScale==0,"Home pauses from the ending");
                    stoppedPosition=r.VictoryPosition;Go(4,.6);break;
                case 4:
                    Check(Vector2.Distance(stoppedPosition,r.VictoryPosition)<.001f,"Star remains still under Home pause");
                    Object.FindFirstObjectByType<MainMenuButtonUI>().ContinuePlaying();
                    Check(Time.timeScale==1 && r.Ending.IsOpen,"Home resume restores the ending");
                    var restart=r.player.GetComponent<RestartMenuUI>();if(restart==null)restart=r.player.gameObject.AddComponent<RestartMenuUI>();
                    restart.Show(r.player);Check(restart.IsOpen && Time.timeScale==0,"R dialog can overlay the ending");
                    restart.Close();Check(Time.timeScale==1 && r.Ending.IsOpen,"Cancel retains the ending");
                    oldRoom=r.GetInstanceID();r.player.ConfirmManualRestart(false);Go(5,2);break;
                case 5:
                    if(r.GetInstanceID()==oldRoom || !r.Completed)return;
                    Check(r.Score==3 && r.Ending.IsOpen,"Checkpoint recovery restores completed journey without extra points");
                    Check(Object.FindObjectsByType<Level03FinaleFireworks>(FindObjectsSortMode.None).Length==1,"Retry has one fireworks layer, no leftover objects");
                    r.Ending.BackToMenu();Go(9,1);break;
            }
        }
        catch(Exception e)
        {
            Log("FAIL "+e);SessionState.SetBool(Key,false);EditorApplication.update-=Tick;
            Debug.LogException(e);
        }
    }
    static void Place(Rigidbody2D body,Vector2 at){body.position=at;body.linearVelocity=Vector2.zero;Physics2D.SyncTransforms();}
    static void Go(int value,double wait){step=value;next=EditorApplication.timeSinceStartup+wait;}
    static void Check(bool ok,string text){if(!ok)throw new Exception(text);Log("PASS "+text);}
    static void Log(string text)=>File.AppendAllText(Output,text+"\n");
}
