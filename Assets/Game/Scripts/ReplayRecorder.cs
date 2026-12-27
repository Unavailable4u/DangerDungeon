using System.Collections.Generic;
using UnityEngine;

// Remembers where the player has been, so the boss can watch it again.
public class ReplayRecorder : MonoBehaviour
{
    public struct Sample
    {
        public float Time;
        public Vector2 Position;
        public bool Sliding;
    }

    const int MaxSamples = 15000; // five minutes of physics steps

    readonly List<Sample> samples = new List<Sample>();
    PlayerController player;

    public void Init(PlayerController controller) => player = controller;

    public void Clear() => samples.Clear();

    void FixedUpdate()
    {
        if (player == null || player.Frozen || player.Held) return;
        if (samples.Count >= MaxSamples) samples.RemoveRange(0, MaxSamples / 3);
        samples.Add(new Sample { Time = Time.time, Position = player.Center, Sliding = player.Sliding });
    }

    public List<Sample> Between(float from, float to)
    {
        var clip = new List<Sample>();
        foreach (var sample in samples)
        {
            if (sample.Time >= from && sample.Time <= to) clip.Add(sample);
        }
        return clip;
    }
}
