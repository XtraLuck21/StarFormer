using TMPro;
using UnityEngine;

/// <summary>Presentation only: one useful parking bay, rotating wheels and the current objective.</summary>
public sealed class Level03CarrierReadability : MonoBehaviour
{
    public Level03CarrierRoom room;
    public Transform[] wheels;
    public TMP_Text objective;
    public TMP_Text bayLabel;
    float previousX;
    public bool InBay => room.carrier.position.x >= 7.2f && room.carrier.position.x <= 8.21f;
    void Start() { previousX = room.carrier.position.x; }
    void LateUpdate()
    {
        float x = room.carrier.position.x;
        foreach (var wheel in wheels) wheel.Rotate(0, 0, -(x - previousX) / .3f * Mathf.Rad2Deg);
        previousX = x;
        bool ready = InBay && Mathf.Abs(room.carrier.linearVelocity.x) < .15f;
        bayLabel.text = ready ? "CART IN PLACE" : "CART BAY";
        if (room.Completed) objective.text = "Stage access reached";
        else if (!ready) objective.text = "Move the cart beneath the gap";
        else if (room.player.CurrentBody != null && room.player.CurrentBody.Form == BodyForm.Spider)
            objective.text = "Climb the cart and reach the exit";
        else objective.text = "Cart in place. Use Spider to reach the exit";
    }
}
