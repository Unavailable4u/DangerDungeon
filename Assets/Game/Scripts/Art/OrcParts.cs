using UnityEngine;

// The orc warlord's body, painted piece by piece in side view, facing right. Every piece is drawn
// round its joint and lit as a solid form, so the pieces can be posed like a puppet.
public static class OrcParts
{
    const float PPU = 72f;
    static Vector2 V(float x, float y) => new Vector2(x, y);

    // Muted, worn colours: the only bright things are his eyes and the runes
    static readonly Color Skin = Painter.Hex(0x586343);
    static readonly Color SkinDark = Painter.Hex(0x3B442E);
    static readonly Color Iron = Painter.Hex(0x454955);
    static readonly Color IronDark = Painter.Hex(0x23252F);
    static readonly Color Rust = Painter.Hex(0x61412F);
    static readonly Color Leather = Painter.Hex(0x3A261C);
    static readonly Color Cloth = Painter.Hex(0x45101A);
    static readonly Color Bone = Painter.Hex(0xB9AD92);
    static readonly Color Bronze = Painter.Hex(0x8C6B33);
    static readonly Color Hair = Painter.Hex(0x14100F);
    static readonly Color Paint = Painter.Hex(0x8E1B22);

    public class Part
    {
        public Sprite Sprite, Flash;
    }

    static Painter Sheet(float x0, float y0, float x1, float y1) => new Painter(x0, y0, x1, y1, PPU);

    // Adds one layer of detail: painted alone, rounded by light, then laid on with its shadow
    static void Solid(Painter p, System.Action<Painter> paint, float depth = 0.09f, float light = 0.9f,
                      float shine = 0f, float shadow = 0.45f)
    {
        var sheet = p.Layer();
        paint(sheet);
        sheet.Sculpt(depth, light, shine);
        p.Stamp(sheet, default, shadow);
    }

    static void Rivets(Painter p, Vector2 from, Vector2 to, int count)
    {
        for (int i = 0; i < count; i++)
        {
            var at = Vector2.Lerp(from, to, count == 1 ? 0.5f : i / (count - 1f));
            p.Circle(at, 0.033f, IronDark);
            p.Circle(at + V(-0.008f, 0.01f), 0.017f, Painter.Hex(0x9AA0B0));
        }
    }

    static void Skull(Painter p, Vector2 c, float s)
    {
        p.Circle(c, 0.12f * s, Bone);
        p.Box(c.x - 0.065f * s, c.y - 0.17f * s, c.x + 0.075f * s, c.y - 0.04f * s, Bone, 0.02f * s);
        p.Circle(c + V(-0.04f, -0.01f) * s, 0.033f * s, Hair);
        p.Circle(c + V(0.058f, -0.01f) * s, 0.033f * s, Hair);
        for (int i = 0; i < 3; i++)
            p.Limb(c + V(-0.035f + i * 0.035f, -0.1f) * s, c + V(-0.035f + i * 0.035f, -0.17f) * s, 0.006f, 0.006f, Hair);
    }

    static void Rim(Painter p)
    {
        p.Rim(new Color(1f, 0.42f, 0.5f, 0.75f), -0.9f, 0.4f, 0.035f);     // the red hall behind him
        p.Rim(new Color(1f, 0.86f, 0.66f, 0.35f), 0.9f, 0.45f, 0.028f);
    }

    static Part Make(string key, float x0, float y0, float x1, float y1, System.Action<Painter> draw)
    {
        var sheet = default(Painter);
        var part = new Part
        {
            Sprite = Art.Get("orc " + key, () =>
            {
                sheet = Sheet(x0, y0, x1, y1);
                draw(sheet);
                Rim(sheet);
                return sheet.ToSprite();
            })
        };
        part.Flash = Art.Get("orc flash " + key, () =>
        {
            if (sheet == null)
            {
                sheet = Sheet(x0, y0, x1, y1);
                draw(sheet);
            }
            sheet.Silhouette(Color.white);
            return sheet.ToSprite();
        });
        return part;
    }

    // ---- Torso: pivot at the pelvis ----

    public static Part Torso => Make("torso", -1.3f, -0.35f, 1.2f, 2.2f, DrawTorso);

