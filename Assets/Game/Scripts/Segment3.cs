using UnityEngine;

// The path past gate 2: the same three ideas as segment 2, twice as mean. It is built from what
// the player did most recently, so changing style in segment 2 changes what waits here.
public static class Segment3
{
    public const float Start = 147f;
    public const float GateX = 220f;

    const int Number = 3;

    static readonly Color Stone = new Color(0.32f, 0.33f, 0.4f);
    static readonly Color Ledge = new Color(0.45f, 0.4f, 0.55f);

    public static readonly Vector2[] SparkTargets =
        { new Vector2(158f, 0.8f), new Vector2(178f, 0.8f), new Vector2(202f, 0.8f) };

    public static void Build(Transform root, GameFlow flow, PlayerController player,
                             HabitTracker tracker, SegmentPlan plan)
    {
        Dungeon.Block(root, "Floor F", Start, 194f, -5f, 0f, Stone);
        Dungeon.Block(root, "Floor G", 208f, 228f, -5f, 0f, Stone);
        Dungeon.Block(root, "Last wall", 228f, 229f, -5f, 12f, Stone);

        BeamPart(root, flow, player, tracker, plan.Traps[0]);
        MonsterPart(root, flow, player, tracker, plan.Traps[1]);
        PitPart(root, flow, player, tracker, plan.Traps[2]);

        Dungeon.Gate(root, GateX);
    }

    // Part 1: the low beam again
    static void BeamPart(Transform root, GameFlow flow, PlayerController player, HabitTracker tracker,
                         Choice choice)
    {
        Dungeon.Block(root, "Low beam", 155f, 157.5f, 1f, 2.2f, Ledge);

        float zoneEnd = choice == Choice.Fight ? 159f : 166f;
        Dungeon.Watch(tracker, "Beam", ObstacleKind.Beam, 151f, zoneEnd, 156.25f, Number,
                      Choice.Jump, Choice.Slide, Choice.Blink);

        if (choice == Choice.Jump)
        {
            // Teeth over the beam: there is no room to hop it. Slide.
            Dungeon.Block(root, "Low ceiling", 153f, 160f, 3.9f, 4.7f, Ledge);
            Spikes.CreateHanging(root, 153f, 160f, 3.9f, () => flow.MarkTrap(Number, 0, Choice.Jump));
        }
        else if (choice == Choice.Slide)
        {
            // Teeth under the beam: go over
            flow.RegisterSegment(PopSpikes.Create(root, player, 155.5f, 159f, 150f, 159f, choice,
                                                  () => flow.MarkTrap(Number, 0, choice)));
        }
        else if (choice == Choice.Blink)
        {
            // A wide bed of teeth where a blink over the beam comes down
            flow.RegisterSegment(PopSpikes.Create(root, player, 159f, 163f, 150f, 163f, choice,
                                                  () => flow.MarkTrap(Number, 0, choice)));
        }
        else if (choice == Choice.Fight)
        {
            AddGuard(root, flow, tracker, 0, 159.5f, 163f, 159f, 164.5f, false);
            AddGuard(root, flow, tracker, 0, 165f, 168.5f, 164.5f, 170f, false);
        }
    }

    // Part 2: two monsters instead of one
    static void MonsterPart(Transform root, GameFlow flow, PlayerController player, HabitTracker tracker,
                            Choice choice)
    {
        if (choice == Choice.Fight)
        {
            // Spiked armour: swinging while the spikes are out hurts you
            AddGuard(root, flow, tracker, 1, 173f, 177f, 170f, 179f, true);
            AddGuard(root, flow, tracker, 1, 181f, 185f, 179f, 189f, true);
            return;
        }

        AddMonster(root, flow, tracker, 172f, 176f, 170f, 179.5f, MonsterKind.Goblin);
        AddMonster(root, flow, tracker, 181f, 185f, 179.5f, 189f, MonsterKind.Demon);

        if (choice == Choice.Jump)
        {
            Dungeon.Block(root, "Low ceiling", 170f, 188f, 3.6f, 4.4f, Ledge);
            Spikes.CreateHanging(root, 170f, 188f, 3.6f, () => flow.MarkTrap(Number, 1, Choice.Jump));
        }
        else
        {
            // Teeth between the two
            flow.RegisterSegment(PopSpikes.Create(root, player, 177.5f, 179f, 168f, 186f, choice,
                                                  () => flow.MarkTrap(Number, 1, choice)));
        }
    }

