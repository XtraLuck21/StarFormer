using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Object=UnityEngine.Object;

[InitializeOnLoad]
public static class Level03CarrierProjectionVerification
{
    const string RunKey="L03.Projection.Test";
    static readonly float[] Parking = {6.4f,8.4f,10.5f};
    static int trial;
    static Keyboard keyboard; static int step; static float since; static double deadline,nextLog; static bool passed;
    static Key[] held=Array.Empty<Key>(); static string mode; static int previousRoom;
    static Level03CarrierProjectionVerification(){EditorApplication.playModeStateChanged+=Changed;}
    [MenuItem("StarFormer/Level03/Verify Carrier Projection Routes")]
    public static void Carrier()=>Begin("carrier");
    static void Begin(string value)
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Level03-"+value+".unity");
        SessionState.SetString(RunKey+".Mode",value);SessionState.SetBool(RunKey,true);
        SessionState.SetInt(RunKey+".Input",(int)InputSystem.settings.editorInputBehaviorInPlayMode);
        SessionState.SetInt(RunKey+".Background",(int)InputSystem.settings.backgroundBehavior);
        File.WriteAllText("/private/tmp/carrier-projection-routes.txt","START\n");EditorApplication.EnterPlaymode();
    }
    static void Changed(PlayModeStateChange s)
    {
        if(!SessionState.GetBool(RunKey,false))return;
        if(s==PlayModeStateChange.EnteredPlayMode){mode=SessionState.GetString(RunKey+".Mode","");trial=0;keyboard=InputSystem.AddDevice<Keyboard>();InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;passed=false;held=Array.Empty<Key>();nextLog=0;step=0;since=Time.time;deadline=EditorApplication.timeSinceStartup+140;EditorApplication.update+=Tick;}
        if(s==PlayModeStateChange.EnteredEditMode){EditorApplication.update-=Tick;if(keyboard!=null&&keyboard.added)InputSystem.RemoveDevice(keyboard);SessionState.SetBool(RunKey,false);InputSystem.settings.editorInputBehaviorInPlayMode=(InputSettings.EditorInputBehaviorInPlayMode)SessionState.GetInt(RunKey+".Input",0);InputSystem.settings.backgroundBehavior=(InputSettings.BackgroundBehavior)SessionState.GetInt(RunKey+".Background",0);if(Application.isBatchMode)EditorApplication.Exit(passed?0:1);}
    }
    static void Tick()
    {
        if(!EditorApplication.isPlaying)return;EditorApplication.QueuePlayerLoopUpdate();
        try{
            if(EditorApplication.timeSinceStartup>deadline)throw new Exception("Route timeout");
            var p=Object.FindFirstObjectByType<PlayerPossessionController>();if(p==null||p.CurrentBody==null)return;
            var b=p.CurrentBody;Vector2 pos=b.Body.position;
            if(EditorApplication.timeSinceStartup>nextLog){nextLog=EditorApplication.timeSinceStartup+2;Log($"trial={trial} step={step} form={b.Form} pos={pos}");}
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
                    if(r.carrier.position.x>Parking[trial]-.6f){Log("PASS single continuous push parks between the upper platforms");Go(2,Key.A);}
                    break;
                case 2:if(Time.time-since>.6f)Go(3,Key.A);break;
                case 3:if(b.Form==BodyForm.Spider){
                    // Isolate exact endpoints after a real push/return. Route movement after this fixture is the real controller.
                    Log("FIXTURE exact cart center="+Parking[trial]+" after real push and return; no player teleport");
                    r.carrier.position=new Vector2(Parking[trial],0);r.carrier.linearVelocity=Vector2.zero;Physics2D.SyncTransforms();
                    Go(4,Key.A);}break;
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
                    Check(Mathf.Abs(r.carrier.position.x-Parking[trial])<.08f,"Cart stays at test position");
                    if(pos.y>3.8f && pos.x>Parking[trial]+.5f){
                        var art=Object.FindFirstObjectByType<Level03CarrierFilmNight>();
                        Check(art.StageReady==(trial<2),"Projection range state matches test position");
                        Check(art.ProjectionVisible==(trial<2),"Beam and screen symbol state matches position");
                        Capture("cart-ready");Go(10);Cast(b,new Vector2(trial<2?9.5f:10.6f,5));}
                    break;
                case 10:if(Time.time-since>1.3f)Go(11,Key.D);break;
                case 11:
                    if(r.Completed){Capture("clear");Log("PASS one push, one Box-to-Spider handoff, cart climb, silk traversal and exit");previousRoom=r.GetInstanceID();p.ConfirmManualRestart(false);Go(12);}
                    break;
                case 12:
                    if(r.GetInstanceID()!=previousRoom){Check(!r.Completed&&r.carrier.position.x<0,"Restart resets cart and completion");
                        Log("PASS route at cart x="+Parking[trial]);trial++;
                        if(trial==Parking.Length)Finish();else{deadline=EditorApplication.timeSinceStartup+140;Go(0);}}
                    break;
                }
            }
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(held));
        }catch(Exception e){Log("FAIL "+e);Capture("failure");EditorApplication.ExitPlaymode();}
    }
    static void Cast(PossessableBody b,Vector2 target){Check(b.GetComponent<SpiderSilkAbility>().TryFire(target-b.Body.position),"Silk fires through actual ability");}
    static void Go(int n,params Key[] keys){step=n;since=Time.time;held=keys;}
    static void Check(bool c,string s){if(!c)throw new Exception(s);}
    static void Log(string s)=>File.AppendAllText("/private/tmp/carrier-projection-routes.txt",s+"\n");
    static void Finish(){Log("PASS full-room reset");passed=true;EditorApplication.ExitPlaymode();}
    static void Capture(string name){if(SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null)return;var c=Camera.main;var old=RenderTexture.active;var target=c.targetTexture;var rt=new RenderTexture(1600,900,24);var t=new Texture2D(1600,900,TextureFormat.RGB24,false);c.targetTexture=rt;c.Render();RenderTexture.active=rt;t.ReadPixels(new Rect(0,0,1600,900),0,0);t.Apply();File.WriteAllBytes("/private/tmp/carrier-projection-"+trial+"-"+name+".png",t.EncodeToPNG());c.targetTexture=target;RenderTexture.active=old;Object.DestroyImmediate(t);rt.Release();Object.DestroyImmediate(rt);}
}
