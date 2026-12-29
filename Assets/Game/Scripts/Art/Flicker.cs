using UnityEngine;

// A gentle pulse of light: chest glow, braziers
public class Flicker : MonoBehaviour
{
    public float Speed = 9f, Amount = 0.15f;
    Vector3 size;
    bool measured;

    void Update()
    {
        if (!measured)
        {
            measured = true;
            size = transform.localScale;
        }
        float wave = Painter.Noise(Time.time * Speed, transform.position.x, 4) - 0.5f;
        transform.localScale = new Vector3(size.x * (1f - wave * Amount), size.y * (1f + wave * Amount * 2f), 1f);
    }
}
