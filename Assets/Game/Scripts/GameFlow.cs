using System;
using System.Collections.Generic;
using UnityEngine;

// Death, respawn, restart, the gates and what the dungeon does between them.
public class GameFlow : MonoBehaviour
{
    const float TrapMemory = 2.5f;
    const int Segments = 3;

    readonly List<IResettable> resettables = new List<IResettable>();
    readonly List<IResettable> segmentItems = new List<IResettable>();
    PlayerController player;
    PlayerHealth health;
    HabitTracker tracker;
    ReplayRecorder recorder;
    ThroneScene throne;
    AiDungeonMaster master;
    BossFight boss;
    Powers powers;
    readonly List<GameObject> builtSegments = new List<GameObject>();
    GameObject closingWall;                             // stands where the next segment will start
    float diedAt;
    float startedAt;
    float bannerUntil;
    string bannerText;

    // What the last gate learned
    Choice? counter;
    int counterChosen;
    int counterOffered;
    int deathsAtGate;

    SegmentPlan plan;                                   // what the newest segment is built from
    readonly int[] trapHits = new int[SegmentPlan.Parts];

    Choice trapMove;
    int trapPart;
    float trapAt = -10f;
    int trapDeaths;

    public int Deaths { get; private set; }
    public Powers Powers => powers;
    public bool Won { get; private set; }
    public int WinSeconds { get; private set; }
    public string Rank => Deaths <= GameConfig.RankSDeaths ? "S" : Deaths <= GameConfig.RankADeaths ? "A" : "B";
    public string DeathCause { get; private set; }
    public string Taunt { get; private set; }
    public int GatesReached { get; private set; }
    public int Segment => Mathf.Min(GatesReached + 1, Segments);
    public bool Waiting { get; set; }   // still on the title screen
    public string Banner => Time.time < bannerUntil ? bannerText : null;
    public bool Dead => player != null && player.Frozen;
    public bool InCutscene => throne != null && throne.Playing;

    public string PlanName => plan == null ? "not decided" : plan.Describe();
    public string AiStatus => master == null ? "missing" : master.Enabled ? master.Status : "off";

    public void Init(PlayerController controller, PlayerHealth playerHealth, HabitTracker habits)
    {
        player = controller;
        health = playerHealth;
        tracker = habits;
        Register(habits);
        startedAt = Time.time;
    }

    public void Register(IResettable item) => resettables.Add(item);

    public void Begin()
    {
        Waiting = false;
        startedAt = Time.time;
    }

    public void SetScene(ReplayRecorder replay, ThroneScene scene, AiDungeonMaster dungeonMaster)
    {
        recorder = replay;
        throne = scene;
        master = dungeonMaster;
    }

    public void SetPowers(Powers all) => powers = all;

    // Things that disappear again on a full restart
    public void RegisterSegment(IResettable item) => segmentItems.Add(item);

    // A trap built to punish this move has just gone off
    public void MarkTrap(int segment, int part, Choice move)
    {
        if (segment != Segment) return;   // walked back into an old trap: its words are gone
        trapPart = part;
        trapMove = move;
        trapAt = Time.time;
    }

    // Swung at a monster while its spikes were out
    public void SpikedArmourHit(int segment, int part, int knockDirection)
    {
        MarkTrap(segment, part, Choice.Fight);
        health.Damage(1, knockDirection, "His spiked armour bit back.");
    }

    public void PlayerDied(string cause)
    {
        Deaths++;
        DeathCause = cause;
        diedAt = Time.time;
        player.Freeze();        // first, so that an error below cannot make one death repeat
        Taunt = null;
        Taunt = WriteTaunt();
        tracker.PlayerDied();
    }

    string WriteTaunt()
    {
        var cursed = powers.TauntFor(DeathCause);
        if (cursed != null) return cursed;

        if (boss != null) return boss.DeathTaunt();

        if (Time.time - trapAt > TrapMemory)
            return GatesReached == 0 ? "The dungeon is watching." : null;

        // The AI's own lines for this trap come first, then the written ones take turns
        var lines = plan?.Lines[trapPart];
        int hit = trapHits[trapPart]++;
        if (lines != null && hit < lines.Length) return lines[hit];

        if (DeathCause == "His spiked armour bit back.") return Taunts.SpikedArmour;

        if (counter.HasValue && counter.Value == trapMove)
            return Taunts.ForHabit(trapMove, counterChosen, counterOffered, GatesReached > 1, trapDeaths++);

        return Taunts.ForMove(trapMove);
    }

    public void OpenedChest()
    {
        health.Restore();
        ShowBanner("Treasure! Health restored.", 2f);
    }

    void Update()
    {
        if (Waiting) return;
        var input = PlayerInput2D.Read();

        if (input.AiTogglePressed && master != null)
        {
            master.Enabled = !master.Enabled;
            ShowBanner("AI Dungeon Master: " + (master.Enabled ? "on" : "off"), 2f);
        }

        if (input.ResetPressed)
        {
            Restart();
            return;
        }

        if (powers.Choosing) return;

        if (Dead)
        {
            float waited = Time.time - diedAt;
            bool taunting = Taunt != null && GatesReached > 0;
            float delay = taunting ? GameConfig.TauntTime : GameConfig.RespawnDelay;
            float skipAfter = taunting ? GameConfig.TauntSkipAfter : GameConfig.RespawnSkipAfter;
            bool skip = input.JumpPressed && waited >= skipAfter;
            if (skip || waited >= delay)
            {
                Respawn(player.Checkpoint);
                powers.AfterDeath(Deaths, boss != null);
            }
            return;
        }

        if (InCutscene) return;

        // Editor only: F4 gives the next power tier at once, for testing
        if (input.PowerTestPressed && Application.isEditor && !player.Held)
        {
            powers.Grant(boss != null);
            return;
        }

        // Editor only: F3 goes straight to the boss, for testing
        if (input.BossTestPressed && Application.isEditor && boss == null)
        {
            EnterBoss();
            return;
        }

        // Checked by position, so a blink cannot skip over a gate
        if (GatesReached < Segments && player.Center.x >= GateX(GatesReached + 1)) ReachGate();
    }

