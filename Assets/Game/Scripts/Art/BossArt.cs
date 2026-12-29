using UnityEngine;

public enum BossMove
{
    Idle, Walk, Fall, Roar, SlamWind, SlamHit, SweepWind, SweepHit, ChopWind, ChopHit,
    ThrowWind, ThrowRelease, Kneel, Stagger, Dead, Sit, SitCast
}

// The orc warlord as a puppet: hips, lean, hands, axe and feet are posed, the elbows and knees follow.
// The game says which move he is in; this eases towards that pose. Looks only, no hit boxes.
public class BossArt : MonoBehaviour
{
    const float ThighLength = 0.85f, ShinLength = 0.72f, UpperLength = 0.82f, ForeLength = 0.82f;

    struct Pose
    {
        public Vector2 Hip, Hand, OffHand, Foot, BackFoot;
        public float Lean, Head, Jaw, Axe, Reach, Grip;   // Grip 1: both hands on the haft

        public static Pose Mix(Pose a, Pose b, float t) => new Pose
        {
            Hip = Vector2.Lerp(a.Hip, b.Hip, t), Hand = Vector2.Lerp(a.Hand, b.Hand, t),
            OffHand = Vector2.Lerp(a.OffHand, b.OffHand, t), Foot = Vector2.Lerp(a.Foot, b.Foot, t),
            BackFoot = Vector2.Lerp(a.BackFoot, b.BackFoot, t), Lean = Mathf.Lerp(a.Lean, b.Lean, t),
            Head = Mathf.Lerp(a.Head, b.Head, t), Jaw = Mathf.Lerp(a.Jaw, b.Jaw, t),
            Axe = Mathf.Lerp(a.Axe, b.Axe, t), Reach = Mathf.Lerp(a.Reach, b.Reach, t),
            Grip = Mathf.Lerp(a.Grip, b.Grip, t)
        };
    }

    static Vector2 V(float x, float y) => new Vector2(x, y);

    // hip, hand, off hand, front foot, back foot, lean, head, jaw, axe angle, grip
    static Pose P(Vector2 hip, Vector2 hand, Vector2 off, Vector2 foot, Vector2 back, float lean, float head,
                  float jaw, float axe, float grip) => new Pose
    {
        Hip = hip, Hand = hand, OffHand = off, Foot = foot, BackFoot = back,
        Lean = lean, Head = head, Jaw = jaw, Axe = axe, Reach = 1f, Grip = grip
    };

