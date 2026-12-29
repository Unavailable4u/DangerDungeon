using UnityEngine;

// Paints over the grey boxes of the level. Colliders are never touched: the art is a child of the
// box it covers, so it moves, hides and is destroyed together with it.
public static class TerrainArt
{
    static Vector2 V(float x, float y) => new Vector2(x, y);
    static readonly Color Line = Painter.Hex(0x26243C);

    // The colour of the light on edges, one for each world
    public static Color RimAt(float x) =>
        Painter.Hex(x < -60f || x > 270f ? 0xFF5C78 : x < 88f ? 0x72E8D4 : x < 147f ? 0xFF9E5E : 0x9E90FF);

    public static void Dress(GameObject box, string name, float left, float right, float bottom, float top)
    {
        box.GetComponent<SpriteRenderer>().enabled = false;
        var art = Art.Unstretched(box.transform);
        float w = right - left, h = top - bottom, x = (left + right) * 0.5f;
        var rim = RimAt(x);
        string kind = name.ToLowerInvariant();

        if (kind.Contains("wall")) Wall(art, w, h, rim);
        else if (kind.Contains("beam")) Beam(art, w, h, rim);
        else if (kind.Contains("ceiling") || kind.Contains("roof")) Ceiling(art, w, h, rim);
        else if (kind == "false floor") Ground(art, w, h, rim, left, Scatter.Nothing);
        else if (h >= 1.4f) Ground(art, w, h, rim, left, top > -1f ? Scatter.Keepsakes : Scatter.Bones);
        else Platform(art, w, h, rim, Mathf.RoundToInt(left * 10f), true);

        // Darkness gathers in a pit, so it reads as a drop
        if (kind == "pit bottom" && top < 0f)
            Art.Scaled(art, "Pit shadow", Depth, V(0f, h * 0.5f - top * 0.5f), V(w, -top),
                       new Color(0.01f, 0.01f, 0.04f, 0.82f), Layer.Decoration + 6);
    }

    // Solid at the bottom, clear at the top
    static Sprite Depth => Art.Unit("depth", p => p.Each((x, y) =>
        new Color(1f, 1f, 1f, Mathf.Pow(1f - y, 1.3f))), 64);

    // ---- Ground ----

    public enum Scatter { Nothing, Keepsakes, Bones }

    public static void Ground(Transform art, float w, float h, Color rim, float left, Scatter scatter)
    {
        float top = h * 0.5f;
        Art.Tiled(art, "Rock", RockFill, Vector2.zero, new Vector2(w, h), Layer.Ground - 2);
        // Deeper is darker
        if (h > 1.4f)
            Art.Scaled(art, "Deep", Depth, new Vector2(0f, -0.3f), new Vector2(w, h - 0.6f),
                       new Color(0.012f, 0.012f, 0.035f, 0.9f), Layer.Ground - 1);
        Art.Tiled(art, "Surface", Surface, new Vector2(0f, top - 0.1f), new Vector2(w, 1f), Layer.Ground + 1);
        var edge = Art.Tiled(art, "Surface light", SurfaceLight, new Vector2(0f, top - 0.1f), new Vector2(w, 1f),
                             Layer.Ground + 2);
        edge.color = rim;
        float depth = Mathf.Min(1.9f, h);
        for (int side = -1; side <= 1; side += 2)
        {
            var face = Art.Scaled(art, "Face", SideLight, new Vector2(side * (w * 0.5f - 0.1f), top - depth * 0.5f),
                                  new Vector2(0.2f, depth), Art.Fade(rim, 0.55f), Layer.Ground + 2);
            face.flipX = side < 0;
        }
        if (scatter == Scatter.Keepsakes) Decorate(art, w, top, left);
        else if (scatter == Scatter.Bones) Bones(art, w, top, left);
    }

