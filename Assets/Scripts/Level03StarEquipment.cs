using System.Collections.Generic;
using UnityEngine;

/// <summary>Chapter-local appearance. Entry checkpoints imply the already-earned helmet;
/// Carrier/UCLA entries also imply armor; UCLA adds ceremonial weapons.
/// Restarting Fire Rope resets all appearance milestones.</summary>
[DisallowMultipleComponent, DefaultExecutionOrder(150)]
public sealed class Level03StarEquipment : MonoBehaviour
{
    [SerializeField] private Sprite helmetSprite;
    [SerializeField] private Sprite armorSprite;
    [SerializeField] private Sprite spearSprite;
    [SerializeField] private Sprite shieldSprite;
    [SerializeField, Range(.5f,1.5f)] private float armorWidth = .88f;
    [SerializeField, Range(-.3f,.3f)] private float armorVerticalOffset = -.06f;
    [SerializeField] private Sprite softGlow;
    [SerializeField] private Material presentationMaterial;
    private PlayerPossessionController player;
    private Level03FireRopeRoom fireRoom;
    private SpriteRenderer helmet, armor, spear, shield, halo, core;
    private PossessableBody tracked;
    private SpriteRenderer star;
    private StarVisual finale;
    // Shared artwork for the ending portraits; never duplicate equipment textures.
    public Sprite HelmetArtwork => helmetSprite;
    public Sprite ArmorArtwork => armorSprite;
    public Sprite SpearArtwork => spearSprite;
    public Sprite ShieldArtwork => shieldSprite;
    public Sprite GlowArtwork => softGlow;
    public void ShowFinale(StarVisual visual) { finale = visual; tracked = null; }
    private Transform visuals;
    private readonly List<Material> materials = new List<Material>();
    private float revealAge = 1;
    public bool HasHelmet { get; private set; }
    public bool HelmetVisible => helmet != null && helmet.enabled;
    public bool HasArmor { get; private set; }
    public bool ArmorVisible => armor != null && armor.enabled;
    public bool HasWeapons { get; private set; }
    public bool WeaponsVisible => spear != null && shield != null && spear.enabled && shield.enabled;
    public bool IsRevealing => HasHelmet && revealAge < .8f;

    void Awake()
    {
        player = GetComponent<PlayerPossessionController>();
        string scene = gameObject.scene.name;
        HasHelmet = scene == Level03ChapterFlow.WaterScene || scene == Level03ChapterFlow.CarrierScene || scene == Level03ChapterFlow.UCLAScene;
        HasArmor = scene == Level03ChapterFlow.CarrierScene || scene == Level03ChapterFlow.UCLAScene;
        HasWeapons = scene == Level03ChapterFlow.UCLAScene;
        if (scene == Level03ChapterFlow.StartScene) fireRoom = FindFirstObjectByType<Level03FireRopeRoom>();
        visuals = new GameObject("Chapter Star appearance").transform;
        visuals.SetParent(transform, false);
        helmet = Sprite("Trojan helmet A", helmetSprite, 14);
        armor = Sprite("Trojan armor B", armorSprite, 13);
        spear = Sprite("Trojan short spear B", spearSprite, 15);
        shield = Sprite("Trojan sun shield B", shieldSprite, 16);
        halo = Sprite("Chapter Star halo", softGlow, 9);
        core = Sprite("Chapter Star inner light", null, 11);
        helmet.enabled = armor.enabled = spear.enabled = shield.enabled = halo.enabled = core.enabled = false;
    }

