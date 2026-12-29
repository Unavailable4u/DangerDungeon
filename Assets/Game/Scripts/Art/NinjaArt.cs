using UnityEngine;

// The hero: a hooded ninja with a long red scarf. The frames are painted from a jointed skeleton,
// and the scarf is simulated, so it streams behind every move. Looks only: no physics here.
public class NinjaArt : MonoBehaviour
{
    const float PPU = 90f;
    const float TuckCentre = 0.8f;   // the rolling ball turns about this height
    const float Size = 1.14f;        // drawn a touch larger than the hit box

    // Angles are in radians, measured from straight down, positive towards the way he faces
    struct Pose
    {
        public float Lift, Lean, LegF, KneeF, LegB, KneeB, ArmF, ElbowF, ArmB, ElbowB, Blade;
        public bool Drawn, Planted;
    }

    class Frame { public Sprite Sprite; public Vector2 Neck; }

    static Frame[] idle, run, attack, slide;
    static Frame rise, fall, land, kick, tuck;
    static Sprite echoRun, echoSlide;
    static bool echo;               // painting the white outline that the boss's mirror shows

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ClearStatics()
    {
        idle = null;
        echoRun = echoSlide = null;
        echo = false;
    }

    // The player's own outline, for the Dungeon Master's mirror
    public static Sprite Echo(bool sliding)
    {
        if (sliding && echoSlide != null) return echoSlide;
        if (!sliding && echoRun != null) return echoRun;

        echo = true;
        var pose = sliding
            ? new Pose { Planted = true, Lean = -1.12f, LegF = 1.52f, KneeF = 0.06f, LegB = 0.95f, KneeB = 2f,
                         ArmF = 1.35f, ElbowF = 0.3f, ArmB = -0.75f, ElbowB = -0.35f }
            : new Pose { Planted = true, Lean = 0.3f, LegF = 0.75f, KneeF = 0.45f, LegB = -0.7f, KneeB = 0.8f,
                         ArmF = -1.05f, ElbowF = -0.25f, ArmB = -1.4f, ElbowB = -0.15f };
        var sprite = Paint(pose).Sprite;
        echo = false;
        if (sliding) echoSlide = sprite;
        else echoRun = sprite;
        return sprite;
    }

    PlayerController player;
    PlayerAttack swinger;
    SpriteRenderer body;
    Ribbon longTail, shortTail;
    Frame current;
    float runPhase, attackAt = -10f, dustAt, ghostAt, seenLanding;
    int combo;
    int seenSwings, seenJumps;
    bool wasFrozen;

    public void Init(PlayerController controller)
    {
        player = controller;
        Build();
        body = Art.Add(transform, "Ninja", idle[0].Sprite, new Vector2(0f, -GameConfig.StandHeight * 0.5f),
                       Layer.Player);
        body.transform.localScale = new Vector3(Size, Size, 1f);
        longTail = new Ribbon(transform, "Scarf", 11, 0.14f, 0.19f, Layer.Scarf);
        shortTail = new Ribbon(transform, "Scarf end", 8, 0.13f, 0.15f, Layer.Scarf - 1);
        current = idle[0];
    }

    // A faint copy left behind by a blink
    public void Blinked(Vector2 from, Vector2 to)
    {
        for (int i = 0; i < 4; i++)
        {
            var at = Vector2.Lerp(from, to, i / 4f) + Vector2.down * (GameConfig.StandHeight * 0.5f);
            Fx.Ghost(current.Sprite, at, player.Facing < 0, Art.Fade(Palette.Spark, 0.25f + i * 0.18f),
                     0.18f + i * 0.04f, Size);
        }
        Fx.Ring(to, Palette.Spark, 0.4f, 2.2f, 0.22f);
    }

    void LateUpdate()
    {
        if (player == null) return;
        if (swinger == null) swinger = player.GetComponent<PlayerAttack>();

        Events();
        Choose(out var offset, out float angle);

        bool shown = player.Visible;
        body.enabled = shown;
        body.sprite = current.Sprite;
        body.flipX = player.Facing < 0;
        body.transform.localPosition = offset;
        body.transform.localRotation = Quaternion.Euler(0f, 0f, angle);

        var neck = current.Neck * Size;
        neck.x *= player.Facing;
        Vector2 anchor = (Vector2)body.transform.position
                         + (Vector2)(Quaternion.Euler(0f, 0f, angle) * neck);
        var colour = player.BlinkReady ? Palette.Scarf : Palette.ScarfSpent;
        longTail.Step(anchor, player.Facing, colour, shown, 0f);
        shortTail.Step(anchor, player.Facing, Color.Lerp(colour, Color.black, 0.3f), shown, 2.1f);
    }