    static Sprite RockFill => Art.Get("rock fill", () =>
    {
        var p = new Painter(0f, 0f, 4f, 4f, 64f);
        p.Wrap = 4f;
        p.Box(-1f, -1f, 5f, 5f, Palette.Rock);
        // Courses of rough, uneven stone. None crosses the top or bottom edge, so it tiles.
        for (int row = 0; row < 5; row++)
        {
            float low = row * 0.8f + 0.045f, high = row * 0.8f + 0.755f;
            float x = Painter.Hash(row, 71);
            float end = x + 4f;
            for (int i = 0; x < end - 0.3f; i++)
            {
                float w = 0.55f + Painter.Hash(row * 9 + i, 2) * 0.85f;
                if (end - x - w < 0.45f) w = end - x;
                float a = x + 0.035f, b = x + w - 0.035f;
                float dent = 0.04f + Painter.Hash(i, row + 30) * 0.12f;
                var colour = Painter.Hex(Painter.Hash(row, i + 4) > 0.65f ? 0x161527 : 0x121122);
                p.Poly(colour, V(a, low + dent), V(a + dent, low), V(b - 0.09f, low + 0.01f), V(b, low + 0.14f),
                       V(b - 0.02f, high - dent), V(b - dent, high), V(a + 0.13f, high - 0.015f), V(a, high - 0.17f));
                p.Limb(V(a + 0.15f, high - 0.035f), V(b - dent - 0.04f, high - 0.025f), 0.012f, 0.005f, Line);
                if (Painter.Hash(i, row + 50) > 0.7f)
                    p.Limb(V(a + w * 0.4f, high - 0.04f), V(a + w * 0.55f, low + 0.3f), 0.014f, 0.003f, Palette.Ink);
                x += w;
            }
        }
        p.Atop = true;
        p.Grain(0.22f, 0.11f, 3);
        return p.ToSprite(2f, 2f, true);
    });

    // The top of the ground: solid up to the surface, with grass and pebbles standing on it
    static Sprite Surface => Art.Get("surface", () =>
    {
        var p = new Painter(0f, -0.5f, 8f, 0.5f, 64f);
        p.Wrap = 8f;
        var soil = Palette.Ink;
        p.Box(-1f, -0.34f, 9f, 0f, soil);
        for (int i = 0; i < 40; i++)
        {
            float x = i * 0.2f + Painter.Hash(i, 1) * 0.1f;
            p.Circle(V(x, -0.32f - Painter.Hash(i, 2) * 0.08f), 0.06f + Painter.Hash(i, 3) * 0.08f, soil);
        }
        for (int i = 0; i < 26; i++)
        {
            float x = i * 8f / 26f + Painter.Hash(i, 4) * 0.2f;
            int blades = 1 + (int)(Painter.Hash(i, 5) * 4f);
            for (int k = 0; k < blades; k++)
            {
                float lean = (k - blades * 0.5f) * 0.09f + 0.03f;
                float tall = 0.08f + Painter.Hash(i, 6 + k) * 0.22f;
                p.Curve(V(x + k * 0.03f, -0.03f), V(x + k * 0.03f, tall * 0.7f), V(x + lean * 2f, tall), 0.026f, 0.002f, soil);
            }
            if (i % 3 == 0) p.Ellipse(V(x + 0.17f, 0f), 0.09f, 0.05f, soil);
        }
        return p.ToSprite(4f, 0f, true);
    });

    static Sprite SurfaceLight => Art.Get("surface light", () =>
    {
        var p = new Painter(0f, -0.5f, 8f, 0.5f, 64f);
        p.Wrap = 8f;
        p.Each((x, y) =>
        {
            if (y > 0f) return Color.clear;
            float ragged = y + (Painter.Noise(x * 6f, 0f, 5) - 0.5f) * 0.02f;
            float a = ragged > -0.05f ? 0.95f : 0.3f * Mathf.Clamp01(1f + ragged / 0.26f);
            return new Color(1f, 1f, 1f, a);
        });
        for (int i = 0; i < 60; i++)
        {
            float x = Painter.Hash(i, 8) * 8f;
            p.Circle(V(x, -0.08f - Painter.Hash(i, 9) * 0.14f), 0.012f + Painter.Hash(i, 10) * 0.018f,
                     new Color(1f, 1f, 1f, 0.45f));
        }
        return p.ToSprite(4f, 0f, true);
    });

    static Sprite SideLight => Art.Unit("side light", p => p.Each((x, y) =>
        new Color(1f, 1f, 1f, Mathf.Clamp01((x - 0.55f) * 2.2f) * y * y)), 64);

    // Things lying about. They sit behind everything and are small, so none looks like a hazard.
    static void Decorate(Transform art, float w, float top, float left)
    {
        for (float at = 1.4f; at < w - 1f; at += 2.6f)
        {
            int seed = Mathf.RoundToInt((left + at) * 3f);
            float x = -w * 0.5f + at + Painter.Hash(seed, 1) * 1.2f - 0.6f;
            int kind = (int)(Painter.Hash(seed, 2) * 7f);
            if (kind > 4) continue;
            var piece = Art.Add(art, "Decoration", Decoration(kind), V(x, top - 0.02f), Layer.Decoration);
            piece.flipX = Painter.Hash(seed, 3) > 0.5f;
        }
    }

