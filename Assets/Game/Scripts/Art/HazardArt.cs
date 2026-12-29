using UnityEngine;

// Attacks and warnings. Each is exactly 1 x 1 unit, so the game's rectangles keep their size and
// therefore their hit boxes: only the picture inside them changes. All white, tinted by the caller.
public static class HazardArt
{
    static Vector2 V(float x, float y) => new Vector2(x, y);
    static Color White(float a) => new Color(1f, 1f, 1f, a);

    // A warning painted along the floor or across the air
    public static Sprite Band => Art.Unit("band", p => p.Each((x, y) =>
    {
        float d = Mathf.Abs(y - 0.5f) * 2f;
        float stripes = Mathf.Repeat(x * 24f + y * 2f, 1f) < 0.55f ? 1f : 0.7f;
        return White(Mathf.Clamp01((1f - d * d) * 1.25f) * stripes);
    }), 96);

    // The Dungeon Master's sweeping blade
    public static Sprite Blade => Art.Unit("blade", p =>
    {
        p.Each((x, y) => White(Mathf.Pow(Mathf.Clamp01(1f - Mathf.Abs(y - 0.5f) * 2f), 1.6f) * 0.85f));
        for (int i = 0; i < 14; i++)
        {
            float y = 0.12f + Painter.Hash(i, 1) * 0.76f, x = Painter.Hash(i, 2) * 0.7f;
            p.Limb(V(x, y), V(x + 0.15f + Painter.Hash(i, 3) * 0.3f, y), 0.001f, 0.018f, White(0.9f));
        }
        p.Box(0f, 0.45f, 1f, 0.55f, Color.white);
    });

    // A pillar of lightning
    public static Sprite Bolt => Art.Unit("bolt", p =>
    {
        p.Each((x, y) => White(Mathf.Pow(Mathf.Clamp01(1f - Mathf.Abs(x - 0.5f) * 2f), 2f) * 0.6f));
        for (int strand = 0; strand < 3; strand++)
        {
            var from = V(0.5f, 1f);
            for (int i = 1; i <= 9; i++)
            {
                var to = V(0.5f + (Painter.Hash(strand * 20 + i, 7) - 0.5f) * (0.35f + strand * 0.3f), 1f - i / 9f);
                p.Limb(from, to, strand == 0 ? 0.055f : 0.016f, strand == 0 ? 0.055f : 0.016f, Color.white);
                from = to;
            }
        }
    }, 160);

    // The shockwave: a curling crest, running to the right
    public static Sprite Wave => Art.Unit("wave", p =>
    {
        p.Glow(V(0.5f, 0.3f), 0.55f, White(0.6f));
        p.Curve(V(0f, 0.04f), V(0.85f, 0.1f), V(0.66f, 0.98f), 0.02f, 0.01f, White(0.7f));
        p.Poly(White(0.9f), V(0.02f, 0f), V(0.45f, 0.18f), V(0.68f, 0.55f), V(0.64f, 1f), V(0.95f, 0.62f),
               V(1f, 0.28f), V(0.88f, 0f));
        p.Curve(V(0.66f, 0.96f), V(1.02f, 0.55f), V(0.9f, 0.04f), 0.015f, 0.07f, Color.white);
    });

    public static Sprite Fire => Art.Unit("fire", p =>
    {
        p.Glow(V(0.5f, 0.15f), 0.5f, 0.55f, White(0.7f));
        for (int i = 0; i < 9; i++)
        {
            float x = 0.1f + i * 0.1f, h = 0.45f + Painter.Hash(i, 11) * 0.52f;
            p.Curve(V(x, 0.04f), V(x + (Painter.Hash(i, 12) - 0.5f) * 0.4f, h * 0.6f),
                    V(x + (Painter.Hash(i, 13) - 0.5f) * 0.2f, h), 0.075f, 0.004f, White(0.95f));
        }
    });

    // Jaws of a snare closing
    public static Sprite Snare => Art.Unit("snare", p =>
    {
        var c = V(0.5f, 0.5f);
        p.Glow(c, 0.5f, White(0.35f), 1f);
        p.Ring(c, 0.4f, 0.04f, Color.white);
        p.Ring(c, 0.27f, 0.014f, White(0.8f));
        for (int i = 0; i < 12; i++)
        {
            float a = i / 12f * Mathf.PI * 2f;
            var dir = V(Mathf.Cos(a), Mathf.Sin(a));
            var side = V(-dir.y, dir.x) * 0.055f;
            p.Poly(Color.white, c + dir * 0.4f + side, c + dir * 0.2f, c + dir * 0.4f - side);
        }
    });

    // The guard: a curved rune barrier bulging to the right
    public static Sprite Shield => Art.Unit("shield", p =>
    {
        p.Glow(V(0.45f, 0.5f), 0.5f, White(0.4f), 1f);
        p.Curve(V(0.2f, 0.03f), V(1.05f, 0.5f), V(0.2f, 0.97f), 0.04f, 0.04f, Color.white);
        p.Curve(V(0.12f, 0.12f), V(0.72f, 0.5f), V(0.12f, 0.88f), 0.014f, 0.014f, White(0.7f));
        for (int i = 0; i < 5; i++)
        {
            float t = 0.14f + i * 0.18f, x = 0.2f + 1.3f * t * (1f - t);
            p.Poly(White(0.95f), V(x - 0.07f, t), V(x, t + 0.05f), V(x + 0.07f, t), V(x, t - 0.05f));
        }
    });

    // The crescent left by a sword swing
    public static Sprite Slash => Art.Unit("slash", p =>
    {
        p.Each((x, y) =>
        {
            float outer = Mathf.Sqrt((x - 0.3f) * (x - 0.3f) + (y - 0.5f) * (y - 0.5f));
            float inner = Mathf.Sqrt((x - 0.06f) * (x - 0.06f) + (y - 0.54f) * (y - 0.54f));
            float edge = Mathf.Clamp01((0.68f - outer) * 60f), hole = Mathf.Clamp01((inner - 0.66f) * 9f);
            float fade = Mathf.Clamp01((x - 0.22f) * 2.4f);
            return White(edge * hole * fade);
        });
    }, 160);

    // Speed lines behind a flying kick
    public static Sprite Streak => Art.Unit("streak", p =>
    {
        p.Glow(V(0.75f, 0.5f), 0.25f, White(0.8f));
        for (int i = 0; i < 5; i++)
        {
            float y = 0.18f + i * 0.16f, start = Mathf.Abs(i - 2) * 0.12f;
            p.Limb(V(start, y), V(0.95f - Mathf.Abs(i - 2) * 0.14f, y), 0.002f, 0.04f - Mathf.Abs(i - 2) * 0.008f,
                   White(0.95f));
        }
    });

    // The ground split open by the axe
    public static Sprite Crack => Art.Unit("crack", p =>
    {
        p.Glow(V(0.5f, 0.85f), 0.45f, 0.2f, White(0.55f));
        for (int i = 0; i < 9; i++)
        {
            var from = V(0.5f, 0.86f);
            float way = (i - 4) / 4f;
            for (int k = 1; k <= 3; k++)
            {
                var to = V(0.5f + way * k * 0.16f + (Painter.Hash(i, k) - 0.5f) * 0.08f,
                           0.86f - k * 0.2f * (1f - Mathf.Abs(way) * 0.7f));
                p.Limb(from, to, 0.026f - k * 0.006f, 0.022f - k * 0.006f, Color.white);
                from = to;
            }
        }
    });
}