    static void DrawTorso(Painter p)
    {
        Solid(p, s =>
        {
            s.Poly(Skin, V(-0.42f, -0.08f), V(-0.62f, 0.45f), V(-0.92f, 1.05f), V(-0.86f, 1.55f), V(-0.5f, 1.88f),
                   V(0.02f, 1.98f), V(0.42f, 1.8f), V(0.78f, 1.4f), V(0.76f, 1.02f), V(0.52f, 0.7f), V(0.56f, 0.3f),
                   V(0.42f, -0.08f));
            s.Ellipse(V(0.34f, 1.3f), 0.45f, 0.37f, Skin, -12f);
            s.Atop = true;
            s.Grain(0.12f, 0.07f, 21);
            for (int i = 0; i < 3; i++)
                s.Curve(V(0.18f, 0.62f - i * 0.17f), V(0.36f, 0.56f - i * 0.17f), V(0.52f, 0.64f - i * 0.17f),
                        0.022f, 0.008f, SkinDark);
            s.Limb(V(0.3f, 0.95f), V(0.55f, 0.72f), 0.014f, 0.005f, Painter.Hex(0x8C7A66));
            s.Limb(V(0.42f, 0.93f), V(0.36f, 0.78f), 0.01f, 0.01f, Painter.Hex(0x8C7A66));
        }, 0.24f, 1.25f, 0.04f, 0f);

        // Overlapping back plates, dented and rusted
        for (int i = 0; i < 3; i++)
        {
            float y = 0.55f + i * 0.42f, x = -0.62f - i * 0.13f;
            Solid(p, s =>
            {
                s.Poly(Iron, V(x - 0.14f, y), V(x - 0.1f, y + 0.5f), V(x + 0.3f, y + 0.62f), V(x + 0.52f, y + 0.34f),
                       V(x + 0.34f, y + 0.02f));
                s.Atop = true;
                s.Glow(V(x + 0.05f, y + 0.14f), 0.26f, Art.Fade(Rust, 0.95f), 1f);
                s.Grain(0.2f, 0.06f, 30 + i);
                s.Atop = false;
                Rivets(s, V(x + 0.02f, y + 0.08f), V(x + 0.34f, y + 0.12f), 3);
            }, 0.08f, 1.1f, 0.22f);
        }

        // Strap and breast plate
        Solid(p, s =>
        {
            s.Limb(V(-0.55f, 1.72f), V(0.45f, 0.32f), 0.09f, 0.09f, Leather);
            Rivets(s, V(-0.3f, 1.37f), V(0.3f, 0.53f), 5);
        }, 0.04f);
        Solid(p, s =>
        {
            s.Poly(Iron, V(0.08f, 1.68f), V(0.5f, 1.74f), V(0.84f, 1.38f), V(0.82f, 1.02f), V(0.5f, 0.86f), V(0.1f, 1.06f));
            s.Atop = true;
            s.Grain(0.18f, 0.05f, 41);
            s.Limb(V(0.45f, 1.62f), V(0.72f, 1.1f), 0.012f, 0.004f, Painter.Hex(0x8A90A2));
            s.Limb(V(0.2f, 1.28f), V(0.4f, 1.12f), 0.01f, 0.003f, IronDark);
            s.Atop = false;
            s.Curve(V(0.1f, 1.08f), V(0.42f, 0.88f), V(0.82f, 1.04f), 0.035f, 0.035f, Bronze);
            s.Curve(V(0.1f, 1.65f), V(0.52f, 1.76f), V(0.82f, 1.38f), 0.035f, 0.035f, Bronze);
            Skull(s, V(0.5f, 1.36f), 1.05f);
        }, 0.13f, 1.1f, 0.3f);

        // Necklace of fangs
        for (int i = 0; i < 6; i++)
        {
            float t = i / 5f;
            var at = V(-0.02f + t * 0.66f, 1.83f - Mathf.Sin(t * 2.6f) * 0.2f - t * 0.18f);
            p.Curve(at, at + V(0.04f, -0.09f), at + V(0.0f, -0.19f), 0.034f, 0.003f, Bone);
        }

        // War belt
        Solid(p, s =>
        {
            s.Poly(Leather, V(-0.54f, 0.02f), V(0.52f, 0.02f), V(0.55f, 0.3f), V(-0.58f, 0.3f));
            Rivets(s, V(-0.46f, 0.16f), V(0.18f, 0.16f), 5);
            s.Circle(V(0.4f, 0.14f), 0.17f, Bronze);
            Skull(s, V(0.4f, 0.17f), 0.85f);
        }, 0.07f, 1f, 0.12f);
    }

    // ---- Head: pivot at the root of the neck ----