    static float GateX(int gate)
    {
        if (gate == 1) return Dungeon.GateX;
        return gate == 2 ? Segment2.GateX : Segment3.GateX;
    }

    void ReachGate()
    {
        GatesReached++;
        player.SetCheckpoint(new Vector2(GateX(GatesReached), Dungeon.StartPosition.y));

        if (GatesReached == Segments)
        {
            EnterBoss();
            return;
        }

        int next = GatesReached + 1;
        var last = new AiDungeonMaster.Gate
        {
            NextSegment = next,
            Deaths = Deaths,
            LastPlan = plan,
            LastHabit = counter,
            LastDeaths = Deaths - deathsAtGate
        };
        deathsAtGate = Deaths;

        // Gate 1 judges everything so far. Later gates judge the latest choices, to keep up.
        int chosen, offered;
        Choice habit;
        bool found = next == 2
            ? tracker.TryGetTopHabit(out habit, out chosen, out offered)
            : tracker.TryGetRecentHabit(counter, out habit, out chosen, out offered);
        counter = null;
        if (found)
        {
            counter = habit;
            counterChosen = chosen;
            counterOffered = offered;
        }
        last.Habit = counter;

        // The rules answer first. The AI may replace that while the boss watches his mirror.
        var rules = SegmentPlan.FromRules(counter);
        if (next > 2) rules.GateLine = Taunts.AtSecondGate(last.LastHabit, counter, last.LastDeaths);
        plan = rules;
        Array.Clear(trapHits, 0, trapHits.Length);
        trapDeaths = 0;
        trapAt = -10f;
        Debug.Log(tracker.Report() + "Rules say: " + plan.Describe());

        if (throne == null)
        {
            BuildSegment(next);
            return;
        }

        if (master != null)
        {
            master.Ask(tracker, last, answer =>
            {
                if (answer.GateLine == null) answer.GateLine = rules.GateLine;
                plan = answer;
            });
        }

        player.Hold(true);
        bannerUntil = 0f;
        var sparkTargets = next == 2 ? Segment2.SparkTargets : Segment3.SparkTargets;
        Func<bool> planReady = () => master == null || !master.Busy;
        Func<string> gateLine = () => plan.GateLine;
        string done = next == 2 ? "GATE 1   The dungeon has changed." : "GATE 2   He has changed it again.";
        throne.Play(ReplayClips.Pick(tracker, recorder, counter, next - 1), sparkTargets, planReady, gateLine,
                    () => BuildSegment(next), () =>
        {
            player.Hold(false);
            ShowBanner(done, 3f);
        });
    }

    void EnterBoss()
    {
        GatesReached = Segments;
        bannerUntil = 0f;
        if (master != null) master.Cancel();

        var arena = new GameObject("Boss arena");
        arena.transform.SetParent(transform, false);
        builtSegments.Add(arena);

        player.Revive(BossFight.PlayerStart);      // also the checkpoint from now on
        health.Restore();
        boss = arena.AddComponent<BossFight>();
        boss.Init(this, player, health, tracker);
        RegisterSegment(boss);
    }

    public void BossBeaten()
    {
        WinSeconds = Mathf.RoundToInt(Time.time - startedAt);
        Won = true;         // Powers draws the result card
        bannerUntil = 0f;
    }

    void BuildSegment(int number)
    {
        if (master != null) master.Cancel();   // too late to change anything now
        Debug.Log("Segment " + number + ": " + plan.Describe());

        if (closingWall != null)
        {
            closingWall.SetActive(false);      // gone at once; Destroy waits for the frame to end
            Destroy(closingWall);
        }

        var segment = new GameObject("Segment " + number);
        segment.transform.SetParent(transform, false);
        builtSegments.Add(segment);

        if (number == 2) closingWall = Segment2.Build(segment.transform, this, player, tracker, plan);
        else Segment3.Build(segment.transform, this, player, tracker, plan);
    }

    void Restart()
    {
        Deaths = 0;
        GatesReached = 0;
        trapDeaths = 0;
        deathsAtGate = 0;
        counter = null;
        plan = null;
        Array.Clear(trapHits, 0, trapHits.Length);
        bannerUntil = 0f;
        startedAt = Time.time;

        if (master != null) master.Cancel();
        if (throne != null) throne.Abort();
        player.Hold(false);
        if (recorder != null) recorder.Clear();

        if (boss != null) boss.Leave();
        boss = null;
        Won = false;
        powers.Clear();

        segmentItems.Clear();
        foreach (var segment in builtSegments) Destroy(segment);
        builtSegments.Clear();
        closingWall = null;

        tracker.Clear();
        Respawn(Dungeon.StartPosition);
    }

    void ShowBanner(string message, float seconds)
    {
        bannerText = message;
        bannerUntil = Time.time + seconds;
    }

    void Respawn(Vector2 position)
    {
        foreach (var item in resettables) item.ResetState();
        foreach (var item in segmentItems) item.ResetState();
        trapAt = -10f;
        health.Restore();
        player.Revive(position);
    }
}