    // Dust, sparks and the burst of shadow on death
    void Events()
    {
        Vector2 feet = player.Center + Vector2.down * (GameConfig.StandHeight * 0.5f);

        if (player.Frozen != wasFrozen)
        {
            wasFrozen = player.Frozen;
            if (wasFrozen) Fx.Shatter(player.Center);
            else Fx.Smoke(player.Center);
        }
        if (player.Frozen) return;

        // Afterimages: a slide or a kick is fast enough to leave them
        if ((player.Sliding || player.Scripted) && Time.time >= ghostAt)
        {
            ghostAt = Time.time + 0.035f;
            var tint = player.Sliding ? Art.Fade(Palette.Spark, 0.42f) : new Color(1f, 0.45f, 0.25f, 0.5f);
            Fx.Ghost(current.Sprite, body.transform.position, player.Facing < 0, tint, 0.17f, Size);
        }

        if (swinger != null && swinger.SwingCount != seenSwings)
        {
            seenSwings = swinger.SwingCount;
            attackAt = Time.time;
            combo = swinger.Combo;
        }
        if (player.JumpCount != seenJumps)
        {
            seenJumps = player.JumpCount;
            Fx.Dust(feet, 6, 2.2f);
        }
        if (player.LandedAt != seenLanding)
        {
            seenLanding = player.LandedAt;
            if (seenLanding > 0f) Fx.Dust(feet, 9, 3f);
        }
        if (player.Grounded && Time.time >= dustAt && Mathf.Abs(player.RunningSpeed) > 4f)
        {
            dustAt = Time.time + (player.Sliding ? 0.04f : 0.16f);
            Fx.Dust(feet + Vector2.left * (player.Facing * 0.25f), player.Sliding ? 2 : 1, 1f);
        }
    }

    void Choose(out Vector2 offset, out float angle)
    {
        offset = new Vector2(0f, -GameConfig.StandHeight * 0.5f);
        angle = 0f;

        if (player.Scripted)        // a kick
        {
            if (player.Tucked)
            {
                current = tuck;
                offset = Vector2.zero;
                angle = player.PoseAngle;
            }
            else current = kick;
            return;
        }

        float swing = Time.time - attackAt;
        float swingTime = combo == 2 ? 0.3f : 0.22f;
        float speed = Mathf.Abs(player.RunningSpeed);
        if (swing < swingTime) current = attack[combo * 4 + Mathf.Min(3, (int)(swing / (swingTime / 4f)))];
        else if (player.Sliding) current = slide[(int)(Time.time * 14f) % slide.Length];
        else if (!player.Grounded) current = player.VerticalSpeed > 1f ? rise : fall;
        else if (Time.time - player.LandedAt < 0.09f) current = land;
        else if (speed > 1f)
        {
            runPhase = Mathf.Repeat(runPhase + speed * Time.deltaTime / 2.4f, 1f);
            current = run[(int)(runPhase * run.Length) % run.Length];
        }
        else current = idle[(int)(Time.time * 7f) % idle.Length];
    }

    // ---- Painting ----

    static Vector2 Down(float angle) => new Vector2(Mathf.Sin(angle), -Mathf.Cos(angle));