    void LateUpdate()
    {
        var body = player.CurrentBody;
        // The clear right bank is already safe and precedes the existing castle exit.
        // No collider, movement parameter or checkpoint is introduced by this visual milestone.
        if (!HasHelmet && fireRoom != null && fireRoom.BridgeDown && body != null &&
            player.isActiveAndEnabled && !player.IsDead && !player.IsRestarting &&
            Time.timeScale > 0 && body.Body.position.x > 6.75f && body.IsGrounded())
        {
            if (body.Form == BodyForm.Fan) player.RestoreStarAfterFanPuzzle(body.Body.position);
            body = player.CurrentBody;
            if (body != null && body.Form == BodyForm.Star) { HasHelmet = true; revealAge = 0; }
        }
        revealAge += Time.deltaTime;
        if (finale != null)
        {
            star = finale.GetComponent<SpriteRenderer>();
        }
        else if (tracked != body)
        {
            tracked = body;
            var visual = body != null && body.Form == BodyForm.Star ? body.GetComponentInChildren<StarVisual>(true) : null;
            star = visual != null ? visual.GetComponent<SpriteRenderer>() : null;
        }
        bool visible = star != null && star.enabled && star.gameObject.activeInHierarchy && !player.IsDead && !player.IsRestarting;
        helmet.enabled = visible && HasHelmet;
        armor.enabled = visible && HasArmor && armorSprite != null;
        spear.enabled = visible && HasWeapons && spearSprite != null;
        shield.enabled = visible && HasWeapons && shieldSprite != null;
        // Fire Rope already owns its glow; other chapter scenes use this same appearance.
        halo.enabled = core.enabled = visible && fireRoom == null;
        if (!visible) return;
        float width = Mathf.Max(.1f, star.bounds.size.x);
        if (armor.enabled)
        {
            // Entry already grants the outfit; no reveal delay or gameplay state change.
            armor.transform.position = star.bounds.center + Vector3.up * (width * armorVerticalOffset);
            armor.transform.localScale = Vector3.one * (width * armorWidth / armorSprite.bounds.size.x);
        }
        // Purely decorative: keep equipment upright like the helmet, with no colliders
        // or changes to the Star's movement, possession or attack rules.
        if (spear.enabled)
        {
            spear.transform.position = star.bounds.center + new Vector3(-.43f, .15f, 0) * width;
            spear.transform.localScale = Vector3.one * (width * 1.15f / spearSprite.bounds.size.y);
        }
        if (shield.enabled)
        {
            shield.transform.position = star.bounds.center + new Vector3(.43f, -.015f, 0) * width;
            shield.transform.localScale = Vector3.one * (width * .39f / shieldSprite.bounds.size.x);
        }
        float t = Mathf.SmoothStep(0, 1, Mathf.Clamp01(revealAge / .8f));
        helmet.transform.position = star.bounds.center + Vector3.up * (width * .25f + (1-t) * .45f);
        // The imported pivot is at the open brow; artwork has deliberate transparent padding.
        float scale = width * 1.55f / helmetSprite.bounds.size.x;
        helmet.transform.localScale = Vector3.one * scale;
        helmet.color = new Color(1, 1, 1, t);
        halo.transform.position = star.bounds.center;
        halo.transform.localScale = Vector3.one * width * 2.3f / softGlow.bounds.size.x;
        halo.color = new Color(1,.66f,.14f,.55f);
        core.sprite = star.sprite;
        core.sharedMaterial.mainTexture = star.sprite.texture;
        core.transform.SetPositionAndRotation(star.transform.position, star.transform.rotation);
        core.transform.localScale = star.transform.lossyScale * .68f;
        core.color = new Color(1,.94f,.62f,.9f);
    }
    SpriteRenderer Sprite(string name, Sprite sprite, int order)
    {
        var r = new GameObject(name, typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
        r.transform.SetParent(visuals, false); r.sprite = sprite;
        var material = new Material(presentationMaterial) { name = name + " material" };
        material.mainTexture = sprite != null ? sprite.texture : Texture2D.whiteTexture;
        materials.Add(material); r.sharedMaterial = material; r.sortingOrder = order; return r;
    }
    void OnDestroy() { foreach (var material in materials) if (material != null) Destroy(material); }
    void OnEnable() { if (visuals != null) visuals.gameObject.SetActive(true); }
    void OnDisable() { if (visuals != null) visuals.gameObject.SetActive(false); }
}
