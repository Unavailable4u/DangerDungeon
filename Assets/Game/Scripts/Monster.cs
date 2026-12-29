using System;
using UnityEngine;

public enum MonsterKind { Demon, Goblin, Skeleton }

// Paces its post until it sees you, then comes straight for you. Hurts on touch.
// Jump over it, fight it, or dash through it, which cuts it down.
public class Monster : MonoBehaviour, IHittable, IResettable
{
    Rigidbody2D body;
    MonsterArt art;
    Vector2 start;
    float left;
    float right;
    float push;
    float stunnedUntil;
    float flashUntil;
    float chargeAt;
    float nextSwing;
    int direction = -1;
    int damageTaken;
    int maxHealth;
    Action hurtPlayer;
    Action<int> parry;              // set when the armour is spiked
    GameObject spikes;
    float cycleStart;

    public static bool Enraged;     // his Blood Rage; set by Powers, which also resets it
    public bool Alive => gameObject.activeSelf;
    public float X => transform.position.x;
    public MonsterKind Kind { get; private set; }
    public bool Armoured { get; private set; }
    public bool Alerted { get; private set; }
    public int Facing => direction;
    public float AttackedAt { get; private set; } = -10f;   // for the drawing's strike
    public Choice? SlainBy { get; private set; }            // set when a dash cut it down
    public bool Flashing => Time.time < flashUntil;
    public bool SpikesOut => parry != null
        && Mathf.Repeat(Time.time - cycleStart, GameConfig.SpikesOutTime + GameConfig.SpikesInTime)
           < GameConfig.SpikesOutTime;

    float ChaseSpeed => Armoured ? GameConfig.KnightChaseSpeed
                      : Kind == MonsterKind.Goblin ? GameConfig.GoblinChaseSpeed
                      : Kind == MonsterKind.Skeleton ? GameConfig.SkeletonChaseSpeed
                      : GameConfig.DemonChaseSpeed;

    public static Monster Create(Transform parent, float leftX, float rightX,
                                 int armouredHealth = 0, Action onHurtPlayer = null,
                                 MonsterKind kind = MonsterKind.Demon)
    {
        var go = new GameObject("Monster") { layer = PlayerController.ActorLayer };
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector2(rightX, 0.6f);

        var monster = go.AddComponent<Monster>();
        monster.left = leftX;
        monster.right = rightX;
        monster.start = go.transform.position;
        monster.hurtPlayer = onHurtPlayer;
        monster.Kind = kind;
        if (armouredHealth > 0)
        {
            monster.maxHealth = armouredHealth;
            monster.Armoured = true;    // steel plates
        }
        return monster;
    }

    void Awake()
    {
        body = gameObject.AddComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Kinematic;

        var box = gameObject.AddComponent<BoxCollider2D>();
        box.size = new Vector2(0.9f, 1.2f);
        box.isTrigger = true;

        maxHealth = GameConfig.MonsterHealth;
        art = gameObject.AddComponent<MonsterArt>();
        art.Init(this);
    }

    // The spikes come and go. Swinging at them while they are out calls onParry instead of hurting.
    public void AddSpikes(Action<int> onParry)
    {
        parry = onParry;
        cycleStart = Time.time;

        spikes = new GameObject("Armour spikes");
        spikes.transform.SetParent(transform, false);
        Art.Add(spikes.transform, "Blades", MonsterArt.Spikes, Vector2.zero, Layer.Monster + 2);
    }

    void Update()
    {
        if (spikes != null) spikes.SetActive(SpikesOut);
    }

    void FixedUpdate()
    {
        var position = body.position;

        if (Time.time >= stunnedUntil)
        {
            Look(position);
            float speed = GameConfig.MonsterSpeed;
            if (Alerted)
            {
                float gap = PlayerController.Current.Center.x - position.x;
                if (Mathf.Abs(gap) > 0.15f) direction = gap > 0f ? 1 : -1;
                // It stops at arm's length and swings, rather than walking through you
                speed = Time.time < chargeAt || Mathf.Abs(gap) <= 0.6f ? 0f : ChaseSpeed;
            }
            else if (position.x <= left) direction = 1;
            else if (position.x >= right) direction = -1;

            float next = position.x + direction * speed * (Enraged ? 1.4f : 1f) * Time.fixedDeltaTime;
            if (CanStand(position, next, direction)) position.x = next;
            else if (!Alerted) direction = -direction;
        }

        if (push != 0f)
        {
            if (CanStand(position, position.x + push, push > 0f ? 1 : -1)) position.x += push;
            push = 0f;
        }
        body.MovePosition(position);
    }