    static Pose Of(BossMove move)
    {
        Vector2 front = V(0.78f, 0.28f), rear = V(-0.72f, 0.28f);
        switch (move)
        {
            case BossMove.Roar:
                return P(V(0f, 1.68f), V(1.35f, 3.45f), V(-1.2f, 2.9f), front, rear, -8f, -24f, 1f, 96f, 0f);
            case BossMove.Fall:
                return P(V(0f, 1.55f), V(0.2f, 3.8f), V(0f, 3.4f), V(0.6f, 0.75f), V(-0.45f, 0.6f), 8f, 6f, 0.8f, 112f, 1f);
            case BossMove.SlamWind:
                return P(V(-0.18f, 1.7f), V(-0.1f, 3.95f), V(0f, 3f), V(0.85f, 0.28f), V(-0.8f, 0.28f), -15f, -8f, 0.9f, 156f, 1f);
            case BossMove.SlamHit:
                return P(V(0.3f, 1.12f), V(1.55f, 1.35f), V(1f, 1.7f), V(1.2f, 0.28f), V(-0.8f, 0.28f), 46f, -6f, 1f, -46f, 1f);
            case BossMove.SweepWind:
                return P(V(-0.22f, 1.4f), V(-0.7f, 2.05f), V(0f, 2f), V(0.95f, 0.28f), V(-0.85f, 0.28f), 6f, -4f, 0.5f, 184f, 1f);
            case BossMove.SweepHit:
            {
                var pose = P(V(0.28f, 1.34f), V(1.55f, 1.95f), V(0.9f, 2f), V(1.2f, 0.28f), V(-0.85f, 0.28f), 26f, -10f, 1f, 176f, 1f);
                pose.Reach = -1f;       // the swing passes across the screen: the axe turns through
                return pose;
            }
            case BossMove.ChopWind:
                return P(V(-0.12f, 1.66f), V(0.3f, 3.85f), V(0f, 3f), front, rear, -9f, -4f, 0.7f, 128f, 1f);
            case BossMove.ChopHit:
                return P(V(0.38f, 1.26f), V(1.65f, 1.7f), V(1.1f, 2f), V(1.3f, 0.28f), rear, 39f, -4f, 1f, -30f, 1f);
            case BossMove.ThrowWind:
                return P(V(-0.22f, 1.58f), V(-0.65f, 3.45f), V(1.45f, 2.6f), V(0.95f, 0.28f), V(-0.75f, 0.28f), -14f, -4f, 0.5f, 166f, 0f);
            case BossMove.ThrowRelease:
                return P(V(0.3f, 1.38f), V(1.75f, 2.6f), V(-0.4f, 1.6f), V(1.15f, 0.28f), rear, 32f, -8f, 1f, 16f, 0f);
            case BossMove.Kneel:
                return P(V(-0.08f, 0.95f), V(1.2f, 1.8f), V(0.6f, 1f), V(0.95f, 0.28f), V(-1.1f, 0.3f), 30f, 24f, 0.6f, -88f, 0f);
            case BossMove.Stagger:
                return P(V(-0.28f, 1.54f), V(0.35f, 2.45f), V(-0.8f, 2.5f), V(0.55f, 0.45f), rear, -17f, -22f, 1f, 138f, 0f);
            case BossMove.Dead:
                return P(V(-0.35f, 0.55f), V(1.75f, 0.3f), V(0.95f, 0.3f), V(0.5f, 0.25f), V(-1.4f, 0.25f), 74f, 28f, 0.7f, 2f, 0f);
            case BossMove.Sit:
                return P(V(-0.4f, 1.35f), V(1.15f, 1.78f), V(-0.35f, 1.85f), V(0.9f, 0.28f), V(0.4f, 0.28f), -9f, 4f, 0f, -87f, 0f);
            case BossMove.SitCast:
                return P(V(-0.4f, 1.35f), V(1.35f, 3.15f), V(-0.35f, 1.85f), V(0.9f, 0.28f), V(0.4f, 0.28f), 4f, -8f, 0.7f, 74f, 0f);
            default:    // on guard, the axe laid back over his shoulder
                return P(V(0f, 1.6f), V(0.92f, 2.14f), V(0.3f, 1.55f), front, rear, 13f, 0f, 0f, 127f, 0f);
        }
    }

    class Limb
    {
        public SpriteRenderer Look, Flash;
        public OrcParts.Part Part;
    }

    Transform rig;
    Limb torso, head, jaw, tasset, cape, pauldron, axe;
    Limb upper, fore, backUpper, backFore, thigh, shin, boot, backThigh, backShin, backBoot;
    SpriteRenderer eye, runes, aura;
    Limb[] near, farSide;           // for tinting and hit flashes

    Pose pose;
    BossMove move = BossMove.Idle;
    float amount = 1f, stride, lastX, hurtUntil, emberAt, trailAt;
    bool flashing, enraged, warning, posed, hard;

    // The thrown axe
    Vector2 throwFrom, throwTo, loose;
    float flight = -1f, recall;
    bool thrown;

    public int Facing { get; set; } = -1;
    public float Size { get; set; } = 1f;
    public bool Seated { get; set; }
    public Color? EyeColor { get; set; }

    public void Init()
    {
        aura = Art.Scaled(transform, "Aura", Fx.Dot, V(0f, 2.3f * Size), V(6.5f * Size, 6.5f * Size), Color.clear,
                          Layer.Monster - 6);
        rig = new GameObject("Rig").transform;
        rig.SetParent(transform, false);

        // Back to front. The axe has a second place, behind his head.
        cape = Add("Cape", OrcParts.Cape, -5);
        backUpper = Add("Back upper arm", OrcParts.UpperArm, -4);
        backFore = Add("Back forearm", OrcParts.ForeArm, -3);
        backThigh = Add("Back thigh", OrcParts.Thigh, -2);
        backShin = Add("Back shin", OrcParts.Shin, -1);
        backBoot = Add("Back boot", OrcParts.Boot, 0);
        thigh = Add("Thigh", OrcParts.Thigh, 3);
        shin = Add("Shin", OrcParts.Shin, 4);
        boot = Add("Boot", OrcParts.Boot, 5);
        torso = Add("Torso", OrcParts.Torso, 6);
        tasset = Add("Tasset", OrcParts.Tasset, 7);
        head = Add("Head", OrcParts.Head, 8);
        jaw = Add("Jaw", OrcParts.Jaw, 9);
        eye = Art.Add(head.Look.transform, "Eye", OrcParts.Eye, V(0.45f, 0.45f), Layer.Monster + 10);
        upper = Add("Upper arm", OrcParts.UpperArm, 11);
        pauldron = Add("Pauldron", OrcParts.Pauldron, 12);
        axe = Add("Axe", OrcParts.Axe, AxeFront);
        runes = Art.Add(axe.Look.transform, "Runes", OrcParts.Runes, Vector2.zero, Layer.Monster + AxeFront + 1);
        fore = Add("Forearm", OrcParts.ForeArm, 15);
        tasset.Look.transform.localScale = new Vector3(1f, 0.74f, 1f);

        near = new[] { torso, head, jaw, tasset, cape, pauldron, axe, upper, fore, thigh, shin, boot };
        farSide = new[] { backUpper, backFore, backThigh, backShin, backBoot };

        pose = Of(Seated ? BossMove.Sit : BossMove.Idle);
        lastX = transform.position.x;
        Apply(0f);
    }

