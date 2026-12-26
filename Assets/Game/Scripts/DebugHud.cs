using UnityEngine;

// Temporary on-screen help for testing. Scales with the window so it stays readable.
public class DebugHud : MonoBehaviour
{
    const float ReferenceHeight = 540f;

    PlayerController player;
    PlayerHealth health;
    GameFlow flow;
    GUIStyle text;
    GUIStyle title;

    public void Init(PlayerController controller, PlayerHealth playerHealth, GameFlow gameFlow)
    {
        player = controller;
        health = playerHealth;
        flow = gameFlow;
    }

    void OnGUI()
    {
        if (player == null || health == null || flow == null) return;

        if (text == null)
        {
            text = new GUIStyle(GUI.skin.label) { fontSize = 16 };
            title = new GUIStyle(GUI.skin.label) { fontSize = 44, alignment = TextAnchor.MiddleCenter };
        }

        float scale = Screen.height / ReferenceHeight;
        float width = Screen.width / scale;
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));

        string state = player.Sliding ? "Sliding" : player.Grounded ? "On ground" : "In air";
        string blink = player.BlinkReady ? "ready" : "used";

        GUI.Label(new Rect(12, 8, width, 24), "PATCH 03  |  A/D move   Space jump   Shift/K dash   J/click attack   R restart");
        GUI.Label(new Rect(12, 30, width, 24), "State: " + state + "   Blink: " + blink + "   Deaths: " + flow.Deaths);

        for (int i = 0; i < GameConfig.MaxHealth; i++)
        {
            Fill(new Rect(12 + i * 26, 58, 20, 20),
                 i < health.Current ? new Color(0.95f, 0.25f, 0.35f) : new Color(0.3f, 0.3f, 0.35f));
        }

        if (flow.Banner != null)
        {
            var banner = new GUIStyle(title) { fontSize = 26 };
            GUI.Label(new Rect(0, 100, width, 40), flow.Banner, banner);
        }

        if (!flow.Dead) return;

        Fill(new Rect(0, 0, width, ReferenceHeight), new Color(0f, 0f, 0f, 0.6f));
        GUI.Label(new Rect(0, 190, width, 70), "YOU DIED", title);
        var centered = new GUIStyle(text) { alignment = TextAnchor.MiddleCenter };
        GUI.Label(new Rect(0, 265, width, 28), flow.DeathCause + "   Deaths: " + flow.Deaths, centered);
    }

    static void Fill(Rect area, Color color)
    {
        var previous = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(area, Texture2D.whiteTexture);
        GUI.color = previous;
    }
}