    static void Bones(Transform art, float w, float top, float left)
    {
        for (float at = 0.8f; at < w - 0.5f; at += 2.3f)
        {
            int seed = Mathf.RoundToInt((left + at) * 5f);
            Art.Add(art, "Bones", Decoration(2), V(-w * 0.5f + at + Painter.Hash(seed, 1), top - 0.05f), Layer.Ground + 2);
        }
    }

    static Sprite Decoration(int kind) => Art.Get("decoration" + kind, () =>
    {
        var p = new Painter(-0.8f, -0.05f, 0.8f, 1.2f, 64f);
        var dark = Painter.Hex(0x131527);
        switch (kind)
        {
            case 0:     // tall grass
                for (int i = 0; i < 13; i++)
                {
                    float x = (i - 6) * 0.055f, h = 0.25f + Painter.Hash(i, 2) * 0.45f;
                    p.Curve(V(x * 0.4f, 0f), V(x, h), V(x * 1.9f, h * 0.85f), 0.028f, 0.002f, dark);
                }
                break;
            case 1:     // rocks
                p.Poly(dark, V(-0.55f, 0f), V(-0.4f, 0.3f), V(-0.12f, 0.38f), V(0.1f, 0.14f), V(0.2f, 0f));
                p.Poly(dark, V(0f, 0f), V(0.14f, 0.2f), V(0.38f, 0.24f), V(0.52f, 0f));
                break;
            case 2:     // a skull among bones
                var bone = Painter.Hex(0x565A74);
                p.Circle(V(0f, 0.15f), 0.13f, bone);
                p.Box(-0.07f, 0f, 0.08f, 0.1f, bone, 0.02f);
                p.Circle(V(-0.045f, 0.15f), 0.033f, Palette.Ink);
                p.Circle(V(0.065f, 0.15f), 0.033f, Palette.Ink);
                p.Limb(V(-0.45f, 0.04f), V(-0.17f, 0.12f), 0.025f, 0.025f, bone);
                p.Limb(V(0.18f, 0.03f), V(0.46f, 0.07f), 0.025f, 0.025f, bone);
                break;
            case 3:     // a sword left behind
                p.Limb(V(0.02f, 0f), V(0.2f, 0.72f), 0.02f, 0.035f, Painter.Hex(0x333A58));
                p.Limb(V(0.06f, 0.7f), V(0.34f, 0.63f), 0.028f, 0.028f, dark);
                p.Limb(V(0.2f, 0.72f), V(0.27f, 1f), 0.033f, 0.033f, dark);
                p.Circle(V(0.28f, 1.03f), 0.047f, Palette.GoldDark);
                p.Curve(V(0.25f, 0.9f), V(0.06f, 0.82f), V(0.02f, 0.55f), 0.03f, 0.004f, Painter.Hex(0x5A1626));
                break;
            default:    // glowing mushrooms
                for (int i = 0; i < 3; i++)
                {
                    float x = -0.25f + i * 0.24f, h = 0.12f + Painter.Hash(i, 7) * 0.2f;
                    p.Limb(V(x, 0f), V(x + 0.02f, h), 0.025f, 0.018f, dark);
                    p.Glow(V(x + 0.02f, h), 0.24f, Art.Fade(Palette.Spark, 0.4f));
                    p.Ellipse(V(x + 0.02f, h + 0.02f), 0.085f, 0.048f, Painter.Hex(0x6FD9D0));
                }
                break;
        }
        return p.ToSprite(0f, 0f);
    });

    // ---- Blocks above the ground ----

