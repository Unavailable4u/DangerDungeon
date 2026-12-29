using UnityEngine;

// A short melee swing in front of the player. Quick swings chain into a three-cut combo, which
// changes only how it looks: reach, damage and timing are the same for each.
public class PlayerAttack : MonoBehaviour
{
    PlayerController player;
    SpriteRenderer swing;
    float nextAttackTime;
    float hideAt;
    float lastSwingAt = -10f;

    public int SwingCount { get; private set; }
    public int Combo { get; private set; }      // 0 falling cut, 1 rising cut, 2 heavy finisher
    public bool LongBlade { get; set; }

    public void Init(PlayerController controller)
    {
        player = controller;
        swing = Art.Scaled(transform, "Swing", HazardArt.Slash, Vector2.zero,
                           new Vector2(GameConfig.AttackReach, GameConfig.AttackHeight),
                           new Color(0.85f, 0.97f, 1f, 0.95f), Layer.Effect - 1);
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
        Combo = Time.time - lastSwingAt < GameConfig.ComboWindow ? (Combo + 1) % 3 : 0;
        lastSwingAt = Time.time;
        nextAttackTime = Time.time + GameConfig.AttackCooldown;
        hideAt = Time.time + GameConfig.AttackShowTime;

        float reach = GameConfig.AttackReach * (LongBlade ? 1.6f : 1f);
        float reachCenter = (GameConfig.BodyWidth + reach) * 0.5f;
        var offset = new Vector2(player.Facing * reachCenter, 0f);

        bool heavy = Combo == 2;
        float big = heavy ? 1.4f : 1f;
        swing.transform.localPosition = offset;
        swing.transform.localScale = new Vector3(reach * 1.25f * big, GameConfig.AttackHeight * 1.4f * big, 1f);
        swing.flipX = player.Facing < 0;
        swing.flipY = Combo == 1;
        swing.color = heavy ? new Color(1f, 0.78f, 0.55f, 1f) : new Color(0.85f, 0.97f, 1f, 0.95f);
        swing.enabled = true;

        var size = new Vector2(reach, GameConfig.AttackHeight);
        var hits = Physics2D.OverlapBoxAll(player.Center + offset, size, 0f,
                                           1 << PlayerController.ActorLayer);
        foreach (var hit in hits)
        {
            var target = hit.GetComponent<IHittable>();
            if (target == null) continue;
            Vector2 at = hit.transform.position;
            float slant = Combo == 0 ? -40f : Combo == 1 ? 40f : -8f;
            Fx.Hit(at, player.Facing);
            Fx.Cut(at, slant * player.Facing, heavy ? 3f : 2.2f);
            Fx.HitStop(heavy ? 0.08f : 0.035f);
            target.Hit(player.Facing);
            if (LongBlade) target.Hit(player.Facing);
        }
    }
}
