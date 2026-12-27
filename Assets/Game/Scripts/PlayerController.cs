using UnityEngine;

public class PlayerController : MonoBehaviour
{
    // "Ignore Raycast" layer: ground checks and blink skip the player, monsters and spikes
    public const int ActorLayer = 2;

    static readonly Color Normal = new Color(0.95f, 0.85f, 0.45f);
    static readonly Color NoBlink = new Color(0.7f, 0.5f, 0.35f);

    Rigidbody2D body;
    BoxCollider2D box;
    SpriteRenderer visual;
    Transform eye;

    PlayerInput2D input;
    float jumpBufferedUntil = -1f;
    float coyoteUntil = -1f;
    float nextDashTime;
    float slideUntil;
    float knockbackUntil;
    bool jumpRising;
    int blinksUsed;
    bool airJumpUsed;
    int facing = 1;
    Vector2 checkpoint;
    MovingPlatform ride;
    float carriedSpeed;
    float airSince = -1f;

    public bool Grounded { get; private set; }
    public bool Sliding { get; private set; }
    public bool BlinkReady => blinksUsed < MaxBlinks;
    public bool HasBlinked => blinksUsed > 0;       // since last on the ground
    public int MaxBlinks { get; set; } = 1;
    public bool DoubleJump { get; set; }
    public bool Frozen { get; private set; }
    public bool Held { get; private set; }   // watching a cutscene
    public bool Scripted { get; private set; }   // in a kick: something else is moving the body
    public int Facing => facing;
    public bool Riding => ride != null;
    public float LandedAt { get; private set; } = -10f;
    public float HorizontalSpeed => body.linearVelocity.x;
    public int JumpCount { get; private set; }
    public int SlideCount { get; private set; }
    public int BlinkCount { get; private set; }
    public Vector2 Center => body.position;
    public Vector2 Checkpoint => checkpoint;

    public static PlayerController Create(Transform parent, Vector2 position)
    {
        var go = new GameObject("Player") { layer = ActorLayer };
        go.transform.SetParent(parent, false);
        go.transform.position = position;
        return go.AddComponent<PlayerController>();
    }

    void Awake()
    {
        body = gameObject.AddComponent<Rigidbody2D>();
        body.freezeRotation = true;
        body.gravityScale = GameConfig.GravityScale;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        body.sleepMode = RigidbodySleepMode2D.NeverSleep;

        box = gameObject.AddComponent<BoxCollider2D>();
        // No friction, so the player never sticks to walls
        box.sharedMaterial = new PhysicsMaterial2D("NoFriction") { friction = 0f, bounciness = 0f };

        visual = Shapes.Rectangle("Body", transform, Vector2.zero, Vector2.one, Normal, 5);
        eye = Shapes.Rectangle("Eye", transform, Vector2.zero, new Vector2(0.18f, 0.18f),
                               Color.black, 6).transform;

        SetHeight(GameConfig.StandHeight);
        checkpoint = transform.position;
    }

    void Update()
    {
        if (Frozen || Held || Scripted) return;
        input = PlayerInput2D.Read();

        if (input.Move != 0f && !Sliding) facing = input.Move > 0f ? 1 : -1;
        if (input.JumpPressed) jumpBufferedUntil = Time.time + GameConfig.JumpBufferTime;
        if (input.DashPressed && Time.time >= nextDashTime) Dash();

        eye.localPosition = new Vector2(facing * 0.2f, Sliding ? -0.2f : 0.45f);
        visual.color = BlinkReady ? Normal : NoBlink;
    }

    void FixedUpdate()
    {
        if (Frozen || Scripted) return;
        CheckGround();

        if (Sliding && Time.time >= slideUntil && HasHeadroom()) EndSlide();

        TryJump();

        var velocity = body.linearVelocity;
        velocity.x -= carriedSpeed; // steer relative to whatever we stand on

        if (Sliding)
        {
            velocity.x = facing * GameConfig.SlideSpeed;
        }
        else if (Time.time >= knockbackUntil)
        {
            float acceleration = Grounded ? GameConfig.GroundAcceleration : GameConfig.AirAcceleration;
            velocity.x = Mathf.MoveTowards(velocity.x, input.Move * GameConfig.RunSpeed,
                                           acceleration * Time.fixedDeltaTime);
        }

        carriedSpeed = ride != null ? ride.VelocityX : 0f;
        velocity.x += carriedSpeed;

        if (jumpRising && !input.JumpHeld && velocity.y > 0f)
        {
            velocity.y *= GameConfig.JumpCutMultiplier;
            jumpRising = false;
        }
        if (velocity.y <= 0f) jumpRising = false;

        velocity.y = Mathf.Max(velocity.y, -GameConfig.MaxFallSpeed);
        body.linearVelocity = velocity;
        body.gravityScale = velocity.y < 0f
            ? GameConfig.GravityScale * GameConfig.FallGravityMultiplier
            : GameConfig.GravityScale;
    }

