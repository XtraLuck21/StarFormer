using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Object=UnityEngine.Object;

[InitializeOnLoad]
public static class Level03UCLAVerification
{
    const string KeyRun="UCLA.test";
    static Keyboard keyboard; static Key[] held=Array.Empty<Key>();
    static int step, instance; static bool interrupted; static float since; static double deadline,nextLog;static bool passed;
    static Level03UCLAVerification(){EditorApplication.playModeStateChanged+=Changed;}
    public static void ReviseAndRun(){Level03UCLASetup.UpdateStage();Run();}
    public static void Run(){if(!AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/Level03-UCLA.unity"))Level03UCLASetup.Build();EditorSceneManager.OpenScene("Assets/Scenes/Level03-UCLA.unity");SessionState.SetInt(KeyRun+"input",(int)InputSystem.settings.editorInputBehaviorInPlayMode);SessionState.SetInt(KeyRun+"background",(int)InputSystem.settings.backgroundBehavior);SessionState.SetBool(KeyRun,true);File.WriteAllText("/private/tmp/ucla-test.txt","START\n");EditorApplication.EnterPlaymode();}
    static void Changed(PlayModeStateChange s)
    {
        if(!SessionState.GetBool(KeyRun,false))return;
        if(s==PlayModeStateChange.EnteredPlayMode){keyboard=InputSystem.AddDevice<Keyboard>();InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;step=0;since=Time.time;deadline=EditorApplication.timeSinceStartup+220;nextLog=0;EditorApplication.update+=Tick;}
        if(s==PlayModeStateChange.EnteredEditMode){EditorApplication.update-=Tick;if(keyboard!=null&&keyboard.added)InputSystem.RemoveDevice(keyboard);InputSystem.settings.editorInputBehaviorInPlayMode=(InputSettings.EditorInputBehaviorInPlayMode)SessionState.GetInt(KeyRun+"input",0);InputSystem.settings.backgroundBehavior=(InputSettings.BackgroundBehavior)SessionState.GetInt(KeyRun+"background",0);SessionState.SetBool(KeyRun,false);if(Application.isBatchMode)EditorApplication.Exit(passed?0:1);}
    }
    static void Tick()
    {
        if(!EditorApplication.isPlaying)return;EditorApplication.QueuePlayerLoopUpdate();
        try{
            if(EditorApplication.timeSinceStartup>deadline)throw new Exception("Route timeout");
            var r=Object.FindFirstObjectByType<Level03UCLARoom>();if(r==null||r.player.CurrentBody==null)return;
            var p=r.player;var b=p.CurrentBody;var pos=b.Body.position;
            if(EditorApplication.timeSinceStartup>nextLog){nextLog=EditorApplication.timeSinceStartup+2;Log($"step={step} {b.Form} {pos} balls={r.BallCount} panel={r.panel.CurrentRise} A={r.PanelCleared} L={r.LeftCleared} R={r.SpikesCleared} steps={r.SignSteps}");}
            Check(!p.IsDead,"No unexpected death");
            switch(step){
                case 0:if(Time.time-since>1){Check(Object.FindObjectsByType<PossessableBody>(FindObjectsSortMode.None).All(x=>x.Form!=BodyForm.Box),"No Box in stage");Object.Destroy(p.GetComponent<Level03ChapterFlow>());Capture("entry");Go(1,Key.D);}break;
                case 1:if(b.Form==BodyForm.Fan)Go(2,Key.F);break;
                case 2:if(Time.time-since>.2f)held=Array.Empty<Key>();if(r.DoorOpen){Check(r.BallCount==3,"All balls captured");Go(3,Key.Q);}break;
                case 3:if(b.Form==BodyForm.Star)Go(4,Key.D);break;
                case 4:if(b.Form==BodyForm.Bubble){Capture("stage-initial");Go(5);}break;
                case 5:if(Time.time-since>2){Check(!r.LeftCleared&&pos.y<2.7f,"Canopy requires steering, not straight ascent");Go(6,Key.D);}break;
                case 6:if(pos.x>5.9f)Go(7);break;
                case 7:if(pos.y>3.9f)Go(8,Key.A);break;
                case 8:if(pos.x<4.05f)Go(9);break;
                case 9:if(!interrupted && r.LeftCharge>.3f){Check(!r.LeftCleared,"Brief touch does not open ribbon");interrupted=true;Go(901,Key.D);}else if(r.LeftCleared){Check(!r.Completed&&!r.SpikesCleared&&!r.PanelCleared,"Left ribbon alone cannot complete stage");Capture("left-ribbon");Log("PASS left Bubble canopy and ribbon");Go(10,Key.Q,Key.D);}break;
                case 901:if(pos.x>5.2f)Go(902);break;
                case 902:if(Time.time-since>.7f){Check(r.LeftCharge==0&&!r.LeftCleared,"Interrupted ceiling press resets visible progress");Log("PASS sustained pressure, interruption and retry");Go(8,Key.A);}break;
                case 10:if(pos.x>5.85f)Go(11);break;
                case 11:if(b.Form==BodyForm.Star&&pos.y<.6f)Go(12,Key.D);break;
                case 12:if(b.Form==BodyForm.BouncyBall)Go(13);break;
                case 13:if(r.SignSteps==1){Check(!r.PanelCleared,"One impact is only one grid step");Capture("sign-one-step");Go(14);}break;
                case 14:if(Time.time-since<.15f)Check(Mathf.Abs(r.panel.CurrentRise-.7f)<.025f,"Each grid step pauses visibly");if(r.SignSteps==2){Check(!r.PanelCleared,"Two impacts do not clear sign");Capture("sign-half");instance=r.GetInstanceID();Go(15,Key.R);}break;
                case 15:if(r.GetInstanceID()!=instance){Check(r.LeftCleared&&r.SignSteps==2&&!r.PanelCleared&&!r.SpikesCleared,"Retry preserves partial sign and left ribbon");Log("PASS partial ratchet and ribbon checkpoint");Go(16,Key.D);}break;
                case 16:if(pos.x>5.8f)Go(17,Key.D);break;
                case 17:if(b.Form==BodyForm.BouncyBall)Go(18);else if(b.Form==BodyForm.Bubble && pos.x>9.95f)Go(171,Key.Q);break;
                case 171:if(b.Form==BodyForm.BouncyBall)Go(18);break;
                case 18:if(r.PanelCleared){Check(r.SignSteps==4&&!r.Completed,"Four steps reveal USC; right ribbon still required");Capture("sign-clear");Log("PASS four discrete Ball lifts");Go(19,Key.D);}break;
                case 19:if(pos.x>15.45f)Go(20);break;
                case 20:if(b.Form==BodyForm.Bubble)Go(21);break;
                case 21:Check(Time.time-since<4,"Abandoned Ball must not pin rising Bubble");if(pos.y>3.9f)Go(22,Key.D);break;
                case 22:Check(b.Form==BodyForm.Bubble,"Right route stays Bubble");if(pos.x>17.65f)Go(23);break;
                case 23:if(r.Completed){Check(r.LeftCleared&&r.SpikesCleared&&r.PanelCleared,"All three mechanisms required");Check(r.leftRibbons.activeSelf&&r.ribbons.activeSelf,"Both ribbon sets revealed");Capture("twin-ribbon-clear");Log("PASS right Bubble route and complete stage");instance=r.GetInstanceID();Go(24,Key.LeftShift,Key.R);}break;
                case 24:if(r.GetInstanceID()!=instance){Check(!r.LeftCleared&&!r.SpikesCleared&&!r.PanelCleared&&r.SignSteps==0&&!r.DoorOpen,"Full reset restores all mechanisms");Log("PASS full reset");passed=true;EditorApplication.ExitPlaymode();}break;
            }
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(held));
        }catch(Exception e){Log("FAIL "+e);Capture("failure");EditorApplication.ExitPlaymode();}
    }
    static void Go(int s,params Key[] keys){step=s;since=Time.time;held=keys;}
    static void Check(bool c,string m){if(!c)throw new Exception(m);}
    static void Log(string s)=>File.AppendAllText("/private/tmp/ucla-test.txt",s+"\n");
    static void Capture(string n){if(SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null)return;var c=Camera.main;var old=RenderTexture.active;var target=c.targetTexture;float oldSize=c.orthographicSize;var room=Object.FindFirstObjectByType<Level03UCLARoom>();c.orthographicSize=Mathf.Max(4.4f,(room.StageEntered?11.7f:7.2f)/(1600f/900));var rt=new RenderTexture(1600,900,24);var t=new Texture2D(1600,900,TextureFormat.RGB24,false);c.targetTexture=rt;c.Render();RenderTexture.active=rt;t.ReadPixels(new Rect(0,0,1600,900),0,0);t.Apply();File.WriteAllBytes("/private/tmp/ucla-"+n+".png",t.EncodeToPNG());c.targetTexture=target;c.orthographicSize=oldSize;RenderTexture.active=old;Object.DestroyImmediate(t);rt.Release();Object.DestroyImmediate(rt);}
}