    static void Build()
    {
        if (idle != null && idle[0].Sprite != null) return;

        idle = new Frame[8];
        for (int i = 0; i < idle.Length; i++)
        {
            float breath = Mathf.Sin(i / 8f * Mathf.PI * 2f);
            idle[i] = Paint(new Pose
            {
                Planted = true, Lift = -0.012f - 0.012f * breath, Lean = 0.08f + 0.02f * breath,
                LegF = 0.28f, KneeF = 0.2f, LegB = -0.32f, KneeB = 0.14f,
                ArmF = 0.22f + 0.05f * breath, ElbowF = 0.55f, ArmB = -0.3f - 0.04f * breath, ElbowB = 0.3f
            });
        }

        run = new Frame[12];
        for (int i = 0; i < run.Length; i++)
        {
            float t = i / 12f * Mathf.PI * 2f, s = Mathf.Sin(t), c = Mathf.Cos(t);
            run[i] = Paint(new Pose
            {
                Planted = true, Lift = 0.05f * Mathf.Abs(c), Lean = 0.44f,
                LegF = 0.15f + 0.85f * s, KneeF = 0.25f + 1.5f * Mathf.Max(0f, c),
                LegB = 0.15f - 0.85f * s, KneeB = 0.25f + 1.5f * Mathf.Max(0f, -c),
                // Arms thrown back: the way a ninja runs
                ArmF = -1.05f - 0.16f * s, ElbowF = -0.25f, ArmB = -1.35f + 0.16f * s, ElbowB = -0.15f
            });
        }

        rise = Paint(new Pose { Lift = 0.04f, Lean = 0.22f, LegF = 1.2f, KneeF = 1.9f, LegB = -0.25f,
                                KneeB = 0.85f, ArmF = -0.8f, ElbowF = 0.5f, ArmB = -1.5f, ElbowB = 0.2f });
        fall = Paint(new Pose { Lift = 0.04f, Lean = 0.04f, LegF = 0.6f, KneeF = 0.8f, LegB = -0.35f,
                                KneeB = 1.2f, ArmF = 2.2f, ElbowF = 0.5f, ArmB = -2.1f, ElbowB = -0.4f });
        land = Paint(new Pose { Planted = true, Lean = 0.45f, LegF = 1.05f, KneeF = 1.9f, LegB = -0.15f,
                                KneeB = 1.7f, ArmF = 0.7f, ElbowF = 0.6f, ArmB = -0.9f, ElbowB = 0.4f });

        slide = new Frame[2];
        for (int i = 0; i < slide.Length; i++)
        {
            slide[i] = Paint(new Pose
            {
                Planted = true, Lean = -1.12f, LegF = 1.52f, KneeF = 0.06f, LegB = 0.95f, KneeB = 2.05f - i * 0.1f,
                ArmF = 1.35f, ElbowF = 0.25f + i * 0.08f, ArmB = -0.75f, ElbowB = -0.35f
            });
        }

        // Three cuts of four frames: falling, rising, then a heavy one with the whole body behind it
        var lunge = new Pose { Planted = true, LegF = 0.75f, KneeF = 0.75f, LegB = -0.75f, KneeB = 0.2f,
                               ArmB = -1.1f, ElbowB = 0.3f, Drawn = true };
        float[] lean = { -0.08f, 0.3f, 0.42f, 0.25f,   0.45f, 0.25f, -0.1f, 0.05f,   -0.35f, 0.55f, 0.8f, 0.5f };
        float[] arm = { -2.5f, 1.65f, 0.85f, 0.45f,    0.15f, 1.25f, 2.6f, 2.2f,     -3f, 1.9f, 0.7f, 0.55f };
        float[] elbow = { -0.5f, 0.05f, 0.05f, 0.3f,   0.25f, 0.1f, 0.15f, 0.45f,    -0.6f, 0f, 0.1f, 0.3f };
        float[] blade = { -2.3f, 1.65f, 0.75f, 0.35f,  0.5f, 1.55f, 2.9f, 2.5f,      -2.6f, 1.9f, 0.35f, 0.3f };
        attack = new Frame[12];
        for (int i = 0; i < attack.Length; i++)
        {
            var pose = lunge;
            pose.Lean = lean[i]; pose.ArmF = arm[i]; pose.ElbowF = elbow[i]; pose.Blade = blade[i];
            if (i >= 8) { pose.LegF = 1.1f; pose.KneeF = 1.15f; pose.LegB = -1.05f; pose.KneeB = 0.25f; }
            attack[i] = Paint(pose);
        }

        kick = Paint(new Pose { Lift = 0.1f, Lean = -0.55f, LegF = 1.6f, KneeF = 0f, LegB = 0.95f,
                                KneeB = 2.2f, ArmF = -0.6f, ElbowF = 0.7f, ArmB = -1.7f, ElbowB = 0.2f });
        tuck = PaintTuck();
    }