    void CheckGround()
    {
        var feet = body.position + Vector2.down * (GameConfig.StandHeight * 0.5f + 0.04f);
        var size = new Vector2(GameConfig.BodyWidth - 0.1f, 0.06f);
        var under = Physics2D.OverlapBox(feet, size, 0f, Physics2D.DefaultRaycastLayers);
        Grounded = body.linearVelocity.y <= 0.1f && under != null;
        ride = Grounded ? under.GetComponent<MovingPlatform>() : null;

        if (!Grounded)
        {
            if (airSince < 0f) airSince = Time.time;
            return;
        }
        if (airSince >= 0f && Time.time - airSince > 0.1f) LandedAt = Time.time;
        airSince = -1f;
        coyoteUntil = Time.time + GameConfig.CoyoteTime;
        blinksUsed = 0;
        airJumpUsed = false;
    }

    void TryJump()
    {
        if (Time.time > jumpBufferedUntil) return;
        bool fromGround = Time.time <= coyoteUntil;
        // Near the floor the press is kept for the landing, not spent on the air jump
        if (!fromGround && (!DoubleJump || airJumpUsed || Sliding || LandingSoon())) return;
        if (Sliding)
        {
            if (!HasHeadroom()) return;
            EndSlide();
        }

        var velocity = body.linearVelocity;
        float gravity = Mathf.Abs(Physics2D.gravity.y) * GameConfig.GravityScale;
        velocity.y = Mathf.Sqrt(2f * gravity * GameConfig.JumpHeight);
        body.linearVelocity = velocity;

        if (!fromGround) airJumpUsed = true;
        JumpCount++;
        jumpRising = true;
        jumpBufferedUntil = -1f;
        coyoteUntil = -1f;
    }

    bool LandingSoon()
    {
        if (body.linearVelocity.y >= 0f) return false;
        var feet = body.position + Vector2.down * (GameConfig.StandHeight * 0.5f - 0.1f);
        var size = new Vector2(GameConfig.BodyWidth - 0.1f, 0.1f);
        return Physics2D.BoxCast(feet, size, 0f, Vector2.down, 0.7f, Physics2D.DefaultRaycastLayers).collider != null;
    }

    // Is any part of the body inside this rectangle?
    public bool Touches(SpriteRenderer area)
    {
        Vector2 center = area.transform.position;
        Vector2 size = area.transform.localScale;
        float bottom = body.position.y - GameConfig.StandHeight * 0.5f;
        float top = bottom + (Sliding ? GameConfig.SlideHeight : GameConfig.StandHeight);
        return Mathf.Abs(body.position.x - center.x) < (size.x + GameConfig.BodyWidth) * 0.5f
               && bottom < center.y + size.y * 0.5f && top > center.y - size.y * 0.5f;
    }

    void Dash()
    {
        if (Sliding) return;

        if (Grounded)
        {
            Sliding = true;
            SlideCount++;
            slideUntil = Time.time + GameConfig.SlideDuration;
            SetHeight(GameConfig.SlideHeight);
        }
        else
        {
            if (!BlinkReady) return;
            Blink();
        }
        nextDashTime = Time.time + GameConfig.DashCooldown;
    }

    // Short teleport that stops in front of walls
    void Blink()
    {
        var direction = Vector2.right * facing;
        var size = new Vector2(GameConfig.BodyWidth - 0.05f, GameConfig.StandHeight - 0.1f);
        var hit = Physics2D.BoxCast(body.position, size, 0f, direction,
                                    GameConfig.BlinkDistance, Physics2D.DefaultRaycastLayers);
        float distance = hit.collider != null ? hit.distance : GameConfig.BlinkDistance;

        var trail = Shapes.Rectangle("Blink trail", transform.parent, transform.position,
                                     new Vector2(GameConfig.BodyWidth, GameConfig.StandHeight),
                                     new Color(0.5f, 0.8f, 1f, 0.45f), 4);
        Destroy(trail.gameObject, 0.15f);

        var target = body.position + direction * distance;
        body.position = target;
        transform.position = target;
        body.linearVelocity = new Vector2(facing * GameConfig.RunSpeed, 0f);

        carriedSpeed = 0f;
        BlinkCount++;
        blinksUsed++;
        jumpRising = false;
    }