    public static Part Head => Make("head", -1.15f, -0.55f, 1.2f, 1.5f, DrawHead);

    static void DrawHead(Painter p)
    {
        Solid(p, s =>
        {
            // Mane falling down his back
            for (int i = 0; i < 9; i++)
            {
                var root = V(-0.05f - i * 0.012f, 0.72f - i * 0.045f);
                s.Curve(root, root + V(-0.45f - i * 0.03f, 0.1f - i * 0.02f),
                        root + V(-0.62f - Painter.Hash(i, 3) * 0.3f, -0.45f - i * 0.04f), 0.07f, 0.004f, Hair);
            }
        }, 0.04f, 1.4f, 0.1f, 0f);

        Solid(p, s =>
        {
            s.Limb(V(-0.08f, -0.08f), V(0.18f, 0.3f), 0.29f, 0.24f, Skin);      // bull neck
            s.Ellipse(V(0.2f, 0.45f), 0.38f, 0.34f, Skin);
            s.Poly(Skin, V(0.3f, 0.66f), V(0.66f, 0.55f), V(0.68f, 0.46f), V(0.52f, 0.44f), V(0.62f, 0.38f),
                   V(0.71f, 0.3f), V(0.62f, 0.22f), V(0.3f, 0.2f));              // brow and flat nose
            s.Atop = true;
            s.Grain(0.13f, 0.05f, 51);
            s.Limb(V(0.62f, 0.27f), V(0.67f, 0.28f), 0.022f, 0.022f, Hair);    // nostril
            s.Poly(Paint, V(0.06f, 0.74f), V(0.22f, 0.76f), V(0.56f, 0.32f), V(0.47f, 0.27f));   // war paint
            s.Limb(V(0.3f, 0.6f), V(0.62f, 0.52f), 0.035f, 0.025f, SkinDark);  // scowl
            s.Ellipse(V(0.45f, 0.45f), 0.085f, 0.055f, Hair, -12f);
        }, 0.13f, 1.15f, 0.06f);

        // Torn ear with an iron ring
        Solid(p, s =>
        {
            s.Poly(Skin, V(0.04f, 0.54f), V(-0.46f, 0.72f), V(-0.24f, 0.55f), V(-0.3f, 0.48f), V(0.02f, 0.34f));
            s.Limb(V(-0.18f, 0.58f), V(0.0f, 0.46f), 0.03f, 0.02f, SkinDark);
            s.Ring(V(-0.1f, 0.34f), 0.07f, 0.028f, Painter.Hex(0x9AA0B0));
        }, 0.05f);

        // Half helm with one great horn and one broken
        Solid(p, s =>
        {
            s.Curve(V(0.28f, 0.78f), V(0.3f, 1.1f), V(0.52f, 1.14f), 0.09f, 0.055f, Painter.Hex(0x6E6553));
        }, 0.05f, 1f, 0.1f, 0f);
        Solid(p, s =>
        {
            s.Poly(Iron, V(-0.2f, 0.56f), V(-0.12f, 0.8f), V(0.14f, 0.92f), V(0.45f, 0.82f), V(0.66f, 0.62f),
                   V(0.57f, 0.57f), V(0.36f, 0.68f), V(0.06f, 0.62f));
            s.Atop = true;
            s.Grain(0.2f, 0.05f, 61);
            s.Glow(V(0.0f, 0.7f), 0.22f, Art.Fade(Rust, 0.85f), 1f);
            s.Atop = false;
            s.Curve(V(-0.16f, 0.62f), V(0.2f, 0.72f), V(0.62f, 0.6f), 0.035f, 0.03f, Bronze);
            s.Poly(IronDark, V(0.02f, 0.86f), V(0.12f, 1.08f), V(0.22f, 0.9f));
        }, 0.09f, 1.15f, 0.3f);
        Solid(p, s =>
        {
            var horn = Painter.Hex(0x8D8068);
            s.Curve(V(0.0f, 0.74f), V(-0.42f, 1.0f), V(-0.22f, 1.3f), 0.14f, 0.09f, horn);
            s.Curve(V(-0.22f, 1.3f), V(0.0f, 1.5f), V(0.46f, 1.26f), 0.09f, 0.008f, Painter.Hex(0xC4B89C));
            s.Atop = true;
            for (int i = 0; i < 4; i++)
                s.Limb(V(-0.3f + i * 0.02f, 0.9f + i * 0.11f), V(-0.08f + i * 0.01f, 0.86f + i * 0.13f), 0.012f, 0.012f, Leather);
        }, 0.07f, 1.1f, 0.14f);
    }