    public static void Platform(Transform art, float w, float h, Color rim, int seed, bool hanging)
    {
        string key = w.ToString("0.0") + "x" + h.ToString("0.0") + (hanging ? "h" : "") + (seed % 3);
        var body = Art.Get("slab" + key, () =>
        {
            var p = new Painter(-w * 0.5f - 0.15f, -h * 0.5f - 0.85f, w * 0.5f + 0.15f, h * 0.5f + 0.35f, 64f);
            float top = h * 0.5f, under = -h * 0.5f;
            if (hanging)
            {
                const int teeth = 9;
                var shape = new Vector2[teeth + 2];
                shape[0] = V(-w * 0.5f + 0.02f, under + 0.1f);
                for (int i = 0; i < teeth; i++)
                {
                    float t = (i + 0.5f) / teeth;
                    float deep = (0.08f + 0.36f * Mathf.Sin(t * Mathf.PI)) * (i % 2 == 0 ? 1f : 0.45f)
                                 * (0.7f + Painter.Hash(seed, i) * 0.5f);
                    shape[i + 1] = V(-w * 0.5f + w * t, under - deep);
                }
                shape[teeth + 1] = V(w * 0.5f - 0.02f, under + 0.1f);
                p.Poly(Palette.Ink, shape);
                for (int i = 0; i < 4; i++)
                {
                    var from = V(-w * 0.4f + Painter.Hash(seed, 20 + i) * w * 0.8f, under);
                    var to = from + V(Painter.Hash(seed, 30 + i) * 0.3f - 0.15f, -0.35f - Painter.Hash(seed, 40 + i) * 0.35f);
                    p.Curve(from, from + V(0.14f, -0.25f), to, 0.018f, 0.004f, Palette.Ink);
                }
            }
            p.Box(-w * 0.5f, under, w * 0.5f, top, Palette.RockLight, 0.05f);
            p.Atop = true;
            for (float x = -w * 0.5f + 0.5f; x < w * 0.5f - 0.2f; x += 0.75f)
                p.Limb(V(x, top), V(x + Painter.Hash(seed, (int)(x * 10f)) * 0.2f - 0.1f, under), 0.016f, 0.01f, Palette.Ink);
            p.Grain(0.2f, 0.1f, seed);
            p.Atop = false;
            for (float x = -w * 0.5f + 0.15f; x < w * 0.5f - 0.1f; x += 0.42f)
                for (int k = 0; k < 3; k++)
                    p.Curve(V(x, top - 0.02f), V(x + (k - 1) * 0.04f, top + 0.09f),
                            V(x + (k - 1) * 0.11f, top + 0.06f + Painter.Hash(seed, (int)(x * 20f) + k) * 0.13f),
                            0.022f, 0.002f, Palette.Ink);
            return p.ToSprite();
        });
        Art.Add(art, "Slab", body, Vector2.zero, Layer.Ground);
        Edges(art, w, h, rim, true, true);
    }

    // Light along the top (and underside) of a block, so its true shape is easy to read
    static void Edges(Transform art, float w, float h, Color rim, bool top, bool under)
    {
        if (top)
            Art.Scaled(art, "Top light", TopLight, V(0f, h * 0.5f - 0.11f), V(w - 0.04f, 0.22f), rim, Layer.Ground + 2);
        if (under)
        {
            var low = Art.Scaled(art, "Under light", TopLight, V(0f, -h * 0.5f + 0.08f), V(w - 0.08f, 0.16f),
                                 Art.Fade(rim, 0.55f), Layer.Ground + 2);
            low.flipY = true;
        }
    }

    static Sprite TopLight => Art.Unit("top light", p => p.Each((x, y) =>
    {
        float ends = Mathf.Clamp01(Mathf.Min(x, 1f - x) * 60f);
        return new Color(1f, 1f, 1f, ends * (y > 0.76f ? 0.95f : 0.3f * y * y));
    }), 64);

    static Sprite Chain => Art.Get("chain", () =>
    {
        var p = new Painter(-0.15f, 0f, 0.15f, 0.56f, 64f);
        var iron = Painter.Hex(0x171A2E);
        p.Ring(V(0f, 0.14f), 0.085f, 0.04f, iron);
        p.Box(-0.022f, 0.19f, 0.022f, 0.37f, iron, 0.02f);
        p.Ring(V(0f, 0.42f), 0.085f, 0.04f, iron);
        p.Box(-0.022f, 0.47f, 0.022f, 0.56f, iron);
        p.Box(-0.022f, 0f, 0.022f, 0.09f, iron);
        p.Rim(Art.Fade(Palette.Moonlight, 0.5f), -1f, 0f, 0.016f);
        return p.ToSprite(0f, 0.28f, true);
    });

    static void Chains(Transform art, float w, float top)
    {
        for (int side = -1; side <= 1; side += 2)
            Art.Tiled(art, "Chain", Chain, V(side * w * 0.36f, top + 4.48f), V(0.3f, 8.96f), Layer.Decoration - 2);
    }

