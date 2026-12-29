using UnityEngine;

// The path past gate 1. It is assembled once, from a plan made out of what the player did in
// segment 1, and stays the same on every retry so it can be learned.
public static class Segment2
{
    public const float Start = 90f;
    public const float GateX = 138f;

    const int Number = 2;

    static readonly Color Stone = new Color(0.32f, 0.33f, 0.4f);
    static readonly Color Ledge = new Color(0.45f, 0.4f, 0.55f);

    // Where the boss's spark lands: one on each trap
    public static readonly Vector2[] SparkTargets =
        { new Vector2(100f, 0.5f), new Vector2(111.5f, 0.5f), new Vector2(126f, 0.8f) };

    // Returns the wall that closes the path until the next segment is built
    public static GameObject Build(Transform root, GameFlow flow, PlayerController player,
                                   HabitTracker tracker, SegmentPlan plan)
    {
        Dungeon.Block(root, "Floor C", Start, 97.5f, -5f, 0f, Stone);
        Dungeon.Block(root, "Floor D", 104f, 122f, -5f, 0f, Stone);
        Dungeon.Block(root, "Floor E", 129f, 147f, -5f, 0f, Stone);
        var wall = Dungeon.Block(root, "End wall", 147f, 148f, -5f, 12f, Stone);

        // Any trap may go in any part: the parts are far enough apart not to affect each other
        BeamPart(root, flow, player, tracker, plan.Traps[0]);
        MonsterPart(root, flow, player, tracker, plan.Traps[1]);
        PitPart(root, flow, player, tracker, plan.Traps[2]);

        Dungeon.Gate(root, GateX);
        return wall;
    }

    // Part 1: a familiar low beam, with a surprise behind it
    static void BeamPart(Transform root, GameFlow flow, PlayerController player, HabitTracker tracker,
                         Choice choice)
    {
        Dungeon.Block(root, "Low beam", 95f, 97.5f, 1f, 2.2f, Ledge);

        // A guard behind the beam is watched on its own, so the beam's zone ends before him
        float zoneEnd = choice == Choice.Fight ? 98f : 105f;
        Dungeon.Watch(tracker, "Beam", ObstacleKind.Beam, 93f, zoneEnd, 96.25f, Number,
                      Choice.Jump, Choice.Slide, Choice.Blink);

        if (choice == Choice.Jump)
        {
            // Jump over or onto the beam and the landing spot gives way. Sliding through is safe.
            Dungeon.Block(root, "Pit bottom", 97.5f, 104f, -5f, -3.5f, Stone);
            Spikes.Create(root, 97.5f, 104f, -3.5f);
            flow.RegisterSegment(CrumblingTile.Create(root, player, 97.5f, 104f, -0.6f, 0f, 0.12f, true,
                                                      Stone, () => flow.MarkTrap(Number, 0, Choice.Jump)));
            return;
        }

        Dungeon.Block(root, "Floor patch", 97.5f, 104f, -5f, 0f, Stone);
        if (choice == Choice.Slide || choice == Choice.Blink)
        {
            flow.RegisterSegment(PopSpikes.Create(root, player, 99f, 100.5f, 92f, 101f, choice,
                                                  () => flow.MarkTrap(Number, 0, choice)));
        }
        else if (choice == Choice.Fight)
        {
            AddArmoured(root, flow, tracker, 0, 99f, 103f, 98f, 105f);
        }
    }

    // Part 2: a patrolling monster
    static void MonsterPart(Transform root, GameFlow flow, PlayerController player, HabitTracker tracker,
                            Choice choice)
    {
        if (choice == Choice.Fight)
        {
            AddArmoured(root, flow, tracker, 1, 109f, 114f, 106f, 120f);
            return;
        }

        var monster = Monster.Create(root, 109f, 114f, kind: MonsterKind.Demon);
        flow.RegisterSegment(monster);
        Dungeon.Watch(tracker, "Monster", ObstacleKind.Monster, 106f, 120f, 111.5f, Number,
                      Choice.Jump, Choice.Slide, Choice.Blink, Choice.Fight).Monster = monster;

        if (choice == Choice.Jump)
        {
            // A full jump hits the ceiling. Slide, blink, fight or hop very low.
            Dungeon.Block(root, "Low ceiling", 106f, 117f, 3.6f, 4.4f, Ledge);
            Spikes.CreateHanging(root, 106f, 117f, 3.6f, () => flow.MarkTrap(Number, 1, Choice.Jump));
        }
        else
        {
            flow.RegisterSegment(PopSpikes.Create(root, player, 116.5f, 118f, 105f, 118f, choice,
                                                  () => flow.MarkTrap(Number, 1, choice)));
        }
    }

    // Part 3: a pit with a stone in the middle
    static void PitPart(Transform root, GameFlow flow, PlayerController player, HabitTracker tracker,
                        Choice choice)
    {
        float zoneEnd = choice == Choice.Fight ? 130f : 134f;
        Dungeon.Watch(tracker, "Pit", ObstacleKind.Pit, 120f, zoneEnd, 129f, Number,
                      Choice.Jump, Choice.Blink);

        Dungeon.Block(root, "Pit bottom", 122f, 129f, -5f, -3.5f, Stone);
        Spikes.Create(root, 122f, 129f, -3.5f);

        if (choice == Choice.Jump)
        {
            // The stone only holds for a moment: hop again at once
            flow.RegisterSegment(CrumblingTile.Create(root, player, 124.5f, 127.4f, 0.5f, 0.8f, 0.3f, false,
                                                      Ledge, () => flow.MarkTrap(Number, 2, Choice.Jump)));
        }
        else
        {
            Dungeon.Block(root, "Stone", 124.5f, 127.4f, 0.5f, 0.8f, Ledge);
        }

        if (choice == Choice.Slide || choice == Choice.Blink)
        {
            float from = choice == Choice.Blink ? 129.5f : 130.5f;
            flow.RegisterSegment(PopSpikes.Create(root, player, from, 132f, 119f, 133f, choice,
                                                  () => flow.MarkTrap(Number, 2, choice)));
        }
        else if (choice == Choice.Fight)
        {
            AddArmoured(root, flow, tracker, 2, 131f, 135f, 130f, 137f);
        }
    }

    static void AddArmoured(Transform root, GameFlow flow, HabitTracker tracker, int part,
                            float left, float right, float zoneFrom, float zoneTo)
    {
        var guard = Monster.Create(root, left, right, GameConfig.ArmouredHealth,
                                   () => flow.MarkTrap(Number, part, Choice.Fight));
        flow.RegisterSegment(guard);
        Dungeon.Watch(tracker, "Guard", ObstacleKind.Monster, zoneFrom, zoneTo, (left + right) * 0.5f, Number,
                      Choice.Jump, Choice.Slide, Choice.Blink, Choice.Fight).Monster = guard;
    }
}