    const int AxeFront = 13, AxeBehind = 1;

    Limb Add(string name, OrcParts.Part part, int order)
    {
        var limb = new Limb { Part = part, Look = Art.Add(rig, name, part.Sprite, Vector2.zero, Layer.Monster + order) };
        limb.Flash = Art.Add(limb.Look.transform, "Flash", part.Flash, Vector2.zero, Layer.Monster + order);
        limb.Flash.color = new Color(1f, 0.88f, 0.82f, 0.42f);
        limb.Flash.enabled = false;
        return limb;
    }

    // Called every frame by whoever moves him. t: how far a wind-up has got.
    public void Show(BossMove next, float t = 1f)
    {
        move = next;
        amount = Mathf.Clamp01(t);
    }

    public void Paint(bool hit, bool angry, bool warns)
    {
        flashing = hit;
        enraged = angry;
        warning = warns;
    }

    public void Hurt() => hurtUntil = Time.time + 0.28f;

    // Where a kick of yours should go: 0 body, 1 legs, 2 head, following the pose he is in
    public Vector2 Spot(int index)
    {
        Vector2 local = index == 1 ? Vector2.Lerp(pose.Hip, pose.Foot, 0.6f)
                      : index == 2 ? Neck() + Turn(V(0.25f, 0.45f), -pose.Lean * 0.35f - pose.Head)
                                   : pose.Hip + Turn(V(0.05f, 0.95f), -pose.Lean);
        return World(local);
    }

    Vector2 World(Vector2 local) => (Vector2)transform.position + V(local.x * Facing, local.y) * Size;
    Vector2 Neck() => pose.Hip + Turn(V(0.34f, 1.66f), -pose.Lean);

    // ---- The thrown axe ----

    // progress 0..1 from his hand to the mark
    public void Throw(Vector2 target, float progress)
    {
        if (!thrown)
        {
            thrown = true;
            throwFrom = axe.Look.transform.position;
        }
        throwTo = target;
        flight = Mathf.Clamp01(progress);
        recall = 0f;
    }

    public void Recall()
    {
        if (thrown && flight >= 0f && recall <= 0f) recall = 0.001f;
    }

    public void DropThrow()
    {
        thrown = false;
        flight = -1f;
        recall = 0f;
    }

    // ---- Posing ----

    void LateUpdate()
    {
        float x = transform.position.x;
        float travelled = x - lastX;
        lastX = x;

        var target = Of(Seated && move != BossMove.SitCast ? BossMove.Sit : move);
        float rate = 11f;
        hard = false;
        switch (move)
        {
            case BossMove.Walk:
            {
                stride += Mathf.Abs(travelled) / 2.2f;
                float a = stride * Mathf.PI * 2f, way = travelled * Facing >= 0f ? 1f : -1f;
                target.Foot = V(0.15f + 0.65f * Mathf.Sin(a) * way, 0.28f + 0.3f * Mathf.Max(0f, Mathf.Cos(a)));
                target.BackFoot = V(-0.1f - 0.65f * Mathf.Sin(a) * way, 0.28f + 0.3f * Mathf.Max(0f, -Mathf.Cos(a)));
                target.Hip.y += 0.07f * Mathf.Abs(Mathf.Cos(a));
                rate = 18f;
                break;
            }
            case BossMove.SlamWind:
            case BossMove.SweepWind:
            case BossMove.ChopWind:
            case BossMove.ThrowWind:
            {
                // The wind-up builds, then he trembles with it: the moment to move
                target = Pose.Mix(Of(BossMove.Idle), target, Mathf.SmoothStep(0f, 1f, amount * 1.45f));
                if (amount > 0.68f) target.Hand += V(Mathf.Sin(Time.time * 70f) * 0.05f, Mathf.Cos(Time.time * 83f) * 0.05f);
                rate = 16f;
                break;
            }
            case BossMove.SlamHit:
            case BossMove.SweepHit:
            case BossMove.ChopHit:
            case BossMove.ThrowRelease:
                rate = 34f;
                hard = true;
                break;
            case BossMove.Dead:
            case BossMove.Kneel:
                rate = 8f;
                break;
        }
        float breath = Mathf.Sin(Time.time * (enraged ? 5f : 2.4f));
        if (move != BossMove.Dead)
        {
            target.Hip.y += breath * 0.035f;
            target.Lean += breath * 1.4f;
            target.Hand.y += breath * 0.03f;
        }
        if (Time.time < hurtUntil && move != BossMove.Dead && move != BossMove.Kneel)
        {
            target = Pose.Mix(target, Of(BossMove.Stagger), 0.85f);
            rate = 30f;
        }

        pose = Pose.Mix(pose, target, posed ? 1f - Mathf.Exp(-rate * Time.deltaTime) : 1f);
        posed = true;
        Apply(Time.deltaTime);
        Effects();
    }