    static void Beam(Transform art, float w, float h, Color rim)
    {
        var sprite = Art.Get("beam" + w.ToString("0.0") + "x" + h.ToString("0.0"), () =>
        {
            var p = new Painter(-w * 0.5f - 0.15f, -h * 0.5f - 0.05f, w * 0.5f + 0.15f, h * 0.5f + 0.15f, 72f);
            float x = w * 0.5f, y = h * 0.5f;
            p.Box(-x, -y, x, y, Painter.Hex(0x24121A), 0.06f);
            p.Atop = true;
            for (int i = 1; i < 4; i++)
                p.Limb(V(-x, -y + h * i / 4f), V(x, -y + h * i / 4f), 0.022f, 0.022f, Painter.Hex(0x0F070C));
            for (int i = 0; i < 46; i++)
            {
                var from = V(-x + Painter.Hash(i, 1) * w, -y + Painter.Hash(i, 2) * h);
                p.Limb(from, from + V(0.2f + Painter.Hash(i, 3) * 0.5f, Painter.Hash(i, 4) * 0.04f - 0.02f),
                       0.008f, 0.003f, Painter.Hex(Painter.Hash(i, 5) > 0.5f ? 0x3B1F28 : 0x12080D));
            }
            p.Grain(0.16f, 0.07f, 8);
            p.Atop = false;
            for (int side = -1; side <= 1; side += 2)
            {
                float band = side * (x - 0.34f);
                p.Box(band - 0.14f, -y, band + 0.14f, y, Painter.Hex(0x171A2E), 0.02f);
                p.Limb(V(band - 0.1f, -y + 0.04f), V(band - 0.1f, y - 0.04f), 0.012f, 0.012f, Painter.Hex(0x49527A));
                for (int i = 0; i < 3; i++)
                    p.Circle(V(band + 0.02f, -y + h * (0.2f + i * 0.3f)), 0.038f, Painter.Hex(0x6C77A8));
                p.Circle(V(band, y), 0.09f, Painter.Hex(0x171A2E));
            }
            // A carved eye: someone is watching
            p.Glow(Vector2.zero, 0.38f, 0.22f, Art.Fade(Palette.Danger, 0.35f));
            p.Curve(V(-0.3f, 0f), V(0f, 0.24f), V(0.3f, 0f), 0.022f, 0.022f, Palette.GoldDark);
            p.Curve(V(-0.3f, 0f), V(0f, -0.24f), V(0.3f, 0f), 0.022f, 0.022f, Palette.GoldDark);
            p.Ellipse(Vector2.zero, 0.04f, 0.1f, Palette.Gold);
            return p.ToSprite();
        });
        Art.Add(art, "Beam", sprite, Vector2.zero, Layer.Ground);
        Edges(art, w, h, rim, true, true);
        Chains(art, w, h * 0.5f);
    }

    static void Ceiling(Transform art, float w, float h, Color rim)
    {
        Art.Tiled(art, "Rock", RockFill, Vector2.zero, V(w, h), Layer.Ground);
        Edges(art, w, h, rim, false, true);
        Art.Scaled(art, "Top light", TopLight, V(0f, h * 0.5f - 0.08f), V(w, 0.16f), Art.Fade(rim, 0.4f),
                   Layer.Ground + 1);
        for (float x = -w * 0.5f + 0.7f; x < w * 0.5f; x += 3.4f)
            Art.Tiled(art, "Chain", Chain, V(x, h * 0.5f + 4.48f), V(0.3f, 8.96f), Layer.Decoration - 2);
    }

    static void Wall(Transform art, float w, float h, Color rim)
    {
        Art.Tiled(art, "Rock", RockFill, Vector2.zero, V(w, h), Layer.Ground);
        for (int side = -1; side <= 1; side += 2)
        {
            var face = Art.Scaled(art, "Face", SideLight, V(side * (w * 0.5f - 0.1f), 0f), V(0.2f, h * 1.8f),
                                  Art.Fade(rim, 0.5f), Layer.Ground + 1);
            face.flipX = side < 0;
        }
    }

