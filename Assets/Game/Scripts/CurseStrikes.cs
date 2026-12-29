using System.Collections.Generic;
using UnityEngine;

// His powers in action: a mark flashes where your move ended, then it strikes. Keep moving.
public class CurseStrikes : MonoBehaviour, IResettable
{
    class Mark { public SpriteRenderer Sprite; public float Born; public Curse Curse; }

    // In the same order as Curse (Blood Rage strikes nothing)
    public static readonly string[] Causes =
        { "His storm found you.", "His fire caught you.", "His snare closed on you." };
    static readonly Color[] Colors =
        { new Color(0.75f, 0.85f, 1f), new Color(1f, 0.55f, 0.15f), new Color(0.85f, 0.35f, 1f) };

    readonly List<Mark> marks = new List<Mark>();
    readonly float[] nextAt = new float[3];

    PlayerController player;
    PlayerHealth health;
    GameFlow flow;
    Powers powers;
    float seenLanding;
    int seenBlinks;
    bool wasSliding;

    public void Init(PlayerController controller, PlayerHealth playerHealth, GameFlow gameFlow, Powers all)
    {
        player = controller;
        health = playerHealth;
        flow = gameFlow;
        powers = all;
    }

    public void ResetState()
    {
        foreach (var mark in marks) Destroy(mark.Sprite.gameObject);
        marks.Clear();
        nextAt[0] = nextAt[1] = nextAt[2] = 0f;
        Sync();
    }

    void Sync()
    {
        seenLanding = player.LandedAt;
        seenBlinks = player.BlinkCount;
        wasSliding = false;
    }

    void Update()
    {
        if (player.Frozen) return;
        if (player.Held || flow.Won)        // cutscenes and menus are safe
        {
            ResetState();
            return;
        }

        float feet = player.Center.y - GameConfig.StandHeight * 0.5f;
        float x = player.Center.x;

        if (player.LandedAt != seenLanding && player.LandedAt > 0f)
            Add(Curse.StormStep, new Vector2(x, feet + 3f), new Vector2(1.2f, 6f));
        if (wasSliding && !player.Sliding)
            Add(Curse.EmberTrail, new Vector2(x, feet + 0.35f), new Vector2(1.8f, 0.7f));
        if (player.BlinkCount != seenBlinks)
            Add(Curse.Snare, player.Center, new Vector2(1.8f, 1.8f));

        seenLanding = player.LandedAt;
        seenBlinks = player.BlinkCount;
        wasSliding = player.Sliding;

        for (int i = marks.Count - 1; i >= 0; i--)
        {
            var mark = marks[i];
            float age = Time.time - mark.Born;
            bool striking = age >= GameConfig.CurseWarnTime;
            var color = Colors[(int)mark.Curse];
            color.a = striking ? 1f : (int)(age * 12f) % 2 == 0 ? 0.65f : 0.3f;
            mark.Sprite.color = color;

            if (striking && player.Touches(mark.Sprite))
                health.Damage(1, x >= mark.Sprite.transform.position.x ? 1 : -1, Causes[(int)mark.Curse]);
            if (player.Frozen) return;

            // Embers burn on for a while; the others are a single flash
            float lasts = mark.Curse == Curse.EmberTrail ? 0.8f : GameConfig.StrikeTime;
            if (age < GameConfig.CurseWarnTime + lasts) continue;
            Destroy(mark.Sprite.gameObject);
            marks.RemoveAt(i);
        }
    }

    void Add(Curse curse, Vector2 center, Vector2 size)
    {
        int index = (int)curse;
        if (!powers.Has(curse) || Time.time < nextAt[index]) return;
        nextAt[index] = Time.time + GameConfig.CurseCooldown;

        var sprite = Shapes.Rectangle("Curse", transform, center, size, Color.clear, Layer.Effect);
        sprite.sprite = curse == Curse.StormStep ? HazardArt.Bolt
                      : curse == Curse.EmberTrail ? HazardArt.Fire : HazardArt.Snare;
        marks.Add(new Mark { Sprite = sprite, Born = Time.time, Curse = curse });
    }
}
