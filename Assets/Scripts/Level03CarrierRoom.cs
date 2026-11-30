using TMPro;
using UnityEngine;

/// <summary>Scene-local rail cart; platform reach, rather than a switch, determines useful parking positions.</summary>
public sealed class Level03CarrierRoom : MonoBehaviour
{
    public PlayerPossessionController player;
    public Rigidbody2D carrier;
    public Collider2D exitSensor;
    public SpriteRenderer exitLight;
    public Camera roomCamera;
    public TMP_Text status;
    [SerializeField] private Vector2 railLimits = new Vector2(-1f, 11.4f);
    public Vector2 RailLimits => railLimits;
    public bool Completed { get; private set; }
    void Awake() { if (player.GetComponent<Level03ChapterFlow>() == null) PlayerPossessionController.ResetCheckpointSession(); }
    void FixedUpdate()
    {
        // Rails constrain movement without requiring a particular pushing form.
        float x = Mathf.Clamp(carrier.position.x, railLimits.x, railLimits.y);
        if (x != carrier.position.x) { carrier.position = new Vector2(x, carrier.position.y); carrier.linearVelocity = Vector2.zero; }
        if (!player.isActiveAndEnabled || player.IsDead || player.IsRestarting || player.CurrentBody == null) return;
        if (!Completed && exitSensor.IsTouching(player.CurrentBody.BodyCollider))
        {
            var flow = player.GetComponent<Level03ChapterFlow>();
            if (flow == null || flow.TryEnterUCLA())
            { Completed = true; exitLight.color = Color.green; if (status != null) status.text = "CLEAR"; }
        }
    }
    void Update()
    {
        roomCamera.orthographicSize = Mathf.Max(5.6f, 12.8f / roomCamera.aspect);
    }
}
