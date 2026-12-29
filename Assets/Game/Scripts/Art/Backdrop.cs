using UnityEngine;

// The sky, moon, parallax layers, fog and drifting motes. Each part of the run has its own world
// and they fade into each other as the camera walks from one to the next.
[DefaultExecutionOrder(1000)]        // after anything that moves the camera
public class Backdrop : MonoBehaviour
{
    const int Themes = 4;            // woods, shrine, abyss, throne hall
    const int Motes = 45;

    // Sky: top, middle, horizon
    static readonly int[][] Sky =
    {
        new[] { 0x07102B, 0x134A6E, 0x7BC9B4 },
        new[] { 0x1C0A30, 0x86224F, 0xFFA45C },
        new[] { 0x04031A, 0x21135E, 0x6653CF },
        new[] { 0x0A0207, 0x2A0716, 0x671830 }
    };
    static readonly int[] FogColour = { 0x8FE6D2, 0xFFA878, 0x8774FF, 0xC03050 };
    static readonly int[] MoteColour = { 0xD9FF8F, 0xFF5540, 0x8FE9FF, 0xFFA040 };

    class Layer3
    {
        public SpriteRenderer[] Copies;
        public float Factor, Drift;
        public int Theme;
        public float Alpha = 1f;
    }

    Camera view;
    readonly SpriteRenderer[] sky = new SpriteRenderer[Themes];
    readonly SpriteRenderer[] orbs = new SpriteRenderer[Themes];
    readonly System.Collections.Generic.List<Layer3> layers = new System.Collections.Generic.List<Layer3>();
    readonly SpriteRenderer[] motes = new SpriteRenderer[Motes];
    readonly Vector2[] motePlace = new Vector2[Motes];
    SpriteRenderer stars, vignette;
    readonly float[] weight = new float[Themes];

    public void Init(Camera camera)
    {
        view = camera;
        for (int t = 0; t < Themes; t++)
        {
            sky[t] = Art.Add(transform, "Sky", SkySprite(t), Vector2.zero, Layer.Backdrop + t);
            orbs[t] = Art.Add(transform, "Orb", Orb(t), Vector2.zero, -94 + t);
            AddLayer(t, Scenery.Far(t), 0.1f, 0f, -90 + t, 1f);
            AddLayer(t, Fog(t), 0.18f, 0.35f, -86 + t, 0.5f);
            AddLayer(t, Scenery.Mid(t), 0.28f, 0f, -82 + t, 1f);
            AddLayer(t, Fog(t), 0.4f, -0.5f, -78 + t, 0.34f);
            AddLayer(t, Scenery.Near(t), 0.52f, 0f, -74 + t, 0.96f);
            AddLayer(t, Fog(t), 0.66f, 0.8f, -70 + t, 0.2f);
            AddLayer(t, Scenery.Front(t), 1.25f, 0f, Layer.Foreground + t, 0.96f);
        }
        stars = Art.Add(transform, "Stars", Stars, Vector2.zero, -95);
        vignette = Art.Add(transform, "Vignette", Vignette, Vector2.zero, Layer.Foreground + 8);

        for (int i = 0; i < Motes; i++)
        {
            motes[i] = Art.Add(transform, "Mote", Fx.Dot, Vector2.zero, i % 4 == 0 ? Layer.Foreground + 6 : -66);
            motePlace[i] = new Vector2(Painter.Hash(i, 1) * 30f - 15f, Painter.Hash(i, 2) * 14f - 6f)
                           + (Vector2)view.transform.position;
        }
        LateUpdate();
    }

    void AddLayer(int theme, Sprite sprite, float factor, float drift, int order, float alpha)
    {
        var layer = new Layer3 { Theme = theme, Factor = factor, Drift = drift, Alpha = alpha, Copies = new SpriteRenderer[3] };
        for (int i = 0; i < 3; i++) layer.Copies[i] = Art.Add(transform, "Layer", sprite, Vector2.zero, order);
        layers.Add(layer);
    }

