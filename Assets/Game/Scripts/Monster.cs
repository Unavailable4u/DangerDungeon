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
    int health;
    int maxHealth;
    Color tint;
    Action hurtPlayer;

    public bool Alive => gameObject.activeSelf;
    public float X => transform.position.x;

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
            monster.maxHealth = monster.health = armouredHealth;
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
        maxHealth = health = GameConfig.MonsterHealth;
        tint = Normal;
    }

    void Update() => visual.color = Time.time < flashUntil ? Color.white : tint;

    void FixedUpdate()
    {
        var position = body.position;

        if (Time.time >= stunnedUntil)
        {
            position.x += direction * GameConfig.MonsterSpeed * Time.fixedDeltaTime;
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
        health--;
        if (health <= 0)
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
        health = maxHealth;
        direction = -1;
        push = 0f;
        stunnedUntil = 0f;
        flashUntil = 0f;
    }
}
