using System.Collections.Generic;
using UnityEngine;

// Death, respawn, restart and the gate.
public class GameFlow : MonoBehaviour
{
    readonly List<IResettable> resettables = new List<IResettable>();
    PlayerController player;
    PlayerHealth health;
    HabitTracker tracker;
    float diedAt;
    float startedAt;
    float bannerUntil;

    public int Deaths { get; private set; }
    public string DeathCause { get; private set; }
    public bool GateReached { get; private set; }
    public string Banner => Time.time < bannerUntil ? bannerText : null;
    public bool Dead => player != null && player.Frozen;

    string bannerText;

    public void Init(PlayerController controller, PlayerHealth playerHealth, HabitTracker habits)
    {
        player = controller;
        health = playerHealth;
        tracker = habits;
        Register(habits);
        startedAt = Time.time;
    }

    public void Register(IResettable item) => resettables.Add(item);

    public void PlayerDied(string cause)
    {
        Deaths++;
        DeathCause = cause;
        diedAt = Time.time;
        tracker.PlayerDied();
        player.Freeze();
    }

    public void OpenedChest()
    {
        health.Restore();
        ShowBanner("Treasure! Health restored.", 2f);
    }

    void Update()
    {
        var input = PlayerInput2D.Read();

        if (input.ResetPressed)
        {
            Restart();
            return;
        }

        if (Dead)
        {
            float waited = Time.time - diedAt;
            bool skip = input.JumpPressed && waited >= GameConfig.RespawnSkipAfter;
            if (skip || waited >= GameConfig.RespawnDelay) Respawn(player.Checkpoint);
            return;
        }

        // Checked by position, so a blink cannot skip over the gate
        if (!GateReached && player.Center.x >= Dungeon.GateX) ReachGate();
    }

    void ReachGate()
    {
        GateReached = true;
        player.SetCheckpoint(new Vector2(Dungeon.GateX, Dungeon.StartPosition.y));
        int seconds = Mathf.RoundToInt(Time.time - startedAt);
        ShowBanner("GATE 1 REACHED   " + seconds + " s, deaths: " + Deaths, 4f);
        Debug.Log(tracker.Report());
    }

    void Restart()
    {
        Deaths = 0;
        GateReached = false;
        bannerUntil = 0f;
        startedAt = Time.time;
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
        health.Restore();
        player.Revive(position);
    }
}
