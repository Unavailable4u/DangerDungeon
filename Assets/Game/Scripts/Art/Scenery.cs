using UnityEngine;

// What stands in each parallax layer of the four worlds. Every strip is Width units wide and
// repeats without a seam, so anything periodic here uses whole waves across that width.
public static class Scenery
{
    public const float Width = 32f;
    const float Half = Width * 0.5f;
    const float Floor = -6.5f, Top = 10f;

    static Vector2 V(float x, float y) => new Vector2(x, y);

    static Painter Strip(float ppu)
    {
        var p = new Painter(-Half, Floor, Half, Top, ppu);
        p.Wrap = Width;
        return p;
    }

    static float Wave(float x, int count, float phase) => Mathf.Sin(x / Width * Mathf.PI * 2f * count + phase);

    // Sharp mountain peaks
    static float Peaks(float x, int count, float phase) =>
        1f - Mathf.Abs(Mathf.Sin(x / Width * Mathf.PI * count + phase));

    static float Hill(float x, float level, float size, float phase) =>
        level + size * (0.6f * Wave(x, 3, phase) + 0.3f * Wave(x, 7, phase * 2f) + 0.1f * Wave(x, 19, phase));

    public static Sprite Far(int theme) => Art.Get("far" + theme, () =>
    {
        var p = Strip(24f);
        switch (theme)
        {
            case 0:
                p.Ridge(x => 0.6f + 3.4f * Peaks(x, 5, 0.3f) + 0.25f * Wave(x, 23, 1f), Painter.Hex(0x2F7385));
                Pagoda(p, -6f, 2.2f, 3, 0.8f, Painter.Hex(0x245B72), Painter.Hex(0x9FF0D8));
                p.Ridge(x => -0.4f + 2.2f * Peaks(x, 7, 1.9f) + 0.2f * Wave(x, 29, 2f), Painter.Hex(0x225C72));
                break;
            case 1:
                p.Ridge(x => 0.4f + 3f * Peaks(x, 4, 1.1f) + 0.2f * Wave(x, 21, 0f), Painter.Hex(0xA8405A));
                Pagoda(p, 4f, 1.2f, 5, 1.25f, Painter.Hex(0x6E2250), Painter.Hex(0xFFD08A));
                p.Ridge(x => -0.3f + 1.8f * Peaks(x, 6, 0.2f) + 0.2f * Wave(x, 31, 1f), Painter.Hex(0x7E2A52));
                break;
            case 2:
                for (int i = 0; i < 22; i++)
                {
                    float x = -Half + i * Width / 22f + Painter.Hash(i, 3);
                    float h = 1.5f + Painter.Hash(i, 5) * 5.5f, w = 0.35f + Painter.Hash(i, 9) * 0.7f;
                    p.Poly(Painter.Hex(0x352A88), V(x - w, -1f), V(x - w * 0.25f, h * 0.7f), V(x + w * 0.1f, h),
                           V(x + w * 0.35f, h * 0.55f), V(x + w, -1f));
                }
                p.Ridge(x => -0.2f + 1.2f * Peaks(x, 9, 0.7f), Painter.Hex(0x2A2072));
                break;
            default:
                for (int i = 0; i < 6; i++) Arch(p, -Half + 2.5f + i * Width / 6f);
                p.Ridge(x => -0.6f, Painter.Hex(0x3C0D22));
                break;
        }
        // Mist lying at the foot of the far things
        p.Atop = true;
        var mist = theme == 0 ? Painter.Hex(0x7FD8C8) : theme == 1 ? Painter.Hex(0xFF9A6A)
                 : theme == 2 ? Painter.Hex(0x7A68F0) : Painter.Hex(0xA82840);
        p.Gradient(-1f, Art.Fade(mist, 0.65f), 2.6f, Art.Fade(mist, 0f));
        return p.ToSprite(0f, 0f);
    });

    public static Sprite Mid(int theme) => Art.Get("mid" + theme, () =>
    {
        var p = Strip(30f);
        switch (theme)
        {
            case 0: BambooGrove(p); break;
            case 1: Shrines(p); break;
            case 2: FloatingRuins(p); break;
            default: Columns(p); break;
        }
        return p.ToSprite(0f, 0f);
    });

