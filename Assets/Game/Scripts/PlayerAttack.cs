using UnityEngine;

// A short melee swing in front of the player.
public class PlayerAttack : MonoBehaviour
{
    PlayerController player;
    SpriteRenderer swing;
    float nextAttackTime;
    float hideAt;

    public int SwingCount { get; private set; }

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
        if (player.Frozen || player.Held || player.Sliding || player.Scripted || Time.time < nextAttackTime) return;
        if (PlayerInput2D.Read().AttackPressed) Swing();
    }

    void Swing()
    {
        SwingCount++;
        nextAttackTime = Time.time + GameConfig.AttackCooldown;
        hideAt = Time.time + GameConfig.AttackShowTime;

        float reachCenter = (GameConfig.BodyWidth + GameConfig.AttackReach) * 0.5f;
        var offset = new Vector2(player.Facing * reachCenter, 0f);
        swing.transform.localPosition = offset;
        swing.enabled = true;

        var size = new Vector2(GameConfig.AttackReach, GameConfig.AttackHeight);
        var hits = Physics2D.OverlapBoxAll(player.Center + offset, size, 0f,
                                           1 << PlayerController.ActorLayer);
        foreach (var hit in hits)
        {
            var target = hit.GetComponent<IHittable>();
            if (target != null) target.Hit(player.Facing);
        }
    }
}