    // The lower jaw, hinged, so that he can roar
    public static Part Jaw => Make("jaw", -0.2f, -0.4f, 0.8f, 0.6f, DrawJaw);

    static void DrawJaw(Painter p)
    {
        Solid(p, s =>
        {
            s.Poly(Skin, V(-0.08f, 0.14f), V(0.1f, 0.06f), V(0.4f, 0.08f), V(0.62f, 0.06f), V(0.68f, -0.04f),
                   V(0.54f, -0.21f), V(0.22f, -0.24f), V(-0.04f, -0.1f));
            s.Atop = true;
            s.Grain(0.12f, 0.05f, 55);
            s.Limb(V(0.18f, 0.06f), V(0.6f, 0.06f), 0.025f, 0.025f, Hair);
        }, 0.09f, 1.15f, 0.05f, 0f);
        for (int i = 0; i < 3; i++)
        {
            var at = V(0.26f + i * 0.09f, 0.06f);
            p.Poly(Bone, at, at + V(0.06f, 0f), at + V(0.03f, 0.075f));
        }
        Solid(p, s =>
        {
            s.Curve(V(0.52f, -0.02f), V(0.74f, 0.08f), V(0.69f, 0.4f), 0.075f, 0.006f, Painter.Hex(0xD6CBAE));
            s.Ring(V(0.66f, 0.09f), 0.05f, 0.03f, Bronze);
        }, 0.035f, 0.9f, 0.3f);
    }

    // ---- Arms: pivot at the upper joint, hanging down ----

    public static Part UpperArm => Make("upper arm", -0.5f, -1.15f, 0.5f, 0.4f, p =>
    {
        Solid(p, s =>
        {
            s.Limb(V(0f, 0f), V(0.02f, -0.82f), 0.27f, 0.17f, Skin);
            s.Ellipse(V(0.07f, -0.34f), 0.27f, 0.32f, Skin, 8f);
            s.Ellipse(V(-0.07f, -0.22f), 0.2f, 0.27f, Skin, -10f);
            s.Atop = true;
            s.Grain(0.13f, 0.06f, 71);
            for (int i = 0; i < 3; i++)
                s.Limb(V(0.04f + i * 0.06f, -0.16f - i * 0.04f), V(0.14f + i * 0.06f, -0.42f - i * 0.02f),
                       0.014f, 0.004f, Paint);
        }, 0.15f, 1.3f, 0.05f, 0f);
        Solid(p, s =>
        {
            s.Limb(V(-0.19f, -0.62f), V(0.22f, -0.6f), 0.055f, 0.055f, Bronze);
            Rivets(s, V(-0.1f, -0.62f), V(0.14f, -0.61f), 3);
        }, 0.04f, 1f, 0.3f);
    });

    public static Part ForeArm => Make("forearm", -0.55f, -1.2f, 0.55f, 0.3f, p =>
    {
        Solid(p, s => s.Limb(V(0f, 0f), V(0f, -0.78f), 0.2f, 0.14f, Skin), 0.11f, 1.2f, 0.04f, 0f);
        Solid(p, s =>
        {
            s.Poly(Iron, V(-0.21f, -0.2f), V(0.22f, -0.16f), V(0.19f, -0.68f), V(-0.17f, -0.7f));
            s.Atop = true;
            s.Grain(0.18f, 0.05f, 81);
            s.Atop = false;
            for (int i = 0; i < 3; i++)
            {
                float y = -0.26f - i * 0.15f;
                s.Poly(IronDark, V(-0.18f, y + 0.02f), V(-0.4f, y + 0.08f), V(-0.17f, y - 0.09f));
            }
            s.Limb(V(-0.2f, -0.19f), V(0.21f, -0.15f), 0.035f, 0.035f, Bronze);
            s.Limb(V(-0.17f, -0.68f), V(0.19f, -0.66f), 0.035f, 0.035f, Bronze);
        }, 0.09f, 1.15f, 0.28f);
        Solid(p, s =>
        {
            s.Circle(V(0f, -0.82f), 0.19f, Skin);
            s.Atop = true;
            for (int i = 0; i < 3; i++)
                s.Limb(V(0.02f, -0.74f - i * 0.085f), V(0.19f, -0.75f - i * 0.085f), 0.012f, 0.012f, SkinDark);
        }, 0.09f, 1.2f, 0.04f);
    });

