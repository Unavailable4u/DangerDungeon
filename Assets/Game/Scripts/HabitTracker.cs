using System.Collections.Generic;
using System.Text;
using UnityEngine;

public enum Choice { Jump, Slide, Blink, Fight, Wait, Loot, Skip, Walk }

public enum ObstacleKind { Beam, Monster, Pit, Treasure, Tunnel, Spikes }

// One obstacle and what has happened at it during the current life.
public class Obstacle
{
    public string Name;
    public int Segment;
    public ObstacleKind Kind;
    public float From;              // zone, used to blame deaths
    public float To;
    public float Line;              // crossing this x decides the choice
    public Choice[] Offered;
    public Monster Monster;
    public Chest Chest;

    public bool Done;
    public bool Entered;            // the player has been over it in this life
    public Record Latest;
    public bool Jumped, Slid, Blinked, Attacked, Rode, Stepped;
    public float PreviousGap;       // player x minus monster x

    public void NewAttempt()
    {
        Done = false;
        Entered = false;
        Latest = null;
        Jumped = Slid = Blinked = Attacked = Rode = Stepped = false;
        PreviousGap = 0f;           // only a real change from behind to in front counts
    }
}

public class Record
{
    public Obstacle Obstacle;
    public Choice Choice;
    public bool Success;
    public float Time;      // when it was decided, for the replay
    public float MonsterX;  // where the monster was then
}

// Watches how the player gets past each obstacle. Later patches and the AI read this.
public class HabitTracker : MonoBehaviour, IResettable
{
    public static readonly Choice[] Traits =
        { Choice.Jump, Choice.Slide, Choice.Blink, Choice.Fight, Choice.Wait, Choice.Loot };

    static readonly Choice[] Counterable = { Choice.Jump, Choice.Slide, Choice.Blink, Choice.Fight };

    readonly List<Obstacle> obstacles = new List<Obstacle>();
    readonly List<Record> records = new List<Record>();

    PlayerController player;
    PlayerAttack attack;
    float previousX;
    bool needsSync = true;
    int jumpBase, slideBase, blinkBase, swingBase;
    int lastSwings;

    public IReadOnlyList<Obstacle> Obstacles => obstacles;
    public IReadOnlyList<Record> Records => records;
    public float IdleSeconds { get; private set; }
    public int Jumps => player.JumpCount - jumpBase;
    public int Slides => player.SlideCount - slideBase;
    public int Blinks => player.BlinkCount - blinkBase;
    public int Swings => attack.SwingCount - swingBase;

    public void Init(PlayerController controller, PlayerAttack playerAttack)
    {
        player = controller;
        attack = playerAttack;
    }

    public void Add(Obstacle obstacle)
    {
        obstacle.NewAttempt();
        obstacles.Add(obstacle);
    }

    // After a death: keep the history, start a new attempt
    public void ResetState()
    {
        foreach (var obstacle in obstacles) obstacle.NewAttempt();
        needsSync = true;
    }

    // Restart from the beginning: forget everything, including the segments that will be rebuilt
    public void Clear()
    {
        obstacles.RemoveAll(obstacle => obstacle.Segment > 1);
        records.Clear();
        IdleSeconds = 0f;
        jumpBase = player.JumpCount;
        slideBase = player.SlideCount;
        blinkBase = player.BlinkCount;
        swingBase = attack.SwingCount;
        ResetState();
    }

    void LateUpdate()
    {
        if (player == null || player.Frozen) return;

        float x = player.Center.x;
        float feet = player.Center.y - GameConfig.StandHeight * 0.5f;
        bool swung = attack.SwingCount != lastSwings;
        lastSwings = attack.SwingCount;

        if (needsSync)
        {
            previousX = x;
            needsSync = false;
        }

        bool standingStill = player.Grounded && !player.Sliding && !player.Riding
                             && Mathf.Abs(player.HorizontalSpeed) < 0.5f;
        if (standingStill && !player.Held && x > 2f && x < Segment3.GateX) IdleSeconds += Time.deltaTime;

        foreach (var obstacle in obstacles)
        {
            if (x >= obstacle.From && x <= obstacle.To)
            {
                obstacle.Entered |= x < obstacle.Line;
                obstacle.Jumped |= !player.Grounded && !player.Riding && feet > 0.3f;
                obstacle.Slid |= player.Sliding;
                obstacle.Blinked |= player.HasBlinked;
                obstacle.Attacked |= swung;
                obstacle.Rode |= player.Riding;
                obstacle.Stepped |= obstacle.Kind == ObstacleKind.Pit && player.Grounded
                                    && !player.Riding && feet > 0.5f;   // on a stepping stone
            }
            if (!obstacle.Done) Check(obstacle, x, feet);
            else if (obstacle.Chest != null && obstacle.Chest.Opened && obstacle.Latest != null)
                obstacle.Latest.Choice = Choice.Loot;
        }

        previousX = x;
    }

