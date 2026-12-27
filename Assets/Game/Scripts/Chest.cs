using UnityEngine;

// Hit it to open it. Restores health.
public class Chest : MonoBehaviour, IHittable, IResettable
{
    static readonly Color Closed = new Color(0.75f, 0.5f, 0.2f);
    static readonly Color Open = new Color(0.35f, 0.25f, 0.15f);

    GameFlow flow;
    SpriteRenderer box;
    SpriteRenderer latch;

    public bool Opened { get; private set; }

    public static Chest Create(Transform parent, Vector2 position, GameFlow gameFlow)
    {
        var go = new GameObject("Chest") { layer = PlayerController.ActorLayer };
        go.transform.SetParent(parent, false);
        go.transform.position = position;

        var collider = go.AddComponent<BoxCollider2D>();
        collider.size = new Vector2(1f, 0.8f);
        collider.isTrigger = true;

        var chest = go.AddComponent<Chest>();
        chest.flow = gameFlow;
        chest.box = Shapes.Rectangle("Box", go.transform, Vector2.zero, new Vector2(1f, 0.8f), Closed, 2);
        chest.latch = Shapes.Rectangle("Lock", go.transform, new Vector2(0f, 0.1f),
                                       new Vector2(0.2f, 0.25f), new Color(1f, 0.9f, 0.4f), 3);
        return chest;
    }

    public void Hit(int fromDirection)
    {
        if (Opened) return;
        Opened = true;
        box.color = Open;
        latch.enabled = false;
        flow.OpenedChest();
    }

    public void ResetState()
    {
        Opened = false;
        box.color = Closed;
        latch.enabled = true;
    }
}