    // ---- Shoulder armour: pivot at the shoulder ----

    public static Part Pauldron => Make("pauldron", -0.85f, -0.6f, 0.75f, 0.95f, DrawPauldron);

    static Painter PauldronSheet()
    {
        var sheet = Sheet(-0.85f, -0.6f, 0.75f, 0.95f);
        DrawPauldron(sheet);
        return sheet;
    }

    static void DrawPauldron(Painter p)
    {
        // Spikes behind the plates
        Solid(p, s =>
        {
            s.Curve(V(-0.3f, 0.2f), V(-0.62f, 0.45f), V(-0.66f, 0.82f), 0.11f, 0.004f, Painter.Hex(0x9C9078));
            s.Curve(V(-0.02f, 0.28f), V(-0.14f, 0.62f), V(-0.04f, 0.9f), 0.1f, 0.004f, Painter.Hex(0xB9AD92));
            s.Curve(V(0.24f, 0.22f), V(0.34f, 0.46f), V(0.55f, 0.56f), 0.085f, 0.004f, Painter.Hex(0x9C9078));
        }, 0.04f, 1.1f, 0.2f, 0f);
        for (int i = 2; i >= 0; i--)
        {
            float y = 0.02f - i * 0.17f, wide = 0.48f - i * 0.06f;
            Solid(p, s =>
            {
                s.Ellipse(V(-0.02f, y), wide, 0.3f - i * 0.04f, i == 1 ? IronDark : Iron, -6f);
                s.Atop = true;
                s.Grain(0.18f, 0.05f, 90 + i);
                s.Glow(V(-0.2f, y - 0.1f), 0.22f, Art.Fade(Rust, 0.8f), 1f);
                s.Atop = false;
                s.Curve(V(-wide + 0.04f, y - 0.05f), V(0f, y - 0.36f + i * 0.04f), V(wide - 0.06f, y - 0.1f),
                        0.028f, 0.028f, Bronze);
                Rivets(s, V(-wide * 0.5f, y - 0.11f), V(wide * 0.45f, y - 0.14f), 3);
            }, 0.11f, 1.15f, 0.3f);
        }
        Solid(p, s => Skull(s, V(0.08f, 0.08f), 1.5f), 0.06f, 0.9f, 0.1f);
    }

    // ---- Legs ----

    public static Part Thigh => Make("thigh", -0.55f, -1.15f, 0.55f, 0.4f, p =>
    {
        Solid(p, s =>
        {
            s.Limb(V(0f, 0f), V(0f, -0.85f), 0.3f, 0.19f, Skin);
            s.Ellipse(V(0.05f, -0.42f), 0.28f, 0.33f, Skin, 6f);
            s.Atop = true;
            s.Grain(0.13f, 0.06f, 101);
        }, 0.15f, 1.3f, 0.04f, 0f);
        Solid(p, s =>      // ragged hide breeches
        {
            s.Poly(Painter.Hex(0x4A3428), V(-0.33f, 0.12f), V(0.33f, 0.12f), V(0.31f, -0.42f), V(0.17f, -0.32f),
                   V(0.06f, -0.55f), V(-0.08f, -0.36f), V(-0.2f, -0.52f), V(-0.31f, -0.3f));
            s.Atop = true;
            s.Grain(0.3f, 0.04f, 102);
        }, 0.09f, 1.2f);
        Solid(p, s =>
        {
            s.Limb(V(-0.22f, -0.56f), V(0.24f, -0.48f), 0.045f, 0.045f, Leather);
            Rivets(s, V(-0.12f, -0.55f), V(0.16f, -0.5f), 3);
        }, 0.035f);
    });

    public static Part Shin => Make("shin", -0.55f, -1.05f, 0.75f, 0.35f, p =>
    {
        Solid(p, s => s.Limb(V(0f, 0f), V(0f, -0.74f), 0.2f, 0.14f, SkinDark), 0.1f, 1.2f, 0f, 0f);
        Solid(p, s =>      // greave and knee guard
        {
            s.Poly(Iron, V(-0.15f, -0.08f), V(0.24f, -0.06f), V(0.2f, -0.72f), V(-0.14f, -0.72f));
            s.Ellipse(V(0.07f, 0f), 0.21f, 0.2f, Iron);
            s.Atop = true;
            s.Grain(0.18f, 0.05f, 111);
            s.Atop = false;
            s.Poly(IronDark, V(0.2f, 0.08f), V(0.48f, 0.06f), V(0.22f, -0.1f));
            s.Ring(V(0.07f, 0f), 0.11f, 0.028f, Bronze);
            s.Limb(V(-0.14f, -0.66f), V(0.2f, -0.66f), 0.04f, 0.04f, Bronze);
        }, 0.09f, 1.2f, 0.32f);
    });

