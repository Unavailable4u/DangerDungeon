using UnityEngine;

// The lesser dungeon folk: a goblin cutthroat, a skeleton swordsman, a shadow demon, and the
// heavy knight that wears the armour. Each has a walk and a strike.
public class MonsterArt : MonoBehaviour
{
    enum Look { Demon, Goblin, Skeleton, Knight }

    const float PPU = 80f;
    const float FeetBelow = 0.6f;       // the monster's position is the middle of its hit box
    const float StrikeTime = 0.36f;

    Monster monster;
    SpriteRenderer body, flash, aura;
    float lastX, step;
    int shown;

    static Vector2 V(float x, float y) => new Vector2(x, y);
    static Vector2 Down(float angle) => new Vector2(Mathf.Sin(angle), -Mathf.Cos(angle));

    public void Init(Monster owner)
    {
        monster = owner;
        var feet = new Vector2(0f, -FeetBelow);
        aura = Art.Scaled(transform, "Aura", Fx.Dot, new Vector2(0f, 0.05f), new Vector2(2.4f, 2.2f),
                          Art.Fade(Palette.Danger, 0.16f), Layer.Monster - 1);
        body = Art.Add(transform, "Monster art", null, feet, Layer.Monster);
        flash = Art.Add(transform, "Flash", null, feet, Layer.Monster + 1);
        flash.enabled = false;
        lastX = transform.position.x;
    }

    bool warmed;

    // All twelve frames at once when the monster is first seen by the game, to avoid stutters later
    void Warm()
    {
        warmed = true;
        for (int i = 0; i < 12; i++) Frame(Kind, i);
    }

    // Set after creation, so it is read each time rather than stored
    Look Kind => monster.Armoured ? Look.Knight
               : monster.Kind == MonsterKind.Goblin ? Look.Goblin
               : monster.Kind == MonsterKind.Skeleton ? Look.Skeleton : Look.Demon;

