using UnityEngine;

// The Dungeon Master's hall: throne, mirror, braziers, and the small pictures the mirror shows.
public static class ThroneArt
{
    const float PPU = 72f;
    static Vector2 V(float x, float y) => new Vector2(x, y);

    public static SpriteRenderer Put(Transform room, string name, Sprite sprite, Vector2 at, int order) =>
        Art.Add(room, name, sprite, at, order);

    // Everything that never moves
    public static void Set(Transform room, Vector2 origin)
    {
        var floor = new GameObject("Hall floor").transform;
        floor.SetParent(room, false);
        floor.localPosition = origin + V(0f, -5f);
        TerrainArt.Ground(floor, 30f, 2f, TerrainArt.RimAt(origin.x), origin.x, TerrainArt.Scatter.Nothing);

        var dais = new GameObject("Dais").transform;
        dais.SetParent(room, false);
        dais.localPosition = origin + V(-6f, -3.6f);
        TerrainArt.Platform(dais, 5.4f, 0.8f, Palette.Gold, 7, false);

        Put(room, "Throne", Throne, origin + V(-6f, -3.2f), 1);

        Put(room, "Mirror glass", Glass, origin + V(3f, 0.2f), 1);
        Put(room, "Mirror sheen", Sheen, origin + V(3f, 0.2f), 5);
        Put(room, "Mirror frame", Frame, origin + V(3f, 0.2f), 6);

        foreach (float x in new[] { -10.15f, 9.85f })
        {
            var at = origin + V(x, -4f);
            var glow = Put(room, "Brazier light", Fx.Dot, at + V(0f, 1.7f), 0);
            glow.transform.localScale = new Vector3(4.2f, 4.2f, 1f);
            glow.color = new Color(1f, 0.35f, 0.18f, 0.38f);
            glow.gameObject.AddComponent<Flicker>().Amount = 0.14f;
            Put(room, "Flame", Flame, at + V(0f, 1.35f), 3).gameObject.AddComponent<Flicker>().Amount = 0.3f;
            Put(room, "Brazier", Brazier, at, 4);
        }
    }

