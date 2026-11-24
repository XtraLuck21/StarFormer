using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Object=UnityEngine.Object;

[InitializeOnLoad]
public static class Level03PrototypeVerification
{
    const string RunKey="L03.Prototype.Test";
    static Keyboard keyboard; static int step; static float since; static double deadline,nextLog; static bool passed;
    static Key[] held=Array.Empty<Key>(); static string mode; static int previousRoom;
    static Level03PrototypeVerification(){EditorApplication.playModeStateChanged+=Changed;}
    [MenuItem("StarFormer/Level03/Verify Carrier Single Push")]
    public static void Carrier()=>Begin("carrier"); public static void Fire()=>Level03OpeningVerification.Run();
    static void Begin(string value)
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Level03-"+value+".unity");
        SessionState.SetString(RunKey+".Mode",value);SessionState.SetBool(RunKey,true);
        SessionState.SetInt(RunKey+".Input",(int)InputSystem.settings.editorInputBehaviorInPlayMode);
        SessionState.SetInt(RunKey+".Background",(int)InputSystem.settings.backgroundBehavior);
        File.WriteAllText("/private/tmp/level03-"+value+"-test.txt","START\n");EditorApplication.EnterPlaymode();
    }
    static void Changed(PlayModeStateChange s)
    {
        if(!SessionState.GetBool(RunKey,false))return;
        if(s==PlayModeStateChange.EnteredPlayMode){mode=SessionState.GetString(RunKey+".Mode","");keyboard=InputSystem.AddDevice<Keyboard>();InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;passed=false;held=Array.Empty<Key>();nextLog=0;step=0;since=Time.time;deadline=EditorApplication.timeSinceStartup+140;EditorApplication.update+=Tick;}
        if(s==PlayModeStateChange.EnteredEditMode){EditorApplication.update-=Tick;if(keyboard!=null&&keyboard.added)InputSystem.RemoveDevice(keyboard);SessionState.SetBool(RunKey,false);InputSystem.settings.editorInputBehaviorInPlayMode=(InputSettings.EditorInputBehaviorInPlayMode)SessionState.GetInt(RunKey+".Input",0);InputSystem.settings.backgroundBehavior=(InputSettings.BackgroundBehavior)SessionState.GetInt(RunKey+".Background",0);if(Application.isBatchMode)EditorApplication.Exit(passed?0:1);}
    }
    static void Tick()
    {
        if(!EditorApplication.isPlaying)return;EditorApplication.QueuePlayerLoopUpdate();
        try{
            if(EditorApplication.timeSinceStartup>deadline)throw new Exception("Route timeout");
            var p=Object.FindFirstObjectByType<PlayerPossessionController>();if(p==null||p.CurrentBody==null)return;
            var b=p.CurrentBody;Vector2 pos=b.Body.position;
            if(EditorApplication.timeSinceStartup>nextLog){nextLog=EditorApplication.timeSinceStartup+2;Log($"step={step} form={b.Form} pos={pos}");}
            Check(!p.IsDead,"No deaths");
            if(mode=="carrier"){
                var r=Object.FindFirstObjectByType<Level03CarrierRoom>();
                if(step>=4 && step<=11) Check(b.Form==BodyForm.Spider,"No further form switching after Spider handoff");
                switch(step){
                case 0:
                    if(Time.time-since>1){
                        Check(GameObject.Find("Rail release")==null && GameObject.Find("Visible retracting rail stop")==null,"No hidden switch or intermediate stop");
                        Object.Destroy(p.GetComponent<Level03ChapterFlow>());
                        Capture("initial"); Go(1,Key.D);
                    }
                    break;
                case 1:
                    if(r.carrier.position.x>7.5f){Log("PASS single continuous push reaches the projection area");Go(2,Key.A);}
                    break;
                case 2:if(Time.time-since>.6f)Go(3,Key.A);break;
                case 3:if(b.Form==BodyForm.Spider)Go(4,Key.A);break;
                case 4:
                    Check(b.Form==BodyForm.Spider,"Keep Spider while climbing bypass");
                    if(pos.y>2.8f&&pos.x>-7.2f){Capture("above-box");Go(5);}
                    break;
                case 5:
                    Check(b.Form==BodyForm.Spider,"Pausing above Box must not transfer");
                    if(Time.time-since>.8f)Go(6,Key.D);
                    break;
                case 6:
                    Check(b.Form==BodyForm.Spider,"Reversing above Box must not transfer");
                    if(Time.time-since>.25f)Go(7,Key.A);
                    break;
                case 7:
                    Check(b.Form==BodyForm.Spider,"Cross above Box after separation");
                    if(pos.x>-3.1f&&pos.y<3.1f){Log("PASS Spider bypass keeps control without returning to Box");Go(8);Cast(b,new Vector2(pos.x,0));}
                    break;
                case 8:if(Time.time-since>1.3f)Go(9,Key.D);break;
                case 9:
                    Check(b.Form==BodyForm.Spider,"Remain Spider on way to cart");
                    Check(r.carrier.position.x >= r.GetComponent<Level03CarrierReadability>().PresentationRange.x && r.carrier.position.x <= r.RailLimits.y,"Cart remains in the traversable section of the rail");
                    if(pos.y>3.8f&&pos.x>7.4f){Go(10);Cast(b,new Vector2(10,5));}
                    break;
                case 10:if(Time.time-since>1.3f)Go(11,Key.D);break;
                case 11:
                    if(r.Completed){Capture("clear");Log("PASS one push, one Box-to-Spider handoff, cart climb, silk traversal and exit");previousRoom=r.GetInstanceID();p.ConfirmManualRestart(false);Go(12);}
                    break;
                case 12:
                    if(r.GetInstanceID()!=previousRoom){Check(!r.Completed&&r.carrier.position.x<0,"Restart resets cart and completion");Finish();}
                    break;
                }
            }else{
                var r=Object.FindFirstObjectByType<Level03FireRopeRoom>();
                switch(step){
                case 0:if(Time.time-since>1){Capture("initial");Go(1,Key.D);}break;
                case 1:if(b.Form==BodyForm.Fan)Go(2,Key.A);break;
                case 2:if(Time.time-since>.15f)Go(3,Key.F);break;
                case 3:if(Time.time-since>2.3f){Check(r.BurnProgress==0&&!r.BridgeDown,"Wrong-facing wind cannot burn rope");Go(4,Key.D);}break;
                case 4:if(Time.time-since>.15f)Go(5);break;
                case 5:if(r.BurnProgress>.3f){Go(6,Key.F);Capture("burning");}break;
                case 6:if(Time.time-since>.2f)held=Array.Empty<Key>();if(Time.time-since>1){Check(!r.RopeBurned&&!r.WindReachesHearth,"Interrupted burn stays incomplete");Go(7,Key.F);}break;
                case 7:if(r.BridgeDown){Capture("bridge-down");Check(!r.rope.enabled,"Rope disappears");Go(8,Key.Q);}break;
                case 8:if(b.Form==BodyForm.Star)Go(9,Key.D);break;
                case 9:if(r.Completed){Capture("clear");Log("PASS wrong wind, partial burn, resumed burn, bridge, crossing");previousRoom=r.GetInstanceID();p.ConfirmManualRestart(true);Go(10);}break;
                case 10:if(r.GetInstanceID()!=previousRoom){Check(!r.RopeBurned&&!r.BridgeDown&&r.BurnProgress==0&&r.rope.enabled,"Restart resets consumed rope");Finish();}break;
                }
            }
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(held));
        }catch(Exception e){Log("FAIL "+e);Capture("failure");EditorApplication.ExitPlaymode();}
    }
    static void Cast(PossessableBody b,Vector2 target){Check(b.GetComponent<SpiderSilkAbility>().TryFire(target-b.Body.position),"Silk fires through actual ability");}
    static void Go(int n,params Key[] keys){step=n;since=Time.time;held=keys;}
    static void Check(bool c,string s){if(!c)throw new Exception(s);}
    static void Log(string s)=>File.AppendAllText("/private/tmp/level03-"+mode+"-test.txt",s+"\n");
    static void Finish(){Log("PASS full-room reset");passed=true;EditorApplication.ExitPlaymode();}
    static void Capture(string name){if(SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null)return;var c=Camera.main;var old=RenderTexture.active;var target=c.targetTexture;var rt=new RenderTexture(1600,900,24);var t=new Texture2D(1600,900,TextureFormat.RGB24,false);c.targetTexture=rt;c.Render();RenderTexture.active=rt;t.ReadPixels(new Rect(0,0,1600,900),0,0);t.Apply();File.WriteAllBytes("/private/tmp/level03-"+mode+"-"+name+".png",t.EncodeToPNG());c.targetTexture=target;RenderTexture.active=old;Object.DestroyImmediate(t);rt.Release();Object.DestroyImmediate(rt);}
}