    // Iron boot, pivot at the ankle; it stays flat on the floor whatever the leg does
    public static Part Boot => Make("boot", -0.45f, -0.35f, 0.75f, 0.3f, p =>
    {
        Solid(p, s =>
        {
            s.Poly(IronDark, V(-0.19f, 0.13f), V(0.17f, 0.13f), V(0.22f, -0.07f), V(0.5f, -0.17f), V(0.53f, -0.28f),
                   V(-0.25f, -0.28f));
            s.Atop = true;
            s.Grain(0.2f, 0.05f, 115);
            s.Atop = false;
            s.Limb(V(-0.18f, 0.08f), V(0.18f, 0.08f), 0.05f, 0.05f, Leather);
            s.Limb(V(-0.2f, -0.25f), V(0.5f, -0.25f), 0.03f, 0.03f, Iron);
            s.Poly(Bone, V(0.4f, -0.13f), V(0.68f, -0.16f), V(0.45f, -0.22f));
        }, 0.08f, 1.25f, 0.25f, 0f);
    });

    // Loincloth and hanging armour, pivot at the pelvis
    public static Part Tasset => Make("tasset", -0.85f, -1.25f, 0.85f, 0.35f, p =>
    {
        for (int i = 0; i < 4; i++)
        {
            float x = -0.56f + i * 0.2f;
            Solid(p, s =>
            {
                s.Poly(Leather, V(x, 0.12f), V(x + 0.2f, 0.12f), V(x + 0.17f - i * 0.01f, -0.56f), V(x + 0.07f, -0.66f),
                       V(x - 0.05f, -0.54f));
                Rivets(s, V(x + 0.09f, -0.06f), V(x + 0.07f, -0.46f), 3);
            }, 0.045f, 1f, 0.05f);
        }
        Solid(p, s =>
        {
            s.Poly(Cloth, V(0.14f, 0.1f), V(0.54f, 0.1f), V(0.62f, -0.82f), V(0.52f, -0.68f), V(0.45f, -1.04f),
                   V(0.34f, -0.82f), V(0.22f, -0.96f), V(0.16f, -0.6f));
            s.Atop = true;
            s.Grain(0.22f, 0.07f, 121);
            s.Limb(V(0.26f, 0f), V(0.33f, -0.76f), 0.02f, 0.02f, Painter.Hex(0x2A080F));
            s.Limb(V(0.45f, 0f), V(0.5f, -0.6f), 0.022f, 0.022f, Painter.Hex(0x2A080F));
            s.Ring(V(0.36f, -0.34f), 0.09f, 0.025f, Bronze);
        }, 0.08f, 1.1f);
    });

    // A torn war cloak with a fur collar, pivot at the top of his back
    public static Part Cape => Make("cape", -2f, -3.2f, 0.7f, 0.5f, p =>
    {
        Solid(p, s =>
        {
            s.Poly(Painter.Hex(0x35101A), V(-0.2f, 0.1f), V(0.4f, -0.05f), V(-0.15f, -1.2f), V(-0.1f, -2.75f),
                   V(-0.35f, -2.35f), V(-0.55f, -2.9f), V(-0.72f, -2.4f), V(-1.05f, -3.0f), V(-1.08f, -2.35f),
                   V(-1.55f, -2.65f), V(-1.35f, -1.95f), V(-1.8f, -2.05f), V(-1.2f, -1.0f), V(-0.72f, -0.2f));
            s.Atop = true;
            for (int i = 0; i < 4; i++)
                s.Curve(V(-0.3f - i * 0.1f, -0.3f), V(-0.5f - i * 0.25f, -1.3f), V(-0.25f - i * 0.38f, -2.7f),
                        0.04f, 0.09f, Painter.Hex(i % 2 == 0 ? 0x1C070D : 0x4A1724));
            s.Grain(0.2f, 0.09f, 131);
        }, 0.16f, 0.9f, 0f, 0f);
        Solid(p, s =>
        {
            for (int i = 0; i < 46; i++)
            {
                var at = V(-0.72f + Painter.Hash(i, 1) * 0.98f, -0.14f + Painter.Hash(i, 2) * 0.3f);
                var colour = Painter.Hex(Painter.Hash(i, 3) > 0.5f ? 0x4B3D36 : 0x2C231F);
                s.Curve(at, at + V(-0.14f, 0f), at + V(-0.26f, -0.16f - Painter.Hash(i, 4) * 0.2f), 0.085f, 0.004f, colour);
            }
        }, 0.05f, 1.3f);
    });

