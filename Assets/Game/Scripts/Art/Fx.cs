using System.Collections.Generic;
using UnityEngine;

// Short-lived pieces: dust, sparks, smoke, afterimages and rings. Plain sprites from a small pool,
// so nothing needs a particle material.
public class Fx : MonoBehaviour
{
    class Piece
    {
        public SpriteRenderer Sprite;
        public Vector2 Velocity;
        public Color Colour;
        public float Born, Life, From, To, Gravity, Spin, Drag;
        public float Squash = 1f;
        public float Turn;
        public bool Fixed;          // keeps its own size and rotation: afterimages and cracks
        public Vector3 Size;
    }

    float resumeAt = -1f;
    const float Slowed = 0.05f;

    static Fx runner;
    readonly List<Piece> live = new List<Piece>();
    readonly Stack<SpriteRenderer> spare = new Stack<SpriteRenderer>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ClearStatics()
    {
        runner = null;
        Time.timeScale = 1f;
    }

    static Fx Runner
    {
        get
        {
            if (runner == null) runner = new GameObject("Effects").AddComponent<Fx>();
            return runner;
        }
    }

    // ---- Shapes ----

    public static Sprite Dot => Art.Unit("dot", p => p.Glow(new Vector2(0.5f, 0.5f), 0.5f, Color.white), 64);

    public static Sprite Leaf => Art.Unit("leaf", p =>
    {
        // A five-pointed maple leaf
        var points = new Vector2[10];
        for (int i = 0; i < points.Length; i++)
        {
            float a = Mathf.PI * 0.5f + i * Mathf.PI / 5f, r = i % 2 == 0 ? 0.49f : 0.2f;
            points[i] = new Vector2(0.5f + Mathf.Cos(a) * r, 0.5f + Mathf.Sin(a) * r);
        }
        p.Poly(Color.white, points);
    }, 32);

    static Sprite Shard => Art.Unit("shard", p =>
        p.Poly(Color.white, new Vector2(0.1f, 0.2f), new Vector2(0.95f, 0.5f), new Vector2(0.3f, 0.85f)), 32);

    public static Sprite RingShape => Art.Unit("ring", p =>
    {
        p.Ring(new Vector2(0.5f, 0.5f), 0.43f, 0.05f, Color.white);
        p.Glow(new Vector2(0.5f, 0.5f), 0.5f, new Color(1f, 1f, 1f, 0.3f), 1f);
    });

    static Sprite Puff => Art.Unit("puff", p =>
    {
        for (int i = 0; i < 7; i++)
        {
            float a = i * 0.9f;
            p.Glow(new Vector2(0.5f + Mathf.Cos(a) * 0.2f, 0.5f + Mathf.Sin(a) * 0.17f), 0.28f,
                   new Color(1f, 1f, 1f, 0.85f));
        }
    }, 64);

    public static Sprite Vignette(float strength) => Art.Get("fx vignette", () =>
    {
        var p = new Painter(-0.5f, -0.5f, 0.5f, 0.5f, 64f);
        p.Each((x, y) => new Color(0f, 0f, 0f, strength * Mathf.Clamp01((Mathf.Sqrt(x * x + y * y) - 0.3f) * 2.4f)));
        return p.ToSprite();
    });

    // ---- Spawning ----

    Piece Spawn(Sprite sprite, Vector2 at, Color colour, float life, float from, float to, int order)
    {
        SpriteRenderer renderer = null;
        while (spare.Count > 0 && renderer == null) renderer = spare.Pop();
        if (renderer == null) renderer = Art.Add(transform, "Bit", sprite, at, order);
        renderer.sprite = sprite;
        renderer.sortingOrder = order;
        renderer.flipX = false;
        renderer.flipY = false;
        renderer.enabled = true;
        renderer.color = colour;
        renderer.transform.position = at;
        renderer.transform.rotation = Quaternion.identity;
        renderer.transform.localScale = new Vector3(from, from, 1f);
        var piece = new Piece { Sprite = renderer, Colour = colour, Born = Time.time, Life = life, From = from, To = to };
        live.Add(piece);
        return piece;
    }

