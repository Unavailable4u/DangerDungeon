using System;
using UnityEngine;

// Hidden spikes that rise when the player uses a particular move nearby.
public class PopSpikes : MonoBehaviour, IResettable
{
    PlayerController player;
    PlayerHealth health;
    GameObject teeth;
    Action triggered;
    Choice move;          // Slide or Blink
    float left, right, zoneFrom, zoneTo, floor;
    bool up;

    public static PopSpikes Create(Transform parent, PlayerController player, float left, float right,
                                   float zoneFrom, float zoneTo, Choice move, Action triggered,
                                   float floorY = 0f)
    {
        var go = new GameObject("Hidden spikes");
        go.transform.SetParent(parent, false);

        // The tell: small holes in the floor
        var hole = new Color(0.08f, 0.07f, 0.12f);
        for (float x = left + 0.25f; x < right; x += 0.5f)
        {
            Shapes.Rectangle("Hole", go.transform, new Vector2(x, floorY - 0.08f), new Vector2(0.2f, 0.12f), hole, 1);
        }

        var teeth = new GameObject("Teeth");
        teeth.transform.SetParent(go.transform, false);
        var red = new Color(0.9f, 0.3f, 0.3f);
        for (float x = left + 0.25f; x < right; x += 0.5f)
        {
            var tooth = Shapes.Rectangle("Tooth", teeth.transform, new Vector2(x, floorY),
                                         new Vector2(0.38f, 0.38f), red, -1);
            tooth.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
        }
        teeth.SetActive(false);

        var spikes = go.AddComponent<PopSpikes>();
        spikes.player = player;
        spikes.health = player.GetComponent<PlayerHealth>();
        spikes.teeth = teeth;
        spikes.left = left;
        spikes.right = right;
        spikes.zoneFrom = zoneFrom;
        spikes.zoneTo = zoneTo;
        spikes.floor = floorY;
        spikes.move = move;
        spikes.triggered = triggered;
        return spikes;
    }

    void Update()
    {
        if (player.Frozen) return;
        float x = player.Center.x;

        if (!up)
        {
            bool used = move == Choice.Slide ? player.Sliding : !player.BlinkReady;
            if (!used || x < zoneFrom || x > zoneTo) return;
            up = true;
            teeth.SetActive(true);
        }

        float feet = player.Center.y - GameConfig.StandHeight * 0.5f;
        float half = GameConfig.BodyWidth * 0.5f - 0.1f;
        if (x + half > left && x - half < right && feet < floor + 0.25f && feet > floor - 0.5f)
        {
            triggered?.Invoke();
            health.Kill("Spikes.");
        }
    }

    public void ResetState()
    {
        up = false;
        teeth.SetActive(false);
    }
}
