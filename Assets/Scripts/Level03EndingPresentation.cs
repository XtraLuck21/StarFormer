using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Scene-local curtain call. Owns presentation only, never puzzle progress or time scale.</summary>
public sealed class Level03EndingPresentation : MonoBehaviour
{
    Level03UCLARoom room;
    TMP_FontAsset font;
    GameObject canvasObject, card;
    RectTransform layout;
    CanvasGroup cardGroup;
    Button stay, back, reopen;
    float age;
    bool leaving;
    static readonly Color Gold = new Color(1f, .84f, .43f);
    static readonly Color Burgundy = new Color(.38f, .008f, .045f, 1f);
    public bool IsOpen => card != null && card.activeSelf;

    public void Initialize(Level03UCLARoom owner, Level03StarEquipment equipment)
    {
        if (canvasObject != null) return;
        room = owner;
        font = owner.status.font;
        canvasObject = new GameObject("Level Three curtain call", typeof(RectTransform), typeof(Canvas),
            typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasObject.transform.SetParent(transform, false);
        var canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        // Home and R dialogs stay above the ending and retain their existing pause rules.
        canvas.sortingOrder = 30000;
        var scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1600, 900);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

        layout = Rect("Safe composition", canvasObject.transform, Vector2.zero, new Vector2(1600, 900));
        card = Rect("Growth portrait card", layout, Vector2.zero, new Vector2(1600, 900)).gameObject;
        cardGroup = card.AddComponent<CanvasGroup>();
        var backdrop = Picture("Stadium at dusk", card.transform, null, Vector2.zero, new Vector2(1600, 900), Color.white);
        var arena = GameObject.Find("Arena dusk");
        if (arena != null) backdrop.sprite = arena.GetComponent<SpriteRenderer>().sprite;
        backdrop.color = new Color(.64f, .62f, .76f, 1);
        backdrop.preserveAspect = false;
        backdrop.raycastTarget = true;
        Picture("Evening veil", card.transform, null, Vector2.zero, new Vector2(1600, 900), new Color(.035f,.025f,.10f,.24f));
        // Fireworks also remain visible after choosing Stay & Celebrate.
        var fireworks = Rect("Gold and cardinal fireworks", layout, Vector2.zero, new Vector2(1600, 900));
        fireworks.gameObject.AddComponent<Level03FinaleFireworks>().raycastTarget = false;
        var content = Rect("Ending content", card.transform, Vector2.zero, new Vector2(1600, 900));
        // Render bursts above the background but below all lettering and portraits.
        fireworks.SetParent(card.transform, false);
        fireworks.SetSiblingIndex(content.GetSiblingIndex());

        Label("THANKS FOR PLAYING!", content, 65, new Vector2(0, 355), new Vector2(1400, 90));
        var subtitle = Label("YOUR JOURNEY IS COMPLETE", content, 23, new Vector2(0, 292), new Vector2(1100, 44));
        subtitle.characterSpacing = 5;
        Line(content, new Vector2(-565,292), new Vector2(140,2));
        Line(content, new Vector2(565,292), new Vector2(140,2));

        var star = room.trojan.GetComponentInChildren<StarVisual>().GetComponent<SpriteRenderer>().sprite;
        Portrait(content, equipment, star, new Vector2(0, 65), 220, 3, "Final equipped Star portrait");
        var panel = Framed("Growth keepsake", content, new Vector2(0, -180), new Vector2(1160, 300));
        for (int i=0; i<4; i++)
        {
            Portrait(panel, equipment, star, new Vector2(-390 + i*260, 45), 96, i, "Growth stage " + i);
            if (i<3) Label("\u2192", panel, 32, new Vector2(-260+i*260, 57), new Vector2(70,45));
        }
        Label("EVERY STEP HELPED YOU SHINE.", panel, 25, new Vector2(0,-37), new Vector2(1080,42));
        Label("FIGHT ON!", panel, 49, new Vector2(0,-83), new Vector2(1000,65));
        Label("The Starformer Team", panel, 22, new Vector2(0,-127), new Vector2(900,36));
        stay = Choice("Stay & Celebrate", content, new Vector2(-237,-385), new Vector2(420,68), StayAndCelebrate);
        back = Choice("Back to Menu", content, new Vector2(237,-385), new Vector2(420,68), BackToMenu);
        stay.navigation = new Navigation { mode=Navigation.Mode.Explicit, selectOnRight=back, selectOnDown=back, selectOnUp=back };
        back.navigation = new Navigation { mode=Navigation.Mode.Explicit, selectOnLeft=stay, selectOnDown=stay, selectOnUp=stay };
        reopen = Choice("View Celebration", layout, new Vector2(0,-395), new Vector2(340,56), ShowCard);
        reopen.gameObject.SetActive(false);
        // Keep the burst layer after dismissing the card, without retaining its blocking backdrop.
        celebrationFireworks = fireworks;
        room.status.text = "";
        ShowCard();
    }

    RectTransform celebrationFireworks;
    void Update()
    {
        if (room == null) return;
        // A fixed-aspect composition inside the device safe area, including narrow windows.
        Rect safe = Screen.safeArea;
        if (Screen.width > 0 && Screen.height > 0)
        {
            var parent = (RectTransform)canvasObject.transform;
            float scale = Mathf.Min(parent.rect.width * safe.width / Screen.width / 1600f,
                parent.rect.height * safe.height / Screen.height / 900f);
            layout.localScale = Vector3.one * scale;
            layout.anchoredPosition = new Vector2((safe.center.x / Screen.width - .5f) * parent.rect.width,
                (safe.center.y / Screen.height - .5f) * parent.rect.height);
        }
        age += Time.deltaTime;
        cardGroup.alpha = Mathf.SmoothStep(0,1,age/.8f);
        // Prevent a second UI behind a paused Home/R dialog from accepting pointer or submit input.
        bool available = Time.timeScale > 0 && !room.player.IsRestarting && !leaving;
        cardGroup.interactable = available;
        reopen.interactable = available;
    }