    public static Sprite Near(int theme) => Art.Get("near" + theme, () =>
    {
        var p = Strip(32f);
        switch (theme)
        {
            case 0: DeadWood(p); break;
            case 1: Maples(p); break;
            case 2: Crystals(p); break;
            default: Braziers(p); break;
        }
        return p.ToSprite(0f, 0f);
    });

    // A tower of curved roofs with lit windows
    static void Pagoda(Painter p, float x, float ground, int tiers, float size, Color colour, Color light)
    {
        float y = ground;
        p.Box(x - 0.9f * size, -2f, x + 0.9f * size, y, colour);
        for (int i = 0; i < tiers; i++)
        {
            float w = (1f - i * 0.13f) * size;
            p.Box(x - 0.55f * w, y, x + 0.55f * w, y + 0.6f * size, colour);
            for (int k = -1; k <= 1; k++)
                p.Box(x + k * 0.3f * w - 0.05f, y + 0.14f * size, x + k * 0.3f * w + 0.05f, y + 0.36f * size,
                      Art.Fade(light, 0.75f));
            Roof(p, x, y + 0.58f * size, 1.25f * w, 0.36f * size, colour);
            y += 0.82f * size;
        }
        p.Limb(V(x, y - 0.1f), V(x, y + 0.9f * size), 0.07f * size, 0.015f, colour);
    }

    static void Roof(Painter p, float x, float y, float half, float rise, Color colour)
    {
        p.Poly(colour, V(x - half, y + rise * 0.35f), V(x - half * 0.55f, y + rise * 0.15f), V(x - half * 0.3f, y + rise),
               V(x + half * 0.3f, y + rise), V(x + half * 0.55f, y + rise * 0.15f), V(x + half, y + rise * 0.35f),
               V(x + half * 0.75f, y - 0.05f), V(x - half * 0.75f, y - 0.05f));
    }

    static void Arch(Painter p, float x)
    {
        var stone = Painter.Hex(0x4E1230);
        p.Box(x - 1.75f, -2f, x + 1.75f, 4.4f, stone);
        p.Poly(stone, V(x - 1.75f, 4.3f), V(x, 7f), V(x + 1.75f, 4.3f));
        // Tall lit window
        p.Box(x - 0.85f, 0.6f, x + 0.85f, 4f, Painter.Hex(0x86213C));
        p.Poly(Painter.Hex(0x86213C), V(x - 0.85f, 3.95f), V(x, 5.5f), V(x + 0.85f, 3.95f));
        p.Glow(V(x, 3f), 1.2f, 2.6f, Art.Fade(Painter.Hex(0xE0705A), 0.42f));
        p.Limb(V(x, 0.6f), V(x, 5.45f), 0.06f, 0.06f, stone);
        for (int i = 0; i < 4; i++) p.Limb(V(x - 0.85f, 1.3f + i * 0.85f), V(x + 0.85f, 1.3f + i * 0.85f), 0.045f, 0.045f, stone);
        p.Ring(V(x, 4.25f), 0.42f, 0.09f, stone);
    }

    static void BambooGrove(Painter p)
    {
        var stalk = Painter.Hex(0x174760);
        var lit = Painter.Hex(0x2C7182);
        for (int i = 0; i < 34; i++)
        {
            // Stalks grow in clumps with gaps between them
            float x = -Half + (i / 6) * 5.6f + Painter.Hash(i, 1) * 2.4f;
            float h = 4f + Painter.Hash(i, 2) * 5.5f, lean = (Painter.Hash(i, 3) - 0.5f) * 1.2f;
            float r = 0.05f + Painter.Hash(i, 4) * 0.08f;
            var root = V(x, -3f);
            var tip = V(x + lean, h);
            p.Limb(root, tip, r, r * 0.55f, stalk);
            p.Limb(root + V(r * 0.45f, 0f), tip + V(r * 0.25f, 0f), r * 0.25f, r * 0.15f, lit);
            for (float t = 0.12f; t < 1f; t += 0.11f)
            {
                var node = Vector2.Lerp(root, tip, t);
                p.Limb(node - V(r * 1.15f, 0f), node + V(r * 1.15f, 0f), 0.025f, 0.025f, lit);
            }
            for (int k = 0; k < 9; k++)
            {
                var at = Vector2.Lerp(root, tip, 0.62f + Painter.Hash(i, 10 + k) * 0.38f);
                float side = Painter.Hash(i, 30 + k) > 0.5f ? 1f : -1f;
                var end = at + V(side * (0.4f + Painter.Hash(i, 50 + k) * 0.55f), -0.15f - Painter.Hash(i, 70 + k) * 0.35f);
                p.Curve(at, (at + end) * 0.5f + V(0f, 0.22f), end, 0.065f, 0.004f, stalk);
            }
        }
        p.Ridge(x => Hill(x, -0.7f, 0.45f, 2f), Painter.Hex(0x143F55));
    }

