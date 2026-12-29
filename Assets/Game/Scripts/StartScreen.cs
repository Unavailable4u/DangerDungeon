using UnityEngine;

// Title and controls. Also gives the browser a click so it starts listening to the keyboard.
public class StartScreen : MonoBehaviour
{
    PlayerController player;
    GameFlow flow;
    GUIStyle title;
    GUIStyle text;

    public void Init(PlayerController controller, GameFlow gameFlow)
    {
        player = controller;
        flow = gameFlow;
        flow.Waiting = true;
        player.Hold(true);
    }

    void Update()
    {
        var input = PlayerInput2D.Read();
        if (!input.JumpPressed && !input.SkipPressed && !input.AttackPressed) return;

        flow.Begin();
        player.Hold(false);
        Destroy(this);
    }

    void OnGUI()
    {
        if (player == null) return;

        const float reference = 540f;
        float scale = Screen.height / reference;
        float width = Screen.width / scale;
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));

        if (title == null)
        {
            title = new GUIStyle(GUI.skin.label) { fontSize = 52, alignment = TextAnchor.MiddleCenter };
            text = new GUIStyle(GUI.skin.label) { fontSize = 20, alignment = TextAnchor.MiddleCenter };
        }

        var previous = GUI.color;
        // Thin enough for the moonlit woods to show behind the words
        GUI.color = new Color(0.02f, 0.02f, 0.07f, 0.5f);
        GUI.DrawTexture(new Rect(0f, 0f, width, reference), Texture2D.whiteTexture);
        GUI.color = new Color(0.02f, 0.02f, 0.07f, 0.55f);
        GUI.DrawTexture(new Rect(width * 0.5f - 260f, 236f, 520f, 120f), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(width * 0.5f - 200f, 396f, 400f, 38f), Texture2D.whiteTexture);

        GUI.color = new Color(0f, 0f, 0f, 0.75f);
        GUI.Label(new Rect(3f, 93f, width, 70f), "DANGER DUNGEON", title);
        GUI.color = new Color(1f, 0.85f, 0.45f);
        GUI.Label(new Rect(0f, 90f, width, 70f), "DANGER DUNGEON", title);
        GUI.color = new Color(1f, 0.45f, 0.45f);
        GUI.Label(new Rect(0f, 165f, width, 30f), "The dungeon is watching you.", text);

        GUI.color = Color.white;
        GUI.Label(new Rect(0f, 250f, width, 28f), "A / D  move          Space  jump", text);
        GUI.Label(new Rect(0f, 282f, width, 28f), "Shift / K  slide on the ground, blink in the air", text);
        GUI.Label(new Rect(0f, 314f, width, 28f), "J / click  attack          R  restart", text);

        GUI.color = new Color(0.55f, 0.95f, 1f);
        GUI.Label(new Rect(0f, 400f, width, 30f), "Click or press Space to enter", text);
        GUI.color = previous;
    }
}
