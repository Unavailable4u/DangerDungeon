using UnityEngine;

// Segment 1: six obstacles, each with at least two ways through. The floor surface is at y = 0.
public static class Dungeon
{
    public const float GateX = 76f;

    static readonly Color Stone = new Color(0.32f, 0.33f, 0.4f);
    static readonly Color Ledge = new Color(0.45f, 0.4f, 0.55f);

    public static Vector2 StartPosition => new Vector2(0f, GameConfig.StandHeight * 0.5f);

    public static void Build(Transform root, GameFlow flow, HabitTracker tracker)
    {
        Block(root, "Left wall", -7f, -6f, -5f, 12f, Stone);
        Block(root, "Floor A", -6f, 28f, -5f, 0f, Stone);
        Block(root, "Floor B", 36f, 90f, -5f, 0f, Stone);

        // 1. Low beam: slide under it, or jump onto it
        Block(root, "Low beam", 8f, 10.5f, 1f, 2.2f, Ledge);

        Watch(tracker, "1 Low beam", ObstacleKind.Beam, 7f, 11.5f, 9.25f, 1, Choice.Jump, Choice.Slide, Choice.Blink);

        // 2. Monster: fight, jump over, slide past or blink past
        var guard = Monster.Create(root, 16f, 21f);
        flow.Register(guard);
        Watch(tracker, "2 Monster", ObstacleKind.Monster, 14f, 23f, 18.5f, 1,
              Choice.Jump, Choice.Slide, Choice.Blink, Choice.Fight).Monster = guard;

        // 3. Wide pit: hop on the small stone, jump then blink, or ride the ferry below
        Block(root, "Pit bottom", 28f, 36f, -5f, -3.5f, Stone);
        Spikes.Create(root, 28f, 36f, -3.5f);
        Block(root, "Small stone", 31.6f, 33.4f, 0.5f, 0.8f, Ledge);
        flow.Register(MovingPlatform.Create(root, 29.2f, 34.8f, -1.2f, 2.2f));
        Watch(tracker, "3 Wide pit", ObstacleKind.Pit, 27f, 37f, 36f, 1, Choice.Jump, Choice.Blink, Choice.Wait);

        // 4. Treasure on a ledge: climb up for it, or keep going
        Block(root, "Treasure ledge", 41f, 45f, 2.1f, 2.5f, Ledge);
        var chest = Chest.Create(root, new Vector2(44f, 2.9f), flow);
        flow.Register(chest);
        Watch(tracker, "4 Treasure", ObstacleKind.Treasure, 40f, 47f, 48f, 1, Choice.Loot).Chest = chest;

        // 5. Guarded tunnel: slide through, walk over the top, or fight
        Block(root, "Tunnel roof", 52f, 57f, 1.4f, 2.4f, Ledge);
        var sentry = Monster.Create(root, 52.5f, 56.5f);
        flow.Register(sentry);
        Watch(tracker, "5 Tunnel", ObstacleKind.Tunnel, 50f, 58f, 54.5f, 1,
              Choice.Jump, Choice.Slide, Choice.Blink, Choice.Fight).Monster = sentry;

        // 6. Spike strip: a well timed jump, or jump then blink
        Spikes.Create(root, 64f, 67.5f, 0f);
        Watch(tracker, "6 Spikes", ObstacleKind.Spikes, 62f, 69f, 65.75f, 1, Choice.Jump, Choice.Blink);

        Gate(root, GateX);
    }

    public static void Gate(Transform root, float x)
    {
        var gold = new Color(0.85f, 0.7f, 0.3f);
        Shapes.Rectangle("Gate post left", root, new Vector2(x - 1.2f, 1.75f), new Vector2(0.4f, 3.5f), gold, -2);
        Shapes.Rectangle("Gate post right", root, new Vector2(x + 1.2f, 1.75f), new Vector2(0.4f, 3.5f), gold, -2);
        Shapes.Rectangle("Gate top", root, new Vector2(x, 3.75f), new Vector2(3.2f, 0.5f), gold, -2);
    }

    public static Obstacle Watch(HabitTracker tracker, string name, ObstacleKind kind,
                                 float from, float to, float line, int segment, params Choice[] offered)
    {
        var obstacle = new Obstacle
        {
            Name = name, Kind = kind, From = from, To = to, Line = line, Segment = segment,
            Offered = offered
        };
        tracker.Add(obstacle);
        return obstacle;
    }

    public static GameObject Block(Transform root, string name, float left, float right,
                                   float bottom, float top, Color color)
    {
        var position = new Vector2((left + right) * 0.5f, (bottom + top) * 0.5f);
        var size = new Vector2(right - left, top - bottom);
        var block = Shapes.Rectangle(name, root, position, size, color);
        block.gameObject.AddComponent<BoxCollider2D>(); // picks up its size from the sprite
        return block.gameObject;
    }
}
