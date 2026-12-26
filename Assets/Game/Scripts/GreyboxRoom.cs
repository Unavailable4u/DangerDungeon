using UnityEngine;

// Test room. The floor surface is at y = 0.
public static class GreyboxRoom
{
    static readonly Color Stone = new Color(0.32f, 0.33f, 0.4f);
    static readonly Color Ledge = new Color(0.45f, 0.4f, 0.55f);

    public static Vector2 StartPosition => new Vector2(0f, GameConfig.StandHeight * 0.5f);

    // Where you come back after falling: the furthest one you have walked past.
    public static readonly float[] CheckpointX = { 0f, 18f, 40f };

    public static void Build(Transform root, GameFlow flow)
    {
        // Floors, with two pits between them
        Block(root, "Floor A", -6f, 12f, -3f, 0f, Stone);
        Block(root, "Floor B", 16.5f, 30f, -3f, 0f, Stone);
        Block(root, "Floor C", 38f, 54f, -3f, 0f, Stone);

        // Obstacle 1: low beam. Slide under it, or jump on top of it.
        Block(root, "Low beam", 5f, 7.5f, 1f, 2.2f, Ledge);

        // Obstacle 2: the gap from x = 12 to 16.5. A running jump clears it.

        // Obstacle 3: wide pit. Jump then blink, or use the stepping stone.
        Block(root, "Stepping stone", 33f, 35.6f, -0.5f, 0f, Ledge);

        // Practice platforms
        Block(root, "Platform low", 42f, 45f, 2f, 2.5f, Ledge);
        Block(root, "Platform high", 47f, 50f, 4.3f, 4.8f, Ledge);

        // Dangers
        Spikes.Create(root, 21f, 23f);
        flow.Register(Monster.Create(root, 25f, 29f));
        flow.Register(Monster.Create(root, 46f, 52.5f));

        // Walls
        Block(root, "Left wall", -7f, -6f, -3f, 10f, Stone);
        Block(root, "Right wall", 54f, 55f, -3f, 10f, Stone);
    }

    static void Block(Transform root, string name, float left, float right,
                      float bottom, float top, Color color)
    {
        var position = new Vector2((left + right) * 0.5f, (bottom + top) * 0.5f);
        var size = new Vector2(right - left, top - bottom);
        var block = Shapes.Rectangle(name, root, position, size, color);
        block.gameObject.AddComponent<BoxCollider2D>(); // picks up its size from the sprite
    }
}