    void LateUpdate()
    {
        if (monster == null) return;
        if (!warmed) Warm();
        float x = transform.position.x;
        float moved = x - lastX;
        lastX = x;
        bool stunned = monster.Flashing;
        if (!stunned && Mathf.Abs(moved) < 1f) step = Mathf.Repeat(step + Mathf.Abs(moved) / 1.1f, 1f);

        float since = Time.time - monster.AttackedAt;
        shown = since < StrikeTime ? 8 + Mathf.Min(3, (int)(since / (StrikeTime / 4f))) : (int)(step * 8f) % 8;

        body.sprite = Frame(Kind, shown);
        body.flipX = monster.Facing < 0;
        flash.enabled = stunned;
        if (stunned)
        {
            flash.sprite = Flash(Kind, shown);
            flash.flipX = body.flipX;
        }

        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * (monster.Alerted ? 11f : 5f));
        aura.color = Monster.Enraged ? new Color(1f, 0.55f, 0f, 0.4f + 0.2f * pulse)
                                     : Art.Fade(Palette.Danger, (monster.Alerted ? 0.26f : 0.08f) + 0.1f * pulse);
        body.color = Monster.Enraged ? new Color(1f, 0.82f, 0.7f) : Color.white;
    }

    // Cut in two where it stood
    public void Slain(int direction)
    {
        var whole = Frame(Kind, shown);
        var texture = whole.texture;
        int cut = Mathf.RoundToInt(texture.height * 0.4f);
        var feet = (Vector2)transform.position + Vector2.down * FeetBelow;
        float footPixel = 0.1f * PPU, middle = 1.1f * PPU;

        string key = Kind + " " + shown;
        var low = Art.Get(key + " low", () => Sprite.Create(texture, new Rect(0f, 0f, texture.width, cut),
                              V(middle / texture.width, 0.5f), PPU, 0, SpriteMeshType.FullRect));
        var high = Art.Get(key + " high", () => Sprite.Create(texture, new Rect(0f, cut, texture.width, texture.height - cut),
                              V(middle / texture.width, 0.3f), PPU, 0, SpriteMeshType.FullRect));
        var lowAt = feet + Vector2.up * ((cut * 0.5f - footPixel) / PPU);
        var highAt = feet + Vector2.up * ((cut + (texture.height - cut) * 0.3f - footPixel) / PPU);
        Fx.Cleave(high, low, highAt, lowAt, monster.Facing < 0, direction);
    }

    static Painter Sheet() => new Painter(-1.1f, -0.1f, 1.55f, 2.35f, PPU);

    // The white copy for hit flashes is made from the same painting, so nothing is painted twice
    static Sprite Frame(Look look, int frame) => Art.Get(look + " " + frame, () =>
    {
        var p = Sheet();
        Draw(p, look, frame);
        var picture = p.ToSprite();
        p.Silhouette(Art.Fade(Color.white, 0.9f));
        Art.Get(look + " flash " + frame, () => p.ToSprite());
        return picture;
    });

    static Sprite Flash(Look look, int frame)
    {
        Frame(look, frame);
        return Art.Get(look + " flash " + frame, () => Frame(look, frame));
    }

    // Frames 0-7 walk, 8-11 strike
    static void Draw(Painter p, Look look, int frame)
    {
        float phase = frame < 8 ? frame / 8f : 0.1f;
        int blow = frame - 8;
        var rim = look == Look.Demon ? Painter.Hex(0xFF4D6A) : look == Look.Goblin ? Painter.Hex(0xD8FF9A)
                : look == Look.Skeleton ? Painter.Hex(0xFFF0CC) : Painter.Hex(0xBFE3FF);
        if (look == Look.Demon)
        {
            float lunge = blow < 0 ? 0f : new[] { -0.6f, 1.2f, 1.4f, 0.5f }[blow];
            Demon(p, phase, lunge);
            p.Rim(Art.Fade(rim, 0.8f), -0.6f, 0.8f, 0.03f);
            DemonEyes(p, phase, lunge);
            return;
        }
        Fighter(p, look, phase, blow, rim);
    }

    static void Solid(Painter p, System.Action<Painter> paint, float depth = 0.05f, float light = 1.1f)
    {
        var sheet = p.Layer();
        paint(sheet);
        sheet.Sculpt(depth, light, 0.08f);
        p.Stamp(sheet, default, 0.4f);
    }

    // The three that walk on two legs
    static void Fighter(Painter p, Look look, float phase, int blow, Color rim)
    {
        bool goblin = look == Look.Goblin, bones = look == Look.Skeleton, knight = look == Look.Knight;
        float t = phase * Mathf.PI * 2f;
        float leg = goblin ? 0.25f : knight ? 0.38f : 0.34f;
        float thick = goblin ? 0.075f : knight ? 0.15f : 0.052f;
        var skin = goblin ? Painter.Hex(0x64783C) : bones ? Painter.Hex(0xC2B79A) : Painter.Hex(0x3B4460);
        var far = Color.Lerp(skin, Color.black, 0.45f);
        var cloth = goblin ? Painter.Hex(0x4A2B1C) : bones ? Painter.Hex(0x4D121C) : Painter.Hex(0x3A0E1C);
        float lunge = blow < 0 ? 0f : new[] { -0.08f, 0.14f, 0.18f, 0.06f }[blow];

        var hip = V(lunge, leg * 1.82f + 0.03f * Mathf.Abs(Mathf.Sin(t)));
        float lean = (goblin ? 0.45f : knight ? 0.12f : 0.18f) + lunge * 1.4f;
        var up = V(Mathf.Sin(lean), Mathf.Cos(lean));
        float spine = goblin ? 0.34f : knight ? 0.55f : 0.47f;
        var chest = hip + up * spine;
        var head = chest + up * (goblin ? 0.19f : knight ? 0.24f : 0.25f) + V(goblin ? 0.1f : 0.04f, 0f);

        // Swinging arm: raised behind, then through and down
        float arm = blow < 0 ? 0.5f + 0.25f * Mathf.Sin(t) : new[] { -2.6f, 1.6f, 0.8f, 0.5f }[blow];
        float bend = blow < 0 ? 0.9f : new[] { -0.5f, 0.1f, 0.2f, 0.7f }[blow];
        float blade = blow < 0 ? 2.1f : new[] { -2.5f, 1.55f, 0.55f, 1.6f }[blow];
        float upper = goblin ? 0.22f : knight ? 0.32f : 0.29f;

        System.Action<Painter, float, Color> Leg = (s, side, colour) =>
        {
            float a = Mathf.Sin(t + side) * 0.55f, kink = 0.15f + Mathf.Max(0f, Mathf.Cos(t + side)) * 0.8f;
            var root = hip + V(side > 0f ? -0.05f : 0.05f, 0f);
            var knee = root + Down(a + 0.35f) * leg;
            var foot = knee + Down(a + 0.35f - 0.7f - kink) * leg;
            float lift = Mathf.Max(0.06f, foot.y);
            foot.y = lift;
            s.Limb(root, knee, thick * 1.25f, thick, colour);
            s.Limb(knee, foot, thick, thick * 0.8f, colour);
            s.Limb(foot, foot + V(goblin ? 0.17f : 0.15f, -0.02f), thick * 0.9f, thick * 0.55f,
                   knight ? Painter.Hex(0x232A40) : colour);
            if (bones) s.Circle(knee, 0.066f, colour);
            if (knight) s.Ellipse(knee, 0.14f, 0.12f, Painter.Hex(0x59668C));
        };

        var shoulder = chest + V(-0.04f, -0.03f);
        var backShoulder = chest + V(-0.12f, 0f);
        var backElbow = backShoulder + Down(-0.3f - 0.2f * Mathf.Sin(t)) * upper;
        var backHand = backElbow + Down(0.8f) * upper;

        Solid(p, s =>
        {
            Leg(s, Mathf.PI, far);
            s.Limb(backShoulder, backElbow, thick * 1.1f, thick * 0.9f, far);
            s.Limb(backElbow, backHand, thick * 0.9f, thick * 0.8f, far);
        });
        if (knight || goblin)
        {
            // A ragged cape
            Solid(p, s => s.Poly(cloth, chest + V(-0.08f, 0.08f), chest + V(-0.45f, -0.15f), hip + V(-0.56f, -0.2f),
                                 hip + V(-0.36f, -0.06f), hip + V(-0.3f, -0.32f), hip + V(-0.08f, 0.1f)));
        }
        Solid(p, s => Leg(s, 0f, skin));

        Solid(p, s =>
        {
            if (bones)
            {
                s.Limb(hip, chest, 0.04f, 0.045f, skin);
                for (int i = 0; i < 4; i++)
                {
                    var mid = Vector2.Lerp(hip, chest, 0.42f + i * 0.17f);
                    float wide = 0.16f + i * 0.025f;
                    s.Curve(mid + V(-wide * 0.6f, 0.03f), mid + V(wide * 0.9f, 0.07f), mid + V(wide * 0.8f, -0.09f),
                            0.033f, 0.022f, skin);
                }
                s.Ellipse(hip, 0.14f, 0.09f, skin);
                s.Poly(cloth, hip + V(-0.17f, 0.03f), hip + V(0.17f, 0.03f), hip + V(0.13f, -0.34f), hip + V(0.04f, -0.2f),
                       hip + V(-0.05f, -0.38f), hip + V(-0.11f, -0.18f));
                s.Limb(chest + V(-0.2f, 0.04f), hip + V(0.16f, 0.06f), 0.032f, 0.032f, Painter.Hex(0x3A261C));
            }
            else if (goblin)
            {
                s.Limb(hip, chest, 0.17f, 0.2f, skin);
                s.Poly(cloth, hip + V(-0.2f, 0.09f), chest + V(-0.2f, 0.06f), chest + V(0.17f, -0.02f), hip + V(0.19f, 0.09f));
                s.Limb(hip + V(-0.19f, 0.07f), hip + V(0.2f, 0.07f), 0.042f, 0.042f, Painter.Hex(0x241409));
                s.Poly(cloth, hip + V(-0.05f, 0.05f), hip + V(0.2f, 0.05f), hip + V(0.13f, -0.24f), hip + V(0.04f, -0.14f));
            }
            else
            {
                s.Limb(hip, chest, 0.21f, 0.3f, skin);
                s.Ellipse(chest + V(0.06f, -0.06f), 0.29f, 0.27f, Painter.Hex(0x4A5678));
                s.Limb(hip + V(-0.24f, 0.05f), hip + V(0.25f, 0.05f), 0.065f, 0.065f, Painter.Hex(0x232A40));
                s.Poly(cloth, hip + V(0f, 0.02f), hip + V(0.23f, 0.02f), hip + V(0.2f, -0.42f), hip + V(0.11f, -0.3f),
                       hip + V(0.02f, -0.42f));
                s.Circle(chest + V(0.14f, -0.06f), 0.07f, Painter.Hex(0x8C6B33));
            }
        }, knight ? 0.11f : 0.06f);

        // Heads
        Solid(p, s =>
        {
            if (goblin)
            {
                s.Poly(Color.Lerp(skin, Color.black, 0.25f), head + V(-0.12f, 0.06f), head + V(-0.66f, 0.27f), head + V(-0.16f, -0.08f));
                s.Ellipse(head, 0.24f, 0.21f, skin);
                s.Poly(skin, head + V(0.1f, 0.05f), head + V(0.48f, -0.1f), head + V(0.14f, -0.09f));      // long nose
                s.Poly(skin, head + V(-0.02f, -0.1f), head + V(0.27f, -0.14f), head + V(0.14f, -0.27f));   // chin
                s.Poly(cloth, head + V(-0.25f, -0.04f), head + V(-0.2f, 0.2f), head + V(0.02f, 0.29f), head + V(0.23f, 0.15f),
                       head + V(0.05f, 0.11f), head + V(-0.1f, 0.03f));
            }
            else if (bones)
            {
                s.Circle(head, 0.2f, skin);
                s.Box(head.x - 0.04f, head.y - 0.29f, head.x + 0.19f, head.y - 0.12f, skin, 0.04f);
                s.Curve(head + V(-0.19f, 0.07f), head + V(-0.03f, 0.3f), head + V(0.21f, 0.09f), 0.05f, 0.035f,
                        Painter.Hex(0x5A4A3A));   // a rusted cap
            }
            else
            {
                var steel = Painter.Hex(0x4C597C);
                s.Box(head.x - 0.2f, head.y - 0.22f, head.x + 0.21f, head.y + 0.2f, steel, 0.12f);
                s.Curve(head + V(-0.13f, 0.14f), head + V(-0.45f, 0.28f), head + V(-0.36f, 0.56f), 0.075f, 0.004f, Painter.Hex(0x9C9078));
                s.Curve(head + V(0.1f, 0.16f), head + V(0.36f, 0.26f), head + V(0.34f, 0.5f), 0.065f, 0.004f, Painter.Hex(0xC4B89C));
                s.Limb(head + V(-0.2f, 0.09f), head + V(0.21f, 0.09f), 0.028f, 0.028f, Painter.Hex(0x8C6B33));
            }
        }, goblin ? 0.07f : 0.08f);

        if (knight)
        {
            // A spiked shield on the far arm, held forward
            Solid(p, s =>
            {
                var c = chest + V(0.3f + lunge * 0.3f, -0.22f);
                s.Ellipse(c, 0.17f, 0.34f, Painter.Hex(0x2C344C), -6f);
                s.Ring(c, 0.1f, 0.035f, Painter.Hex(0x8C6B33));
                s.Poly(Painter.Hex(0xAFC4E8), c + V(0.06f, 0.06f), c + V(0.3f, 0f), c + V(0.06f, -0.06f));
            }, 0.09f, 1.2f);
        }
        // Weapon arm, in front of all
        var elbow = shoulder + Down(arm) * upper;
        var hand = elbow + Down(arm + bend) * upper;
        var along = Down(blade);
        var across = V(-along.y, along.x);
        Solid(p, s =>
        {
            float reach = goblin ? 0.42f : knight ? 0.8f : 0.66f;
            var metal = bones ? Painter.Hex(0x8E7468) : Painter.Hex(0x9AA8C8);
            s.Limb(hand - along * 0.1f, hand + along * 0.08f, 0.035f, 0.035f, Painter.Hex(0x2A1A12));
            s.Limb(hand + along * 0.09f - across * 0.09f, hand + along * 0.09f + across * 0.09f, 0.026f, 0.026f, Painter.Hex(0x5A4426));
            if (knight)
                s.Poly(metal, hand + along * 0.12f + across * 0.05f, hand + along * reach + across * 0.07f,
                       hand + along * (reach + 0.08f) - across * 0.08f, hand + along * 0.55f - across * 0.2f,
                       hand + along * 0.12f - across * 0.05f);
            else
                s.Curve(hand + along * 0.11f, hand + along * reach * 0.6f - across * 0.09f, hand + along * reach + across * 0.02f,
                        0.055f, 0.004f, metal);
            if (bones)
                for (int i = 0; i < 3; i++) s.Circle(hand + along * (0.24f + i * 0.13f) - across * 0.03f, 0.022f, Painter.Hex(0x5E3A28));
        }, 0.03f, 1.3f);
        Solid(p, s =>
        {
            s.Limb(shoulder, elbow, thick * 1.2f, thick, skin);
            s.Limb(elbow, hand, thick, thick * 0.85f, skin);
            s.Circle(hand, thick * (bones ? 1.2f : 0.95f), skin);
            if (knight)
            {
                s.Ellipse(shoulder + V(0f, 0.05f), 0.24f, 0.18f, Painter.Hex(0x59668C), -8f);
                s.Poly(Painter.Hex(0x9C9078), shoulder + V(-0.14f, 0.18f), shoulder + V(-0.18f, 0.44f), shoulder + V(0.03f, 0.21f));
            }
        });
        if (bones)
        {
            Solid(p, s =>
            {
                var c = backHand + V(0.08f, 0f);
                s.Circle(c, 0.21f, Painter.Hex(0x3F2C20));
                s.Ring(c, 0.19f, 0.035f, Painter.Hex(0x6B5A4A));
                s.Circle(c, 0.06f, Painter.Hex(0x8E7468));
            }, 0.07f);
        }

        p.Rim(Art.Fade(rim, 0.75f), -0.6f, 0.8f, 0.028f);

        // Faces go on after the light, so the eyes stay bright
        if (goblin)
        {
            p.Glow(head + V(0.1f, 0.045f), 0.13f, Painter.Hex(0xFFE14D, 0.8f));
            p.Limb(head + V(0.06f, 0.06f), head + V(0.16f, 0.035f), 0.014f, 0.03f, Painter.Hex(0xFFF7B0));
            p.Limb(head + V(0.07f, -0.13f), head + V(0.22f, -0.12f), 0.018f, 0.018f, Palette.Ink);
            for (int i = 0; i < 3; i++)
                p.Poly(Painter.Hex(0xE8E0C8), head + V(0.09f + i * 0.045f, -0.12f), head + V(0.12f + i * 0.045f, -0.12f),
                       head + V(0.105f + i * 0.045f, -0.165f));
        }
        else if (bones)
        {
            for (int i = 0; i < 2; i++)
            {
                var socket = head + V(0.02f + i * 0.12f, -0.01f);
                p.Circle(socket, 0.052f, Palette.Ink);
                p.Glow(socket, 0.09f, Painter.Hex(0xFF3B47, 0.85f));
                p.Circle(socket, 0.018f, Painter.Hex(0xFFD0C8));
            }
            p.Poly(Palette.Ink, head + V(0.13f, -0.06f), head + V(0.16f, -0.12f), head + V(0.1f, -0.12f));
            for (int i = 0; i < 4; i++)
                p.Limb(head + V(0.01f + i * 0.045f, -0.19f), head + V(0.01f + i * 0.045f, -0.25f), 0.006f, 0.006f, Palette.Ink);
        }
        else
        {
            p.Glow(head + V(0.1f, -0.01f), 0.2f, Painter.Hex(0xFF3B47, 0.7f));
            p.Limb(head + V(-0.02f, -0.005f), head + V(0.2f, -0.005f), 0.03f, 0.03f, Palette.Ink);
            p.Limb(head + V(0.05f, -0.005f), head + V(0.18f, -0.005f), 0.012f, 0.016f, Painter.Hex(0xFFB0A8));
            p.Limb(head + V(0.11f, -0.04f), head + V(0.11f, -0.18f), 0.012f, 0.012f, Palette.Ink);
        }
    }

    static void DemonLeg(Painter p, float hipX, float t, Color colour)
    {
        float swing = Mathf.Sin(t) * 0.14f, lift = Mathf.Max(0f, Mathf.Cos(t)) * 0.1f;
        var hip = Painter.V(hipX, 0.46f);
        var knee = Painter.V(hipX + 0.13f + swing * 0.5f, 0.26f + lift);
        var foot = Painter.V(hipX - 0.02f + swing, 0.065f + lift);
        p.Limb(hip, knee, 0.13f, 0.08f, colour);
        p.Limb(knee, foot, 0.08f, 0.055f, colour);
        for (int toe = 0; toe < 2; toe++)
            p.Limb(foot, foot + Painter.V(0.13f + toe * 0.05f, -0.04f + toe * 0.01f), 0.045f, 0.008f, colour);
    }

    static void Claw(Painter p, Vector2 shoulder, float swing, Color colour)
    {
        var elbow = shoulder + Painter.V(0.27f + swing * 0.5f, -0.24f);
        var hand = elbow + Painter.V(0.07f + swing, -0.27f);
        p.Limb(shoulder, elbow, 0.15f, 0.09f, colour);
        p.Limb(elbow, hand, 0.085f, 0.11f, colour);
        for (int i = -1; i <= 1; i++)
            p.Curve(hand, hand + Painter.V(0.14f + i * 0.04f, -0.03f - i * 0.05f),
                    hand + Painter.V(0.13f + i * 0.08f, -0.18f), 0.04f, 0.004f, colour);
    }

    static void Demon(Painter p, float phase, float lunge)
    {
        float t = phase * Mathf.PI * 2f;
        var bob = Painter.V(lunge * 0.16f, 0.03f * Mathf.Abs(Mathf.Sin(t)) - lunge * 0.04f);
        var deep = Painter.Hex(0x12050F);
        var near = Painter.Hex(0x240A1C);

        Claw(p, Painter.V(-0.08f, 0.84f) + bob, -Mathf.Sin(t) * 0.09f, deep);
        DemonLeg(p, -0.2f, t + Mathf.PI, deep);
        // Smoke-like tail
        p.Curve(Painter.V(-0.3f, 0.5f) + bob, Painter.V(-0.78f, 0.25f),
                Painter.V(-0.82f, 0.72f + 0.08f * Mathf.Sin(t)), 0.13f, 0.008f, deep);

        p.Ellipse(Painter.V(-0.09f, 0.72f) + bob, 0.43f, 0.37f, deep, 24f);
        // Jagged ridge along the back
        for (int i = 0; i < 4; i++)
        {
            var root = Painter.V(-0.42f + i * 0.13f, 0.86f + i * 0.065f - (i == 0 ? 0.04f : 0f)) + bob;
            p.Poly(deep, root + Painter.V(-0.07f, -0.07f), root + Painter.V(-0.14f, 0.2f - i * 0.012f),
                   root + Painter.V(0.09f, 0.04f));
        }

        DemonLeg(p, 0.08f, t, near);

        var head = Painter.V(0.23f, 0.96f) + bob;
        p.Curve(head + Painter.V(-0.14f, 0.1f), head + Painter.V(-0.34f, 0.42f), head + Painter.V(-0.56f, 0.4f),
                0.07f, 0.006f, deep);
        p.Ellipse(head, 0.29f, 0.25f, near);
        p.Poly(near, head + Painter.V(0f, -0.08f), head + Painter.V(0.36f, -0.06f), head + Painter.V(0.25f, -0.3f),
               head + Painter.V(0.02f, -0.27f));
        p.Curve(head + Painter.V(0.02f, 0.17f), head + Painter.V(-0.01f, 0.56f), head + Painter.V(0.34f, 0.62f),
                0.085f, 0.006f, Painter.Hex(0x3A1526));
        p.Poly(near, head + Painter.V(-0.16f, 0.14f), head + Painter.V(-0.4f, 0.12f), head + Painter.V(-0.18f, -0.02f));

        Claw(p, Painter.V(0.06f, 0.8f) + bob, Mathf.Sin(t) * 0.09f + lunge * 0.3f, near);
    }

    static void DemonEyes(Painter p, float phase, float lunge)
    {
        var head = Painter.V(0.23f + lunge * 0.16f, 0.96f - lunge * 0.04f + 0.03f * Mathf.Abs(Mathf.Sin(phase * Mathf.PI * 2f)));
        var red = Painter.Hex(0xFF2A40);
        p.Glow(head + Painter.V(0.13f, 0.03f), 0.2f, Art.Fade(red, 0.75f));
        p.Limb(head + Painter.V(0.05f, 0.06f), head + Painter.V(0.14f, 0.015f), 0.018f, 0.036f, Painter.Hex(0xFFD0C8));
        p.Limb(head + Painter.V(0.21f, 0.02f), head + Painter.V(0.27f, 0.05f), 0.03f, 0.012f, Painter.Hex(0xFFD0C8));
        // Fangs lit from inside
        p.Glow(head + Painter.V(0.2f, -0.13f), 0.15f, 0.07f, Art.Fade(red, 0.6f));
        for (int i = 0; i < 4; i++)
        {
            var at = head + Painter.V(0.08f + i * 0.065f, -0.1f);
            p.Poly(Painter.Hex(0xF3D9CF), at, at + Painter.V(0.045f, 0f), at + Painter.V(0.022f, -0.065f));
        }
    }

    // The golden blades that slide out of spiked armour
    public static Sprite Spikes => Art.Get("armour spikes", () =>
    {
        var p = new Painter(-1.1f, -1.1f, 1.1f, 1.2f, PPU);
        var c = Painter.V(0f, 0.1f);
        float[] angles = { 90f, 55f, 125f, 15f, 165f, -28f, 208f };
        foreach (float degrees in angles)
        {
            float a = degrees * Mathf.Deg2Rad;
            var out_ = Painter.V(Mathf.Cos(a), Mathf.Sin(a));
            var side = Painter.V(-out_.y, out_.x);
            var root = c + out_ * 0.45f;
            var tip = c + out_ * 0.9f;
            p.Glow(tip, 0.2f, Art.Fade(Palette.Gold, 0.55f));
            p.Poly(Painter.Hex(0xF2B93B), root + side * 0.11f, tip, root - side * 0.11f);
            p.Poly(Painter.Hex(0xFFF1C4), root + side * 0.02f, tip, root - side * 0.06f);
        }
        return p.ToSprite();
    });
}
