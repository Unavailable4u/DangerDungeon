using System;
using System.Collections.Generic;
using UnityEngine;

// Death, respawn, restart, the gates and what the dungeon does between them.
public class GameFlow : MonoBehaviour
{
    const float TrapMemory = 2.5f;

    readonly List<IResettable> resettables = new List<IResettable>();
    readonly List<IResettable> segmentItems = new List<IResettable>();
    PlayerController player;
    PlayerHealth health;
    HabitTracker tracker;
    ReplayRecorder recorder;
    ThroneScene throne;
    AiDungeonMaster master;
    GameObject segment;
    float diedAt;
    float startedAt;
    float bannerUntil;
    string bannerText;

    // What gate 1 learned
    Choice? counter;
    int counterChosen;
    int counterOffered;

    Segment2Plan plan;                                  // what segment 2 is built from
    readonly int[] trapHits = new int[Segment2Plan.Parts];

    Choice trapMove;
    int trapPart;
    float trapAt = -10f;
    int trapDeaths;

    public int Deaths { get; private set; }
    public string DeathCause { get; private set; }
    public string Taunt { get; private set; }
    public int GatesReached { get; private set; }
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

    // Things that disappear again on a full restart
    public void RegisterSegment(IResettable item) => segmentItems.Add(item);

    // A trap built to punish this move has just gone off
    public void MarkTrap(int part, Choice move)
    {
        trapPart = part;
        trapMove = move;
        trapAt = Time.time;
    }

    public void PlayerDied(string cause)
    {
        Deaths++;
        DeathCause = cause;
        diedAt = Time.time;
        Taunt = WriteTaunt();
        tracker.PlayerDied();
        player.Freeze();
    }

    string WriteTaunt()
    {
        if (Time.time - trapAt > TrapMemory)
            return GatesReached == 0 ? "The dungeon is watching." : null;

        // The AI's own lines for this trap come first, then the written ones take turns
        var lines = plan?.Lines[trapPart];
        int hit = trapHits[trapPart]++;
        if (lines != null && hit < lines.Length) return lines[hit];

        if (counter.HasValue && counter.Value == trapMove)
            return Taunts.ForHabit(trapMove, counterChosen, counterOffered, trapDeaths++);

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

        if (Dead)
        {
            float waited = Time.time - diedAt;
            bool taunting = Taunt != null && GatesReached > 0;
            float delay = taunting ? GameConfig.TauntTime : GameConfig.RespawnDelay;
            float skipAfter = taunting ? GameConfig.TauntSkipAfter : GameConfig.RespawnSkipAfter;
            bool skip = input.JumpPressed && waited >= skipAfter;
            if (skip || waited >= delay) Respawn(player.Checkpoint);
            return;
        }

        if (InCutscene) return;

        // Checked by position, so a blink cannot skip over a gate
        if (GatesReached == 0 && player.Center.x >= Dungeon.GateX) ReachFirstGate();
        else if (GatesReached == 1 && player.Center.x >= Segment2.GateX) ReachSecondGate();
    }

    void ReachFirstGate()
    {
        GatesReached = 1;
        player.SetCheckpoint(new Vector2(Dungeon.GateX, Dungeon.StartPosition.y));

        counter = null;
        if (tracker.TryGetTopHabit(out var habit, out int chosen, out int offered))
        {
            counter = habit;
            counterChosen = chosen;
            counterOffered = offered;
        }

        // The rules answer first. The AI may replace that while the boss watches his mirror.
        plan = Segment2Plan.FromRules(counter);
        Debug.Log(tracker.Report() + "Rules say: " + plan.Describe());

        if (throne == null)
        {
            BuildSegment2();
            return;
        }

        if (master != null) master.Ask(tracker, Deaths, answer => plan = answer);

        player.Hold(true);
        bannerUntil = 0f;
        var sparkTargets = new[] { new Vector2(100f, 0.5f), new Vector2(111.5f, 0.5f), new Vector2(126f, 0.8f) };
        Func<bool> planReady = () => master == null || !master.Busy;
        Func<string> gateLine = () => plan.GateLine;
        throne.Play(ReplayClips.Pick(tracker, recorder, counter), sparkTargets, planReady, gateLine,
                    BuildSegment2, () =>
        {
            player.Hold(false);
            ShowBanner("GATE 1   The dungeon has changed.", 3f);
        });
    }

    void BuildSegment2()
    {
        if (master != null) master.Cancel();   // too late to change anything now
        Debug.Log("Segment 2: " + plan.Describe());

        segment = new GameObject("Segment 2");
        segment.transform.SetParent(transform, false);
        Segment2.Build(segment.transform, this, player, plan);
    }

    void ReachSecondGate()
    {
        GatesReached = 2;
        player.SetCheckpoint(new Vector2(Segment2.GateX, Dungeon.StartPosition.y));
        int seconds = Mathf.RoundToInt(Time.time - startedAt);
        ShowBanner("GATE 2   " + seconds + " s, deaths: " + Deaths + "   R: play again", 3600f);
    }

    void Restart()
    {
        Deaths = 0;
        GatesReached = 0;
        trapDeaths = 0;
        counter = null;
        plan = null;
        Array.Clear(trapHits, 0, trapHits.Length);
        bannerUntil = 0f;
        startedAt = Time.time;

        if (master != null) master.Cancel();
        if (throne != null) throne.Abort();
        player.Hold(false);
        if (recorder != null) recorder.Clear();

        segmentItems.Clear();
        if (segment != null) Destroy(segment);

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