    static Frame Paint(Pose pose)
    {
        const float thigh = 0.31f, shin = 0.3f;
        // Feet on the floor: the hips sit wherever the lower foot needs them
        float footF = -Mathf.Cos(pose.LegF) * thigh - Mathf.Cos(pose.LegF - pose.KneeF) * shin;
        float footB = -Mathf.Cos(pose.LegB) * thigh - Mathf.Cos(pose.LegB - pose.KneeB) * shin;
        float hipY = pose.Planted ? -Mathf.Min(footF, footB) + 0.055f : 0.64f;
        var hip = new Vector2(pose.Lean < -0.8f ? 0.16f : 0f, Mathf.Max(0.17f, hipY + pose.Lift));

        var up = new Vector2(Mathf.Sin(pose.Lean), Mathf.Cos(pose.Lean));
        var side = new Vector2(up.y, -up.x);
        var chest = hip + up * 0.34f;
        var neck = hip + up * 0.45f;
        var head = neck + new Vector2(Mathf.Sin(pose.Lean * 0.35f), Mathf.Cos(pose.Lean * 0.35f)) * 0.22f;

        var p = new Painter(-1.3f, -0.25f, 1.6f, 2.3f, PPU);

        Arm(p, chest + up * 0.05f - side * 0.05f, pose.ArmB, pose.ElbowB, Palette.Ink);
        Leg(p, hip - side * 0.04f, pose.LegB, pose.KneeB, Palette.Ink);

        // Sheathed katana across the back
        var hilt = chest + up * 0.3f - side * 0.3f;
        var tip = hip - up * 0.14f + side * 0.16f - new Vector2(0.14f, 0f);
        p.Limb(tip, chest - side * 0.06f, 0.028f, 0.04f, Painter.Hex(0x23182A));
        if (!pose.Drawn)
        {
            p.Limb(chest - side * 0.1f + up * 0.04f, hilt, 0.032f, 0.032f, Painter.Hex(0x3A2430));
            p.Circle(hilt, 0.042f, Palette.GoldDark);
            var guard = Vector2.Lerp(chest, hilt, 0.45f);
            var across = new Vector2(-(hilt - chest).y, (hilt - chest).x).normalized;
            p.Limb(guard - across * 0.07f, guard + across * 0.07f, 0.022f, 0.022f, Palette.Gold);
        }

        // Torso, then the wrapped belt
        p.Poly(Palette.Ink, hip - side * 0.14f, hip + side * 0.13f, chest + side * 0.17f,
               neck + side * 0.09f, neck - side * 0.1f, chest - side * 0.19f);
        p.Circle(chest, 0.175f, Palette.Ink);
        p.Limb(hip - side * 0.14f + up * 0.04f, hip + side * 0.13f + up * 0.04f, 0.04f, 0.04f,
               Painter.Hex(0x7E1C2E));
        p.Limb(hip - side * 0.11f, hip - side * 0.22f - up * 0.17f, 0.035f, 0.008f, Painter.Hex(0x7E1C2E));
        p.Limb(chest + side * 0.12f + up * 0.07f, hip - side * 0.08f + up * 0.08f, 0.014f, 0.014f,
               Painter.Hex(0x2D3150));

        Leg(p, hip + side * 0.04f, pose.LegF, pose.KneeF, Palette.InkFront);

        // Hooded head
        p.Circle(head, 0.265f, Palette.Ink);
        p.Poly(Palette.Ink, head + Painter.V(-0.22f, 0.13f), head + Painter.V(-0.43f, -0.07f),
               head + Painter.V(-0.14f, -0.22f));
        p.Poly(Palette.Ink, head + Painter.V(-0.02f, 0.25f), head + Painter.V(0.21f, 0.21f),
               head + Painter.V(0.29f, 0.07f));

        // Scarf wound round the neck
        p.Limb(neck + Painter.V(-0.15f, 0.015f), neck + Painter.V(0.15f, 0.065f), 0.082f, 0.072f,
               Painter.Hex(0xC01F36));
        p.Limb(neck + Painter.V(-0.13f, -0.02f), neck + Painter.V(0.13f, 0.02f), 0.022f, 0.022f,
               Painter.Hex(0x7E1224));

        Arm(p, chest + up * 0.06f + side * 0.03f, pose.ArmF, pose.ElbowF, Palette.InkFront);
        if (pose.Drawn) Katana(p, Hand(chest + up * 0.06f + side * 0.03f, pose.ArmF, pose.ElbowF), pose.Blade);

        if (echo)
        {
            p.Silhouette(Color.white);
            p.Limb(head + Painter.V(0.02f, 0.03f), head + Painter.V(0.26f, 0.035f), 0.04f, 0.035f,
                   Painter.Hex(0x2A2250));
        }
        else
        {
            p.Rim(Art.Fade(Palette.Moonlight, 0.75f), -0.6f, 0.8f, 0.028f);
            p.Rim(Art.Fade(Palette.Scarf, 0.45f), 0.9f, -0.2f, 0.018f);
            Face(p, head);
        }
        return new Frame { Sprite = p.ToSprite(), Neck = neck + Painter.V(-0.1f, 0.03f) };
    }

