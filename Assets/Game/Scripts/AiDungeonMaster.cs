using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;

// Sends our server a short summary of how the player played and asks which traps to build and
// what to say. The answer is checked here too. If the AI is off, late, broken or missing, the
// plan made by the rules stays.
public class AiDungeonMaster : MonoBehaviour
{
    const int RecentChoices = 12;
    const int MaxLineLength = 100;

    static readonly Choice[] Punishable = { Choice.Jump, Choice.Slide, Choice.Blink, Choice.Fight };

#pragma warning disable 0649 // JsonUtility fills the reply in, which the compiler cannot see
    [Serializable] class MoveCount { public string move; public int chosen; public int offered; }
    [Serializable] class Moment { public string place; public string move; public bool died; }

    [Serializable]
    class Summary
    {
        public MoveCount[] moves;
        public Moment[] recent;
        public string habit, lastHabit;
        public string[] lastTraps;
        public int segment, lastDeaths, deaths, jumps, slides, blinks, swings, idleSeconds;
    }

    [Serializable]
    class Reply
    {
        public string beam, monster, pit, gate, source;
        public string[] beamLines, monsterLines, pitLines;
    }
#pragma warning restore 0649

    Coroutine asking;
    UnityWebRequest request;

    public bool Enabled { get; set; } = true;     // F2 switches it off
    public bool Busy { get; private set; }
    public string Status { get; private set; } = "not asked yet";

    // What the boss knows at a gate, besides what the tracker counted
    public struct Gate
    {
        public int NextSegment;
        public int Deaths;              // in the whole run
        public Choice? Habit;           // the one to punish now
        public SegmentPlan LastPlan;    // null at the first gate
        public Choice? LastHabit;
        public int LastDeaths;          // in the segment just finished
    }

    // done is only called if the AI gives a plan that can be used
    public void Ask(HabitTracker tracker, Gate gate, Action<SegmentPlan> done)
    {
        Cancel();
        if (!Enabled)
        {
            Status = "off";
            return;
        }
        if (string.IsNullOrEmpty(GameConfig.AiServerUrl))
        {
            Status = "no server address";
            return;
        }

        var summary = Summarise(tracker, gate);
        if (Allowed(summary).Count == 0)
        {
            Status = "nothing to go on";
            return;
        }

        Busy = true;
        Status = "asking...";
        asking = StartCoroutine(Send(summary, done));
    }

    public void Cancel()
    {
        if (!Busy) return;
        if (asking != null) StopCoroutine(asking);
        Close();
        Status = "cancelled";
    }

    void OnDestroy() => Cancel();

    void Close()
    {
        if (request != null)
        {
            request.Abort();
            request.Dispose();
            request = null;
        }
        asking = null;
        Busy = false;
    }

    IEnumerator Send(Summary summary, Action<SegmentPlan> done)
    {
        yield return null;

        float started = Time.realtimeSinceStartup;
        request = UnityWebRequest.Post(GameConfig.AiServerUrl.TrimEnd('/') + "/plan",
                                       JsonUtility.ToJson(summary), "application/json");
        var operation = request.SendWebRequest();
        while (!operation.isDone && Time.realtimeSinceStartup - started < GameConfig.AiTimeout)
            yield return null;

        SegmentPlan plan = null;
        if (!operation.isDone)
        {
            Status = "too slow, rules decide";
        }
        else if (request.result != UnityWebRequest.Result.Success)
        {
            Status = "error " + request.responseCode + ", rules decide";
            Debug.Log("AI Dungeon Master: " + request.error + " " + request.downloadHandler.text);
        }
        else
        {
            plan = Read(request.downloadHandler.text, summary);
            float seconds = Time.realtimeSinceStartup - started;
            Status = plan == null ? "bad answer, rules decide"
                                  : plan.Source + " answered in " + seconds.ToString("0.0") + " s";
        }

        Debug.Log("AI Dungeon Master: " + Status);
        Close();
        if (plan != null) done(plan);
    }