    bool HasHeadroom()
    {
        float upperHeight = GameConfig.StandHeight - GameConfig.SlideHeight;
        var center = body.position + Vector2.up * (GameConfig.SlideHeight - upperHeight * 0.5f);
        var size = new Vector2(GameConfig.BodyWidth - 0.05f, upperHeight - 0.05f);
        return Physics2D.OverlapBox(center, size, 0f, Physics2D.DefaultRaycastLayers) == null;
    }

    void EndSlide()
    {
        Sliding = false;
        SetHeight(GameConfig.StandHeight);
    }

    // The feet stay in place; only the top of the body moves
    void SetHeight(float height)
    {
        float offset = (height - GameConfig.StandHeight) * 0.5f;
        // Slightly rounded corners stop the body snagging where two floor pieces meet
        const float corner = 0.04f;
        box.edgeRadius = corner;
        box.size = new Vector2(GameConfig.BodyWidth - corner * 2f, height - corner * 2f);
        box.offset = new Vector2(0f, offset);
        visual.transform.localScale = new Vector3(GameConfig.BodyWidth, height, 1f);
        visual.transform.localPosition = new Vector3(0f, offset, 0f);
    }

    // ---- Kicks ----

    public void BeginMove()
    {
        if (Sliding) EndSlide();
        Scripted = true;
        Grounded = false;
        jumpRising = false;
        jumpBufferedUntil = coyoteUntil = -1f;
        carriedSpeed = 0f;
        ride = null;
        body.linearVelocity = Vector2.zero;
        body.bodyType = RigidbodyType2D.Kinematic;
        body.interpolation = RigidbodyInterpolation2D.None;
    }

    public void MoveTo(Vector2 position)
    {
        body.position = position;
        transform.position = position;
    }

    public void Face(int direction) => facing = direction;

    // Spins the drawing only; a tucked body is a ball
    public void SetPose(float angle, bool tucked)
    {
        var rotation = Quaternion.Euler(0f, 0f, angle);
        visual.transform.localRotation = rotation;
        visual.transform.localScale = tucked
            ? new Vector3(1.1f, 1.1f, 1f)
            : new Vector3(GameConfig.BodyWidth, GameConfig.StandHeight, 1f);
        eye.localPosition = rotation * new Vector3(facing * 0.2f, tucked ? 0.3f : 0.45f, 0f);
    }

    void EndMove()
    {
        if (!Scripted) return;
        Scripted = false;
        body.bodyType = RigidbodyType2D.Dynamic;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;
        body.linearVelocity = Vector2.zero;
        input = new PlayerInput2D();
        SetPose(0f, false);
    }

    // Thrown off after a kick or a bump, with steering locked for a moment
    public void Launch(Vector2 velocity, float lockTime)
    {
        EndMove();
        if (Sliding && HasHeadroom()) EndSlide();
        knockbackUntil = Time.time + lockTime;
        body.linearVelocity = velocity;
        carriedSpeed = 0f;
        jumpRising = false;
        blinksUsed = 0;
    }

    public void Knockback(int direction)
    {
        EndMove();
        if (Sliding && HasHeadroom()) EndSlide();
        knockbackUntil = Time.time + GameConfig.KnockbackTime;
        body.linearVelocity = new Vector2(direction * GameConfig.KnockbackSpeed,
                                          GameConfig.KnockbackSpeed * 0.6f);
        carriedSpeed = 0f;
        jumpRising = false;
    }

    public void SetCheckpoint(Vector2 position) => checkpoint = position;

    public void Hold(bool held)
    {
        Held = held;
        input = new PlayerInput2D();
        jumpBufferedUntil = -1f;
    }

    public void SetVisible(bool visible)
    {
        visual.enabled = visible;
        eye.gameObject.SetActive(visible);
    }

    // Used on death: stop moving and disappear
    public void Freeze()
    {
        EndMove();
        Frozen = true;
        body.linearVelocity = Vector2.zero;
        body.simulated = false;
        SetVisible(false);
    }

    public void Revive(Vector2 position)
    {
        EndMove();
        if (Sliding) EndSlide();
        checkpoint = position;

        transform.position = position;
        body.simulated = true;
        body.position = position;
        body.linearVelocity = Vector2.zero;

        input = new PlayerInput2D();
        jumpBufferedUntil = -1f;
        coyoteUntil = -1f;
        knockbackUntil = 0f;
        carriedSpeed = 0f;
        ride = null;
        airSince = -1f;
        LandedAt = -10f;
        jumpRising = false;
        blinksUsed = 0;
        airJumpUsed = false;
        Frozen = false;
        SetVisible(true);
    }
}
