using TMPro;
using UnityEngine;

/// <summary>Placeholder doorframes only. Existing exit sensors and geometry own gameplay.</summary>
public sealed class Level03PassageMarkers : MonoBehaviour
{
    Transform root;
    SpriteRenderer source;

    public void Initialize(string scene)
    {
        source = GameObject.Find("Floor").GetComponent<SpriteRenderer>();
        root = new GameObject("Stage access doorway").transform;
        root.SetParent(transform, false);
        Vector2 basePoint;
        if (scene == Level03ChapterFlow.WaterScene)
        {
            var room = FindFirstObjectByType<Level03WaterRoom>();
            basePoint = new Vector2(-12.6f, 4f);
            room.exitSensor.GetComponent<SpriteRenderer>().enabled = false;
            var old = GameObject.Find("Exit hint");
            if (old != null) old.SetActive(false);
        }
        else basePoint = new Vector2(-6f, 0f);
        Rect("Door recess",basePoint+Vector2.up*.8f,new Vector2(1.25f,1.6f),new Color(.055f,.09f,.12f));
        Rect("Left jamb",basePoint+new Vector2(-.7f,.85f),new Vector2(.12f,1.7f),new Color(.60f,.65f,.67f));
        Rect("Right jamb",basePoint+new Vector2(.7f,.85f),new Vector2(.12f,1.7f),new Color(.60f,.65f,.67f));
        Rect("Lintel",basePoint+Vector2.up*1.7f,new Vector2(1.52f,.12f),new Color(.60f,.65f,.67f));
        var label=new GameObject("Stage access sign",typeof(TextMeshPro)).GetComponent<TextMeshPro>();
        label.transform.SetParent(root,false); label.transform.position=basePoint+Vector2.up*1.23f;
        label.text="STAGE\nACCESS";label.fontSize=1.8f;label.alignment=TextAlignmentOptions.Center;
        label.rectTransform.sizeDelta=new Vector2(1.2f,.65f);label.GetComponent<MeshRenderer>().sortingOrder=-1;
    }
    void Rect(string name,Vector2 position,Vector2 size,Color color)
    {
        var renderer=new GameObject(name,typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
        renderer.transform.SetParent(root,false);renderer.transform.position=position;
        renderer.transform.localScale=new Vector3(size.x,size.y,1);
        renderer.sprite=source.sprite;renderer.sharedMaterial=source.sharedMaterial;renderer.color=color;renderer.sortingOrder=-1;
    }
}
