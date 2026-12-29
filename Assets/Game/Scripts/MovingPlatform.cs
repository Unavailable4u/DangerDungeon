using UnityEngine;

// Slides left and right, pausing at each end, and carries whoever stands on it.
public class MovingPlatform : MonoBehaviour, IResettable
{
    const float Height = 0.4f;

    Rigidbody2D body;
    Vector2 start;
    float left;
    float right;
    float waitUntil;
    int direction = 1;

    public float VelocityX { get; private set; }

    public static MovingPlatform Create(Transform parent, float leftX, float rightX, float topY, float width)
    {
        var position = new Vector2(leftX, topY - Height * 0.5f);
        var shape = Shapes.Rectangle("Ferry", parent, position, new Vector2(width, Height),
                                     new Color(0.35f, 0.65f, 0.7f));
        var go = shape.gameObject;

        var rigidbody = go.AddComponent<Rigidbody2D>();
        rigidbody.bodyType = RigidbodyType2D.Kinematic;
        rigidbody.interpolation = RigidbodyInterpolation2D.Interpolate;
        go.AddComponent<BoxCollider2D>();
        TerrainArt.Ferry(go.transform, width, Height);

        var platform = go.AddComponent<MovingPlatform>();
        platform.body = rigidbody;
        platform.start = position;
        platform.left = leftX;
        platform.right = rightX;
        return platform;
    }

    void FixedUpdate()
    {
        var position = body.position;
        VelocityX = 0f;

        if (Time.time >= waitUntil)
        {
            float goal = direction > 0 ? right : left;
            float next = Mathf.MoveTowards(position.x, goal, GameConfig.FerrySpeed * Time.fixedDeltaTime);
            VelocityX = (next - position.x) / Time.fixedDeltaTime;
            position.x = next;

            if (Mathf.Abs(goal - next) < 0.001f)
            {
                direction = -direction;
                waitUntil = Time.time + GameConfig.FerryPause;
            }
        }

        body.MovePosition(position);
    }

    public void ResetState()
    {
        transform.position = start;
        body.position = start;
        direction = 1;
        waitUntil = Time.time + GameConfig.FerryPause;
        VelocityX = 0f;
    }
}
