// What gets built past gate 1: which move each part punishes, and what the boss says about it.
// The rules write one of these. The AI may write a better one.
public class Segment2Plan
{
    public const int Parts = 3;   // beam, monster, pit

    public readonly Choice[] Traps;
    public readonly string[][] Lines = new string[Parts][];   // death taunts for each part, may be empty
    public string GateLine;       // null: the usual words
    public string Source = "rules";

    public Segment2Plan(params Choice[] traps) => Traps = traps;

    // With a clear habit every part punishes it. Without one, each part tests a different move.
    public static Segment2Plan FromRules(Choice? counter) =>
        new Segment2Plan(counter ?? Choice.Jump, counter ?? Choice.Slide, counter ?? Choice.Blink);

    public string Describe() => Traps[0] + ", " + Traps[1] + ", " + Traps[2] + " (" + Source + ")";
}