    static Summary Summarise(HabitTracker tracker, Gate gate)
    {
        var moves = new List<MoveCount>();
        foreach (var trait in HabitTracker.Traits)
        {
            tracker.Count(trait, out int chosen, out int offered);
            moves.Add(new MoveCount { move = Name(trait), chosen = chosen, offered = offered });
        }

        var recent = new List<Moment>();
        for (int i = Mathf.Max(0, tracker.Records.Count - RecentChoices); i < tracker.Records.Count; i++)
        {
            var record = tracker.Records[i];
            recent.Add(new Moment
            {
                place = record.Obstacle.Kind.ToString().ToLowerInvariant(),
                move = Name(record.Choice),
                died = !record.Success
            });
        }

        return new Summary
        {
            moves = moves.ToArray(),
            recent = recent.ToArray(),
            segment = gate.NextSegment,
            habit = gate.Habit.HasValue ? Name(gate.Habit.Value) : "",
            lastHabit = gate.LastHabit.HasValue ? Name(gate.LastHabit.Value) : "",
            lastTraps = gate.LastPlan == null ? new string[0]
                        : Array.ConvertAll(gate.LastPlan.Traps, Name),
            lastDeaths = gate.LastDeaths,
            deaths = gate.Deaths,
            jumps = tracker.Jumps,
            slides = tracker.Slides,
            blinks = tracker.Blinks,
            swings = tracker.Swings,
            idleSeconds = Mathf.RoundToInt(tracker.IdleSeconds)
        };
    }

    // Returns null if the traps break the rules
    static SegmentPlan Read(string json, Summary summary)
    {
        Reply reply;
        try
        {
            reply = JsonUtility.FromJson<Reply>(json);
        }
        catch (ArgumentException)
        {
            return null;
        }
        if (reply == null) return null;

        var allowed = Allowed(summary);
        var names = new[] { reply.beam, reply.monster, reply.pit };
        var traps = new Choice[SegmentPlan.Parts];
        int punishingHabit = 0;
        for (int i = 0; i < traps.Length; i++)
        {
            int found = allowed.FindIndex(move => Name(move) == names[i]);
            if (found < 0) return null;
            traps[i] = allowed[found];
            if (names[i] == summary.habit) punishingHabit++;
        }

        // A clear habit must be answered. Without one the parts must not all be the same.
        if (summary.habit.Length > 0 && punishingHabit < 2) return null;
        bool allSame = traps[0] == traps[1] && traps[1] == traps[2];
        if (summary.habit.Length == 0 && allowed.Count > 1 && allSame) return null;

        var plan = new SegmentPlan(traps)
        {
            Source = reply.source == "workers-ai" ? "Workers AI" : "Groq",
            GateLine = Fill(reply.gate, summary)
        };
        plan.Lines[0] = FillAll(reply.beamLines, summary);
        plan.Lines[1] = FillAll(reply.monsterLines, summary);
        plan.Lines[2] = FillAll(reply.pitLines, summary);
        return plan;
    }

    static string[] FillAll(string[] lines, Summary summary)
    {
        var good = new List<string>();
        if (lines != null)
        {
            foreach (var line in lines)
            {
                var filled = Fill(line, summary);
                if (filled != null) good.Add(filled);
            }
        }
        return good.ToArray();
    }

    // Swaps {jump} and friends for the real counts, so the AI never supplies a number itself.
    // Returns null if the line cannot be trusted.
    static string Fill(string line, Summary summary)
    {
        if (string.IsNullOrEmpty(line) || line.Length > MaxLineLength) return null;
        foreach (char letter in line)
        {
            if (char.IsDigit(letter) || letter == '<' || letter == '>') return null;
        }

        foreach (var count in summary.moves)
        {
            if (count.chosen > 0)
                line = line.Replace("{" + count.move + "}", count.chosen + " of " + count.offered);
        }
        return line.IndexOf('{') < 0 && line.IndexOf('}') < 0 ? line : null;
    }

    // A trap may only punish a move the player has really used
    static List<Choice> Allowed(Summary summary)
    {
        var allowed = new List<Choice>();
        foreach (var move in Punishable)
        {
            foreach (var count in summary.moves)
            {
                if (count.move == Name(move) && count.chosen > 0) allowed.Add(move);
            }
        }
        return allowed;
    }

    static string Name(Choice choice) => choice.ToString().ToLowerInvariant();
}
