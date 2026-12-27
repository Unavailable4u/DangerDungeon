using UnityEngine;

// A short melee swing in front of the player.
public class PlayerAttack : MonoBehaviour
{
    PlayerController player;
    SpriteRenderer swing;
    float nextAttackTime;
    float hideAt;
    int struckSlide;

    public int SwingCount { get; private set; }
    public bool LongBlade { get; set; }
    public bool IronBoots { get; set; }

    public void Init(PlayerController controller)
    {
        player = controller;
        swing = Shapes.Rectangle("Swing", transform, Vector2.zero,
                                 new Vector2(GameConfig.AttackReach, 0.25f),
                                 new Color(1f, 1f, 1f, 0.85f), 7);
        swing.enabled = false;
    }

    void Update()
    {
        if (swing.enabled && (Time.time >= hideAt || player.Frozen)) swing.enabled = false;
        if (IronBoots && player.Sliding && player.SlideCount != struckSlide) SlideStrike();
        if (player.Frozen || player.Held || player.Sliding || player.Scripted || Time.time < nextAttackTime) return;
        if (PlayerInput2D.Read().AttackPressed) Swing();
    }

    void Swing()
    {
        SwingCount++;
        nextAttackTime = Time.time + GameConfig.AttackCooldown;
        hideAt = Time.time + GameConfig.AttackShowTime;

        float reach = GameConfig.AttackReach * (LongBlade ? 1.6f : 1f);
        float reachCenter = (GameConfig.BodyWidth + reach) * 0.5f;
        var offset = new Vector2(player.Facing * reachCenter, 0f);
        swing.transform.localPosition = offset;
        swing.transform.localScale = new Vector3(reach, 0.25f, 1f);
        swing.enabled = true;

        var size = new Vector2(reach, GameConfig.AttackHeight);
        var hits = Physics2D.OverlapBoxAll(player.Center + offset, size, 0f,
                                           1 << PlayerController.ActorLayer);
        foreach (var hit in hits)
        {
            var target = hit.GetComponent<IHittable>();
            if (target == null) continue;
            target.Hit(player.Facing);
            if (LongBlade) target.Hit(player.Facing);
        }
    }

    // Iron Boots: a slide hurts the monster it reaches, unless its spikes are out
    void SlideStrike()
    {
        var center = player.Center + new Vector2(player.Facing * 0.5f, -0.4f);
        foreach (var hit in Physics2D.OverlapBoxAll(center, new Vector2(1.2f, 0.7f), 0f,
                                                    1 << PlayerController.ActorLayer))
        {
            var monster = hit.GetComponent<Monster>();
            if (monster == null || monster.SpikesOut) continue;
            monster.Hit(player.Facing);
            struckSlide = player.SlideCount;    // once per slide
        }
    }
}
