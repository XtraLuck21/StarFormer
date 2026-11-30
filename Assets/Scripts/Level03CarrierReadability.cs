using TMPro;
using UnityEngine;

/// <summary>Presentation only: one useful parking bay, rotating wheels and optional legacy labels.</summary>
public sealed class Level03CarrierReadability : MonoBehaviour
{
    public Level03CarrierRoom room;
    public Transform[] wheels;
    public TMP_Text objective;
    public TMP_Text bayLabel;
    [SerializeField] private Vector2 presentationRange = new Vector2(6.4f, 8.4f);
    public Vector2 PresentationRange => presentationRange;
    float previousX;
    public bool InBay => room != null && room.carrier != null && room.carrier.position.x >= presentationRange.x && room.carrier.position.x <= presentationRange.y;
    // This is a projection zone, not a precise parking or velocity requirement.
    public bool Ready => InBay;
    void Start() { previousX = room.carrier.position.x; }
    void LateUpdate()
    {
        float x = room.carrier.position.x;
        foreach (var wheel in wheels) if (wheel != null) wheel.Rotate(0, 0, -(x - previousX) / .3f * Mathf.Rad2Deg);
        previousX = x;
        bool ready = Ready;
        if (bayLabel != null) bayLabel.text = ready ? "CART IN PLACE" : "CART BAY";
        if (objective == null) return;
        if (room.Completed) objective.text = "Stage access reached";
        else if (!ready) objective.text = "Move the cart beneath the gap";
        else if (room.player.CurrentBody != null && room.player.CurrentBody.Form == BodyForm.Spider)
            objective.text = "Climb the cart and reach the exit";
        else objective.text = "Cart in place. Use Spider to reach the exit";
    }
}
