using TMPro;
using UnityEngine;

/// <summary>Fire Rope presentation only. Observes the existing puzzle; never writes physics or puzzle state.</summary>
[DefaultExecutionOrder(100)]
public sealed class Level03FireRopeArt : MonoBehaviour
{
    [SerializeField] private Level03FireRopeRoom room;
    [SerializeField] private Sprite softGlow;
    [SerializeField] private Material effectMaterial;
    [SerializeField] private TMP_Text welcomeHeading;
    [SerializeField] private TMP_Text welcomeInvitation;
    private MeshRenderer[] fireRenderers;
    private float fireStrength = 1f;
    public bool FlameVisible => fireRenderers != null && fireRenderers[0].enabled;
    private GameObject effects;
    private Mesh[] fireMeshes;
    private readonly Vector3[] fireVertices = new Vector3[24];
    private readonly int[] fireTriangles = new int[66];
    private LineRenderer charredEnd, ropeHighlight;
    private LineRenderer[] frays;
    private SpriteRenderer halo, core, reflection, fireGlow;
    private SpriteRenderer[] embers;
    private PlayerPossessionController player;
    private PossessableBody trackedBody;
    private SpriteRenderer trackedStar;
    private float age;
    public float VisualTime => age;
    public bool StarGlowVisible => halo != null && halo.enabled;

    private void Awake()
    {
        player = room.player;
        effects = new GameObject("Animated Fire Rope presentation");
        effects.transform.SetParent(transform, false);
        fireMeshes = new Mesh[3];
        fireRenderers = new MeshRenderer[3];
        for (int i = 0; i < 11; i++)
        {
            int t = i * 6, v = i * 2;
            fireTriangles[t] = v; fireTriangles[t + 1] = v + 1; fireTriangles[t + 2] = v + 2;
            fireTriangles[t + 3] = v + 1; fireTriangles[t + 4] = v + 3; fireTriangles[t + 5] = v + 2;
        }
        for (int i = 0; i < 3; i++)
        {
            var g = new GameObject("Flame layer " + i, typeof(MeshFilter), typeof(MeshRenderer));
            g.transform.SetParent(effects.transform, false);
            var mesh = new Mesh { name = "Fire Rope flame " + i };
            mesh.MarkDynamic(); fireMeshes[i] = mesh;
            mesh.vertices = fireVertices; mesh.triangles = fireTriangles;
            var colors = new Color[24];
            Color c = i == 0 ? new Color(1f, .29f, .06f) : i == 1 ? new Color(1f, .68f, .12f) : new Color(1f, .95f, .55f);
            for (int n = 0; n < colors.Length; n++) colors[n] = c;
            mesh.colors = colors;
            g.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = g.GetComponent<MeshRenderer>(); renderer.sharedMaterial = effectMaterial; renderer.sortingOrder = 6 + i;
            fireRenderers[i] = renderer;
        }
        charredEnd = MakeLine("Persistent char", new Color(.19f,.12f,.08f), .10f, 6, 2);
        ropeHighlight = MakeLine("Rope lit strand", new Color(1f,.83f,.49f), .025f, 4, 3);
        frays = new LineRenderer[3];
        for (int i = 0; i < 3; i++) frays[i] = MakeLine("Frayed rope strand", new Color(.30f,.20f,.12f), .025f, 7, 3);
        halo = Glow("Star soft halo", new Color(1f,.67f,.13f,.7f), 9);
        core = Glow("Star bright center", new Color(1f,.96f,.65f,.85f), 11);
        reflection = Glow("Local star light", new Color(1f,.66f,.1f,.42f), 3);
        fireGlow = Glow("Hearth warm glow", new Color(1f,.41f,.07f,.38f), 4);
        embers = new SpriteRenderer[7];
        for (int i = 0; i < embers.Length; i++) embers[i] = Glow("Burn ember", new Color(1f,.66f,.13f), 9);
        room.flame.enabled = false;
        room.ropeTarget.enabled = false;
    }

    private void LateUpdate()
    {
        // Scaled time freezes all local motion with the existing retry / pause menu.
        age += Time.deltaTime;
        room.flame.enabled = false;
        room.ropeTarget.enabled = false;
        AnimateFire(); AnimateRope(); FollowStar();
        FadeWelcomeTitle();
    }

    private void FadeWelcomeTitle()
    {
        float alpha = Mathf.SmoothStep(0, 1, Mathf.Clamp01(age / .9f));
        welcomeHeading.alpha = welcomeInvitation.alpha = alpha;
    }