    static Vector2 Scatter(int i, int of, float speed)
    {
        float a = (i + Random.value) / of * Mathf.PI * 2f;
        return new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (speed * (0.4f + Random.value * 0.6f));
    }

    public static void Dust(Vector2 at, int count, float speed)
    {
        for (int i = 0; i < count; i++)
        {
            var piece = Runner.Spawn(Puff, at + new Vector2(Random.Range(-0.3f, 0.3f), 0.06f),
                                     new Color(0.72f, 0.78f, 0.92f, 0.38f), 0.3f + Random.value * 0.2f, 0.14f, 0.55f,
                                     Layer.Effect);
            piece.Velocity = new Vector2(Random.Range(-speed, speed), Random.Range(0.1f, 0.7f));
            piece.Drag = 5f;
        }
    }

    public static void Burst(Vector2 at, Color colour, int count, float speed)
    {
        for (int i = 0; i < count; i++)
        {
            var piece = Runner.Spawn(i % 3 == 0 ? Shard : Dot, at, colour, 0.25f + Random.value * 0.35f,
                                     0.14f + Random.value * 0.18f, 0.02f, Layer.Effect + 1);
            piece.Velocity = Scatter(i, count, speed);
            piece.Gravity = 9f;
            piece.Spin = Random.Range(-700f, 700f);
        }
    }

    public static void Ring(Vector2 at, Color colour, float from, float to, float life) =>
        Runner.Spawn(RingShape, at, colour, life, from, to, Layer.Effect);

    public static void Flare(Vector2 at, Color colour, float size, float life) =>
        Runner.Spawn(Dot, at, colour, life, size, size * 1.6f, Layer.Effect + 2);

    public static void Ghost(Sprite sprite, Vector2 at, bool flip, Color colour, float life, float size)
    {
        var piece = Runner.Spawn(sprite, at, colour, life, size, size, Layer.Player - 3);
        piece.Sprite.flipX = flip;
    }

    // A frozen copy at any angle: the smear behind a swung blade
    public static void Smear(Sprite sprite, Vector2 at, bool flipX, bool flipY, float degrees, Color colour,
                             float life, Vector2 size)
    {
        var piece = Runner.Spawn(sprite, at, colour, life, 1f, 1f, Layer.Monster - 3);
        Hold(piece, flipX, flipY, degrees, new Vector3(size.x, size.y, 1f));
    }

    // Something left lying for a while, such as a crack in the floor
    public static void Mark(Sprite sprite, Vector2 at, Vector2 size, Color colour, float life, int order)
    {
        var piece = Runner.Spawn(sprite, at, colour, life, 1f, 1f, order);
        Hold(piece, false, false, 0f, new Vector3(size.x, size.y, 1f));
    }

    static void Hold(Piece piece, bool flipX, bool flipY, float degrees, Vector3 size)
    {
        piece.Fixed = true;
        piece.Size = size;
        piece.Sprite.flipX = flipX;
        piece.Sprite.flipY = flipY;
        piece.Sprite.transform.rotation = Quaternion.Euler(0f, 0f, degrees);
        piece.Sprite.transform.localScale = size;
    }

    // ---- Blows ----

    static Sprite Star => Art.Unit("star", p =>
    {
        var c = new Vector2(0.5f, 0.5f);
        for (int i = 0; i < 9; i++)
        {
            float a = i * Mathf.PI * 2f / 9f + 0.3f, reach = i % 2 == 0 ? 0.5f : 0.3f;
            p.Limb(c, c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * reach, 0.055f, 0.001f, Color.white);
        }
        p.Glow(c, 0.2f, Color.white);
    });