    static Vector2 Turn(Vector2 v, float degrees) => Quaternion.Euler(0f, 0f, degrees) * (Vector3)v;
    static Vector2 Along(float degrees) => V(Mathf.Cos(degrees * Mathf.Deg2Rad), Mathf.Sin(degrees * Mathf.Deg2Rad));

    // The middle joint of a two-part limb; "towards" says which way it bends
    static Vector2 Joint(Vector2 root, ref Vector2 end, float first, float second, Vector2 towards)
    {
        var line = end - root;
        float length = Mathf.Clamp(line.magnitude, Mathf.Abs(first - second) + 0.02f, first + second - 0.01f);
        var dir = line.normalized;
        end = root + dir * length;
        float along = (first * first - second * second + length * length) / (2f * length);
        float off = Mathf.Sqrt(Mathf.Max(0f, first * first - along * along));
        var side = V(-dir.y, dir.x);
        if (side.x * towards.x + side.y * towards.y < 0f) side = -side;
        return root + dir * along + side * off;
    }

    static void Put(Limb limb, Vector2 at, float degrees)
    {
        var t = limb.Look.transform;
        t.localPosition = at;
        t.localRotation = Quaternion.Euler(0f, 0f, degrees);
    }

    // A part painted hanging downwards, laid from one joint to the next
    static void Span(Limb limb, Vector2 from, Vector2 to)
    {
        var d = to - from;
        Put(limb, from, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg + 90f);
    }

    void Apply(float dt)
    {
        rig.localScale = new Vector3(Facing * Size, Size, 1f);
        var hip = pose.Hip;

        Put(torso, hip, -pose.Lean);
        Put(tasset, hip, -pose.Lean * 0.25f);
        Put(cape, hip + Turn(V(-0.45f, 1.66f), -pose.Lean),
            -pose.Lean * 0.25f + Mathf.Sin(Time.time * 2.6f) * 3.5f);

        var neck = Neck();
        float headTurn = -pose.Lean * 0.35f - pose.Head;
        Put(head, neck, headTurn);
        Put(jaw, neck + Turn(V(0.12f, 0.25f), headTurn), headTurn - pose.Jaw * 27f);

        // Legs: knees bend forwards
        for (int side = 0; side < 2; side++)
        {
            bool front = side == 0;
            var root = hip + V(front ? 0.14f : -0.14f, -0.02f);
            var target = front ? pose.Foot : pose.BackFoot;
            target.y = Mathf.Max(target.y, 0.28f);
            var knee = Joint(root, ref target, ThighLength, ShinLength, V(1f, move == BossMove.Kneel && !front ? -0.6f : 0f));
            Span(front ? thigh : backThigh, root, knee);
            Span(front ? shin : backShin, knee, target);
            float tiptoe = Mathf.Clamp01((target.y - 0.3f) * 1.6f) * -22f;
            Put(front ? boot : backBoot, target, move == BossMove.Kneel && !front ? -55f : tiptoe);
        }

        // The axe arm
        var shoulder = hip + Turn(V(0.16f, 1.42f), -pose.Lean);
        var hand = pose.Hand;
        var elbow = Joint(shoulder, ref hand, UpperLength, ForeLength, V(-0.5f, -1f));
        Span(upper, shoulder, elbow);
        Span(fore, elbow, hand);
        Put(pauldron, shoulder, -pose.Lean * 0.7f);

        var haft = Along(pose.Axe) * pose.Reach;
        var other = Vector2.Lerp(pose.OffHand, hand - haft * 0.55f, pose.Grip);
        var backShoulder = hip + Turn(V(-0.1f, 1.52f), -pose.Lean);
        var backElbow = Joint(backShoulder, ref other, UpperLength, ForeLength, V(-0.5f, -1f));
        Span(backUpper, backShoulder, backElbow);
        Span(backFore, backElbow, other);

        PlaceAxe(hand, dt);

        bool angry = enraged || warning;
        eye.color = EyeColor ?? (warning ? Painter.Hex(0xFFE14D) : enraged ? Palette.Danger : Painter.Hex(0xFF7A1E));
        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * (angry ? 14f : 3f));
        runes.color = warning ? new Color(1f, 0.82f, 0.25f, 0.75f + 0.25f * pulse)
                    : enraged ? new Color(1f, 0.2f, 0.15f, 0.65f + 0.35f * pulse)
                              : new Color(1f, 0.38f, 0.12f, 0.45f + 0.3f * pulse);
        aura.color = enraged ? new Color(1f, 0.1f, 0.08f, 0.24f + 0.16f * pulse)
                             : new Color(1f, 0.35f, 0.15f, 0.07f + 0.05f * pulse);