    // Part 3: a wide pit with two stones
    static void PitPart(Transform root, GameFlow flow, PlayerController player, HabitTracker tracker,
                        Choice choice)
    {
        float zoneEnd = choice == Choice.Fight ? 209f : 216f;
        Dungeon.Watch(tracker, "Pit", ObstacleKind.Pit, 190f, zoneEnd, 208f, Number,
                      Choice.Jump, Choice.Blink);

        Dungeon.Block(root, "Pit bottom", 194f, 208f, -5f, -3.5f, Stone);
        Spikes.Create(root, 194f, 208f, -3.5f);

        if (choice == Choice.Jump)
        {
            // Both stones crumble: hop, hop, hop
            AddCrumbling(root, flow, player, 197.5f, 200f);
            AddCrumbling(root, flow, player, 202.5f, 205f);
        }
        else
        {
            Dungeon.Block(root, "Stone", 197.5f, 200f, 0.5f, 0.8f, Ledge);
            // Longer when baited, so there is still a safe half to land on
            Dungeon.Block(root, "Stone", 202.5f, choice == Choice.Blink ? 206.5f : 205f, 0.5f, 0.8f, Ledge);
        }

        if (choice == Choice.Blink)
        {
            flow.RegisterSegment(PopSpikes.Create(root, player, 202.5f, 204f, 190f, 208f, choice,
                                                  () => flow.MarkTrap(Number, 2, choice), 0.8f));
        }
        else if (choice == Choice.Slide)
        {
            flow.RegisterSegment(PopSpikes.Create(root, player, 211.5f, 213.5f, 188f, 214f, choice,
                                                  () => flow.MarkTrap(Number, 2, choice)));
        }
        else if (choice == Choice.Fight)
        {
            AddGuard(root, flow, tracker, 2, 210f, 214f, 209f, 217f, true);
        }
    }

    static void AddMonster(Transform root, GameFlow flow, HabitTracker tracker,
                           float left, float right, float zoneFrom, float zoneTo, MonsterKind kind)
    {
        var monster = Monster.Create(root, left, right, kind: kind);
        flow.RegisterSegment(monster);
        Dungeon.Watch(tracker, "Monster", ObstacleKind.Monster, zoneFrom, zoneTo, (left + right) * 0.5f, Number,
                      Choice.Jump, Choice.Slide, Choice.Blink, Choice.Fight).Monster = monster;
    }

    static void AddGuard(Transform root, GameFlow flow, HabitTracker tracker, int part,
                         float left, float right, float zoneFrom, float zoneTo, bool spiked)
    {
        var guard = Monster.Create(root, left, right,
                                   spiked ? GameConfig.SpikedHealth : GameConfig.ArmouredHealth,
                                   () => flow.MarkTrap(Number, part, Choice.Fight));
        if (spiked)
        {
            guard.AddSpikes(fromDirection => flow.SpikedArmourHit(Number, part, -fromDirection));
        }
        flow.RegisterSegment(guard);
        Dungeon.Watch(tracker, "Guard", ObstacleKind.Monster, zoneFrom, zoneTo, (left + right) * 0.5f, Number,
                      Choice.Jump, Choice.Slide, Choice.Blink, Choice.Fight).Monster = guard;
    }

    static void AddCrumbling(Transform root, GameFlow flow, PlayerController player, float left, float right)
    {
        flow.RegisterSegment(CrumblingTile.Create(root, player, left, right, 0.5f, 0.8f, 0.3f, false,
                                                  Ledge, () => flow.MarkTrap(Number, 2, Choice.Jump)));
    }
}
