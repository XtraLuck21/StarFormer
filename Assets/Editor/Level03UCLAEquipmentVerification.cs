using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

/// <summary>Appearance integration probes, not a complete puzzle playthrough.</summary>
[InitializeOnLoad]
public static class Level03UCLAEquipmentVerification
{
    const string Key="UCLA.Equipment.Verify";
    const string Output="/private/tmp/ucla-equipment-verification.txt";
    static int step, oldPlayer;
    static double deadline, next;
    static Level03UCLAEquipmentVerification(){EditorApplication.playModeStateChanged+=Changed;}
    [MenuItem("StarFormer/Level03/Verify UCLA Equipment B")]
    public static void Run()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)return;
        if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        EditorSceneManager.OpenScene("Assets/Scenes/"+Level03ChapterFlow.CarrierScene+".unity");
        File.WriteAllText(Output,"START: appearance probes; Carrier exit is reached by test placement.\n");
        SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();
    }
    static void Changed(PlayModeStateChange state)
    {
        if(!SessionState.GetBool(Key,false))return;
        if(state==PlayModeStateChange.EnteredPlayMode)
        {step=0;deadline=EditorApplication.timeSinceStartup+75;next=EditorApplication.timeSinceStartup+2;EditorApplication.update+=Tick;}
        if(state==PlayModeStateChange.ExitingPlayMode)EditorApplication.update-=Tick;
        if(state==PlayModeStateChange.EnteredEditMode)
        {SessionState.SetBool(Key,false);EditorSceneManager.OpenScene("Assets/Scenes/"+Level03ChapterFlow.UCLAScene+".unity");}
    }
    static void Tick()
    {
        try
        {
            if(EditorApplication.timeSinceStartup>deadline)throw new Exception("Timeout at step "+step);
            if(EditorApplication.timeSinceStartup<next)return;
            var p=Object.FindFirstObjectByType<PlayerPossessionController>();
            if(p==null||p.CurrentBody==null)return;
            var e=p.GetComponent<Level03StarEquipment>();
            var scene=SceneManager.GetActiveScene().name;
            switch(step)
            {
                case 0:
                    Check(e.HasArmor&&e.ArmorVisible&&!e.HasWeapons&&!e.WeaponsVisible,"Carrier retains helmet/armor only");
                    var room=Object.FindFirstObjectByType<Level03CarrierRoom>();
                    p.CurrentBody.Body.position=room.exitSensor.bounds.center;
                    p.CurrentBody.Body.linearVelocity=Vector2.zero;
                    Go(1);break;
                case 1:
                    if(scene!=Level03ChapterFlow.UCLAScene)return;
                    Check(!p.GetComponent<Level03ChapterFlow>().IsTransitioning,"Arrival fade completed");
                    Full(p,e,"Carrier to UCLA arrival");Capture("arrival",false);Capture("close",true);
                    oldPlayer=p.GetInstanceID();Check(p.ConfirmManualRestart(false),"Checkpoint retry requested");Go(2);break;
                case 2:
                    if(p.GetInstanceID()==oldPlayer)return;
                    Full(p,e,"UCLA checkpoint retry");
                    var target=Object.FindObjectsByType<PossessableBody>(FindObjectsSortMode.None).First(b=>b.Form==BodyForm.Fan&&b.IsReady);
                    p.CurrentBody.Body.position=target.Body.position;
                    p.CurrentBody.Body.linearVelocity=Vector2.zero;
                    Physics2D.SyncTransforms();
                    p.RequestPossession(p.CurrentBody,target);Go(3);break;
                case 3:
                    Check(p.CurrentBody.Form!=BodyForm.Star&&!e.WeaponsVisible&&!e.ArmorVisible&&!e.HelmetVisible,"Possession hides all Star equipment");
                    oldPlayer=p.GetInstanceID();Check(p.ConfirmManualRestart(false),"Retry from occupied form requested");Go(4);break;
                case 4:
                    if(p.GetInstanceID()==oldPlayer)return;
                    Full(p,e,"Return from occupied form to checkpoint");
                    p.KillControlledBody(p.CurrentBody);oldPlayer=p.GetInstanceID();Go(5);break;
                case 5:
                    if(p.GetInstanceID()==oldPlayer)return;
                    Full(p,e,"Death recovery");
                    Check(p.ConfirmManualRestart(true),"Restart Level requested");Go(6);break;
                case 6:
                    if(scene!=Level03ChapterFlow.StartScene)return;
                    Check(!e.HasHelmet&&!e.HasArmor&&!e.HasWeapons&&!e.WeaponsVisible,"Restart Level resets all equipment at Fire Rope");
                    SceneManager.LoadScene(Level03ChapterFlow.UCLAScene);Go(7);break;
                case 7:
                    if(scene!=Level03ChapterFlow.UCLAScene)return;
                    Full(p,e,"Direct UCLA entry");Capture("final",false);
                    File.AppendAllText(Output,"PASS: all appearance integration probes\n");EditorApplication.ExitPlaymode();break;
            }
        }
        catch(Exception ex){File.AppendAllText(Output,"FAIL "+ex+"\n");EditorApplication.ExitPlaymode();}
    }
    static void Full(PlayerPossessionController p,Level03StarEquipment e,string label)
    {
        Check(p.CurrentBody.Form==BodyForm.Star&&e.HelmetVisible&&e.ArmorVisible&&e.WeaponsVisible,label+" displays full B outfit");
        Check(Time.timeScale==1,label+" time restored");
        var roots=Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(t=>t.name=="Chapter Star appearance").ToArray();
        Check(roots.Length==1&&roots[0].GetComponentsInChildren<Collider2D>(true).Length==0,label+" has one decorative root and no equipment colliders");
    }
    static void Check(bool value,string label){if(!value)throw new Exception(label);File.AppendAllText(Output,"PASS "+label+"\n");}
    static void Go(int value){step=value;next=EditorApplication.timeSinceStartup+2;}
    static void Capture(string name,bool close)
    {
        var c=Camera.main;var pos=c.transform.position;float size=c.orthographicSize;
        if(close){var p=Object.FindFirstObjectByType<PlayerPossessionController>();c.transform.position=new Vector3(p.CurrentBody.transform.position.x,p.CurrentBody.transform.position.y+.3f,pos.z);c.orthographicSize=1.7f;}
        var old=RenderTexture.active;var target=c.targetTexture;var rt=new RenderTexture(1600,900,24);var tex=new Texture2D(1600,900,TextureFormat.RGB24,false);
        try{c.targetTexture=rt;c.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,1600,900),0,0);tex.Apply();File.WriteAllBytes("/private/tmp/ucla-equipment-"+name+".png",tex.EncodeToPNG());}
        finally{c.targetTexture=target;RenderTexture.active=old;c.transform.position=pos;c.orthographicSize=size;Object.DestroyImmediate(tex);rt.Release();Object.DestroyImmediate(rt);}
    }
}
