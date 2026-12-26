using UnityEngine;

// Temporary on-screen help for testing.
public class DebugHud : MonoBehaviour
{
    PlayerController player;

    public void Init(PlayerController target) => player = target;

    void OnGUI()
    {
        if (player == null) return;

        string state = player.Sliding ? "Sliding" : player.Grounded ? "On ground" : "In air";
        string blink = player.BlinkReady ? "ready" : "used";

        GUI.Label(new Rect(12, 10, 600, 22), "PATCH 01  |  A/D move   Space jump   Shift or K dash   R restart");
        GUI.Label(new Rect(12, 32, 600, 22), "State: " + state + "   Blink: " + blink);
    }
}
