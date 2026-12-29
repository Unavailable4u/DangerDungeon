using UnityEngine;

// Health, deaths, banners and the death screen. F1 or Tab adds the testing panel.
public class DebugHud : MonoBehaviour
{
    const float ReferenceHeight = 540f;

    PlayerController player;
    PlayerHealth health;
    GameFlow flow;
    HabitTracker tracker;
    bool showPanel;
    GUIStyle text;
    GUIStyle title;

    public void Init(PlayerController controller, PlayerHealth playerHealth, GameFlow gameFlow,
                     HabitTracker habits)
    {
        player = controller;
        health = playerHealth;
        flow = gameFlow;
        tracker = habits;
    }

    void Update()
    {
        if (PlayerInput2D.Read().PanelPressed) showPanel = !showPanel;
    }

    void OnGUI()
    {
        if (player == null || health == null || flow == null || tracker == null) return;
        if (flow.InCutscene || flow.Waiting) return;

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

        GUI.Label(new Rect(12, 8, width, 24), "A/D move   Space jump   Shift/K dash   J/click attack   R restart");
        string debug = showPanel ? "   State: " + state + "   Blink: " + blink : "";
        GUI.Label(new Rect(12, 30, width, 24), "Deaths: " + flow.Deaths + "   Rank: " + flow.Rank + debug);

        var tint = GUI.color;
        for (int i = 0; i < health.Max; i++)
        {
            GUI.color = i < health.Current ? new Color(1f, 0.28f, 0.4f) : new Color(0.28f, 0.28f, 0.38f, 0.85f);
            GUI.DrawTexture(new Rect(10 + i * 28, 54, 28, 28), ThroneArt.Heart);
        }
        GUI.color = tint;

        // Top right, clear of the boss bar and the banners
        var right = new GUIStyle(text) { fontSize = 13, alignment = TextAnchor.UpperRight };
        if (flow.Powers.Yours != null) GUI.Label(new Rect(0, 8, width - 12, 22), "Yours: " + flow.Powers.Yours, right);
        if (flow.Powers.His != null) GUI.Label(new Rect(0, 28, width - 12, 22), "His: " + flow.Powers.His, right);

        if (showPanel) DrawPanel(width);

        if (flow.Banner != null)
        {
            var banner = new GUIStyle(title) { fontSize = 26 };
            GUI.Label(new Rect(0, 100, width, 40), flow.Banner, banner);
        }

        if (!flow.Dead) return;

        Fill(new Rect(0, 0, width, ReferenceHeight), new Color(0f, 0f, 0f, 0.6f));
        GUI.Label(new Rect(0, 150, width, 70), "YOU DIED", title);
        var centered = new GUIStyle(text) { alignment = TextAnchor.MiddleCenter };
        GUI.Label(new Rect(0, 222, width, 28), flow.DeathCause + "   Deaths: " + flow.Deaths, centered);

        if (flow.Taunt == null) return;
        var taunt = new GUIStyle(text) { fontSize = 26, alignment = TextAnchor.MiddleCenter, wordWrap = true };
        var previous = GUI.color;
        GUI.color = new Color(1f, 0.45f, 0.45f);
        GUI.Label(new Rect(width * 0.12f, 280, width * 0.76f, 90), "\"" + flow.Taunt + "\"", taunt);
        GUI.color = previous;
        // The one doing the talking
        GUI.DrawTexture(new Rect(width * 0.5f - 80f, 376f, 160f, 131f), OrcParts.Portrait);
    }

    void DrawPanel(float width)
    {
        const float panelWidth = 330f;
        float x = width - panelWidth - 10f;
        Fill(new Rect(x, 56, panelWidth, 478), new Color(0f, 0f, 0f, 0.8f));

        float y = 62f;
        void Line(string content)
        {
            GUI.Label(new Rect(x + 10, y, panelWidth - 20, 24), content, text);
            y += 20f;
        }

        // Only the segment being played, so the panel stays on the screen
        int segment = flow.Segment;
        Line("SEGMENT " + segment + ": LAST CHOICES");
        foreach (var obstacle in tracker.Obstacles)
        {
            if (obstacle.Segment != segment) continue;
            string last = "-";
            foreach (var record in tracker.Records)
            {
                if (record.Obstacle == obstacle)
                    last = record.Choice + (record.Success ? "" : " (died)");
            }
            Line(obstacle.Name + ":  " + last);
        }

        y += 8f;
        Line("CHOSEN / OFFERED");
        foreach (var trait in HabitTracker.Traits)
        {
            tracker.Count(trait, out int chosen, out int offered);
            Line(trait + ":  " + chosen + " / " + offered);
        }

        y += 8f;
        Line("Jumps " + tracker.Jumps + "  Slides " + tracker.Slides + "  Blinks " + tracker.Blinks);
        Line("Swings " + tracker.Swings + "  Idle " + Mathf.RoundToInt(tracker.IdleSeconds) + " s");
        Line(tracker.TryGetTopHabit(out var habit, out int c, out int o)
            ? "TOP HABIT: " + habit + " (" + c + " of " + o + ")"
            : "TOP HABIT: not enough data");
        Line(tracker.TryGetRecentHabit(null, out var lately, out int lc, out int lo)
            ? "LATELY: " + lately + " (" + lc + " of " + lo + ")"
            : "LATELY: no clear habit");
        Line("TRAPS: " + flow.PlanName);
        Line("AI (F2): " + flow.AiStatus);
    }

    static void Fill(Rect area, Color color)
    {
        var previous = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(area, Texture2D.whiteTexture);
        GUI.color = previous;
    }
}