    // The thin cracks that give a false floor away
    public static void Cracks(Transform art, float w, float h)
    {
        var sprite = Art.Get("cracks" + w.ToString("0.0") + "x" + h.ToString("0.0"), () =>
        {
            var p = new Painter(-w * 0.5f, -h * 0.5f, w * 0.5f, h * 0.5f, 64f);
            int count = Mathf.Max(2, Mathf.RoundToInt(w / 1.3f));
            for (int i = 0; i < count; i++)
            {
                var from = V(-w * 0.5f + w * (i + 0.5f) / count, h * 0.5f);
                for (int k = 0; k < 4; k++)
                {
                    var to = from + V((Painter.Hash(i, k) - 0.5f) * 0.45f, -h * 0.24f);
                    p.Limb(from + V(0.03f, 0f), to + V(0.03f, 0f), 0.016f, 0.008f, new Color(1f, 0.75f, 0.55f, 0.6f));
                    p.Limb(from, to, 0.036f - k * 0.006f, 0.03f - k * 0.006f, Color.black);
                    if (k == 1) p.Limb(to, to + V((Painter.Hash(i, 9) - 0.5f) * 0.7f, -0.05f), 0.018f, 0.004f, Color.black);
                    from = to;
                }
            }
            return p.ToSprite();
        });
        Art.Add(art, "Cracks", sprite, Vector2.zero, Layer.Ground + 3);
    }

    // ---- Traps ----

    static Sprite Blade(int kind) => Art.Get("blade" + kind, () =>
    {
        var p = new Painter(-0.3f, -0.03f, 0.3f, 0.62f, 96f);
        float lean = (kind - 1) * 0.045f, tall = kind == 1 ? 0.5f : 0.43f;
        p.Glow(V(lean, tall - 0.03f), 0.14f, Art.Fade(Palette.Danger, 0.7f));
        p.Poly(Painter.Hex(0x3D4466), V(-0.21f, 0f), V(-0.085f, 0.15f), V(lean, tall), V(0.095f, 0.14f), V(0.21f, 0f));
        p.Poly(Painter.Hex(0xA7B5E0), V(-0.21f, 0f), V(-0.085f, 0.15f), V(lean, tall), V(0f, 0.03f));
        p.Limb(V(-0.08f, 0.15f), V(lean, tall), 0.014f, 0.004f, Color.white);
        p.Poly(Painter.Hex(0xFF4556), V(Mathf.Lerp(-0.085f, lean, 0.62f), Mathf.Lerp(0.15f, tall, 0.62f)), V(lean, tall),
               V(Mathf.Lerp(0.095f, lean, 0.62f), Mathf.Lerp(0.14f, tall, 0.62f)));
        p.Box(-0.2f, -0.03f, 0.2f, 0.045f, Painter.Hex(0x171A2E), 0.02f);
        return p.ToSprite(0f, 0f);
    });

    public static SpriteRenderer Tooth(Transform parent, float x, float y, bool hanging)
    {
        int kind = Mathf.Abs(Mathf.RoundToInt(x * 2f)) % 3;
        var tooth = Art.Add(parent, "Tooth", Blade(kind), V(x, y), Layer.Spikes);
        tooth.flipY = hanging;
        return tooth;
    }

    // A red haze that marks the whole bed as deadly
    public static void Menace(Transform parent, float left, float right, float y, bool hanging)
    {
        var haze = Art.Scaled(parent, "Haze", TopLight, V((left + right) * 0.5f, y + (hanging ? -0.22f : 0.22f)),
                              V(right - left, 0.45f), Art.Fade(Palette.Danger, 0.4f), Layer.Spikes - 1);
        haze.flipY = !hanging;
    }

    // Slots in the floor: the tell of hidden blades
    public static void Slot(Transform parent, float x, float floor)
    {
        var sprite = Art.Get("slot", () =>
        {
            var p = new Painter(-0.25f, -0.14f, 0.25f, 0.06f, 96f);
            p.Ellipse(V(0f, -0.035f), 0.17f, 0.052f, Color.black);
            p.Limb(V(-0.17f, -0.008f), V(0.17f, -0.008f), 0.012f, 0.012f, Painter.Hex(0x9AA6D0));
            p.Poly(Painter.Hex(0xD6DEF5), V(-0.035f, -0.04f), V(0f, 0.02f), V(0.035f, -0.04f));
            return p.ToSprite(0f, 0f);
        });
        Art.Add(parent, "Slot", sprite, V(x, floor), Layer.Spikes);
    }

    // ---- Props ----