    // A blow that lands: star, ring, sparks and a heartbeat of frozen time
    public static void Impact(Vector2 at, Color colour, float size, float freeze)
    {
        Mark(Star, at, new Vector2(size, size), Color.white, 0.14f, Layer.Effect + 6);
        Mark(Star, at, new Vector2(size * 1.5f, size * 1.5f), Art.Fade(colour, 0.7f), 0.2f, Layer.Effect + 5);
        Ring(at, colour, size * 0.25f, size * 1.7f, 0.25f);
        Burst(at, colour, 16, 10f);
        Burst(at, Color.white, 8, 13f);
        HitStop(freeze);
    }

    public static void HitStop(float seconds)
    {
        if (seconds <= 0f || Time.timeScale != 1f) return;      // never fights the card screen's pause
        Time.timeScale = Slowed;
        Runner.resumeAt = Time.unscaledTime + seconds;
    }

    // A bright line where the blade passed
    public static void Cut(Vector2 at, float degrees, float length)
    {
        var piece = Runner.Spawn(Dot, at, Color.white, 0.18f, 1f, 1f, Layer.Effect + 6);
        Hold(piece, false, false, degrees, new Vector3(length, 0.16f, 1f));
        var glow = Runner.Spawn(Dot, at, Art.Fade(Palette.Spark, 0.7f), 0.26f, 1f, 1f, Layer.Effect + 5);
        Hold(glow, false, false, degrees, new Vector3(length * 1.2f, 0.42f, 1f));
    }

    // The two halves of a cut-down enemy sliding apart
    public static void Cleave(Sprite top, Sprite bottom, Vector2 topAt, Vector2 bottomAt, bool flip, int direction)
    {
        for (int half = 0; half < 2; half++)
        {
            bool upper = half == 0;
            var piece = Runner.Spawn(upper ? top : bottom, upper ? topAt : bottomAt, new Color(1f, 0.88f, 0.95f, 1f),
                                     0.65f, 1f, 1f, Layer.Monster + 4);
            piece.Sprite.flipX = flip;
            piece.Velocity = new Vector2(direction * (upper ? 5f : 1.2f), upper ? 4.5f : 1f);
            piece.Gravity = upper ? 14f : 6f;
            piece.Spin = direction * (upper ? -300f : 70f);
        }
    }

    public static void Ember(Vector2 at)
    {
        var piece = Runner.Spawn(Dot, at, new Color(1f, 0.4f, 0.15f, 0.9f), 0.5f + Random.value * 0.4f, 0.16f, 0.02f,
                                 Layer.Effect);
        piece.Velocity = new Vector2(Random.Range(-0.5f, 0.5f), Random.Range(1f, 2.6f));
    }

    // It has seen you
    public static void Alert(Vector2 at)
    {
        var mark = Art.Unit("alert", p =>
        {
            p.Glow(new Vector2(0.5f, 0.5f), 0.5f, new Color(1f, 0.2f, 0.2f, 0.7f));
            p.Poly(Painter.Hex(0xFFE8A0), new Vector2(0.4f, 0.88f), new Vector2(0.6f, 0.88f), new Vector2(0.53f, 0.38f),
                   new Vector2(0.47f, 0.38f));
            p.Circle(new Vector2(0.5f, 0.2f), 0.085f, Painter.Hex(0xFFE8A0));
        });
        var piece = Runner.Spawn(mark, at, Color.white, 0.55f, 0.95f, 0.75f, Layer.Effect + 4);
        piece.Velocity = new Vector2(0f, 0.8f);
    }

    // The ninja arrives in a puff of smoke
    public static void Smoke(Vector2 at)
    {
        for (int i = 0; i < 14; i++)
        {
            var piece = Runner.Spawn(Puff, at + Scatter(i, 14, 0.35f), new Color(0.6f, 0.66f, 0.85f, 0.7f),
                                     0.4f + Random.value * 0.25f, 0.35f, 1.15f, Layer.Effect);
            piece.Velocity = Scatter(i, 14, 2.4f);
            piece.Drag = 4f;
        }
        Ring(at, new Color(0.75f, 0.85f, 1f, 0.8f), 0.3f, 2.4f, 0.3f);
    }