        var tint = enraged ? new Color(1f, 0.74f, 0.7f) : Color.white;
        var far = enraged ? new Color(0.62f, 0.45f, 0.5f) : new Color(0.55f, 0.55f, 0.66f);
        foreach (var limb in near)
        {
            limb.Look.color = tint;
            limb.Flash.enabled = flashing;
        }
        foreach (var limb in farSide)
        {
            limb.Look.color = far;
            limb.Flash.enabled = flashing;
        }
    }

    void PlaceAxe(Vector2 hand, float dt)
    {
        var t = axe.Look.transform;
        float length = pose.Reach >= 0f ? Mathf.Max(0.18f, pose.Reach) : Mathf.Min(-0.18f, pose.Reach);
        // Laid back over the shoulder it passes behind his head
        axe.Look.sortingOrder = Layer.Monster + (pose.Axe > 108f && pose.Reach > 0f && !thrown ? AxeBehind : AxeFront);
        axe.Flash.sortingOrder = axe.Look.sortingOrder;
        runes.sortingOrder = axe.Look.sortingOrder + 1;

        if (!thrown)
        {
            Put(axe, hand, pose.Axe - 90f);
            t.localScale = new Vector3(1f, length, 1f);
            return;
        }

        // In flight: an arc out, stuck in the floor, then spinning home
        float p = flight;
        var stuck = throwTo + V(0.66f * Facing, 1.62f) * Size;       // the head just in the floor
        var at = Vector2.Lerp(throwFrom, stuck, p) + Vector2.up * (Mathf.Sin(p * Mathf.PI) * 3f);
        float spin = p < 1f ? 90f - p * 990f : 248f;
        if (recall > 0f)
        {
            recall += dt / 0.32f;
            at = Vector2.Lerp(stuck, World(hand), recall)
                 + Vector2.up * (Mathf.Sin(Mathf.Clamp01(recall) * Mathf.PI) * 2f);
            spin = 248f + recall * 830f;
            if (recall >= 1f) DropThrow();
        }
        loose = at;
        var local = at - (Vector2)transform.position;
        Put(axe, V(local.x * Facing, local.y) / Size, spin - 90f);
        t.localScale = Vector3.one;
    }

    void Effects()
    {
        // A burning smear behind the blade while it cuts, and behind the axe in flight
        bool flying = thrown && (flight < 1f || recall > 0f);
        if ((hard || flying) && Time.time >= trailAt)
        {
            trailAt = Time.time + 0.022f;
            var t = axe.Look.transform;
            float turn = t.localRotation.eulerAngles.z;
            Fx.Smear(axe.Part.Flash, t.position, Facing < 0, t.localScale.y < 0f, Facing > 0 ? turn : -turn,
                     new Color(1f, 0.55f, 0.2f, 0.34f), 0.16f, new Vector2(1f, Mathf.Abs(t.localScale.y)) * Size);
        }
        if (enraged && move != BossMove.Dead && Time.time >= emberAt)
        {
            emberAt = Time.time + 0.09f;
            Fx.Ember((Vector2)transform.position + V(Random.Range(-1.1f, 1.1f), Random.Range(0.6f, 3.6f)));
        }
    }

    // Where the blade is now, for sparks and dust
    public Vector2 BladePoint
    {
        get
        {
            if (thrown) return loose;
            var local = pose.Hand + Along(pose.Axe) * (1.75f * pose.Reach);
            return World(local);
        }
    }
}
