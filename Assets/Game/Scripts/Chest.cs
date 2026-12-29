using UnityEngine;

// Hit it to open it. Restores health.
public class Chest : MonoBehaviour, IHittable, IResettable
{
    GameFlow flow;
    SpriteRenderer box;
    SpriteRenderer glow;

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
        chest.glow = Art.Scaled(go.transform, "Glow", Fx.Dot, Vector2.zero, new Vector2(2.4f, 1.9f),
                                Art.Fade(Palette.Gold, 0.5f), Layer.Chest);
        chest.glow.gameObject.AddComponent<Flicker>().Speed = 3f;
        chest.box = Art.Add(go.transform, "Box", TerrainArt.Chest(false), Vector2.zero, Layer.Chest + 1);
        return chest;
    }

    public void Hit(int fromDirection)
    {
        if (Opened) return;
        Opened = true;
        box.sprite = TerrainArt.Chest(true);
        glow.enabled = false;
        Fx.Burst(transform.position, Palette.Gold, 22, 6f);
        flow.OpenedChest();
    }

    public void ResetState()
    {
        Opened = false;
        box.sprite = TerrainArt.Chest(false);
        glow.enabled = true;
    }
}