    static void Torii(Painter p, float x, float ground, float size, Color colour)
    {
        p.Limb(V(x - size * 0.7f, ground - 2f), V(x - size * 0.6f, ground + size * 1.6f), 0.11f * size, 0.09f * size, colour);
        p.Limb(V(x + size * 0.7f, ground - 2f), V(x + size * 0.6f, ground + size * 1.6f), 0.11f * size, 0.09f * size, colour);
        p.Box(x - size * 0.8f, ground + size * 1.2f, x + size * 0.8f, ground + size * 1.34f, colour);
        p.Curve(V(x - size * 1.15f, ground + size * 1.85f), V(x, ground + size * 1.55f),
                V(x + size * 1.15f, ground + size * 1.85f), 0.1f * size, 0.1f * size, colour);
        p.Box(x - size * 0.06f, ground + size * 1.3f, x + size * 0.06f, ground + size * 1.65f, colour);
    }

    static void Shrines(Painter p)
    {
        var dark = Painter.Hex(0x4E1642);
        for (int i = 0; i < 3; i++)
        {
            float x = -11f + i * 11f;
            p.Box(x - 1.9f, -2f, x + 1.9f, 1.4f, dark);
            for (int k = -3; k <= 3; k++)
                p.Box(x + k * 0.48f - 0.11f, 0.15f, x + k * 0.48f + 0.11f, 0.95f, Art.Fade(Painter.Hex(0xFFB067), 0.55f));
            Roof(p, x, 1.35f, 2.8f, 0.95f, dark);
            p.Box(x - 1f, 2.2f, x + 1f, 2.9f, dark);
            Roof(p, x, 2.85f, 1.9f, 0.8f, dark);
            Torii(p, x + 5f, -0.2f, 1.25f, Painter.Hex(0x5A1740));
        }
        p.Ridge(x => Hill(x, -0.5f, 0.35f, 4f), dark);
    }

    static void FloatingRuins(Painter p)
    {
        var rock = Painter.Hex(0x1F1760);
        var glow = Painter.Hex(0x9BE8FF);
        for (int i = 0; i < 6; i++)
        {
            float x = -Half + 2.5f + i * Width / 6f + Painter.Hash(i, 11) * 1.5f;
            float y = 1f + Painter.Hash(i, 12) * 3.4f, w = 1f + Painter.Hash(i, 13) * 1.3f;
            p.Poly(rock, V(x - w, y), V(x + w, y + 0.1f), V(x + w * 0.55f, y - 0.6f), V(x + w * 0.2f, y - 0.55f),
                   V(x, y - 1.7f), V(x - w * 0.3f, y - 0.7f), V(x - w * 0.7f, y - 0.5f));
            // A broken tower on each rock, one window still burning
            float h = 0.9f + Painter.Hash(i, 14) * 1.8f;
            p.Poly(rock, V(x - 0.4f, y), V(x - 0.34f, y + h), V(x - 0.1f, y + h - 0.35f), V(x + 0.08f, y + h + 0.25f),
                   V(x + 0.36f, y + h - 0.4f), V(x + 0.42f, y));
            p.Glow(V(x, y + h * 0.55f), 0.45f, Art.Fade(glow, 0.6f));
            p.Box(x - 0.07f, y + h * 0.45f, x + 0.07f, y + h * 0.68f, glow, 0.05f);
            for (float cy = y - 1.6f; cy > -2.5f; cy -= 0.2f) p.Ring(V(x, cy), 0.075f, 0.035f, rock);
        }
        p.Ridge(x => -1.2f + 0.9f * Peaks(x, 11, 0.4f), rock);
    }