    private void AnimateFire()
    {
        Vector3 a = room.hearth.position + Vector3.down * .20f;
        fireStrength = Mathf.MoveTowards(fireStrength, room.RopeBurned ? 0f : 1f, Time.deltaTime / .55f);
        bool lit = fireStrength > .001f;
        foreach (var renderer in fireRenderers) renderer.enabled = lit;
        fireGlow.enabled = lit;
        if (!lit) return;
        Vector3 tip = Vector3.Lerp(a, room.flame.GetPosition(2), fireStrength);
        Vector3 control = Vector3.Lerp(a, room.flame.GetPosition(1), fireStrength);
        for (int layer = 0; layer < 3; layer++)
        {
            float length = 1f - layer * .22f;
            for (int i = 0; i < 12; i++)
            {
                float u = i / 11f, t = u * length;
                Vector3 p = (1-t)*(1-t)*a + 2*(1-t)*t*control + t*t*tip;
                Vector3 tangent = (2*(1-t)*(control-a) + 2*t*(tip-control)).normalized;
                Vector3 normal = new Vector3(-tangent.y,tangent.x,0);
                p += normal * (Mathf.Sin(age*8 + u*11) * .055f * u);
                float width = (.12f + Mathf.Sin(u*Mathf.PI)*.23f) * (1-u) * (1-layer*.26f);
                width *= (1 + Mathf.Sin(age*10 + u*15)*.13f) * fireStrength;
                fireVertices[i*2] = p + normal*width;
                fireVertices[i*2+1] = p - normal*width;
            }
            fireMeshes[layer].vertices = fireVertices; fireMeshes[layer].RecalculateBounds();
        }
        fireGlow.color = new Color(1f,.41f,.07f,.38f * fireStrength);
        fireGlow.transform.position = a + Vector3.up*.2f;
        fireGlow.transform.localScale = Vector3.one * (2.2f + Mathf.Sin(age*5)*.06f);
    }

    private void AnimateRope()
    {
        float progress = room.BurnProgress;
        bool intact = !room.RopeBurned;
        ropeHighlight.enabled = intact;
        if (intact) for (int i = 0; i < 3; i++) ropeHighlight.SetPosition(i, room.rope.GetPosition(i) + Vector3.left*.018f);
        // Char is persistent when wind stops; the puzzle's accumulated progress is authoritative.
        charredEnd.enabled = intact && progress > 0;
        Vector3 end = room.ropeTarget.transform.position;
        charredEnd.SetPosition(0, end); charredEnd.SetPosition(1, end + Vector3.up * (.12f + .65f*progress));
        for (int i = 0; i < frays.Length; i++)
        {
            var strand = frays[i]; strand.enabled = intact;
            strand.startColor = strand.endColor = Color.Lerp(new Color(.86f,.66f,.4f),new Color(.19f,.12f,.08f),progress);
            Vector3 start = end + Vector3.up * (.12f + .22f*progress);
            strand.SetPosition(0,start);
            strand.SetPosition(1,start + new Vector3((i-1)*(.04f+.05f*progress),-.13f,0));
            strand.SetPosition(2,start + new Vector3((i-1)*(.065f+.08f*progress),-.26f,0));
        }
        bool burning = intact && room.WindReachesHearth && room.fan.Facing > 0 && progress > 0;
        for (int i = 0; i < embers.Length; i++)
        {
            var ember=embers[i]; ember.enabled = burning;
            if (!burning) continue;
            float t = Mathf.Repeat(age * .8f + i / (float)embers.Length, 1);
            ember.transform.position = end + Vector3.up*(.2f + t*.85f) + Vector3.right*((i%3-1)*.12f + t*.22f);
            ember.transform.localScale = Vector3.one * Mathf.Lerp(.10f,.025f,t);
            var color = ember.color; color.a = 1-t; ember.color = color;
        }
    }

    private void FollowStar()
    {
        var body = player.CurrentBody;
        if (trackedBody != body)
        {
            trackedBody = body;
            var visual = body != null ? body.GetComponentInChildren<StarVisual>(true) : null;
            trackedStar = visual != null ? visual.GetComponent<SpriteRenderer>() : null;
        }
        bool visible = trackedStar != null && trackedStar.enabled && trackedStar.gameObject.activeInHierarchy && !player.IsDead && !player.IsRestarting;
        halo.enabled = core.enabled = reflection.enabled = visible;
        if (!visible) return;
        Vector3 center = trackedStar.bounds.center;
        float width = Mathf.Max(.25f,trackedStar.bounds.size.x);
        halo.transform.position = center;
        halo.transform.localScale = Vector3.one * width * (2.35f + .06f*Mathf.Sin(age*2.4f));
        core.sprite = trackedStar.sprite;
        core.transform.position = trackedStar.transform.position;
        core.transform.rotation = trackedStar.transform.rotation;
        core.transform.localScale = trackedStar.transform.lossyScale * .67f;
        reflection.enabled = center.y < 1.4f;
        reflection.transform.position = new Vector3(center.x,.025f,center.z);
        reflection.transform.localScale = new Vector3(width*2.1f,.28f,1);
    }

    private SpriteRenderer Glow(string label, Color color, int order)
    {
        var r = new GameObject(label,typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
        r.transform.SetParent(effects.transform,false); r.sprite=softGlow; r.sharedMaterial=effectMaterial; r.color=color; r.sortingOrder=order;
        return r;
    }
    private LineRenderer MakeLine(string label,Color color,float width,int order,int count)
    {
        var r = new GameObject(label,typeof(LineRenderer)).GetComponent<LineRenderer>();r.transform.SetParent(effects.transform,false);
        r.sharedMaterial=effectMaterial;r.useWorldSpace=true;r.positionCount=count;r.startColor=r.endColor=color;
        r.startWidth=r.endWidth=width;r.sortingOrder=order;r.numCapVertices=3;r.numCornerVertices=2;return r;
    }
    private void OnEnable(){if(effects!=null)effects.SetActive(true);}
    private void OnDisable(){if(effects!=null)effects.SetActive(false);}
    private void OnDestroy(){if(fireMeshes!=null)foreach(var mesh in fireMeshes)if(mesh!=null)Destroy(mesh);}
}
