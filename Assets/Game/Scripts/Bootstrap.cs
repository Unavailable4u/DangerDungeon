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

        Time.timeScale = 1f;    // in case Play was stopped on the power screen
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
        var powers = root.gameObject.AddComponent<Powers>();
        powers.Init(player, health, attack, tracker, flow);
        flow.SetPowers(powers);
        var curses = root.gameObject.AddComponent<CurseStrikes>();
        curses.Init(player, health, flow, powers);
        flow.Register(curses);
        Dungeon.Build(root, flow, tracker);

        var camera = Camera.main;
        if (camera == null)
        {
            Debug.LogError("DangerDungeon: no camera tagged MainCamera in the scene.");
            return;
        }
        var follow = camera.gameObject.AddComponent<CameraFollow>();
        follow.Init(camera, player.transform);

        var backdrop = new GameObject("Backdrop");
        backdrop.transform.SetParent(root, false);
        backdrop.AddComponent<Backdrop>().Init(camera);

        var recorder = root.gameObject.AddComponent<ReplayRecorder>();
        recorder.Init(player);
        var throne = root.gameObject.AddComponent<ThroneScene>();
        throne.Init(camera, follow);
        var master = root.gameObject.AddComponent<AiDungeonMaster>();
        flow.SetScene(recorder, throne, master);

        root.gameObject.AddComponent<DebugHud>().Init(player, health, flow, tracker);
        root.gameObject.AddComponent<StartScreen>().Init(player, flow);
    }
}