    static void Columns(Painter p)
    {
        var stone = Painter.Hex(0x2B0919);
        var lit = Painter.Hex(0x4A1228);
        for (int i = 0; i < 4; i++)
        {
            float x = -Half + 4f + i * 8f;
            p.Box(x - 0.8f, -2f, x + 0.8f, Top, stone);
            for (int k = -1; k <= 1; k++) p.Limb(V(x + k * 0.45f, -1f), V(x + k * 0.45f, Top - 1f), 0.09f, 0.09f, lit);
            p.Box(x - 1.15f, -0.9f, x + 1.15f, -0.2f, stone, 0.08f);
            p.Box(x - 1.15f, 6.6f, x + 1.15f, 7.1f, stone, 0.08f);
            // Banner with the Dungeon Master's eye
            float b = x + 4f;
            p.Limb(V(b - 1f, 6.4f), V(b + 1f, 6.4f), 0.07f, 0.07f, Painter.Hex(0x6B4A20));
            p.Poly(Painter.Hex(0x5E0F25), V(b - 0.8f, 6.35f), V(b + 0.8f, 6.35f), V(b + 0.8f, 2.4f), V(b, 3.1f), V(b - 0.8f, 2.4f));
            p.Ring(V(b, 4.75f), 0.38f, 0.07f, Painter.Hex(0xA87C32));
            p.Ellipse(V(b, 4.75f), 0.1f, 0.3f, Painter.Hex(0xD9A64A));
        }
        p.Ridge(x => -0.9f, stone);
    }

    // A crooked tree grown from smaller and smaller branches
    static void Branch(Painter p, Vector2 from, float angle, float length, float radius, int depth, int seed,
                       Color colour, System.Action<Vector2, int> leaves)
    {
        var dir = V(Mathf.Cos(angle), Mathf.Sin(angle));
        var to = from + dir * length;
        float kink = (Painter.Hash(seed, depth) - 0.5f) * length * 0.7f;
        p.Curve(from, (from + to) * 0.5f + V(-dir.y, dir.x) * kink, to, radius, radius * 0.6f, colour);
        if (depth <= 0)
        {
            leaves?.Invoke(to, seed);
            return;
        }
        Branch(p, to, angle + 0.45f + Painter.Hash(seed, depth + 7) * 0.4f, length * 0.72f, radius * 0.6f, depth - 1,
               seed * 3 + 1, colour, leaves);
        Branch(p, to, angle - 0.4f - Painter.Hash(seed, depth + 13) * 0.45f, length * 0.68f, radius * 0.55f, depth - 1,
               seed * 3 + 2, colour, leaves);
    }

    static void StoneLantern(Painter p, float x, float y, Color colour)
    {
        p.Glow(V(x, y + 1.05f), 1.1f, Art.Fade(Painter.Hex(0xFFC56B), 0.45f));
        p.Box(x - 0.38f, y, x + 0.38f, y + 0.18f, colour);
        p.Box(x - 0.13f, y, x + 0.13f, y + 0.85f, colour);
        p.Box(x - 0.34f, y + 0.8f, x + 0.34f, y + 1.3f, colour);
        p.Box(x - 0.18f, y + 0.9f, x + 0.18f, y + 1.19f, Painter.Hex(0xFFD58C), 0.05f);
        Roof(p, x, y + 1.28f, 0.6f, 0.3f, colour);
        p.Circle(V(x, y + 1.65f), 0.09f, colour);
    }

    static void DeadWood(Painter p)
    {
        var wood = Painter.Hex(0x11324A);
        for (int i = 0; i < 4; i++)
        {
            float x = -13f + i * 8.2f + Painter.Hash(i, 21);
            Branch(p, V(x, -2f), Mathf.PI * 0.5f + (Painter.Hash(i, 22) - 0.5f) * 0.5f,
                   2f + Painter.Hash(i, 23) * 1.2f, 0.28f, 4, i + 5, wood, null);
            StoneLantern(p, x + 4f, -0.35f, wood);
        }
        p.Ridge(x => Hill(x, -0.45f, 0.25f, 1f), wood);
        for (int i = 0; i < 150; i++)
        {
            float x = -Half + i * Width / 150f, y = Hill(x, -0.45f, 0.25f, 1f) - 0.05f;
            var end = V(x + (Painter.Hash(i, 25) - 0.5f) * 0.4f, y + 0.15f + Painter.Hash(i, 26) * 0.35f);
            p.Curve(V(x, y), V(x, (y + end.y) * 0.5f), end, 0.04f, 0.004f, wood);
        }
    }

