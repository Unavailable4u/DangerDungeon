using System;
using System.Collections.Generic;
using UnityEngine;

// Shared colours, the sprite cache and helpers for putting painted sprites into the world.
public static class Palette
{
    public static readonly Color Ink = Painter.Hex(0x0B0B14);        // silhouettes
    public static readonly Color InkFront = Painter.Hex(0x171A2B);   // the nearer arm and leg
    public static readonly Color Rock = Painter.Hex(0x0E0D18);
    public static readonly Color RockLight = Painter.Hex(0x1B1A2C);
    public static readonly Color Gold = Painter.Hex(0xE0B45A);
    public static readonly Color GoldDark = Painter.Hex(0x7A5522);
    public static readonly Color Scarf = Painter.Hex(0xE0283F);
    public static readonly Color ScarfSpent = Painter.Hex(0x56688F); // blink used up
    public static readonly Color Moonlight = Painter.Hex(0xA9D8FF);
    public static readonly Color Spark = Painter.Hex(0x8CF2FF);
    public static readonly Color Danger = Painter.Hex(0xFF3B47);
}

// Draw order. Sprites that overlap must not share a number.
public static class Layer
{
    public const int Backdrop = -100;
    public const int Gate = -20;
    public const int Decoration = -10;
    public const int Ground = 0;        // fill, then surface, then rim
    public const int Spikes = 3;
    public const int Warning = 5;
    public const int Chest = 6;
    public const int Monster = 8;       // the orc's pieces run from 2 to 23 around this
    public const int Shield = 25;
    public const int Scarf = 29;
    public const int Player = 30;
    public const int Effect = 34;
    public const int Foreground = 50;
}

public static class Art
{
    static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();

    // Domain reload is off, so the cache is emptied by hand
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ClearStatics() => sprites.Clear();

    public static Sprite Get(string key, Func<Sprite> paint)
    {
        if (!sprites.TryGetValue(key, out var sprite) || sprite == null) sprites[key] = sprite = paint();
        return sprite;
    }

    // A square sprite exactly 1 x 1 units, so an object's scale is its size
    public static Sprite Unit(string key, Action<Painter> paint, int pixels = 128) => Get(key, () =>
    {
        var p = new Painter(0f, 0f, 1f, 1f, pixels);
        paint(p);
        return p.ToSprite(0.5f, 0.5f);
    });

    public static SpriteRenderer Add(Transform parent, string name, Sprite sprite, Vector2 position, int order)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = position;
        var renderer = go.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingOrder = order;
        return renderer;
    }

    public static SpriteRenderer Tiled(Transform parent, string name, Sprite sprite, Vector2 position,
                                       Vector2 size, int order)
    {
        var renderer = Add(parent, name, sprite, position, order);
        renderer.drawMode = SpriteDrawMode.Tiled;
        renderer.size = size;
        return renderer;
    }

    public static SpriteRenderer Scaled(Transform parent, string name, Sprite sprite, Vector2 position,
                                        Vector2 size, Color color, int order)
    {
        var renderer = Add(parent, name, sprite, position, order);
        renderer.transform.localScale = new Vector3(size.x, size.y, 1f);
        renderer.color = color;
        return renderer;
    }

    // A child of a stretched grey box that works in plain world units again
    public static Transform Unstretched(Transform box)
    {
        var go = new GameObject("Art");
        go.transform.SetParent(box, false);
        var scale = box.localScale;
        go.transform.localScale = new Vector3(1f / scale.x, 1f / scale.y, 1f);
        return go.transform;
    }

    public static Color Fade(Color color, float alpha) => new Color(color.r, color.g, color.b, alpha);
}
