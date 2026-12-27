using UnityEngine;

// The path past gate 1. It is assembled once, from a plan made out of what the player did in
// segment 1, and stays the same on every retry so it can be learned.
public static class Segment2
{
    public const float Start = 90f;
    public const float GateX = 138f;

    static readonly Color Stone = new Color(0.32f, 0.33f, 0.4f);
    static readonly Color Ledge = new Color(0.45f, 0.4f, 0.55f);

    public static void Build(Transform root, GameFlow flow, PlayerController player, Segment2Plan plan)
    {
        Dungeon.Block(root, "Floor C", Start, 97.5f, -5f, 0f, Stone);
        Dungeon.Block(root, "Floor D", 104f, 122f, -5f, 0f, Stone);
        Dungeon.Block(root, "Floor E", 129f, 147f, -5f, 0f, Stone);
        Dungeon.Block(root, "End wall", 147f, 148f, -5f, 12f, Stone);

        // Any trap may go in any part: the parts are far enough apart not to affect each other
        BeamPart(root, flow, player, plan.Traps[0]);
        MonsterPart(root, flow, player, plan.Traps[1]);
        PitPart(root, flow, player, plan.Traps[2]);

        Dungeon.Gate(root, GateX);
    }

    // Part 1: a familiar low beam, with a surprise behind it
    static void BeamPart(Transform root, GameFlow flow, PlayerController player, Choice choice)
    {
        Dungeon.Block(root, "Low beam", 95f, 97.5f, 1f, 2.2f, Ledge);

        if (choice == Choice.Jump)
        {
            // Jump over or onto the beam and the landing spot gives way. Sliding through is safe.
            Dungeon.Block(root, "Pit bottom", 97.5f, 104f, -5f, -3.5f, Stone);
            Spikes.Create(root, 97.5f, 104f, -3.5f);
            flow.RegisterSegment(CrumblingTile.Create(root, player, 97.5f, 104f, -0.6f, 0f, 0.12f, true,
                                                      Stone, () => flow.MarkTrap(0, Choice.Jump)));
            return;
        }

        Dungeon.Block(root, "Floor patch", 97.5f, 104f, -5f, 0f, Stone);
        if (choice == Choice.Slide || choice == Choice.Blink)
        {
            flow.RegisterSegment(PopSpikes.Create(root, player, 99f, 100.5f, 92f, 101f, choice,
                                                  () => flow.MarkTrap(0, choice)));
        }
        else if (choice == Choice.Fight)
        {
            AddArmoured(root, flow, 0, 99f, 103f);
        }
    }

    // Part 2: a patrolling monster
    static void MonsterPart(Transform root, GameFlow flow, PlayerController player, Choice choice)
    {
        if (choice == Choice.Fight)
        {
            AddArmoured(root, flow, 1, 109f, 114f);
            return;
        }

        flow.RegisterSegment(Monster.Create(root, 109f, 114f));

        if (choice == Choice.Jump)
        {
            // A full jump hits the ceiling. Slide, blink, fight or hop very low.
            Dungeon.Block(root, "Low ceiling", 106f, 117f, 3.6f, 4.4f, Ledge);
            Spikes.CreateHanging(root, 106f, 117f, 3.6f, () => flow.MarkTrap(1, Choice.Jump));
        }
        else
        {
            flow.RegisterSegment(PopSpikes.Create(root, player, 116.5f, 118f, 105f, 118f, choice,
                                                  () => flow.MarkTrap(1, choice)));
        }
    }

    // Part 3: a pit with a stone in the middle
    static void PitPart(Transform root, GameFlow flow, PlayerController player, Choice choice)
    {
        Dungeon.Block(root, "Pit bottom", 122f, 129f, -5f, -3.5f, Stone);
        Spikes.Create(root, 122f, 129f, -3.5f);

        if (choice == Choice.Jump)
        {
            // The stone only holds for a moment: hop again at once
            flow.RegisterSegment(CrumblingTile.Create(root, player, 124.5f, 127.4f, 0.5f, 0.8f, 0.3f, false,
                                                      Ledge, () => flow.MarkTrap(2, Choice.Jump)));
        }
        else
        {
            Dungeon.Block(root, "Stone", 124.5f, 127.4f, 0.5f, 0.8f, Ledge);
        }

        if (choice == Choice.Slide || choice == Choice.Blink)
        {
            float from = choice == Choice.Blink ? 129.5f : 130.5f;
            flow.RegisterSegment(PopSpikes.Create(root, player, from, 132f, 119f, 133f, choice,
                                                  () => flow.MarkTrap(2, choice)));
        }
        else if (choice == Choice.Fight)
        {
            AddArmoured(root, flow, 2, 131f, 135f);
        }
    }

    static void AddArmoured(Transform root, GameFlow flow, int part, float left, float right)
    {
        flow.RegisterSegment(Monster.Create(root, left, right, GameConfig.ArmouredHealth,
                                            () => flow.MarkTrap(part, Choice.Fight)));
    }
}
