using System.Collections.Generic;
using UnityEngine;

// One frame shown in the mirror.
public struct MirrorFrame
{
    public Vector2 Position;
    public bool Sliding;
    public bool HasMonster;
    public float MonsterX;
    public int Clip;
}

// Picks the moments the boss cares about: the moves he is about to punish.
public static class ReplayClips
{
    const int MaxClips = 3;

    public static List<MirrorFrame> Pick(HabitTracker tracker, ReplayRecorder recorder, Choice? counter,
                                         int segment)
    {
        var chosen = new List<Record>();
        var seenObstacles = new List<Obstacle>();
        var seenChoices = new List<Choice>();

        for (int i = tracker.Records.Count - 1; i >= 0 && chosen.Count < MaxClips; i--)
        {
            var record = tracker.Records[i];
            if (record.Obstacle.Segment != segment) continue;   // he watches the path just walked
            if (!record.Success || seenObstacles.Contains(record.Obstacle)) continue;
            if (counter.HasValue && record.Choice != counter.Value) continue;
            // With no clear habit, show a different move each time
            if (!counter.HasValue && seenChoices.Contains(record.Choice)) continue;

            chosen.Insert(0, record);
            seenObstacles.Add(record.Obstacle);
            seenChoices.Add(record.Choice);
        }

        var frames = new List<MirrorFrame>();
        int clip = 0;
        foreach (var record in chosen)
        {
            clip++;
            bool pit = record.Obstacle.Kind == ObstacleKind.Pit;
            float before = pit ? 1.2f : 0.7f;
            float after = pit ? 0.2f : 0.45f;
            foreach (var sample in recorder.Between(record.Time - before, record.Time + after))
            {
                frames.Add(new MirrorFrame
                {
                    Position = sample.Position,
                    Sliding = sample.Sliding,
                    HasMonster = record.Obstacle.Monster != null,
                    MonsterX = record.MonsterX,
                    Clip = clip
                });
            }
        }

        if (frames.Count == 0)
        {
            foreach (var sample in recorder.Between(Time.time - 2.5f, Time.time))
                frames.Add(new MirrorFrame { Position = sample.Position, Sliding = sample.Sliding });
        }
        return frames;
    }
}