    public void StayAndCelebrate()
    {
        if (!IsOpen || Time.timeScale <= 0 || leaving) return;
        card.SetActive(false);
        celebrationFireworks.SetParent(layout, false);
        celebrationFireworks.SetAsFirstSibling();
        reopen.gameObject.SetActive(true);
        room.status.text = "THANKS FOR PLAYING!  FIGHT ON!";
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(reopen.gameObject);
    }

    public void ShowCard()
    {
        if (leaving || Time.timeScale <= 0) return;
        card.SetActive(true);
        celebrationFireworks.SetParent(card.transform, false);
        celebrationFireworks.SetSiblingIndex(2);
        reopen.gameObject.SetActive(false);
        room.status.text = "";
        age = 0;
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(stay.gameObject);
    }

    public void BackToMenu()
    {
        if (leaving || Time.timeScale <= 0) return;
        if (!Application.CanStreamedLevelBeLoaded("Navigation"))
        { Debug.LogError("Navigation must be enabled in the build scene list.", this); return; }
        leaving = true;
        // This is a completed journey, not an abandonment. Reset chapter checkpoints as Home does.
        PlayerPossessionController.ResetCheckpointSession();
        Time.timeScale = 1;
        SceneManager.LoadScene("Navigation");
    }

    void Portrait(Transform parent, Level03StarEquipment eq, Sprite star, Vector2 center, float width, int stage, string name)
    {
        var root = Rect(name, parent, center, Vector2.one * width);
        if(eq != null) Picture("Warm halo", root, eq.GlowArtwork, Vector2.zero, Vector2.one * width * 2.1f, new Color(1,.65f,.12f,.65f));
        Picture("Star", root, star, Vector2.zero, Vector2.one * width, new Color(1,.83f,.14f));
        if (eq == null) return;
        // Match the existing equipment's world-space proportions, including the helmet's brow pivot.
        if(stage >= 2) Accessory("Armor", root, eq.ArmorArtwork, width*.88f, new Vector2(0,-.06f)*width);
        if(stage >= 1) Accessory("Trojan helmet", root, eq.HelmetArtwork, width*1.55f, new Vector2(0,.25f)*width);
        if(stage >= 3)
        {
            var spear = eq.SpearArtwork;
            if(spear != null) Accessory("Spear", root, spear, width*1.15f*spear.rect.width/spear.rect.height, new Vector2(-.43f,.15f)*width);
            Accessory("Shield", root, eq.ShieldArtwork, width*.39f, new Vector2(.43f,-.015f)*width);
        }
    }
    static void Accessory(string name, Transform parent, Sprite sprite, float width, Vector2 position)
    {
        if(sprite == null) return;
        var size = new Vector2(width, width*sprite.rect.height/sprite.rect.width);
        var pivot = new Vector2(sprite.pivot.x/sprite.rect.width,sprite.pivot.y/sprite.rect.height);
        Picture(name,parent,sprite,position+Vector2.Scale(Vector2.one*.5f-pivot,size),size,Color.white);
    }
    static RectTransform Rect(string name, Transform parent, Vector2 at, Vector2 size)
    {
        var r = new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
        r.SetParent(parent,false); r.anchorMin=r.anchorMax=r.pivot=Vector2.one*.5f;
        r.anchoredPosition=at; r.sizeDelta=size; return r;
    }
    static Image Picture(string name, Transform parent, Sprite sprite, Vector2 at, Vector2 size, Color color)
    {
        var image = Rect(name,parent,at,size).gameObject.AddComponent<Image>();
        image.sprite=sprite; image.color=color; image.raycastTarget=false; image.preserveAspect=true; return image;
    }
    static void Line(Transform parent, Vector2 at, Vector2 size) => Picture("Gold rule",parent,null,at,size,Gold);
    static RectTransform Framed(string name, Transform parent, Vector2 at, Vector2 size)
    {
        var border=Picture(name,parent,null,at,size,Gold).rectTransform;
        Picture("Cardinal inset",border,null,Vector2.zero,size-Vector2.one*5,Burgundy);
        return border;
    }
    TMP_Text Label(string text, Transform parent, float size, Vector2 at, Vector2 dimensions)
    {
        var label=Rect(text,parent,at,dimensions).gameObject.AddComponent<TextMeshProUGUI>();
        label.font=font; label.text=text; label.fontSize=size; label.alignment=TextAlignmentOptions.Center;
        label.color=Gold; label.raycastTarget=false; label.textWrappingMode=TextWrappingModes.NoWrap;
        return label;
    }
    Button Choice(string text, Transform parent, Vector2 at, Vector2 size, UnityEngine.Events.UnityAction action)
    {
        var rect=Framed(text,parent,at,size);
        var face=rect.GetChild(0).GetComponent<Image>(); face.raycastTarget=true;
        var button=rect.gameObject.AddComponent<Button>(); button.targetGraphic=face;
        var colors=button.colors; colors.normalColor=Color.white;
        colors.highlightedColor=colors.selectedColor=new Color(1.5f,1.5f,1.25f);
        colors.pressedColor=new Color(.75f,.75f,.75f); button.colors=colors;
        Label(text,rect,27,Vector2.zero,size-new Vector2(16,4));
        button.onClick.AddListener(action); return button;
    }
    void OnDestroy() { if(canvasObject != null) Destroy(canvasObject); }
}