    // Seen from the side, facing his mirror: a high back of bone and iron, tusks arching over him
    static Sprite Throne => Art.Get("throne", () =>
    {
        var p = new Painter(-3f, -0.1f, 2.6f, 6.6f, PPU);
        var stone = Painter.Hex(0x1B101C);
        var bone = Painter.Hex(0x8F846C);
        var iron = Painter.Hex(0x2C2A38);

        // Spears and banners standing behind it
        for (int i = 0; i < 3; i++)
        {
            float x = -2.45f + i * 0.42f, h = 4.9f + (i % 2) * 0.8f;
            p.Limb(V(x, 0f), V(x - 0.12f, h), 0.035f, 0.03f, stone);
            p.Poly(iron, V(x - 0.25f, h - 0.02f), V(x - 0.13f, h + 0.55f), V(x, h - 0.02f));
            p.Poly(Painter.Hex(0x4A0D1C), V(x - 0.1f, h - 0.15f), V(x - 0.62f, h - 0.3f), V(x - 0.45f, h - 0.8f),
                   V(x - 0.66f, h - 1.2f), V(x - 0.06f, h - 1.0f));
        }

        // The back
        p.Poly(stone, V(-2.15f, 0.8f), V(-2.05f, 4.5f), V(-1.75f, 4.3f), V(-1.62f, 5.35f), V(-1.3f, 4.75f),
               V(-1.02f, 5.05f), V(-0.82f, 4.2f), V(-0.72f, 0.8f));
        p.Poly(Painter.Hex(0x4C0E22), V(-1.3f, 1.2f), V(-1.28f, 4.1f), V(-0.86f, 3.85f), V(-0.8f, 1.2f));
        p.Limb(V(-1.3f, 1.2f), V(-1.28f, 4.1f), 0.05f, 0.05f, Palette.GoldDark);
        for (int i = 0; i < 4; i++)
        {
            float y = 1.5f + i * 0.78f;
            p.Curve(V(-2.05f, y), V(-2.55f, y + 0.05f), V(-2.68f, y + 0.55f), 0.11f, 0.006f, iron);
            p.Circle(V(-1.72f, y), 0.07f, Palette.GoldDark);
        }

        // Two great tusks
        p.Curve(V(-1.6f, 4.4f), V(-1.3f, 6.5f), V(0.35f, 5.75f), 0.23f, 0.01f, bone);
        p.Curve(V(-2.0f, 4.0f), V(-2.95f, 5.1f), V(-2.45f, 6.0f), 0.18f, 0.008f, Painter.Hex(0x6E6553));
        for (int i = 0; i < 4; i++)
            p.Limb(V(-1.62f + i * 0.16f, 4.8f + i * 0.33f), V(-1.28f + i * 0.2f, 4.68f + i * 0.32f), 0.03f, 0.03f, Palette.GoldDark);

        // Seat, plinth and the far armrest
        p.Box(-2.1f, 0f, 0.35f, 0.82f, stone, 0.06f);
        p.Box(-2.15f, 0.82f, 0.45f, 1.08f, iron, 0.06f);
        p.Limb(V(-2.1f, 1.06f), V(0.42f, 1.06f), 0.045f, 0.045f, Palette.Gold);
        p.Box(-1.0f, 1.85f, 0.3f, 2.05f, iron, 0.07f);
        p.Box(0.05f, 1.08f, 0.24f, 1.9f, stone);
        p.Curve(V(0.2f, 1.98f), V(0.65f, 2.0f), V(0.62f, 1.62f), 0.1f, 0.01f, bone);

        p.Rim(Art.Fade(Painter.Hex(0xFF7A9C), 0.8f), -0.6f, 0.75f, 0.04f);

        // Skulls of those who came before
        System.Action<float, float, float> skull = (x, y, s) =>
        {
            p.Circle(V(x, y), 0.17f * s, bone);
            p.Box(x - 0.09f * s, y - 0.24f * s, x + 0.11f * s, y - 0.06f * s, bone, 0.03f * s);
            p.Circle(V(x - 0.055f * s, y - 0.02f * s), 0.048f * s, stone);
            p.Circle(V(x + 0.085f * s, y - 0.02f * s), 0.048f * s, stone);
        };
        for (int i = 0; i < 6; i++) skull(-1.85f + i * 0.42f, 0.28f + (i % 2) * 0.12f, 0.85f);
        skull(-1.4f, 4.55f, 1.5f);
        p.Glow(V(-1.48f, 4.52f), 0.14f, Art.Fade(Palette.Danger, 0.9f));
        p.Glow(V(-1.27f, 4.52f), 0.14f, Art.Fade(Palette.Danger, 0.9f));
        return p.ToSprite(0f, 0f);
    });

    static Sprite Glass => Art.Get("mirror glass", () =>
    {
        var p = new Painter(-4.5f, -3f, 4.5f, 3f, 40f);
        p.Gradient(-3f, Painter.Hex(0x0A0620), 3f, Painter.Hex(0x1D1248));
        p.Atop = true;
        p.Glow(Vector2.zero, 4.6f, 3.2f, Art.Fade(Painter.Hex(0x4C4BB8), 0.45f), 1.5f);
        for (int i = 0; i < 16; i++)
        {
            var at = V(Painter.Hash(i, 1) * 9f - 4.5f, Painter.Hash(i, 2) * 6f - 3f);
            p.Curve(at, at + V(0.9f, 0.5f), at + V(1.9f, Painter.Hash(i, 3) - 0.5f), 0.02f, 0.09f,
                    Art.Fade(Painter.Hex(0x7F86E8), 0.1f));
        }
        return p.ToSprite();
    });

    // Two soft bands of reflected light
    static Sprite Sheen => Art.Get("mirror sheen", () =>
    {
        var p = new Painter(-4.5f, -3f, 4.5f, 3f, 24f);
        p.Each((x, y) =>
        {
            float d = x + y * 0.8f;
            float a = 0.09f * Mathf.Clamp01(1f - Mathf.Abs(d + 2.4f) / 0.8f)
                    + 0.06f * Mathf.Clamp01(1f - Mathf.Abs(d - 2.9f) / 0.45f);
            return new Color(0.8f, 0.9f, 1f, a);
        });
        return p.ToSprite();
    });

