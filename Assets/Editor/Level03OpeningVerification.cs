using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Object=UnityEngine.Object;

[InitializeOnLoad]
public static class Level03OpeningVerification
{
    const string RunKey="L03.Opening.Test";
    static Keyboard keyboard; static int step; static float since; static double deadline,nextLog; static bool passed, markersVisible, earnedHelmet;
    static Key[] held=Array.Empty<Key>(); static string mode; static int previousRoom;
    static Level03OpeningVerification(){EditorApplication.playModeStateChanged+=Changed;}
    public static void Run()=>Begin("fire-rope");
    static void Begin(string value)
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Level03-"+value+".unity");
        SessionState.SetString(RunKey+".Mode",value);SessionState.SetBool(RunKey,true);
        SessionState.SetInt(RunKey+".Input",(int)InputSystem.settings.editorInputBehaviorInPlayMode);
        SessionState.SetInt(RunKey+".Background",(int)InputSystem.settings.backgroundBehavior);
        File.WriteAllText("/private/tmp/opening-"+value+"-test.txt","START\n");EditorApplication.EnterPlaymode();
    }
    static void Changed(PlayModeStateChange s)
    {
        if(!SessionState.GetBool(RunKey,false))return;
        if(s==PlayModeStateChange.EnteredPlayMode){mode=SessionState.GetString(RunKey+".Mode","");keyboard=InputSystem.AddDevice<Keyboard>();InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;passed=false;markersVisible=true;earnedHelmet=false;held=Array.Empty<Key>();nextLog=0;step=0;since=Time.time;deadline=EditorApplication.timeSinceStartup+140;EditorApplication.update+=Tick;}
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
            if (step != 30 && step != 12) Check(!p.IsDead,"No unexpected deaths");
            {
                var r=Object.FindFirstObjectByType<Level03FireRopeRoom>();
                switch(step){
                case 0:if(Time.time-since>1){
                    Check(!Level03ChapterFlow.HasWaterCheckpoint,"No premature checkpoint");
                    Check(pos.x < -16,"Opening spawn");
                    Check(!p.GetComponent<Level03StarEquipment>().HasHelmet,"Opening has no premature helmet");
                    Capture("opening"); previousRoom=p.GetInstanceID();
                    p.KillControlledBody(b); Go(30);
                }break;
                case 30:if(p.GetInstanceID()!=previousRoom){Check(pos.x < -16 && Time.timeScale==1,"Death before CP returns to opening");Go(31,Key.D);}break;
                case 31:if(pos.x > -14){
                    var notice=Object.FindFirstObjectByType<Level03OpeningNotice>();
                    Check(notice.enabled ? notice.IsReading : !notice.IsReading,"Notice obeys scene presentation setting on approach");
                    Capture("notice"); var menu=p.gameObject.AddComponent<RestartMenuUI>();menu.Show(p);
                    Check(Time.timeScale==0,"Retry menu pauses");menu.Close();Check(Time.timeScale==1,"Cancel resumes");Go(1,Key.D);
                }break;
                case 1:if(b.Form==BodyForm.Fan){Check(!Object.FindFirstObjectByType<Level03OpeningNotice>().IsReading,"Notice hides after leaving");Go(2,Key.A);}break;
                case 2:if(Time.time-since>.15f)Go(3,Key.F);break;
                case 3:if(Time.time-since>2.3f){Check(r.BurnProgress==0&&!r.BridgeDown,"Wrong-facing wind cannot burn rope");Go(4,Key.D);}break;
                case 4:if(Time.time-since>.15f)Go(5);break;
                case 5:if(r.BurnProgress>.3f){Go(6,Key.F);Capture("burning");}break;
                case 6:if(Time.time-since>.2f)held=Array.Empty<Key>();if(Time.time-since>1){Check(!r.RopeBurned&&!r.WindReachesHearth,"Interrupted burn stays incomplete");Go(7,Key.F);}break;
                case 7:if(r.BridgeDown){Capture("bridge-down");Check(!r.rope.enabled,"Rope disappears");Go(8,Key.Q);}break;
                case 8:if(b.Form==BodyForm.Star)Go(9,Key.D);break;
                case 9:
                    var equipment = p.GetComponent<Level03StarEquipment>();
                    if (r != null && equipment.HasHelmet && !equipment.IsRevealing && !earnedHelmet)
                    { Check(equipment.HelmetVisible,"Safe-bank helmet is visible before entering Water"); earnedHelmet=true; Capture("helmet-earned"); }
                    if (r != null && r.Completed) Check(!p.GetComponent<Level03ChapterFlow>().TryEnterWater(),"Duplicate exit ignored");
                    if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name==Level03ChapterFlow.WaterScene){
                    Check(earnedHelmet,"Helmet is earned on Fire Rope safe bank before scene transition");
                    Check(Level03ChapterFlow.HasWaterCheckpoint && p.HasCheckpointInCurrentScene,"Crossing saves destination checkpoint");
                    Check(pos.x > -.5f && pos.x < .9f && pos.y > 6.4f,"Safe Water entry");
                    Check(b.Form==BodyForm.Star,"Water enters as Star");
                    Check(Object.FindObjectsByType<PlayerPossessionController>(FindObjectsSortMode.None).Length==1,"Single player");
                    Check(Object.FindObjectsByType<Level03FireRopeRoom>(FindObjectsSortMode.None).Length==0,"Old room unloaded");
                    Log("PASS opening, notice, pause, wrong wind, partial/resumed burn, crossing and saved Water entry");
                    Go(10);
                }break;
                case 10:if(Time.time-since>.8f){
                    Check(pos.y > 6.4f,"Water entry remains safely grounded");
                    Check(p.GetComponent<Level03StarEquipment>().HasHelmet && p.GetComponent<Level03StarEquipment>().HelmetVisible,"Water entry retains visible helmet");Capture("water-entry");
                    Go(40,Key.D);
                }break;
                case 40:if(b.Form==BodyForm.Box)Go(41);break;
                case 41:if(Time.time-since>.3f){RecordBoxMarker(b,"first-entry");Go(42,Key.K);}break;
                case 42:if(Time.time-since>.3f){RecordBoxMarker(b,"shrunk");Go(43,Key.J);}break;
                case 43:if(Time.time-since>.3f){RecordBoxMarker(b,"grown");previousRoom=p.GetInstanceID();p.ConfirmManualRestart(false);Go(11);}break;
                case 11:if(p.GetInstanceID()!=previousRoom){
                    Check(p.IsCurrentCheckpoint(Level03ChapterFlow.WaterCheckpoint),"Manual retry retains CP");Go(45,Key.D);
                }break;
                case 45:if(b.Form==BodyForm.Box)Go(46);break;
                case 46:if(Time.time-since>.3f){RecordBoxMarker(b,"after-checkpoint");previousRoom=p.GetInstanceID();p.KillControlledBody(b);Go(12);}break;
                case 12:if(p.GetInstanceID()!=previousRoom){
                    Check(p.IsCurrentCheckpoint(Level03ChapterFlow.WaterCheckpoint) && b.Form==BodyForm.Star && Time.timeScale==1,"Death restores Water CP and time");
                    Check(pos.x > -.5f && pos.x < .9f && pos.y > 6.4f,"Death restores safe position");
                    Check(p.GetComponent<Level03StarEquipment>().HasHelmet,"Death recovery retains helmet");
                    p.ConfirmManualRestart(true);Go(13);
                }break;
                case 13:if(r!=null){
                    Check(!p.GetComponent<Level03StarEquipment>().HasHelmet,"Restart Level clears helmet");
                    Check(!Level03ChapterFlow.HasWaterCheckpoint && !r.RopeBurned && pos.x < -16,"Full chapter restart returns to opening and resets rope");
                    Log("PASS Water manual retry, death recovery, no transition loop, full Level 3 restart");Check(markersVisible,"Possessed Box marker must be visible on first entry, resize and checkpoint retry");Log("PASS Water Box marker visibility across entry, resize and checkpoint retry");Finish();
                }break;
                }
            }
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(held));
        }catch(Exception e){Log("FAIL "+e);Capture("failure");EditorApplication.ExitPlaymode();}
    }
    static void RecordBoxMarker(PossessableBody body,string phase)
    {
        Check(!Object.FindFirstObjectByType<Level03StarEquipment>().HelmetVisible,"Possessed Box has no floating helmet");
        var mark=body.GetComponentInChildren<StarVisual>(true).GetComponent<SpriteRenderer>();
        var box=body.GetComponent<SpriteRenderer>();
        Check(body.IsControlled && mark.gameObject.activeInHierarchy && mark.enabled && mark.sprite!=null,"Box owns an active generated star marker");
        Capture("box-marker-"+phase);
        // Compare actual camera pixels with and without the marker: an active renderer
        // alone does not prove that the box or plumbing is not drawing over it.
        var camera=Camera.main;var old=RenderTexture.active;var target=camera.targetTexture;
        var rt=new RenderTexture(1600,900,24);var tex=new Texture2D(1600,900,TextureFormat.RGB24,false);
        int changed=0;
        try
        {
            camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;
            tex.ReadPixels(new Rect(0,0,1600,900),0,0);tex.Apply();var shown=tex.GetPixels32();
            mark.enabled=false;camera.Render();tex.ReadPixels(new Rect(0,0,1600,900),0,0);tex.Apply();var hidden=tex.GetPixels32();
            for(int i=0;i<shown.Length;i++)if(Mathf.Abs(shown[i].r-hidden[i].r)+Mathf.Abs(shown[i].g-hidden[i].g)+Mathf.Abs(shown[i].b-hidden[i].b)>20)changed++;
        }
        finally
        {
            mark.enabled=true;camera.targetTexture=target;RenderTexture.active=old;
            Object.DestroyImmediate(tex);rt.Release();Object.DestroyImmediate(rt);
        }
        bool visible=changed>4;markersVisible &= visible;
        Log($"BOX MARKER {phase}: visible={visible} changedPixels={changed} boxOrder={box.sortingOrder} markerOrder={mark.sortingOrder}");
    }
    static void Go(int n,params Key[] keys){step=n;since=Time.time;held=keys;}
    static void Check(bool c,string s){if(!c)throw new Exception(s);}
    static void Log(string s)=>File.AppendAllText("/private/tmp/opening-"+mode+"-test.txt",s+"\n");
    static void Finish(){Log("PASS FIRE OPENING INTEGRATION");passed=true;EditorApplication.ExitPlaymode();}
    static void Capture(string name){if(SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null)return;var c=Camera.main;var old=RenderTexture.active;var target=c.targetTexture;var rt=new RenderTexture(1600,900,24);var t=new Texture2D(1600,900,TextureFormat.RGB24,false);c.targetTexture=rt;c.Render();RenderTexture.active=rt;t.ReadPixels(new Rect(0,0,1600,900),0,0);t.Apply();File.WriteAllBytes("/private/tmp/level03-"+mode+"-"+name+".png",t.EncodeToPNG());c.targetTexture=target;RenderTexture.active=old;Object.DestroyImmediate(t);rt.Release();Object.DestroyImmediate(rt);}
}