    // ---- The great axe: pivot at the grip, haft pointing up ----

    public static Part Axe => Make("axe", -1.15f, -1.05f, 1.3f, 2.75f, p =>
    {
        Solid(p, s =>
        {
            s.Limb(V(0f, -0.78f), V(0f, 2.05f), 0.085f, 0.1f, Painter.Hex(0x3B2A20));
            s.Atop = true;
            for (int i = 0; i < 9; i++)
                s.Limb(V(-0.1f, -0.5f + i * 0.085f), V(0.1f, -0.44f + i * 0.085f), 0.02f, 0.02f, Leather);
        }, 0.05f, 1.1f, 0.1f, 0f);
        Solid(p, s =>
        {
            s.Poly(IronDark, V(-0.12f, -0.72f), V(0.12f, -0.72f), V(0f, -1.02f));
            s.Circle(V(0f, -0.68f), 0.13f, Bronze);
        }, 0.04f, 1f, 0.3f);
        // Two bearded blades, the leading one larger
        Solid(p, s =>
        {
            s.Poly(Iron, V(0.06f, 1.98f), V(0.45f, 2.14f), V(0.78f, 2.5f), V(1.04f, 2.12f), V(1.12f, 1.68f),
                   V(0.98f, 1.22f), V(0.66f, 0.92f), V(0.56f, 1.34f), V(0.3f, 1.46f), V(0.06f, 1.42f));
            s.Poly(Iron, V(-0.06f, 1.96f), V(-0.38f, 2.08f), V(-0.68f, 2.32f), V(-0.86f, 1.86f), V(-0.82f, 1.4f),
                   V(-0.56f, 1.14f), V(-0.42f, 1.46f), V(-0.06f, 1.46f));
            s.Atop = true;
            s.Grain(0.2f, 0.06f, 141);
            s.Glow(V(0.4f, 1.7f), 0.42f, Art.Fade(IronDark, 0.9f), 1f);
            s.Glow(V(-0.36f, 1.68f), 0.34f, Art.Fade(IronDark, 0.9f), 1f);
        }, 0.13f, 1.2f, 0.4f);
        // Honed edges, nicked from use
        var edge = Painter.Hex(0xC9CEDC);
        p.Curve(V(0.78f, 2.47f), V(1.2f, 1.9f), V(0.98f, 1.24f), 0.012f, 0.045f, edge);
        p.Curve(V(0.98f, 1.24f), V(0.86f, 1.04f), V(0.67f, 0.94f), 0.045f, 0.006f, edge);
        p.Curve(V(-0.67f, 2.29f), V(-0.96f, 1.76f), V(-0.57f, 1.16f), 0.01f, 0.03f, edge);
        p.Poly(Hair, V(1.13f, 1.86f), V(0.94f, 1.77f), V(1.14f, 1.7f));
        p.Poly(Hair, V(1.04f, 1.42f), V(0.9f, 1.42f), V(1.02f, 1.32f));
        Solid(p, s =>
        {
            s.Box(-0.17f, 1.34f, 0.17f, 2.08f, IronDark, 0.05f);
            s.Poly(Iron, V(-0.13f, 2.06f), V(0f, 2.68f), V(0.13f, 2.06f));
            s.Limb(V(-0.17f, 1.4f), V(0.17f, 1.4f), 0.035f, 0.035f, Bronze);
            s.Limb(V(-0.17f, 2.02f), V(0.17f, 2.02f), 0.035f, 0.035f, Bronze);
            Skull(s, V(0f, 1.73f), 1.15f);
        }, 0.07f, 1.1f, 0.3f);
    });

