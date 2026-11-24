using TMPro;
using UnityEngine;

/// <summary>Read-only presentation of room progress; gameplay remains in Level03UCLARoom.</summary>
public sealed class Level03UCLARallyPresentation : MonoBehaviour
{
    public Level03UCLARoom room;
    public TMP_Text uscScore;
    public Transform scoreNumber;
    public SpriteRenderer[] taskLights, entryLights;
    public Transform[] cargoLetters;
    public SpriteRenderer[] links;
    public SpriteRenderer objectiveBoard;
    public TMP_Text objectiveText;
    public SpriteRenderer[] targetGlows;
    public LineRenderer[] targetSymbols;
    public float ObjectiveOpacity { get; private set; }
    public Transform plateFace;
    public Transform victoryGlow;
    public GameObject[] entryDecorations;
    Vector3 plateRest;
    float scorePulse = 10;
    void OnEnable() { if(room!=null)room.ScoreChanged+=RefreshScore; }
    void OnDisable() { if(room!=null)room.ScoreChanged-=RefreshScore; }
    void Start(){plateRest=plateFace.position;RefreshScore(room.Score);scorePulse=10;}
    void RefreshScore(int value){uscScore.text=value.ToString();scorePulse=0;}
    void LateUpdate()
    {
        foreach(var decoration in entryDecorations)if(decoration!=null && decoration.activeSelf==room.StageEntered)decoration.SetActive(!room.StageEntered);
        UpdateGuidance();
        scorePulse+=Time.deltaTime;
        scoreNumber.localScale=Vector3.one*(1+.16f*Mathf.Sin(Mathf.Clamp01(scorePulse/.7f)*Mathf.PI));
        bool[] states={room.LeftCleared,room.PanelCleared,room.RightCleared};
        for(int i=0;i<3;i++)taskLights[i].color=states[i]?new Color(1,.83f,.3f):new Color(.23f,.28f,.34f);
        for(int i=0;i<entryLights.Length;i++)entryLights[i].color=room.IsCargoCaught(i)?new Color(1,.83f,.3f):new Color(.14f,.22f,.34f);
        foreach(var t in cargoLetters)if(t!=null)t.rotation=Quaternion.identity;
        links[0].color=room.LeftCleared?new Color(1,.85f,.35f):new Color(.5f,.43f,.28f);
        links[1].color=room.RightCleared?new Color(1,.85f,.35f):new Color(.5f,.43f,.28f);
        plateFace.position=plateRest+Vector3.down*(.06f*room.RightCharge);
        if(victoryGlow!=null){victoryGlow.gameObject.SetActive(room.Completed);if(room.Completed){victoryGlow.position=room.VictoryPosition;victoryGlow.localScale=Vector3.one*(3.1f+.12f*Mathf.Sin(Time.time*2));}}
    }
    void UpdateGuidance()
    {
        if(objectiveBoard==null)return;
        bool show=room.StageEntered&&!room.Completed&&room.Score==0&&room.SignSteps==0;
        if(show&&room.player.CurrentBody!=null)
        {
            var bounds=objectiveBoard.bounds;bounds.Expand(new Vector3(.6f,.5f,0));
            if(bounds.Intersects(room.player.CurrentBody.BodyCollider.bounds))show=false;
        }
        ObjectiveOpacity=Mathf.MoveTowards(ObjectiveOpacity,show?1:0,Time.deltaTime*4);
        objectiveBoard.color=new Color(1,1,1,ObjectiveOpacity);
        objectiveText.color=new Color(1,.88f,.56f,ObjectiveOpacity);
        for(int i=0;i<targetGlows.Length;i++)
        {
            bool done=i==0?room.LeftCleared:room.RightCleared;
            float charge=i==0?room.LeftCharge:room.RightCharge;
            float alpha=done ? .16f : Mathf.Lerp(.30f+.10f*Mathf.Sin(Time.time*2.2f),.7f,charge);
            targetGlows[i].color=new Color(1,.78f,.30f,alpha);
            targetSymbols[i].startColor=targetSymbols[i].endColor=done?new Color(1,.83f,.3f):new Color(.85f,.98f,1);
        }
    }

}
