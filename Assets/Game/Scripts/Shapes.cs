using UnityEngine;

// Plain rectangles. They give levels and attacks their exact size; the art in Art/ is painted over
// them or replaces their picture.
public static class Shapes
{
    static Sprite square;

    static Sprite Square
    {
        get
        {
            if (square == null)
            {
                var texture = Texture2D.whiteTexture;
                square = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height),
                                       new Vector2(0.5f, 0.5f), texture.width);
            }
            return square;
        }
    }

    public static SpriteRenderer Rectangle(string name, Transform parent, Vector2 position,
                                           Vector2 size, Color color, int order = 0)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = position;
        go.transform.localScale = new Vector3(size.x, size.y, 1f);

        var renderer = go.AddComponent<SpriteRenderer>();
        renderer.sprite = Square;
        renderer.color = color;
        renderer.sortingOrder = order;
        return renderer;
    }
}