    // White, to be tinted: the runes that burn brighter before he swings
    public static Sprite Runes => Art.Get("orc runes", () =>
    {
        var p = Sheet(-1.15f, -1.05f, 1.3f, 2.75f);
        for (int i = 0; i < 4; i++)
        {
            var at = V(0.62f + (i % 2) * 0.09f, 1.36f + i * 0.24f);
            p.Glow(at, 0.17f, Art.Fade(Color.white, 0.55f));
            p.Limb(at + V(-0.06f, -0.07f), at + V(0.02f, 0.07f), 0.014f, 0.014f, Color.white);
            p.Limb(at, at + V(0.075f, 0.02f * (i % 2 * 2 - 1)), 0.012f, 0.008f, Color.white);
        }
        p.Glow(V(-0.56f, 1.72f), 0.3f, Art.Fade(Color.white, 0.4f));
        p.Limb(V(-0.62f, 1.5f), V(-0.5f, 1.95f), 0.016f, 0.016f, Color.white);
        p.Limb(V(-0.7f, 1.76f), V(-0.48f, 1.7f), 0.012f, 0.012f, Color.white);
        return p.ToSprite();
    });

    // White, to be tinted
    public static Sprite Eye => Art.Get("orc eye", () =>
    {
        var p = Sheet(-0.35f, -0.25f, 0.35f, 0.25f);
        p.Glow(Vector2.zero, 0.24f, 0.17f, Art.Fade(Color.white, 0.8f));
        p.Poly(Color.white, V(-0.065f, 0.02f), V(0.07f, -0.015f), V(0.04f, -0.045f), V(-0.04f, -0.035f));
        return p.ToSprite();
    });

    // The iron guard that hangs in the air before the spot he protects
    public static Sprite Guard => Art.Get("orc guard", () =>
    {
        var p = Sheet(-0.6f, -0.8f, 0.6f, 0.8f);
        Solid(p, s =>
        {
            s.Poly(Iron, V(-0.34f, 0.55f), V(0f, 0.68f), V(0.34f, 0.55f), V(0.3f, -0.18f), V(0f, -0.7f), V(-0.3f, -0.18f));
            s.Atop = true;
            s.Grain(0.2f, 0.06f, 151);
            s.Glow(V(-0.15f, -0.2f), 0.3f, Art.Fade(Rust, 0.85f), 1f);
        }, 0.17f, 1.3f, 0.35f, 0f);
        var rim = Painter.Hex(0x9BEFFF);
        p.Curve(V(-0.34f, 0.55f), V(0f, 0.74f), V(0.34f, 0.55f), 0.03f, 0.03f, rim);
        p.Curve(V(-0.34f, 0.55f), V(-0.36f, -0.2f), V(0f, -0.7f), 0.03f, 0.02f, rim);
        p.Curve(V(0.34f, 0.55f), V(0.36f, -0.2f), V(0f, -0.7f), 0.03f, 0.02f, rim);
        Solid(p, s => Skull(s, V(0f, 0.12f), 2.1f), 0.08f, 0.9f, 0.1f);
        p.Glow(V(-0.08f, 0.1f), 0.11f, rim);
        p.Glow(V(0.12f, 0.1f), 0.11f, rim);
        return p.ToSprite();
    });

    // Head and shoulders, for the death screen
    public static Texture2D Portrait => Art.Get("orc portrait", () =>
    {
        var p = new Painter(-1.45f, -0.5f, 1.55f, 1.95f, PPU);
        p.Glow(V(0.1f, 0.7f), 1.45f, 1.2f, new Color(0.6f, 0.06f, 0.12f, 0.7f), 1.4f);
        var body = p.Layer();
        var torso = new Painter(-1.3f, -0.35f, 1.2f, 2.2f, PPU);
        DrawTorso(torso);
        body.Stamp(torso, V(-0.28f, -1.68f));
        var head = new Painter(-1.15f, -0.55f, 1.2f, 1.5f, PPU);
        DrawHead(head);
        body.Stamp(head, default, 0.5f);
        var jaw = new Painter(-0.2f, -0.4f, 0.8f, 0.6f, PPU);
        DrawJaw(jaw);
        body.Stamp(jaw, V(0.02f, 0.1f), 0.4f);
        // His spiked shoulder, half in frame
        body.Stamp(PauldronSheet(), V(-0.42f, -0.22f), 0.5f);
        Rim(body);
        body.Glow(V(0.45f, 0.45f), 0.24f, 0.17f, new Color(1f, 0.45f, 0.1f, 0.9f));
        body.Poly(Painter.Hex(0xFFE3A8), V(0.385f, 0.47f), V(0.52f, 0.435f), V(0.49f, 0.405f), V(0.41f, 0.415f));
        body.FadeBelow(-0.45f, 0.05f);
        p.Stamp(body);
        return p.ToSprite();
    }).texture;
}