    // It never walks off a ledge, into a wall, or too far from its post
    bool CanStand(Vector2 at, float x, int way)
    {
        if (x < left - GameConfig.MonsterLeash || x > right + GameConfig.MonsterLeash) return false;
        var floor = new Vector2(x + way * 0.35f, at.y - 0.72f);
        if (Physics2D.OverlapBox(floor, new Vector2(0.1f, 0.16f), 0f, Physics2D.DefaultRaycastLayers) == null)
            return false;
        var ahead = new Vector2(x + way * 0.45f, at.y);
        return Physics2D.OverlapBox(ahead, new Vector2(0.1f, 0.7f), 0f, Physics2D.DefaultRaycastLayers) == null;
    }

    void Look(Vector2 at)
    {
        var player = PlayerController.Current;
        if (player == null || player.Frozen || player.Held)
        {
            Alerted = false;
            return;
        }

        var to = player.Center - at;
        float away = Mathf.Abs(to.x);
        if (Alerted)
        {
            if (away > GameConfig.MonsterGiveUp || Mathf.Abs(to.y) > 4.5f) Alerted = false;
        }
        else if (Mathf.Abs(to.y) < 1.8f
                 && away < (to.x * direction > 0f ? GameConfig.MonsterSightAhead : GameConfig.MonsterSightBehind)
                 && Physics2D.BoxCast(at, new Vector2(0.1f, 0.1f), 0f, new Vector2(to.x > 0f ? 1f : -1f, 0f), away,
                                      Physics2D.DefaultRaycastLayers).collider == null)
        {
            direction = to.x > 0f ? 1 : -1;
            Notice(GameConfig.MonsterNoticeTime);
        }

        if (Alerted && away < 1.7f && Mathf.Abs(to.y) < 1.4f && Time.time >= nextSwing)
        {
            AttackedAt = Time.time;
            nextSwing = Time.time + 0.8f;
        }
    }

    // The pause before the charge is your warning
    void Notice(float pause)
    {
        Alerted = true;
        chargeAt = Time.time + pause;
        Fx.Alert((Vector2)transform.position + Vector2.up * 1.25f);
    }

    void OnTriggerStay2D(Collider2D other)
    {
        var target = other.GetComponent<PlayerHealth>();
        if (target == null) return;
        if (other.GetComponent<PlayerController>().Sliding) return; // sliding dodges it

        int knockDirection = other.transform.position.x >= transform.position.x ? 1 : -1;
        hurtPlayer?.Invoke();
        target.Damage(1, knockDirection, "A monster got you.");
    }

    public void Hit(int fromDirection)
    {
        if (!Alive) return;
        if (SpikesOut)
        {
            parry(fromDirection);
            return;
        }

        damageTaken++;
        if (damageTaken >= maxHealth + (Enraged ? 1 : 0))
        {
            Die(fromDirection);
            return;
        }
        push = fromDirection * GameConfig.MonsterPushBack;
        stunnedUntil = Time.time + GameConfig.MonsterStunTime;
        flashUntil = Time.time + 0.1f;
        if (!Alerted) Notice(0f);
    }

    // A slide or blink goes clean through it, armour, spikes and all
    public void Slay(Choice way, int fromDirection)
    {
        if (!Alive) return;
        SlainBy = way;
        Fx.Cut(transform.position, fromDirection * -18f, 3.2f);
        Fx.HitStop(0.05f);
        Die(fromDirection);
    }

    void Die(int fromDirection)
    {
        art.Slain(fromDirection);
        Fx.Soul(transform.position);
        gameObject.SetActive(false);
    }

    public void ResetState()
    {
        gameObject.SetActive(true);
        transform.position = start;
        body.position = start;
        damageTaken = 0;
        direction = -1;
        push = 0f;
        stunnedUntil = 0f;
        flashUntil = 0f;
        chargeAt = nextSwing = 0f;
        AttackedAt = -10f;
        Alerted = false;
        SlainBy = null;
        cycleStart = Time.time;
    }
}
