using System;
using UnityEngine;

// Walks back and forth. Hurts on touch. Jump over it, slide past it, blink past it or fight it.
public class Monster : MonoBehaviour, IHittable, IResettable
{
    static readonly Color Normal = new Color(0.8f, 0.25f, 0.3f);

    Rigidbody2D body;
    SpriteRenderer visual;
    Vector2 start;
    float left;
    float right;
    float push;
    float stunnedUntil;
    float flashUntil;
    int direction = -1;
    int damageTaken;
    int maxHealth;
    Color tint;
    Action hurtPlayer;
    Action<int> parry;              // set when the armour is spiked
    GameObject spikes;
    float cycleStart;

    public static bool Enraged;     // his Blood Rage; set by Powers, which also resets it
    public bool Alive => gameObject.activeSelf;
    public float X => transform.position.x;
    public bool SpikesOut => parry != null
        && Mathf.Repeat(Time.time - cycleStart, GameConfig.SpikesOutTime + GameConfig.SpikesInTime)
           < GameConfig.SpikesOutTime;

    public static Monster Create(Transform parent, float leftX, float rightX,
                                 int armouredHealth = 0, Action onHurtPlayer = null)
    {
        var go = new GameObject("Monster") { layer = PlayerController.ActorLayer };
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector2(rightX, 0.6f);

        var monster = go.AddComponent<Monster>();
        monster.left = leftX;
        monster.right = rightX;
        monster.start = go.transform.position;
        monster.hurtPlayer = onHurtPlayer;
        if (armouredHealth > 0)
        {
            monster.maxHealth = armouredHealth;
            monster.tint = new Color(0.55f, 0.55f, 0.7f); // steel plates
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

        visual = Shapes.Rectangle("Body", transform, Vector2.zero, new Vector2(0.9f, 1.2f), Normal, 3);
        Shapes.Rectangle("Eye L", transform, new Vector2(-0.2f, 0.25f), new Vector2(0.15f, 0.15f), Color.white, 4);
        Shapes.Rectangle("Eye R", transform, new Vector2(0.2f, 0.25f), new Vector2(0.15f, 0.15f), Color.white, 4);
        maxHealth = GameConfig.MonsterHealth;
        tint = Normal;
    }

    // The spikes come and go. Swinging at them while they are out calls onParry instead of hurting.
    public void AddSpikes(Action<int> onParry)
    {
        parry = onParry;
        cycleStart = Time.time;

        spikes = new GameObject("Armour spikes");
        spikes.transform.SetParent(transform, false);
        var points = new[]
        {
            new Vector2(-0.3f, 0.65f), new Vector2(0f, 0.7f), new Vector2(0.3f, 0.65f),
            new Vector2(-0.5f, 0.2f), new Vector2(0.5f, 0.2f),
            new Vector2(-0.5f, -0.25f), new Vector2(0.5f, -0.25f)
        };
        foreach (var point in points)
        {
            var tooth = Shapes.Rectangle("Spike", spikes.transform, point, new Vector2(0.24f, 0.24f),
                                         new Color(1f, 0.8f, 0.35f), 5);
            tooth.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
        }
    }

    void Update()
    {
        var rage = new Color(1f, 0.55f, 0f);
        visual.color = Time.time < flashUntil ? Color.white : Enraged ? Color.Lerp(tint, rage, 0.55f) : tint;
        if (spikes != null) spikes.SetActive(SpikesOut);
    }

    void FixedUpdate()
    {
        var position = body.position;

        if (Time.time >= stunnedUntil)
        {
            position.x += direction * GameConfig.MonsterSpeed * (Enraged ? 1.4f : 1f) * Time.fixedDeltaTime;
            if (position.x <= left) direction = 1;
            else if (position.x >= right) direction = -1;
        }

        position.x = Mathf.Clamp(position.x + push, left, right);
        push = 0f;
        body.MovePosition(position);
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
        if (SpikesOut)
        {
            parry(fromDirection);
            return;
        }

        damageTaken++;
        if (damageTaken >= maxHealth + (Enraged ? 1 : 0))
        {
            gameObject.SetActive(false);
            return;
        }
        push = fromDirection * GameConfig.MonsterPushBack;
        stunnedUntil = Time.time + GameConfig.MonsterStunTime;
        flashUntil = Time.time + 0.1f;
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
        cycleStart = Time.time;
    }
}
