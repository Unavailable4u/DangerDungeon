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

        // The tell: small slots in the floor
        for (float x = left + 0.25f; x < right; x += 0.5f) TerrainArt.Slot(go.transform, x, floorY);

        var teeth = new GameObject("Teeth");
        teeth.transform.SetParent(go.transform, false);
        for (float x = left + 0.25f; x < right; x += 0.5f)
            TerrainArt.Tooth(teeth.transform, x, floorY, false).sortingOrder = Layer.Spikes + 1;
        teeth.AddComponent<PopRise>();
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