    public static Sprite Chest(bool open) => Art.Get(open ? "chest open" : "chest shut", () =>
    {
        var p = new Painter(-0.8f, -0.45f, 0.8f, 1.05f, 90f);
        var wood = Painter.Hex(0x4A2418);
        var shade = Painter.Hex(0x2B130E);
        if (open)
        {
            p.Poly(shade, V(-0.5f, 0.12f), V(-0.4f, 0.72f), V(0.56f, 0.82f), V(0.5f, 0.12f));
            p.Limb(V(-0.4f, 0.72f), V(0.56f, 0.82f), 0.055f, 0.055f, Palette.Gold);
            p.Glow(V(0f, 0.14f), 0.6f, 0.4f, Art.Fade(Palette.Gold, 0.7f));
            for (int i = 0; i < 16; i++)
                p.Circle(V(-0.34f + Painter.Hash(i, 1) * 0.68f, 0.08f + Painter.Hash(i, 2) * 0.1f), 0.055f,
                         i % 3 == 0 ? Painter.Hex(0xFFE9A0) : Palette.Gold);
        }
        else
        {
            p.Ellipse(V(0f, 0.12f), 0.5f, 0.3f, wood);
            p.Limb(V(-0.3f, 0.3f), V(0.2f, 0.37f), 0.02f, 0.008f, Painter.Hex(0x8A4A2C));
        }
        p.Box(-0.5f, -0.4f, 0.5f, 0.12f, wood, 0.05f);
        p.Limb(V(-0.48f, -0.14f), V(0.48f, -0.14f), 0.012f, 0.012f, shade);
        for (int side = -1; side <= 1; side++)
        {
            float x = side * 0.41f;
            if (side != 0) p.Box(x - 0.065f, -0.4f, x + 0.065f, open ? 0.14f : 0.36f, Palette.GoldDark, 0.03f);
            if (side != 0) p.Limb(V(x - 0.02f, -0.36f), V(x - 0.02f, open ? 0.1f : 0.32f), 0.014f, 0.014f, Palette.Gold);
        }
        p.Box(-0.52f, 0.07f, 0.52f, 0.16f, Palette.Gold, 0.03f);
        p.Box(-0.53f, -0.42f, 0.53f, -0.34f, Palette.GoldDark, 0.02f);
        if (!open)
        {
            p.Box(-0.12f, -0.14f, 0.12f, 0.16f, Palette.Gold, 0.05f);
            p.Circle(V(0f, 0.04f), 0.04f, shade);
            p.Limb(V(0f, 0.02f), V(0f, -0.07f), 0.018f, 0.025f, shade);
        }
        p.Rim(Art.Fade(Painter.Hex(0xFFE3A0), 0.8f), -0.5f, 0.85f, 0.025f);
        return p.ToSprite();
    });

    public static void Ferry(Transform box, float w, float h)
    {
        box.GetComponent<SpriteRenderer>().enabled = false;
        var art = Art.Unstretched(box);
        var sprite = Art.Get("ferry" + w.ToString("0.0"), () =>
        {
            var p = new Painter(-w * 0.5f - 0.3f, -h * 0.5f - 0.75f, w * 0.5f + 0.3f, h * 0.5f + 0.1f, 72f);
            float x = w * 0.5f, y = h * 0.5f;
            p.Glow(V(0f, -y - 0.12f), x + 0.2f, 0.55f, Art.Fade(Palette.Spark, 0.65f));
            p.Poly(Palette.Ink, V(-x + 0.1f, -y + 0.05f), V(x - 0.1f, -y + 0.05f), V(x * 0.55f, -y - 0.2f),
                   V(0f, -y - 0.42f), V(-x * 0.55f, -y - 0.2f));
            p.Box(-x, -y, x, y, Painter.Hex(0x1B2A40), 0.08f);
            p.Box(-x + 0.05f, y - 0.09f, x - 0.05f, y - 0.01f, Palette.Spark, 0.02f);
            for (int i = 0; i < 5; i++)
            {
                float at = -x + w * (i + 0.5f) / 5f;
                p.Glow(V(at, -0.05f), 0.16f, Art.Fade(Palette.Spark, 0.55f));
                p.Poly(Palette.Spark, V(at - 0.07f, -0.05f), V(at, 0.04f), V(at + 0.07f, -0.05f), V(at, -0.14f));
            }
            p.Circle(V(0f, -y - 0.42f), 0.07f, Color.white);
            return p.ToSprite();
        });
        Art.Add(art, "Ferry", sprite, Vector2.zero, Layer.Ground + 1);
    }