    void Check(Obstacle obstacle, float x, float feet)
    {
        bool crossed = previousX < obstacle.Line && x >= obstacle.Line;

        switch (obstacle.Kind)
        {
            case ObstacleKind.Beam:
            case ObstacleKind.Tunnel:
                if (!crossed) return;
                float top = obstacle.Kind == ObstacleKind.Beam ? 2f : 2.2f;
                if (obstacle.Monster != null && !obstacle.Monster.Alive)
                    Finish(obstacle, obstacle.Monster.SlainBy ?? Choice.Fight);
                else if (player.HasBlinked) Finish(obstacle, Choice.Blink);
                else if (feet >= top) Finish(obstacle, Choice.Jump);
                else if (player.Sliding) Finish(obstacle, Choice.Slide);
                else Finish(obstacle, Choice.Walk);
                break;

            case ObstacleKind.Monster:
                if (!obstacle.Monster.Alive)
                {
                    // Cut down by a dash still counts as a slide or a blink: that is what he watches
                    Finish(obstacle, obstacle.Monster.SlainBy ?? Choice.Fight);
                    return;
                }
                float gap = x - obstacle.Monster.X;
                bool passed = obstacle.PreviousGap < 0f && gap >= 0f && x > obstacle.From;
                obstacle.PreviousGap = gap;
                if (!passed) return;
                if (player.Sliding) Finish(obstacle, Choice.Slide);
                else if (player.HasBlinked) Finish(obstacle, Choice.Blink);
                else if (!player.Grounded) Finish(obstacle, Choice.Jump);
                else Finish(obstacle, Choice.Walk);
                break;

            case ObstacleKind.Pit:
                // Decided once the player stands on the far side
                if (!obstacle.Entered || x <= obstacle.Line || !player.Grounded || player.Riding) return;
                if (obstacle.Rode) Finish(obstacle, Choice.Wait);
                else if (obstacle.Blinked) Finish(obstacle, Choice.Blink);
                else Finish(obstacle, Choice.Jump);
                break;

            case ObstacleKind.Treasure:
                if (obstacle.Chest.Opened) Finish(obstacle, Choice.Loot);
                else if (crossed) Finish(obstacle, Choice.Skip);
                break;

            case ObstacleKind.Spikes:
                if (!crossed) return;
                Finish(obstacle, player.HasBlinked ? Choice.Blink : Choice.Jump);
                break;
        }
    }

    public void PlayerDied()
    {
        float x = player.Center.x;
        foreach (var obstacle in obstacles)
        {
            if (x < obstacle.From || x > obstacle.To) continue;

            if (obstacle.Done)
            {
                if (obstacle.Latest != null) obstacle.Latest.Success = false;
                continue;
            }

            // Died before getting past: still record what was being tried
            if (obstacle.Kind == ObstacleKind.Treasure) continue;
            if (obstacle.Rode) Finish(obstacle, Choice.Wait, false);
            else if (obstacle.Blinked) Finish(obstacle, Choice.Blink, false);
            else if (obstacle.Slid) Finish(obstacle, Choice.Slide, false);
            else if (obstacle.Attacked) Finish(obstacle, Choice.Fight, false);
            else if (obstacle.Jumped || obstacle.Stepped) Finish(obstacle, Choice.Jump, false);
        }
    }

    void Finish(Obstacle obstacle, Choice choice, bool success = true)
    {
        var record = new Record
        {
            Obstacle = obstacle,
            Choice = choice,
            Success = success,
            Time = Time.time,
            MonsterX = obstacle.Monster != null ? obstacle.Monster.X : 0f
        };
        records.Add(record);
        obstacle.Done = true;
        obstacle.Latest = record;
        Debug.Log("Habit: " + obstacle.Name + " -> " + choice + (success ? "" : " (died)"));
    }

    // How often a trait was chosen, out of the times it was possible
    public void Count(Choice trait, out int chosen, out int offered)
    {
        chosen = 0;
        offered = 0;
        foreach (var record in records)
        {
            if (System.Array.IndexOf(record.Obstacle.Offered, trait) < 0) continue;
            offered++;
            if (record.Choice == trait) chosen++;
        }
    }

    // The habit worth countering, if there is one yet
    public bool TryGetTopHabit(out Choice habit, out int chosen, out int offered)
    {
        habit = Choice.Walk;
        chosen = 0;
        offered = 0;
        float best = GameConfig.HabitShare;

        foreach (var trait in Counterable)
        {
            Count(trait, out int c, out int o);
            if (o < GameConfig.HabitMinSamples) continue;
            float share = (float)c / o;
            if (share > best)
            {
                best = share;
                habit = trait;
                chosen = c;
                offered = o;
            }
        }
        return offered > 0;
    }

    // The habit they are showing now: each trait's latest few chances, one per obstacle, so that
    // the choice which finally got them through is the one that counts. A player who changes style
    // is noticed quickly. On a tie, the habit that is new wins.
    public bool TryGetRecentHabit(Choice? previous, out Choice habit, out int chosen, out int offered)
    {
        habit = Choice.Walk;
        chosen = 0;
        offered = 0;
        float best = GameConfig.HabitShare;
        var seen = new HashSet<Obstacle>();

        foreach (var trait in Counterable)
        {
            seen.Clear();
            int c = 0, o = 0;
            for (int i = records.Count - 1; i >= 0 && o < GameConfig.HabitRecent; i--)
            {
                var record = records[i];
                if (!seen.Add(record.Obstacle)) continue;
                if (System.Array.IndexOf(record.Obstacle.Offered, trait) < 0) continue;
                o++;
                if (record.Choice == trait) c++;
            }
            if (o < GameConfig.HabitMinSamples) continue;

            float share = (float)c / o;
            bool newerTie = offered > 0 && share == best && habit == previous;
            if (share > best || newerTie)
            {
                best = share;
                habit = trait;
                chosen = c;
                offered = o;
            }
        }
        return offered > 0;
    }

    public string Report()
    {
        var report = new StringBuilder("--- HABIT REPORT ---\n");
        foreach (var trait in Traits)
        {
            Count(trait, out int chosen, out int offered);
            report.AppendLine(trait + ": " + chosen + " of " + offered);
        }
        report.AppendLine("Jumps " + Jumps + ", slides " + Slides + ", blinks " + Blinks
                          + ", swings " + Swings + ", idle " + Mathf.RoundToInt(IdleSeconds) + " s");
        report.AppendLine(TryGetTopHabit(out var habit, out int c, out int o)
            ? "Top habit: " + habit + " (" + c + " of " + o + ")"
            : "Top habit: none yet");
        return report.ToString();
    }
}