    // ...and leaves in shreds of shadow and red cloth
    public static void Shatter(Vector2 at)
    {
        Flare(at, new Color(1f, 0.3f, 0.35f, 0.9f), 2.2f, 0.18f);
        for (int i = 0; i < 34; i++)
        {
            bool cloth = i % 4 == 0;
            var piece = Runner.Spawn(Shard, at + Scatter(i, 34, 0.3f), cloth ? Palette.Scarf : Palette.Ink,
                                     0.5f + Random.value * 0.4f, 0.22f + Random.value * 0.22f, 0.02f, Layer.Effect + 1);
            piece.Velocity = Scatter(i, 34, 9f) + Vector2.up * 2f;
            piece.Gravity = cloth ? 6f : 14f;
            piece.Spin = Random.Range(-800f, 800f);
        }
        Ring(at, Palette.Danger, 0.3f, 3.4f, 0.35f);
    }

    // A slain demon comes apart into violet wisps
    public static void Soul(Vector2 at)
    {
        Flare(at, new Color(0.8f, 0.4f, 1f, 0.9f), 1.8f, 0.2f);
        Burst(at, Palette.Ink, 18, 6f);
        for (int i = 0; i < 16; i++)
        {
            var piece = Runner.Spawn(Dot, at + Scatter(i, 16, 0.6f), new Color(0.66f, 0.42f, 1f, 0.95f),
                                     0.6f + Random.value * 0.5f, 0.3f, 0.04f, Layer.Effect + 1);
            piece.Velocity = new Vector2(Random.Range(-1f, 1f), Random.Range(1f, 3.4f));
            piece.Drag = 1.5f;
        }
    }

    public static void Hit(Vector2 at, int direction)
    {
        Flare(at, Color.white, 1f, 0.09f);
        for (int i = 0; i < 9; i++)
        {
            var piece = Runner.Spawn(Dot, at, i % 2 == 0 ? Color.white : Palette.Spark, 0.16f + Random.value * 0.14f,
                                     0.22f, 0.04f, Layer.Effect + 2);
            piece.Velocity = new Vector2(direction * Random.Range(3f, 11f), Random.Range(-4f, 5f));
            piece.Squash = 0.45f;
            piece.Sprite.transform.rotation =
                Quaternion.Euler(0f, 0f, Mathf.Atan2(piece.Velocity.y, piece.Velocity.x) * Mathf.Rad2Deg);
        }
    }

    void Update()
    {
        if (resumeAt >= 0f && Time.unscaledTime >= resumeAt)
        {
            resumeAt = -1f;
            if (Time.timeScale == Slowed) Time.timeScale = 1f;
        }

        for (int i = live.Count - 1; i >= 0; i--)
        {
            var piece = live[i];
            float age = (Time.time - piece.Born) / piece.Life;
            if (age >= 1f)
            {
                piece.Sprite.enabled = false;
                spare.Push(piece.Sprite);
                live.RemoveAt(i);
                continue;
            }
            float dt = Time.deltaTime;
            piece.Velocity.y -= piece.Gravity * dt;
            piece.Velocity *= Mathf.Max(0f, 1f - piece.Drag * dt);
            var t = piece.Sprite.transform;
            t.position += (Vector3)(piece.Velocity * dt);
            if (piece.Spin != 0f) t.rotation = Quaternion.Euler(0f, 0f, piece.Spin * (Time.time - piece.Born));
            if (!piece.Fixed)
            {
                float size = Mathf.Lerp(piece.From, piece.To, age);
                t.localScale = new Vector3(size, size * piece.Squash, 1f);
            }
            piece.Sprite.color = Art.Fade(piece.Colour, piece.Colour.a * (1f - age * age));
        }
    }
}
