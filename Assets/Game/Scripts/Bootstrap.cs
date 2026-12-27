using UnityEngine;
using UnityEngine.SceneManagement;

// Builds the whole game from code when Play starts, so no Inspector wiring is needed.
public static class Bootstrap
{
    const string GameSceneName = "SampleScene";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Build()
    {
        if (SceneManager.GetActiveScene().name != GameSceneName) return;

        var root = new GameObject("Game").transform;
        var player = PlayerController.Create(root, Dungeon.StartPosition);
        var flow = root.gameObject.AddComponent<GameFlow>();
        var health = player.gameObject.AddComponent<PlayerHealth>();
        health.Init(player, flow);
        var attack = player.gameObject.AddComponent<PlayerAttack>();
        attack.Init(player);
        var tracker = root.gameObject.AddComponent<HabitTracker>();
        tracker.Init(player, attack);
        flow.Init(player, health, tracker);
        Dungeon.Build(root, flow, tracker);

        var camera = Camera.main;
        if (camera == null)
        {
            Debug.LogError("DangerDungeon: no camera tagged MainCamera in the scene.");
            return;
        }
        camera.gameObject.AddComponent<CameraFollow>().Init(camera, player.transform);
        root.gameObject.AddComponent<DebugHud>().Init(player, health, flow, tracker);
    }
}