    // How much of each world shows at this spot
    void Weigh(float x)
    {
        bool hall = x < -60f || x > 270f;
        float toShrine = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(78f, 98f, x));
        float toAbyss = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(138f, 158f, x));
        weight[0] = hall ? 0f : 1f - toShrine;
        weight[1] = hall ? 0f : toShrine * (1f - toAbyss);
        weight[2] = hall ? 0f : toAbyss;
        weight[3] = hall ? 1f : 0f;
    }

    void LateUpdate()
    {
        if (view == null) return;
        Vector2 eye = view.transform.position;
        float tall = view.orthographicSize * 2f, wide = tall * Mathf.Max(1f, view.aspect);
        Weigh(eye.x);

        float sum = 0f;
        for (int t = 0; t < Themes; t++)
        {
            sum += weight[t];
            sky[t].enabled = weight[t] > 0.001f;
            // Drawn one over another, this gives an exact mix
            sky[t].color = new Color(1f, 1f, 1f, sum > 0f ? weight[t] / sum : 0f);
            sky[t].transform.position = eye;
            var size = sky[t].sprite.bounds.size;
            sky[t].transform.localScale = new Vector3((wide + 2f) / size.x, (tall + 1f) / size.y, 1f);

            orbs[t].enabled = weight[t] > 0.001f;
            orbs[t].color = new Color(1f, 1f, 1f, weight[t]);
            orbs[t].transform.position = eye + (t == 1 ? new Vector2(-3.6f, 1.2f) : new Vector2(5.2f, 2.9f));
            orbs[t].transform.rotation = Quaternion.Euler(0f, 0f, t == 2 ? Time.time * 9f : 0f);
        }

        // The throne room floats far above; there the layers simply follow the camera
        float ground = eye.y > 30f ? eye.y - 2f : 0f;
        foreach (var layer in layers)
        {
            float alpha = weight[layer.Theme] * layer.Alpha;
            float offset = Mathf.Repeat(eye.x * layer.Factor - Time.time * layer.Drift, Scenery.Width);
            float y = ground + (eye.y - 2f - ground) * (1f - Mathf.Min(1f, layer.Factor) * 0.6f);
            for (int i = 0; i < 3; i++)
            {
                var copy = layer.Copies[i];
                copy.enabled = alpha > 0.001f;
                copy.color = new Color(1f, 1f, 1f, alpha);
                copy.transform.position = new Vector3(eye.x - offset + (i - 1) * Scenery.Width + Scenery.Width * 0.5f, y, 0f);
            }
        }

        stars.transform.position = eye + new Vector2(0f, 2f);
        stars.color = new Color(1f, 1f, 1f, weight[0] * 0.8f + weight[2] + weight[1] * 0.15f);
        vignette.transform.position = eye;
        vignette.transform.localScale = new Vector3(tall * view.aspect * 1.02f, tall * 1.02f, 1f);

        DriftMotes(eye);
    }

    void DriftMotes(Vector2 eye)
    {
        int theme = 0;
        for (int t = 1; t < Themes; t++) if (weight[t] > weight[theme]) theme = t;
        float dt = Time.deltaTime;

        for (int i = 0; i < Motes; i++)
        {
            float a = Painter.Hash(i, 3), b = Painter.Hash(i, 4), sway = Mathf.Sin(Time.time * (0.7f + a) + i);
            var velocity = theme == 0 ? new Vector2(sway * 0.4f, Mathf.Cos(Time.time * (0.5f + b) + i * 2f) * 0.3f)
                         : theme == 1 ? new Vector2(-0.8f + sway * 0.7f, -0.6f - b * 0.6f)
                         : theme == 2 ? new Vector2(sway * 0.2f, 0.3f + b * 0.6f)
                                      : new Vector2(sway * 0.5f, 0.7f + b);
            var at = motePlace[i] + velocity * dt;
            at.x = eye.x + Mathf.Repeat(at.x - eye.x + 15f, 30f) - 15f;
            at.y = eye.y + Mathf.Repeat(at.y - eye.y + 7f, 14f) - 7f;
            motePlace[i] = at;

            var mote = motes[i];
            mote.transform.position = at;
            var colour = Painter.Hex(MoteColour[theme]);
            if (theme == 1)
            {
                mote.sprite = Fx.Leaf;
                mote.transform.rotation = Quaternion.Euler(0f, 0f, Time.time * (40f + a * 90f) + i * 50f);
                float size = 0.14f + b * 0.14f;
                mote.transform.localScale = new Vector3(size, size * (0.5f + 0.5f * Mathf.Abs(sway)), 1f);
                colour.a = 0.85f;
            }
            else
            {
                mote.sprite = Fx.Dot;
                mote.transform.rotation = Quaternion.identity;
                float size = theme == 0 ? 0.2f + a * 0.14f : 0.12f + a * 0.14f;
                mote.transform.localScale = new Vector3(size, size, 1f);
                colour.a = theme == 0 ? Mathf.Clamp01(Mathf.Sin(Time.time * (1f + b) + i * 3f) + 0.4f) : 0.4f + 0.4f * a;
            }
            mote.color = colour;
        }
    }

    // ---- Painted once ----

    static Sprite SkySprite(int t) => Art.Get("sky" + t, () =>
    {
        var p = new Painter(0f, 0f, 0.0625f, 1f, 256f);
        var horizon = Painter.Hex(Sky[t][2]);
        var middle = Painter.Hex(Sky[t][1]);
        p.Gradient(0f, middle, 1f, middle);
        p.Gradient(0.55f, middle, 0.98f, Painter.Hex(Sky[t][0]));
        p.Atop = true;
        p.Gradient(0.18f, horizon, 0.62f, Art.Fade(horizon, 0f));
        p.Gradient(0.02f, Art.Fade(Painter.Hex(Sky[t][0]), 0.9f), 0.26f, Art.Fade(horizon, 0f));
        return p.ToSprite(0.03125f, 0.5f);
    });

    // Moon, sunset sun, the abyss gate and the blood moon
    static Sprite Orb(int t) => Art.Get("orb" + t, () =>
    {
        var p = new Painter(-3.5f, -3.5f, 3.5f, 3.5f, 40f);
        var centre = Vector2.zero;
        if (t == 2)
        {
            p.Glow(centre, 3.4f, Art.Fade(Painter.Hex(0x6D5BFF), 0.8f));
            for (int i = 0; i < 9; i++)
            {
                float a = i / 9f * Mathf.PI * 2f;
                var from = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 0.35f;
                var mid = new Vector2(Mathf.Cos(a + 0.9f), Mathf.Sin(a + 0.9f)) * 1.45f;
                var to = new Vector2(Mathf.Cos(a + 2f), Mathf.Sin(a + 2f)) * 2.05f;
                p.Curve(from, mid, to, 0.17f, 0.005f, Art.Fade(Painter.Hex(i % 2 == 0 ? 0x8FEBFF : 0xB99CFF), 0.75f));
            }
            p.Ring(centre, 2.05f, 0.09f, Painter.Hex(0x9DEBFF));
            p.Glow(centre, 1.1f, Color.white);
            p.Circle(centre, 0.45f, Painter.Hex(0x070522));
            return p.ToSprite();
        }

        var disc = Painter.Hex(t == 0 ? 0xE9FFF4 : t == 1 ? 0xFFE6A8 : 0xFF6A55);
        var halo = Painter.Hex(t == 0 ? 0x9CF5E4 : t == 1 ? 0xFF8A48 : 0xFF2C48);
        float r = t == 1 ? 2.1f : 1.45f;
        p.Glow(centre, 3.45f, Art.Fade(halo, 0.75f));
        p.Circle(centre, r, disc);
        p.Atop = true;
        p.Glow(new Vector2(0.5f, -0.5f), r * 1.2f, Art.Fade(halo, 0.55f), 1f);
        if (t == 1) return p.ToSprite();
        for (int i = 0; i < 11; i++)
        {
            var at = new Vector2(Painter.Hash(i, 91) - 0.5f, Painter.Hash(i, 92) - 0.5f) * r * 1.6f;
            p.Circle(at, 0.06f + Painter.Hash(i, 93) * 0.24f, Art.Fade(halo, 0.28f));
        }
        return p.ToSprite();
    });

    static Sprite Fog(int t) => Art.Get("fog" + t, () =>
    {
        var p = new Painter(-16f, -2.5f, 16f, 2.5f, 12f);
        p.Wrap = 32f;
        var colour = Painter.Hex(FogColour[t]);
        for (int i = 0; i < 26; i++)
        {
            var at = new Vector2(-16f + i * 32f / 26f, (Painter.Hash(i, 95) - 0.5f) * 1.2f);
            p.Glow(at, 2f + Painter.Hash(i, 96) * 2f, 0.6f + Painter.Hash(i, 97) * 0.9f, Art.Fade(colour, 0.55f), 1.4f);
        }
        return p.ToSprite(0f, -0.3f);
    });

    static Sprite Stars => Art.Get("stars", () =>
    {
        var p = new Painter(-16f, -3f, 16f, 5f, 24f);
        for (int i = 0; i < 170; i++)
        {
            var at = new Vector2(Painter.Hash(i, 101) * 32f - 16f, Painter.Hash(i, 102) * 8f - 3f);
            float r = 0.015f + Painter.Hash(i, 103) * 0.035f;
            p.Circle(at, r, new Color(0.9f, 0.97f, 1f, 0.35f + Painter.Hash(i, 104) * 0.65f));
            if (i % 17 == 0) p.Glow(at, 0.22f, new Color(0.8f, 0.95f, 1f, 0.6f));
        }
        return p.ToSprite();
    });

    // Clear in the middle, darker towards the corners
    static Sprite Vignette => Art.Get("vignette", () =>
    {
        var p = new Painter(-0.5f, -0.5f, 0.5f, 0.5f, 128f);
        p.Each((x, y) => new Color(0f, 0f, 0.02f, 0.66f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.3f, 0.72f,
                                                   Mathf.Sqrt(x * x + y * y)))));
        return p.ToSprite();
    });
}