    // The opening of the hood: headband, shadowed mask and two bright eyes
    static void Face(Painter p, Vector2 head)
    {
        p.Poly(Painter.Hex(0x32263F), head + Painter.V(-0.01f, 0.085f), head + Painter.V(0.255f, 0.075f),
               head + Painter.V(0.25f, -0.035f), head + Painter.V(0.03f, -0.03f));
        p.Limb(head + Painter.V(-0.25f, 0.095f), head + Painter.V(0.25f, 0.11f), 0.03f, 0.028f, Palette.Scarf);
        p.Circle(head + Painter.V(0.11f, 0.107f), 0.022f, Palette.Gold);
        p.Glow(head + Painter.V(0.13f, 0.025f), 0.14f, Art.Fade(Palette.Spark, 0.55f));
        p.Glow(head + Painter.V(0.23f, 0.03f), 0.09f, Art.Fade(Palette.Spark, 0.5f));
        p.Limb(head + Painter.V(0.07f, 0.035f), head + Painter.V(0.15f, 0.015f), 0.014f, 0.022f, Color.white);
        p.Limb(head + Painter.V(0.2f, 0.018f), head + Painter.V(0.248f, 0.034f), 0.019f, 0.01f, Color.white);
    }

    static void Leg(Painter p, Vector2 hip, float angle, float bend, Color colour)
    {
        var knee = hip + Down(angle) * 0.31f;
        var ankle = knee + Down(angle - bend) * 0.3f;
        var toe = ankle + Down(angle - bend + Mathf.PI * 0.5f) * 0.12f;
        p.Limb(hip, knee, 0.108f, 0.078f, colour);
        p.Limb(knee, ankle, 0.078f, 0.05f, colour);
        p.Limb(ankle, toe, 0.055f, 0.038f, colour);
        // Cloth wraps round the shin
        for (int i = 0; i < 3; i++)
        {
            var at = Vector2.Lerp(knee, ankle, 0.45f + i * 0.2f);
            var across = new Vector2(-(ankle - knee).y, (ankle - knee).x).normalized * (0.052f - i * 0.006f);
            p.Limb(at - across, at + across + (knee - ankle) * 0.08f, 0.01f, 0.01f, Painter.Hex(0x3B3F63));
        }
    }

    static Vector2 Hand(Vector2 shoulder, float angle, float bend) =>
        shoulder + Down(angle) * 0.24f + Down(angle + bend) * 0.23f;

    static void Arm(Painter p, Vector2 shoulder, float angle, float bend, Color colour)
    {
        var elbow = shoulder + Down(angle) * 0.24f;
        var hand = Hand(shoulder, angle, bend);
        p.Limb(shoulder, elbow, 0.09f, 0.062f, colour);
        p.Limb(elbow, hand, 0.064f, 0.046f, colour);
        p.Limb(Vector2.Lerp(elbow, hand, 0.3f), Vector2.Lerp(elbow, hand, 0.75f), 0.058f, 0.05f,
               Painter.Hex(0x2A2F4C));          // arm guard
        p.Circle(hand, 0.056f, colour);
    }

    static void Katana(Painter p, Vector2 hand, float angle)
    {
        var along = Down(angle);
        var across = new Vector2(-along.y, along.x);
        p.Limb(hand - along * 0.13f, hand + along * 0.05f, 0.028f, 0.028f, Painter.Hex(0x3A2430));
        p.Limb(hand + along * 0.07f - across * 0.07f, hand + along * 0.07f + across * 0.07f, 0.022f, 0.022f,
               Palette.Gold);
        var from = hand + along * 0.1f;
        var to = hand + along * 0.92f + across * 0.07f;
        var bend = (from + to) * 0.5f - across * 0.035f;
        p.Glow(Vector2.Lerp(from, to, 0.7f), 0.3f, Art.Fade(Palette.Spark, 0.3f));
        p.Curve(from, bend, to, 0.036f, 0.006f, Painter.Hex(0x93A6C8));
        p.Curve(from + across * 0.014f, bend + across * 0.014f, to, 0.014f, 0.004f, Color.white);
    }