    // Gold, wrapped round the glass without covering it
    static Sprite Frame => Art.Get("mirror frame", () =>
    {
        var p = new Painter(-5.6f, -4.1f, 5.6f, 4.6f, 56f);
        const float x = 4.5f, y = 3f, t = 0.36f;
        p.Box(-x - t, y, x + t, y + t, Palette.GoldDark, 0.06f);
        p.Box(-x - t, -y - t, x + t, -y, Palette.GoldDark, 0.06f);
        p.Box(-x - t, -y, -x, y, Palette.GoldDark);
        p.Box(x, -y, x + t, y, Palette.GoldDark);
        for (int side = -1; side <= 1; side += 2)
        {
            p.Limb(V(-x - 0.07f, side * (y + 0.07f)), V(x + 0.07f, side * (y + 0.07f)), 0.04f, 0.04f, Palette.Gold);
            p.Limb(V(side * (x + 0.07f), -y - 0.07f), V(side * (x + 0.07f), y + 0.07f), 0.04f, 0.04f, Palette.Gold);
            for (int i = -4; i <= 4; i++) p.Circle(V(i * 1.05f, side * (y + 0.23f)), 0.075f, Palette.Gold);
            for (int i = -2; i <= 2; i++) p.Circle(V(side * (x + 0.23f), i * 1.05f), 0.075f, Palette.Gold);
        }
        // Curling corners
        for (int sx = -1; sx <= 1; sx += 2)
        {
            for (int sy = -1; sy <= 1; sy += 2)
            {
                var c = V(sx * (x + 0.22f), sy * (y + 0.22f));
                p.Circle(c, 0.34f, Palette.Gold);
                p.Circle(c, 0.16f, Painter.Hex(0x5E0F25));
                p.Curve(c, c + V(sx * 0.85f, sy * 0.1f), c + V(sx * 0.62f, sy * 0.68f), 0.13f, 0.012f, Palette.Gold);
                p.Curve(c, c + V(sx * 0.1f, sy * 0.8f), c + V(sx * -0.45f, sy * 0.62f), 0.11f, 0.012f, Palette.Gold);
            }
        }
        // A horned crest watching from the top
        var top = V(0f, y + 0.62f);
        p.Curve(top, top + V(-1.3f, -0.1f), top + V(-1.35f, 0.75f), 0.16f, 0.01f, Palette.Gold);
        p.Curve(top, top + V(1.3f, -0.1f), top + V(1.35f, 0.75f), 0.16f, 0.01f, Palette.Gold);
        p.Ellipse(top, 0.52f, 0.46f, Palette.Gold);
        p.Glow(top, 0.55f, Art.Fade(Palette.Danger, 0.6f));
        p.Ellipse(top, 0.3f, 0.15f, Painter.Hex(0x3A0715));
        p.Ellipse(top, 0.05f, 0.14f, Painter.Hex(0xFF6A72));
        p.Rim(Art.Fade(Painter.Hex(0xFFF0C0), 0.85f), -0.55f, 0.83f, 0.04f);
        return p.ToSprite();
    });

    static Sprite Brazier => Art.Get("brazier", () =>
    {
        var p = new Painter(-1f, -0.05f, 1f, 1.55f, PPU);
        var iron = Painter.Hex(0x17101F);
        p.Poly(iron, V(-0.75f, 1.42f), V(0.75f, 1.42f), V(0.42f, 0.92f), V(-0.42f, 0.92f));
        p.Limb(V(0f, 1f), V(0f, 0.15f), 0.12f, 0.15f, iron);
        p.Limb(V(0f, 0.5f), V(-0.6f, 0.03f), 0.08f, 0.07f, iron);
        p.Limb(V(0f, 0.5f), V(0.6f, 0.03f), 0.08f, 0.07f, iron);
        p.Limb(V(-0.72f, 1.38f), V(0.72f, 1.38f), 0.045f, 0.045f, Palette.GoldDark);
        p.Rim(Art.Fade(Painter.Hex(0xFFA060), 0.85f), 0f, 1f, 0.035f);
        return p.ToSprite(0f, 0f);
    });

