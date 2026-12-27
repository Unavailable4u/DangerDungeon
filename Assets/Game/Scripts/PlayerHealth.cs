using UnityEngine;

public class PlayerHealth : MonoBehaviour
{
    PlayerController player;
    GameFlow flow;
    float invulnerableUntil;

    public int Current { get; private set; }
    public int Bonus { get; set; }      // Extra Heart
    public int Max => GameConfig.MaxHealth + Bonus;

    public void Init(PlayerController controller, GameFlow gameFlow)
    {
        player = controller;
        flow = gameFlow;
        Restore();
    }

    public void Restore()
    {
        Current = Max;
        invulnerableUntil = 0f;
    }

    void Update()
    {
        if (player.Frozen) return;

        if (transform.position.y < GameConfig.FallResetY)
        {
            Kill("You fell.");
            return;
        }

        // Flicker while invulnerable
        bool flickerOff = Time.time < invulnerableUntil && (int)(Time.time * 14f) % 2 == 0;
        player.SetVisible(!flickerOff);
    }

    public void Damage(int amount, int knockDirection, string cause)
    {
        if (player.Frozen || Time.time < invulnerableUntil) return;

        Current -= amount;
        if (Current <= 0)
        {
            Kill(cause);
            return;
        }
        invulnerableUntil = Time.time + GameConfig.InvulnerableTime;
        player.Knockback(knockDirection);
    }

    public void Kill(string cause)
    {
        if (player.Frozen) return;
        Current = 0;
        flow.PlayerDied(cause);
    }
}
