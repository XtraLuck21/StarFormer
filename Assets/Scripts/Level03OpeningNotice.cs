using TMPro;
using UnityEngine;

/// <summary>Non-blocking, proximity-only whitebox notice.</summary>
public sealed class Level03OpeningNotice : MonoBehaviour
{
    [SerializeField] private PlayerPossessionController player;
    [SerializeField] private TMP_Text message;
    [SerializeField] private float readRadius = 2.3f;
    public bool IsReading => message != null && message.gameObject.activeSelf;
    void Awake() { if (message != null) message.gameObject.SetActive(false); }
    void Update()
    {
        if (message == null) return;
        var body = player != null ? player.CurrentBody : null;
        bool nearby = body != null && !player.IsDead && !player.IsRestarting &&
            body.Form == BodyForm.Star && Mathf.Abs(body.transform.position.x - transform.position.x) <= readRadius;
        message.gameObject.SetActive(nearby);
    }
}