    static void Maples(Painter p)
    {
        var wood = Painter.Hex(0x2C0D2E);
        for (int i = 0; i < 3; i++)
        {
            float x = -12f + i * 10.7f;
            Branch(p, V(x, -2f), Mathf.PI * 0.5f + (Painter.Hash(i, 31) - 0.5f) * 0.4f, 2.3f, 0.3f, 3, i + 2, wood,
                   (tip, seed) =>
                   {
                       for (int k = 0; k < 46; k++)
                       {
                           var at = tip + V((Painter.Hash(seed, k) - 0.5f) * 1.9f, (Painter.Hash(seed, k + 99) - 0.5f) * 1.1f);
                           var colour = Painter.Hex(Painter.Hash(seed, k + 7) > 0.7f ? 0xA8263C : 0x6B1536);
                           p.Ellipse(at, 0.17f, 0.09f, colour, Painter.Hash(seed, k + 3) * 180f);
                       }
                   });
        }
        // Paper lanterns strung between the trees
        for (int i = 0; i < 4; i++)
        {
            float from = -Half + i * 8f, to = from + 8f;
            var sag = V((from + to) * 0.5f, 3f);
            p.Curve(V(from, 4.4f), sag, V(to, 4.4f), 0.018f, 0.018f, wood);
            for (int k = 1; k <= 3; k++)
            {
                float t = k / 4f, u = 1f - t;
                var at = V(from, 4.4f) * (u * u) + sag * (2f * u * t) + V(to, 4.4f) * (t * t) - V(0f, 0.34f);
                p.Glow(at, 0.75f, Art.Fade(Painter.Hex(0xFF8A45), 0.5f));
                p.Ellipse(at, 0.19f, 0.25f, Painter.Hex(0xFFA050));
                p.Ellipse(at, 0.07f, 0.2f, Painter.Hex(0xFFE0A0));
                p.Box(at.x - 0.1f, at.y + 0.2f, at.x + 0.1f, at.y + 0.29f, wood);
                p.Box(at.x - 0.1f, at.y - 0.29f, at.x + 0.1f, at.y - 0.2f, wood);
            }
        }
        p.Ridge(x => Hill(x, -0.6f, 0.2f, 3f), wood);
    }

    static void Crystals(Painter p)
    {
        var dark = Painter.Hex(0x130E3A);
        for (int i = 0; i < 7; i++)
        {
            float x = -Half + 1.5f + i * Width / 7f + Painter.Hash(i, 41);
            bool violet = i % 2 == 0;
            var shine = Painter.Hex(violet ? 0xA77CFF : 0x55D8FF);
            p.Glow(V(x, 0f), 1.8f, 1.6f, Art.Fade(shine, 0.35f));
            for (int k = 0; k < 4; k++)
            {
                float lean = (k - 1.5f) * 0.45f + (Painter.Hash(i, 42 + k) - 0.5f) * 0.3f;
                float h = 0.7f + Painter.Hash(i, 47 + k) * 1.6f, w = 0.16f + Painter.Hash(i, 52 + k) * 0.14f;
                var root = V(x + lean * 0.5f, -0.8f);
                var tip = root + V(lean * h * 0.6f, h + 0.5f);
                p.Poly(dark, root + V(-w, 0f), tip + V(-w * 0.8f, -0.45f), tip, tip + V(w * 0.8f, -0.45f), root + V(w, 0f));
                p.Limb(root, tip, 0.012f, 0.028f, Art.Fade(shine, 0.85f));
            }
        }
        // Broken pillars
        for (int i = 0; i < 4; i++)
        {
            float x = -12f + i * 8.4f, h = 0.9f + Painter.Hash(i, 61) * 2.2f;
            p.Poly(dark, V(x - 0.5f, -2f), V(x - 0.44f, h), V(x - 0.1f, h - 0.3f), V(x + 0.15f, h + 0.2f), V(x + 0.45f, h - 0.15f), V(x + 0.5f, -2f));
        }
        p.Ridge(x => Hill(x, -0.55f, 0.2f, 5f), dark);
    }

