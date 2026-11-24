using UnityEngine;

/// <summary>Scene-local film-night feedback. Parking is presentation only, never an exit requirement.</summary>
public sealed class Level03CarrierFilmNight : MonoBehaviour
{
    [SerializeField] private Level03CarrierReadability cartFeedback;
    [SerializeField] private SpriteRenderer screen;
    [SerializeField] private SpriteRenderer[] stageGlows;
    [SerializeField] private SpriteRenderer exitGlow;
    [SerializeField] private SpriteRenderer projectedIcon;
    [SerializeField] private SpriteRenderer projectorLens;
    [SerializeField] private Material presentationMaterial;
    [SerializeField] private Vector2 beamOrigin = new Vector2(4.85f, 1.45f);
    [SerializeField] private Vector2 beamEnd = new Vector2(10.4f, 2.45f);
    Mesh beamMesh;
    MeshRenderer beamRenderer;
    readonly Color[] beamColors = new Color[3];
    float illumination;
    public bool ProjectionVisible => projectedIcon != null && projectedIcon.color.a > .1f && beamRenderer != null && beamRenderer.enabled;

    void Awake()
    {
        // Scene-owned visual mesh only; it must never become a silk or collision surface.
        var beam = new GameObject("Projector light beam", typeof(MeshFilter), typeof(MeshRenderer));
        beam.transform.SetParent(transform, false);
        beamMesh = new Mesh { name = "Carrier projection cone" };
        beamMesh.vertices = new[]{(Vector3)beamOrigin, (Vector3)(beamEnd + Vector2.up * .85f), (Vector3)(beamEnd - Vector2.up * .85f)};
        beamMesh.triangles = new[]{0,1,2};
        beamMesh.uv = new[]{Vector2.zero,Vector2.up,Vector2.one};
        beamMesh.RecalculateBounds();
        beam.GetComponent<MeshFilter>().sharedMesh = beamMesh;
        beamRenderer = beam.GetComponent<MeshRenderer>();
        beamRenderer.sharedMaterial = presentationMaterial;
        beamRenderer.sortingOrder = -14;
        beamRenderer.enabled = false;
    }
    void OnDestroy()
    {
        if (beamMesh != null) Destroy(beamMesh);
    }
    public bool StageReady => cartFeedback != null && cartFeedback.Ready;
    public float Illumination => illumination;

    void LateUpdate()
    {
        illumination = Mathf.MoveTowards(illumination, StageReady ? 1f : 0f, Time.deltaTime / .8f);
        if (projectedIcon != null) projectedIcon.color = new Color(.32f,.16f,.055f,.72f * illumination);
        if (projectorLens != null) projectorLens.color = new Color(1f,.83f,.40f,.85f * illumination);
        if (beamRenderer != null)
        {
            beamRenderer.enabled = illumination > .01f;
            beamColors[0] = new Color(1f,.83f,.46f,.48f * illumination);
            beamColors[1] = beamColors[2] = new Color(1f,.80f,.40f,.12f * illumination);
            beamMesh.colors = beamColors;
        }
        if (screen != null) screen.color = Color.Lerp(new Color(.48f, .48f, .60f), Color.white, illumination);
        foreach (var glow in stageGlows)
            if (glow != null) glow.color = new Color(1f, .66f, .24f, Mathf.Lerp(.12f, .38f, illumination));
        if (exitGlow != null)
            exitGlow.color = new Color(1f, .76f, .32f, Mathf.Lerp(.18f, .42f, illumination));
    }
}
