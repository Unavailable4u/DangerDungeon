using System;
using UnityEngine;

// Looks like floor. Falls away shortly after the player lands (or steps) on it.
public class CrumblingTile : MonoBehaviour, IResettable
{
    const float FallSpeed = 9f;

    PlayerController player;
    Collider2D solid;
    Vector3 home;
    Action triggered;
    float left, right, top, delay;
    bool onlyOnLanding;
    float collapseAt = -1f;

    public static CrumblingTile Create(Transform parent, PlayerController player, float left, float right,
                                       float bottom, float top, float delay, bool onlyOnLanding,
                                       Color color, Action triggered)
    {
        var go = new GameObject("Cracked floor");
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector2((left + right) * 0.5f, (bottom + top) * 0.5f);

        var size = new Vector2(right - left, top - bottom);
        var body = Shapes.Rectangle("Slab", go.transform, Vector2.zero, size, color);
        var collider = body.gameObject.AddComponent<BoxCollider2D>();

        // The tell: thin cracks, visible if you look
        var crack = new Color(0.12f, 0.1f, 0.16f);
        Shapes.Rectangle("Crack", go.transform, new Vector2(-size.x * 0.22f, 0f),
                         new Vector2(0.06f, size.y * 0.8f), crack, 1);
        Shapes.Rectangle("Crack", go.transform, new Vector2(size.x * 0.2f, size.y * 0.15f),
                         new Vector2(0.06f, size.y * 0.6f), crack, 1);

        var tile = go.AddComponent<CrumblingTile>();
        tile.player = player;
        tile.solid = collider;
        tile.home = go.transform.position;
        tile.left = left;
        tile.right = right;
        tile.top = top;
        tile.delay = delay;
        tile.onlyOnLanding = onlyOnLanding;
        tile.triggered = triggered;
        return tile;
    }

    void FixedUpdate()
    {
        if (collapseAt < 0f)
        {
            if (PlayerSteppedOn())
            {
                collapseAt = Time.time + delay;
                triggered?.Invoke();
            }
            return;
        }

        if (Time.time < collapseAt) return;
        solid.enabled = false;
        if (transform.position.y > home.y - 12f)
            transform.position += Vector3.down * (FallSpeed * Time.fixedDeltaTime);
    }

    bool PlayerSteppedOn()
    {
        if (player.Frozen || !player.Grounded) return false;
        if (onlyOnLanding && Time.time - player.LandedAt > 0.1f) return false;

        float x = player.Center.x;
        float feet = player.Center.y - GameConfig.StandHeight * 0.5f;
        float half = GameConfig.BodyWidth * 0.5f - 0.05f;
        return x + half > left && x - half < right && Mathf.Abs(feet - top) < 0.15f;
    }

    public void ResetState()
    {
        collapseAt = -1f;
        transform.position = home;
        solid.enabled = true;
    }
}