    public static Sprite Flame => Art.Get("flame", () =>
    {
        var p = new Painter(-0.8f, -0.2f, 0.8f, 1.6f, PPU);
        p.Glow(V(0f, 0.3f), 0.75f, 0.6f, Painter.Hex(0xFF5A28, 0.7f));
        p.Curve(V(-0.3f, 0.1f), V(-0.45f, 0.7f), V(0.05f, 1.45f), 0.25f, 0.004f, Painter.Hex(0xF2482C));
        p.Curve(V(0.32f, 0.1f), V(0.45f, 0.55f), V(0.28f, 1.05f), 0.2f, 0.004f, Painter.Hex(0xF2482C));
        p.Curve(V(-0.05f, 0.1f), V(0.22f, 0.6f), V(-0.08f, 1.05f), 0.26f, 0.004f, Painter.Hex(0xFF9A30));
        p.Ellipse(V(0f, 0.2f), 0.19f, 0.32f, Painter.Hex(0xFFE08A));
        return p.ToSprite(0f, 0f);
    });

    // A splinter of the broken mirror
    public static Sprite Splinter => Art.Get("splinter", () =>
    {
        var p = new Painter(-0.7f, -1.4f, 0.7f, 1.4f, 56f);
        p.Poly(Painter.Hex(0x241446), V(-0.45f, -0.7f), V(-0.2f, 1.2f), V(0.12f, 0.85f), V(0.46f, 0.2f), V(0.15f, -1.2f));
        p.Atop = true;
        p.Gradient(-1.2f, Painter.Hex(0x3A0A28, 0.6f), 1.2f, Painter.Hex(0x7E7BE0, 0.6f));
        p.Limb(V(-0.3f, -0.4f), V(0.2f, 0.8f), 0.12f, 0.02f, new Color(0.85f, 0.92f, 1f, 0.28f));
        p.Limb(V(-0.05f, -0.85f), V(0.3f, 0f), 0.04f, 0.01f, new Color(0.85f, 0.92f, 1f, 0.22f));
        p.Atop = false;
        p.Rim(Painter.Hex(0xC9D6FF, 0.9f), -0.8f, 0.5f, 0.035f);
        p.Rim(Painter.Hex(0xFF5C78, 0.7f), 0.8f, -0.4f, 0.025f);
        return p.ToSprite();
    });

    // ---- What the mirror shows. All 1 x 1 units: the scene stretches them into place. ----

    public static Sprite ImageBlock => Art.Unit("image block", p => p.Each((x, y) =>
    {
        float v = y > 0.9f ? 1f : 0.34f + 0.22f * y;
        return new Color(v, v, v, 1f);
    }), 64);

    public static Sprite ImageSpikes => Art.Unit("image spikes", p =>
    {
        for (int i = 0; i < 6; i++)
            p.Poly(Color.white, V(i / 6f, 0f), V((i + 0.5f) / 6f, 1f), V((i + 1f) / 6f, 0f));
    }, 96);

    public static Sprite ImageDemon => Art.Unit("image demon", p =>
    {
        p.Ellipse(V(0.48f, 0.45f), 0.45f, 0.34f, Color.white);
        p.Ellipse(V(0.6f, 0.68f), 0.3f, 0.2f, Color.white);
        p.Poly(Color.white, V(0.36f, 0.74f), V(0.22f, 1f), V(0.58f, 0.84f));
        p.Poly(Color.white, V(0.66f, 0.84f), V(0.98f, 0.98f), V(0.84f, 0.66f));
        p.Limb(V(0.3f, 0.3f), V(0.2f, 0.03f), 0.12f, 0.08f, Color.white);
        p.Limb(V(0.68f, 0.3f), V(0.82f, 0.03f), 0.12f, 0.08f, Color.white);
        p.Atop = true;
        p.Box(0.62f, 0.69f, 0.82f, 0.73f, new Color(0.15f, 0f, 0.05f));
    });

    // ---- For the screen ----

    public static Texture2D Heart => Art.Get("heart", () =>
    {
        var p = new Painter(-0.5f, -0.5f, 0.5f, 0.5f, 64f);
        p.Circle(V(-0.19f, 0.12f), 0.24f, Color.white);
        p.Circle(V(0.19f, 0.12f), 0.24f, Color.white);
        p.Poly(Color.white, V(-0.405f, 0.02f), V(0f, -0.43f), V(0.405f, 0.02f), V(0f, 0.16f));
        p.Atop = true;
        p.Gradient(-0.4f, Painter.Hex(0x8A8A8A), 0.3f, Painter.Hex(0xFFFFFF, 0.2f));
        p.Circle(V(-0.24f, 0.19f), 0.065f, new Color(1f, 1f, 1f, 0.9f));
        return p.ToSprite();
    }).texture;
}
