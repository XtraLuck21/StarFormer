using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Object=UnityEngine.Object;

/// <summary>Boundary probes use explicit test placements; the separate Water-to-UCLA run proves the playable route.</summary>
[InitializeOnLoad]
public static class Level03CarrierFilmNightVerification
{
    const string KeyName="Carrier.FilmNight.Verify";
    const string Output="/private/tmp/carrier-film-boundaries.txt";
    static Keyboard keyboard;
    static int step,shot;
    static float since;
    static double deadline;
    static bool passed;
    static Rigidbody2D probe;
    static readonly Vector2[] Origins={new Vector2(-10,5),new Vector2(12,4),new Vector2(0,8.4f)};
    static readonly Vector2[] Directions={Vector2.left,Vector2.right,Vector2.up};
    static Level03CarrierFilmNightVerification(){EditorApplication.playModeStateChanged+=Changed;}
    [MenuItem("StarFormer/Level03/Verify Carrier Film Night Boundaries")]
    public static void Run()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)return;
        if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        EditorSceneManager.OpenScene("Assets/Scenes/Level03-carrier.unity");
        File.WriteAllText(Output,"START: boundary probes, NOT a substitute for continuous route verification\n");
        SessionState.SetInt(KeyName+".Input",(int)InputSystem.settings.editorInputBehaviorInPlayMode);
        SessionState.SetInt(KeyName+".Background",(int)InputSystem.settings.backgroundBehavior);
        SessionState.SetBool(KeyName,true);EditorApplication.EnterPlaymode();
    }
    static void Changed(PlayModeStateChange s)
    {
        if(!SessionState.GetBool(KeyName,false))return;
        if(s==PlayModeStateChange.EnteredPlayMode)
        {
            keyboard=InputSystem.AddDevice<Keyboard>();
            InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            step=shot=0;passed=false;since=Time.time;deadline=EditorApplication.timeSinceStartup+75;EditorApplication.update+=Tick;
        }
        if(s==PlayModeStateChange.EnteredEditMode)
        {
            EditorApplication.update-=Tick;if(keyboard!=null&&keyboard.added)InputSystem.RemoveDevice(keyboard);
            InputSystem.settings.editorInputBehaviorInPlayMode=(InputSettings.EditorInputBehaviorInPlayMode)SessionState.GetInt(KeyName+".Input",0);
            InputSystem.settings.backgroundBehavior=(InputSettings.BackgroundBehavior)SessionState.GetInt(KeyName+".Background",0);
            SessionState.SetBool(KeyName,false);if(Application.isBatchMode)EditorApplication.Exit(passed?0:1);
        }
    }
    static void Tick()
    {
        if(!EditorApplication.isPlaying)return;EditorApplication.QueuePlayerLoopUpdate();
        try
        {
            Check(EditorApplication.timeSinceStartup<deadline,"Timeout");
            var room=Object.FindFirstObjectByType<Level03CarrierRoom>();if(room==null||room.player.CurrentBody==null)return;
            var p=room.player;var body=p.CurrentBody;var movement=body.GetComponent<HexagonSurfaceMovement>();
            Key[] held=Array.Empty<Key>();
            switch(step)
            {
                case 0:
                    if(Time.time-since<.6f)break;
                    Check(GameObject.Find("First overhead island")==null,"Middle island removed");
                    Check(GameObject.Find("Carrier Film Night Art").GetComponentsInChildren<Collider2D>().Length==0,"Art has no colliders");
                    Check(GameObject.Find("Film night cart artwork").GetComponentsInChildren<Collider2D>().Length==0,"Moving art has no colliders");
                    var labels=Object.FindObjectsByType<TextMeshPro>(FindObjectsSortMode.None).Select(t=>t.text).ToArray();
                    Check(labels.Length==3 && labels.Contains("EXIT") && labels.Contains("USC FILM CLUB") && labels.Contains("SET THE STAGE"),"Only title, subtitle and exit world labels remain");
                    Check(p.GetComponent<FormControlsHUD>()!=null,"Shared upper-left controls retained");
                    Check(Object.FindObjectsByType<NonClimbableSurface>(FindObjectsSortMode.None).Length==4,"Four sealed boundary surfaces");
                    Check(!Object.FindFirstObjectByType<Level03CarrierFilmNight>().StageReady,"Fresh room is unparked");
                    Capture("initial");Go(1);break;
                case 1:
                    held=new[]{Key.A};
                    if(body.Form==BodyForm.Spider)
                    {
                        foreach(var wall in Object.FindObjectsByType<NonClimbableSurface>(FindObjectsSortMode.None))
                        {
                            var c=wall.GetComponent<Collider2D>();Check(!movement.CanClimb(c),"Cannot climb "+wall.name);
                            Check(!movement.TryAttachFromSilk(c,Vector2.up),"Cannot silk-attach "+wall.name);
                        }
                        Check(movement.CanClimb(GameObject.Find("Spider bypass climb pier").GetComponent<Collider2D>()),"Left bypass still climbable");
                        Check(movement.CanClimb(GameObject.Find("Carrier crown").GetComponent<Collider2D>()),"Cart still climbable");
                        held=Array.Empty<Key>();Go(2);
                    }
                    break;
                case 2:
                    movement.Release();body.Body.position=Origins[shot];body.Body.linearVelocity=Vector2.zero;Physics2D.SyncTransforms();
                    Check(body.GetComponent<SpiderSilkAbility>().TryFire(Directions[shot]),"Silk probe fired "+shot);Go(3);break;
                case 3:
                    Check(!body.GetComponent<SpiderSilkAbility>().IsPulling,"Boundary never becomes silk anchor");
                    Check(movement.AttachedSurface==null || movement.AttachedSurface.GetComponentInParent<NonClimbableSurface>()==null,"No boundary attachment");
                    Check(body.Body.position.x>-10.8f && body.Body.position.x<12.8f && body.Body.position.y<9.4f,"Spider stays within bounds");
                    if(Time.time-since>1.1f){Log("PASS actual Spider silk rejected boundary "+shot);shot++;Go(shot<3?2:4);}break;
                case 4:
                    movement.Release();body.Body.position=new Vector2(-10.15f,.65f);body.Body.linearVelocity=Vector2.zero;Physics2D.SyncTransforms();Go(5);break;
                case 5:
                    held=new[]{Key.A};
                    Check(body.Body.position.x>-10.81f,"Left wall blocks walking");Check(body.Body.position.y<1.2f,"Cannot climb left boundary");
                    if(Time.time-since>1.5f){held=Array.Empty<Key>();movement.Release();body.Body.position=new Vector2(12.15f,.65f);body.Body.linearVelocity=Vector2.zero;Go(6);}break;
                case 6:
                    held=new[]{Key.D};
                    Check(body.Body.position.x<12.81f,"Right wall blocks walking");Check(body.Body.position.y<1.2f,"Cannot climb right boundary");
                    if(Time.time-since>1.5f){held=Array.Empty<Key>();Log("PASS actual Spider presses both walls without climbing or escaping");Go(7);}break;
                case 7:
                    p.enabled=false;
                    var go=new GameObject("Temporary corner collision probe",typeof(Rigidbody2D),typeof(CircleCollider2D));
                    probe=go.GetComponent<Rigidbody2D>();probe.gravityScale=0;probe.collisionDetectionMode=CollisionDetectionMode2D.Continuous;go.GetComponent<CircleCollider2D>().radius=.3f;
                    probe.position=new Vector2(12,8.4f);probe.linearVelocity=new Vector2(25,25);Go(8);break;
                case 8:
                    Check(probe.position.x<12.8f && probe.position.y<9.4f,"Top right corner sealed");
                    if(Time.time-since>.6f){probe.position=new Vector2(-10,8.4f);probe.linearVelocity=new Vector2(-25,25);Go(9);}break;
                case 9:
                    Check(probe.position.x>-10.8f && probe.position.y<9.4f,"Top left corner sealed");
                    if(Time.time-since>.6f){probe.position=new Vector2(-10,.6f);probe.linearVelocity=new Vector2(-25,-25);Go(10);}break;
                case 10:
                    Check(probe.position.x>-10.8f && probe.position.y>0,"Lower left corner sealed");
                    if(Time.time-since>.6f){probe.position=new Vector2(12,.6f);probe.linearVelocity=new Vector2(25,-25);Go(11);}break;
                case 11:
                    Check(probe.position.x<12.8f && probe.position.y>0,"Lower right corner sealed");
                    if(Time.time-since>.6f){Object.Destroy(probe.gameObject);probe=null;room.carrier.position=new Vector2(7.8f,0);room.carrier.linearVelocity=Vector2.zero;Go(12);}break;
                case 12:
                    if(Time.time-since<1f)break;
                    var art=Object.FindFirstObjectByType<Level03CarrierFilmNight>();Check(art.StageReady && art.Illumination>.95f && art.ProjectionVisible,"Parked stage lights fade on");Capture("ready");
                    room.carrier.position=new Vector2(6,0);Go(13);break;
                case 13:
                    if(Time.time-since<1f)break;
                    Check(!Object.FindFirstObjectByType<Level03CarrierFilmNight>().StageReady && Object.FindFirstObjectByType<Level03CarrierFilmNight>().Illumination<.05f,"Leaving bay fades stage feedback off");
                    room.carrier.position=new Vector2(6.4f,0);Go(14);break;
                case 14:
                    if(Time.time-since<1f)break;
                    Check(Object.FindFirstObjectByType<Level03CarrierFilmNight>().ProjectionVisible,"Left endpoint projects");
                    room.carrier.position=new Vector2(8.4f,0);Go(15);break;
                case 15:
                    if(Time.time-since<1f)break;
                    Check(Object.FindFirstObjectByType<Level03CarrierFilmNight>().ProjectionVisible,"Right endpoint projects");
                    room.carrier.position=new Vector2(7.3f,0);room.carrier.linearVelocity=new Vector2(.5f,0);
                    Check(Object.FindFirstObjectByType<Level03CarrierFilmNight>().StageReady,"Movement within zone does not switch off projection");
                    room.carrier.position=new Vector2(10.5f,0);room.carrier.linearVelocity=Vector2.zero;Go(16);break;
                case 16:
                    if(Time.time-since<1f)break;
                    Check(!Object.FindFirstObjectByType<Level03CarrierFilmNight>().ProjectionVisible,"Under-exit position is outside projection zone");
                    Check(Mathf.Abs(room.carrier.position.x-10.5f)<.01f,"Rail allows cart beneath exit");
                    Log("PASS four corner probes; hint checks; projection endpoints; moving in zone; fade outside; rail reaches under exit");passed=true;EditorApplication.ExitPlaymode();return;
            }
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(held));
        }
        catch(Exception e){Log("FAIL step="+step+" "+e);Capture("failure");EditorApplication.ExitPlaymode();}
    }
    static void Go(int next){step=next;since=Time.time;}
    static void Check(bool value,string message){if(!value)throw new Exception(message);}
    static void Log(string value)=>File.AppendAllText(Output,value+"\n");
    static void Capture(string name)
    {
        var camera=Camera.main;if(camera==null)return;var old=RenderTexture.active;var target=camera.targetTexture;
        var rt=new RenderTexture(1600,900,24);var texture=new Texture2D(1600,900,TextureFormat.RGB24,false);
        try{camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;texture.ReadPixels(new Rect(0,0,1600,900),0,0);texture.Apply();File.WriteAllBytes("/private/tmp/carrier-film-"+name+".png",texture.EncodeToPNG());}
        finally{camera.targetTexture=target;RenderTexture.active=old;Object.DestroyImmediate(texture);rt.Release();Object.DestroyImmediate(rt);}
    }
}