    static void Braziers(Painter p)
    {
        var iron = Painter.Hex(0x18050F);
        for (int i = 0; i < 4; i++)
        {
            float x = -Half + 3f + i * 8f;
            p.Glow(V(x, 1.5f), 1.6f, 1.9f, Art.Fade(Painter.Hex(0xFF6A30), 0.55f));
            p.Curve(V(x - 0.25f, 1.15f), V(x - 0.3f, 1.8f), V(x + 0.05f, 2.3f), 0.2f, 0.005f, Painter.Hex(0xFF7A30));
            p.Curve(V(x + 0.2f, 1.15f), V(x + 0.35f, 1.6f), V(x + 0.2f, 1.95f), 0.16f, 0.005f, Painter.Hex(0xFFB040));
            p.Ellipse(V(x, 1.2f), 0.18f, 0.24f, Painter.Hex(0xFFE090));
            p.Poly(iron, V(x - 0.65f, 1.2f), V(x + 0.65f, 1.2f), V(x + 0.34f, 0.72f), V(x - 0.34f, 0.72f));
            p.Limb(V(x, 0.8f), V(x, -0.8f), 0.11f, 0.14f, iron);
            p.Limb(V(x, 0.1f), V(x - 0.6f, -0.8f), 0.07f, 0.07f, iron);
            p.Limb(V(x, 0.1f), V(x + 0.6f, -0.8f), 0.07f, 0.07f, iron);
            // Hanging chains
            float h = x + 4f, end = 3f + Painter.Hash(i, 71) * 2f;
            for (float y = Top; y > end; y -= 0.24f) p.Ring(V(h, y), 0.09f, 0.04f, iron);
            p.Curve(V(h, end), V(h + 0.35f, end - 0.3f), V(h - 0.05f, end - 0.5f), 0.06f, 0.012f, iron);
        }
        p.Ridge(x => -0.7f, iron);
    }

    // Dark leaves and chains close to the eye, only along the top of the screen
    public static Sprite Front(int theme) => Art.Get("front" + theme, () =>
    {
        var p = Strip(32f);
        var ink = Painter.Hex(theme == 0 ? 0x061220 : theme == 1 ? 0x17061A : theme == 2 ? 0x07051A : 0x0C0208);
        for (int i = 0; i < 5; i++)
        {
            float x = -Half + 2f + i * Width / 5f + Painter.Hash(i, 81) * 2f;
            if (theme >= 2)
            {
                float end = 6f + Painter.Hash(i, 82) * 1.4f;
                for (float y = Top; y > end; y -= 0.34f) p.Ring(V(x, y), 0.13f, 0.065f, ink);
                p.Poly(ink, V(x - 0.14f, end), V(x, end - 0.55f), V(x + 0.14f, end));
                continue;
            }
            var from = V(x - 1.5f, 8.6f);
            var tip = V(x + 1.2f, 6.6f + Painter.Hash(i, 83) * 0.6f);
            p.Curve(from, V(x, 8f), tip, 0.13f, 0.02f, ink);
            for (int k = 0; k < 30; k++)
            {
                float t = Painter.Hash(i * 40 + k, 84);
                var at = Vector2.Lerp(from, tip, t) + V(0f, Mathf.Sin(t * Mathf.PI) * 0.35f);
                if (theme == 0)
                {
                    var end = at + V((Painter.Hash(i, 85 + k) - 0.4f) * 1.1f, -0.25f - Painter.Hash(i, 120 + k) * 0.6f);
                    p.Curve(at, (at + end) * 0.5f + V(0.18f, 0f), end, 0.085f, 0.004f, ink);
                }
                else p.Ellipse(at + V(0f, -0.15f - Painter.Hash(i, k) * 0.4f), 0.24f, 0.12f, ink, Painter.Hash(i, k + 5) * 180f);
            }
        }
        return p.ToSprite(0f, 0f);
    });
}
