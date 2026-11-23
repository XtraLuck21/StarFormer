using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Scene-local rail cart; platform reach, rather than a switch, determines useful parking positions.</summary>
public sealed class Level03CarrierRoom : MonoBehaviour
{
    public PlayerPossessionController player;
    public Rigidbody2D carrier;
    public Collider2D exitSensor;
    public SpriteRenderer exitLight;
    public Camera roomCamera;
    public TMP_Text status;
    public bool Completed { get; private set; }
    void Awake() { PlayerPossessionController.ResetCheckpointSession(); }
    void FixedUpdate()
    {
        // Rails constrain movement without requiring a particular pushing form.
        float x = Mathf.Clamp(carrier.position.x, -1f, 8.2f);
        if (x != carrier.position.x) { carrier.position = new Vector2(x, carrier.position.y); carrier.linearVelocity = Vector2.zero; }
        if (player.CurrentBody == null) return;
        var bounds = player.CurrentBody.BodyCollider.bounds;
        if (exitSensor.bounds.Intersects(bounds))
        { Completed = true; exitLight.color = Color.green; status.text = "CLEAR"; }
    }
    void Update()
    {
        roomCamera.orthographicSize = Mathf.Max(5.6f, 12.8f / roomCamera.aspect);
        if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame && !player.IsRestarting) player.ConfirmManualRestart(true);
    }
}