    // Curled into a ball for the rolling kick
    static Frame PaintTuck()
    {
        var p = new Painter(-0.8f, 0f, 0.8f, 1.6f, PPU);
        var c = Painter.V(0f, TuckCentre);
        for (int i = 0; i < 3; i++)
        {
            float a = i * 2.1f;
            var from = c + Painter.V(Mathf.Cos(a), Mathf.Sin(a)) * 0.56f;
            var mid = c + Painter.V(Mathf.Cos(a + 0.8f), Mathf.Sin(a + 0.8f)) * 0.7f;
            var to = c + Painter.V(Mathf.Cos(a + 1.6f), Mathf.Sin(a + 1.6f)) * 0.56f;
            p.Curve(from, mid, to, 0.004f, 0.045f, new Color(1f, 1f, 1f, 0.75f));
        }
        p.Circle(c, 0.36f, Palette.Ink);
        p.Curve(c + Painter.V(-0.3f, -0.1f), c + Painter.V(0f, -0.55f), c + Painter.V(0.4f, -0.15f), 0.14f, 0.06f,
                Palette.InkFront);
        p.Circle(c + Painter.V(0.14f, 0.17f), 0.24f, Palette.Ink);
        p.Curve(c + Painter.V(-0.3f, 0.18f), c + Painter.V(-0.05f, -0.1f), c + Painter.V(0.34f, -0.04f),
                0.07f, 0.05f, Painter.Hex(0x232845));
        p.Limb(c + Painter.V(-0.26f, -0.2f), c + Painter.V(0.2f, -0.28f), 0.04f, 0.04f, Painter.Hex(0x7E1C2E));
        p.Rim(Art.Fade(Palette.Moonlight, 0.75f), -0.6f, 0.8f, 0.028f);
        Face(p, c + Painter.V(0.14f, 0.17f));
        return new Frame { Sprite = p.ToSprite(0f, TuckCentre), Neck = new Vector2(-0.05f, 0.05f) };
    }

    // A cloth tail: points that follow one another, drawn as tapering pieces
    class Ribbon
    {
        readonly Vector2[] points, before;
        readonly SpriteRenderer[] pieces;
        readonly float gap, width;
        bool placed;

        public Ribbon(Transform owner, string name, int count, float spacing, float thickness, int order)
        {
            points = new Vector2[count];
            before = new Vector2[count];
            pieces = new SpriteRenderer[count - 1];
            gap = spacing;
            width = thickness;
            var sprite = Art.Unit("ribbon", p =>
                p.Poly(Color.white, Painter.V(0f, 0.08f), Painter.V(0.16f, 0f), Painter.V(0.84f, 0f),
                       Painter.V(1f, 0.08f), Painter.V(1f, 0.92f), Painter.V(0.84f, 1f), Painter.V(0.16f, 1f),
                       Painter.V(0f, 0.92f)), 32);
            for (int i = 0; i < pieces.Length; i++)
                pieces[i] = Art.Add(owner, name, sprite, Vector2.zero, order);
        }

        public void Step(Vector2 anchor, int facing, Color colour, bool shown, float phase)
        {
            // After a teleport the tail starts again beside him
            if (!placed || (anchor - points[0]).sqrMagnitude > 4f)
            {
                placed = true;
                for (int i = 0; i < points.Length; i++)
                    points[i] = before[i] = anchor + new Vector2(-facing * gap * i * 0.9f, -gap * i * 0.4f);
            }
            points[0] = anchor;

            float dt = Mathf.Min(Time.deltaTime, 0.033f);
            if (dt > 0f)
            {
                for (int i = 1; i < points.Length; i++)
                {
                    var move = (points[i] - before[i]) * 0.86f;
                    before[i] = points[i];
                    float wave = Mathf.Sin(Time.time * 11f - i * 0.85f + phase) * (4f + i * 1.3f);
                    points[i] += move + new Vector2(-facing * 17f, -6f + wave) * (dt * dt);
                    var line = points[i] - points[i - 1];
                    points[i] = points[i - 1] + line.normalized * gap;
                }
            }

            for (int i = 0; i < pieces.Length; i++)
            {
                var line = points[i + 1] - points[i];
                var t = pieces[i].transform;
                t.position = (points[i] + points[i + 1]) * 0.5f;
                t.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(line.y, line.x) * Mathf.Rad2Deg);
                t.localScale = new Vector3(gap * 1.45f, width * (1f - 0.75f * i / pieces.Length), 1f);
                pieces[i].color = colour;
                pieces[i].enabled = shown;
            }
        }
    }
}
