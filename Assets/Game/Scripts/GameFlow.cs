using System.Collections.Generic;
using UnityEngine;

// Death, respawn and restart.
public class GameFlow : MonoBehaviour
{
    readonly List<Monster> monsters = new List<Monster>();
    PlayerController player;
    PlayerHealth health;
    float diedAt;

    public int Deaths { get; private set; }
    public string DeathCause { get; private set; }
    public bool Dead => player != null && player.Frozen;

    public void Init(PlayerController controller, PlayerHealth playerHealth)
    {
        player = controller;
        health = playerHealth;
    }

    public void Register(Monster monster) => monsters.Add(monster);

    public void PlayerDied(string cause)
    {
        Deaths++;
        DeathCause = cause;
        diedAt = Time.time;
        player.Freeze();
    }

    void Update()
    {
        var input = PlayerInput2D.Read();

        if (input.ResetPressed)
        {
            Deaths = 0;
            Respawn(GreyboxRoom.StartPosition);
            return;
        }

        if (!Dead) return;

        float waited = Time.time - diedAt;
        bool skip = input.JumpPressed && waited >= GameConfig.RespawnSkipAfter;
        if (skip || waited >= GameConfig.RespawnDelay) Respawn(player.Checkpoint);
    }

    void Respawn(Vector2 position)
    {
        foreach (var monster in monsters) monster.ResetState();
        health.Restore();
        player.Revive(position);
    }
}
