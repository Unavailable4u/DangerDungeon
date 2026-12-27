using System;
using UnityEngine;

// Instant death on touch.
public class Spikes : MonoBehaviour
{
    Action touched;

    // Teeth pointing down from a ceiling
    public static void CreateHanging(Transform parent, float left, float right, float ceilingY, Action touched)
    {
        var go = new GameObject("Hanging spikes") { layer = PlayerController.ActorLayer };
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector2((left + right) * 0.5f, ceilingY - 0.15f);

        var box = go.AddComponent<BoxCollider2D>();
        box.size = new Vector2(right - left - 0.2f, 0.3f);
        box.isTrigger = true;
        go.AddComponent<Spikes>().touched = touched;

        var red = new Color(0.9f, 0.3f, 0.3f);
        for (float x = left + 0.25f; x < right; x += 0.5f)
        {
            var tooth = Shapes.Rectangle("Tooth", parent, new Vector2(x, ceilingY),
                                         new Vector2(0.38f, 0.38f), red, -1);
            tooth.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
        }
    }

    public static void Create(Transform parent, float left, float right, float floorY)
    {
        var go = new GameObject("Spikes") { layer = PlayerController.ActorLayer };
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector2((left + right) * 0.5f, floorY + 0.15f);

        var box = go.AddComponent<BoxCollider2D>();
        box.size = new Vector2(right - left - 0.2f, 0.3f); // a little forgiving at the edges
        box.isTrigger = true;
        go.AddComponent<Spikes>();

        // Squares turned 45 degrees and half buried in the floor look like teeth
        var red = new Color(0.9f, 0.3f, 0.3f);
        for (float x = left + 0.25f; x < right; x += 0.5f)
        {
            var tooth = Shapes.Rectangle("Tooth", parent, new Vector2(x, floorY),
                                         new Vector2(0.38f, 0.38f), red, -1);
            tooth.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
        }
    }

    void OnTriggerStay2D(Collider2D other)
    {
        var health = other.GetComponent<PlayerHealth>();
        if (health == null || other.GetComponent<PlayerController>().Frozen) return;
        touched?.Invoke();
        health.Kill("Spikes.");
    }
}