    // The way to the next segment: a stone arch holding a turning portal
    public static void Gate(Transform parent, float x)
    {
        var root = new GameObject("Gate").transform;
        root.SetParent(parent, false);
        root.localPosition = V(x, 0f);

        var oval = new GameObject("Portal").transform;
        oval.SetParent(root, false);
        oval.localPosition = V(0f, 1.75f);
        oval.localScale = new Vector3(2.35f, 3.7f, 1f);
        Art.Add(oval, "Glow", Fx.Dot, Vector2.zero, Layer.Gate).color = Painter.Hex(0x3D6BFF, 0.95f);
        var swirl = Art.Add(oval, "Swirl", Swirl, Vector2.zero, Layer.Gate + 1);
        swirl.gameObject.AddComponent<Spin>().Speed = -70f;
        var inner = Art.Add(oval, "Swirl inner", Swirl, Vector2.zero, Layer.Gate + 2);
        inner.transform.localScale = new Vector3(0.62f, 0.62f, 1f);
        inner.gameObject.AddComponent<Spin>().Speed = 110f;

        Art.Add(root, "Arch", Arch, Vector2.zero, Layer.Gate + 3);
    }

    static Sprite Swirl => Art.Unit("swirl", p =>
    {
        var c = V(0.5f, 0.5f);
        for (int i = 0; i < 7; i++)
        {
            float a = i / 7f * Mathf.PI * 2f;
            p.Curve(c + V(Mathf.Cos(a), Mathf.Sin(a)) * 0.06f, c + V(Mathf.Cos(a + 1f), Mathf.Sin(a + 1f)) * 0.34f,
                    c + V(Mathf.Cos(a + 2.2f), Mathf.Sin(a + 2.2f)) * 0.47f, 0.04f, 0.002f, Painter.Hex(0xA8F4FF, 0.85f));
        }
        p.Glow(c, 0.2f, Color.white);
    }, 192);

    static Sprite Arch => Art.Get("arch", () =>
    {
        var p = new Painter(-2.6f, -0.1f, 2.6f, 5.3f, 64f);
        for (int side = -1; side <= 1; side += 2)
        {
            p.Poly(Palette.RockLight, V(side * 1.0f, 0f), V(side * 1.62f, 0f), V(side * 1.5f, 3.55f), V(side * 1.08f, 3.55f));
            p.Box(side * 1.33f - 0.42f, 0f, side * 1.33f + 0.42f, 0.3f, Palette.Ink, 0.05f);
            p.Box(side * 1.3f - 0.33f, 3.4f, side * 1.3f + 0.33f, 3.65f, Palette.Ink, 0.05f);
            for (int i = 0; i < 6; i++)
            {
                var at = V(side * 1.3f, 0.7f + i * 0.45f);
                p.Glow(at, 0.2f, Art.Fade(Palette.Spark, 0.55f));
                p.Limb(at + V(-0.07f, -0.1f), at + V(0.06f * (i % 3 - 1), 0.11f), 0.016f, 0.016f, Palette.Spark);
                p.Limb(at, at + V(0.09f, 0.03f * (i % 2 * 2 - 1)), 0.014f, 0.01f, Palette.Spark);
            }
        }
        p.Box(-1.65f, 3.6f, 1.65f, 3.98f, Palette.RockLight, 0.04f);
        p.Curve(V(-2.4f, 4.75f), V(0f, 3.95f), V(2.4f, 4.75f), 0.13f, 0.13f, Palette.Ink);
        p.Curve(V(-2.25f, 4.52f), V(0f, 3.8f), V(2.25f, 4.52f), 0.1f, 0.1f, Palette.RockLight);
        p.Glow(V(0f, 4.15f), 0.55f, Art.Fade(Palette.Spark, 0.55f));
        p.Poly(Palette.Gold, V(-0.3f, 4.12f), V(0f, 4.55f), V(0.3f, 4.12f), V(0f, 3.72f));
        p.Ellipse(V(0f, 4.13f), 0.07f, 0.19f, Painter.Hex(0x0B2A55));
        p.Rim(Art.Fade(Painter.Hex(0x9FDCFF), 0.85f), -0.55f, 0.83f, 0.04f);
        return p.ToSprite(0f, 0f);
    });
}
