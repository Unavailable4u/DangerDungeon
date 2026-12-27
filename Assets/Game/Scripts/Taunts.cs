// What the dungeon says. Every number and claim must come from what the player really did.
public static class Taunts
{
    // A trap chosen because of a habit got the player
    public static string ForHabit(Choice habit, int chosen, int offered, int index)
    {
        string count = chosen + " of " + offered;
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
