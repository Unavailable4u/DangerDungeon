// What the dungeon says. Every number and claim must come from what the player really did.
public static class Taunts
{
    // A trap chosen because of a habit got the player. "recent" means the counts are only
    // the latest chances, and the words must say so.
    public static string ForHabit(Choice habit, int chosen, int offered, bool recent, int index)
    {
        string count = chosen + " of " + (recent ? "your last " : "") + offered;
        string[] lines;
        switch (habit)
        {
            case Choice.Jump:
                lines = new[]
                {
                    count + " times, you jumped. You love jumping, don't you?",
                    "Jumping again? I built that one just for you.",
                    "Your legs are very easy to read."
                };
                break;
            case Choice.Slide:
                lines = new[]
                {
                    count + " times, you slid. So I gave the floor teeth.",
                    "Slide, slide, slide. I can count.",
                    "Keeping low? So are my spikes."
                };
                break;
            case Choice.Blink:
                lines = new[]
                {
                    count + " times, you blinked. I know where you land.",
                    "Vanish all you like. I know where you come back.",
                    "Blink and you'll miss it. You did."
                };
                break;
            default:
                lines = new[]
                {
                    count + " times, you drew your blade. So I gave them armour.",
                    "Still swinging? They like it.",
                    "Not everything has to be a fight."
                };
                break;
        }
        return lines[index % lines.Length];
    }

    // What he says at gate 2, having watched segment 2. "before" and "now" are the habits he
    // saw at gate 1 and at this gate.
    public static string AtSecondGate(Choice? before, Choice? now, int deaths)
    {
        if (deaths == 0) return "Not one death? Fine. No more playing nice.";
        if (before.HasValue && now != before) return "So you changed. Good. So did the floor.";
        if (before.HasValue) return "Still the same trick? You learn slowly.";
        if (now.HasValue) return "There it is. Now I see your trick.";
        return "Hard to read, are you? We will see.";
    }

    public static string SpikedArmour => "Spikes out means hands off.";

    // No clear habit yet, so only speak about what just happened
    public static string ForMove(Choice move)
    {
        switch (move)
        {
            case Choice.Jump: return "You jumped. The floor did not agree.";
            case Choice.Slide: return "You slid. The floor bit back.";
            case Choice.Blink: return "You blinked. I was waiting.";
            default: return "You picked a fight with the wrong one.";
        }
    }
}
