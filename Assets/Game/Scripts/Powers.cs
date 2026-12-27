using System.Collections.Generic;
using UnityEngine;

public enum Boon { Heart, DoubleJump, TwinBlink, IronBoots, LongBlade }   // yours
public enum Curse { StormStep, EmberTrail, Snare, BloodRage }             // his

// Every few deaths both sides grow. He takes the answer to your style, you take 1 of 3.
public class Powers : MonoBehaviour
{
    static readonly string[] BoonNames = { "EXTRA HEART", "DOUBLE JUMP", "TWIN BLINK", "IRON BOOTS", "LONG BLADE" };
    static readonly string[] BoonText =
    {
        "One more heart.", "Jump once more in the air.", "Blink twice before you land.",
        "Your slide strikes monsters. Your kicks on him do +1.", "Longer swing. Monsters take double damage."
    };
    static readonly string[] CurseNames = { "STORM STEP", "EMBER TRAIL", "SNARE", "BLOOD RAGE" };
    static readonly string[] CurseText =
    {
        "Lightning strikes where you land.", "Fire bursts where your slide ends.",
        "A snare snaps shut where you blink to.", "Monsters are faster and tougher. He rests less."
    };
    // In the same order as Curse: the move each one answers
    static readonly Choice[] Answers = { Choice.Jump, Choice.Slide, Choice.Blink, Choice.Fight };
    static readonly string[] Verbs = { "jumped", "slid", "blinked", "fought" };

    readonly List<Boon> boons = new List<Boon>();
    readonly List<Curse> curses = new List<Curse>();     // oldest first
    readonly List<Boon> offer = new List<Boon>();
    readonly string[] reasons = new string[4];

    PlayerController player;
    PlayerHealth health;
    PlayerAttack attack;
    HabitTracker tracker;
    GameFlow flow;

    int deathTiers;
    string news;        // what he just did
    float openedAt;
    int selected;
    bool release;
    GUIStyle label;
    GUIStyle card;

    public bool Choosing { get; private set; }
    public bool Has(Boon boon) => boons.Contains(boon);
    public bool Has(Curse curse) => curses.Contains(curse);

    public string Yours => boons.Count == 0 ? null : string.Join(", ", boons.ConvertAll(b => BoonNames[(int)b]));
    public string His => curses.Count == 0 ? null : string.Join(", ", curses.ConvertAll(c => CurseNames[(int)c]));

    public void Init(PlayerController controller, PlayerHealth playerHealth, PlayerAttack playerAttack,
                     HabitTracker habits, GameFlow gameFlow)
    {
        player = controller;
        health = playerHealth;
        attack = playerAttack;
        tracker = habits;
        flow = gameFlow;
        Apply();
    }

    public void AfterDeath(int deaths, bool inBossFight)
    {
        if (deaths / GameConfig.DeathsPerTier <= deathTiers) return;
        deathTiers = deaths / GameConfig.DeathsPerTier;
        Grant(inBossFight);
    }

    public void Grant(bool inBossFight)
    {
        GiveCurse();

        offer.Clear();
        if (boons.Count < GameConfig.MaxTiers)
        {
            var pool = new List<Boon>();
            foreach (Boon boon in System.Enum.GetValues(typeof(Boon)))
            {
                // A longer blade is no use against him
                if (!Has(boon) && !(inBossFight && boon == Boon.LongBlade)) pool.Add(boon);
            }
            while (offer.Count < 3 && pool.Count > 0)
            {
                int i = Random.Range(0, pool.Count);
                offer.Add(pool[i]);
                pool.RemoveAt(i);
            }
        }

        Choosing = true;
        release = false;
        selected = 0;
        openedAt = Time.unscaledTime;
        Time.timeScale = 0f;        // the whole dungeon waits
        player.Hold(true);
    }

    // The curse for the move you lean on most. With all his slots full, the oldest makes way.
    void GiveCurse()
    {
        Curse best = Curse.StormStep;
        float bestScore = -1f;
        foreach (Curse curse in System.Enum.GetValues(typeof(Curse)))
        {
            if (Has(curse)) continue;
            tracker.Count(Answers[(int)curse], out int chosen, out int offered);
            int uses = curse == Curse.StormStep ? tracker.Jumps : curse == Curse.EmberTrail ? tracker.Slides
                     : curse == Curse.Snare ? tracker.Blinks : tracker.Swings;
            float score = (offered > 0 ? (float)chosen / offered : 0f) + uses * 0.001f;
            if (score <= bestScore) continue;
            bestScore = score;
            best = curse;
        }

        // Only real counts
        tracker.Count(Answers[(int)best], out int times, out int chances);
        reasons[(int)best] = times > 0
            ? "You " + Verbs[(int)best] + " " + times + " of " + chances + " times."
            : "Because I can.";

        news = "HE TAKES " + CurseNames[(int)best];
        if (curses.Count >= GameConfig.MaxTiers)
        {
            news = "HE SWAPS " + CurseNames[(int)curses[0]] + " FOR " + CurseNames[(int)best];
            curses.RemoveAt(0);
        }
        curses.Add(best);
        Apply();
    }

    // What he says when one of his powers gets you
    public string TauntFor(string cause)
    {
        for (int i = 0; i < CurseStrikes.Causes.Length; i++)
        {
            if (cause == CurseStrikes.Causes[i] && reasons[i] != null) return reasons[i] + " So I took this.";
        }
        return null;
    }

    public void Clear()
    {
        boons.Clear();
        curses.Clear();
        deathTiers = 0;
        if (Choosing) Close();
        Apply();
    }

    void Apply()
    {
        health.Bonus = Has(Boon.Heart) ? 1 : 0;
        player.DoubleJump = Has(Boon.DoubleJump);
        player.MaxBlinks = Has(Boon.TwinBlink) ? 2 : 1;
        attack.IronBoots = Has(Boon.IronBoots);
        attack.LongBlade = Has(Boon.LongBlade);
        Monster.Enraged = Has(Curse.BloodRage);
        health.Restore();
    }

    void Pick(int index)
    {
        if (offer.Count > 0) boons.Add(offer[index]);
        Apply();
        Close();
    }

    void Close()
    {
        Choosing = false;
        Time.timeScale = 1f;
        release = true;
    }

    void Update()
    {
        if (!Choosing || Time.unscaledTime - openedAt < GameConfig.PowerPickDelay) return;
        var input = PlayerInput2D.Read();

        if (offer.Count == 0)
        {
            if (input.ConfirmPressed) Pick(0);
            return;
        }
        if (input.LeftPressed) selected = (selected + offer.Count - 1) % offer.Count;
        if (input.RightPressed) selected = (selected + 1) % offer.Count;
        if (input.Pick > 0 && input.Pick <= offer.Count) Pick(input.Pick - 1);
        else if (input.ConfirmPressed) Pick(selected);
    }

    // After every Update, so the press that chose is not also read as a move
    void LateUpdate()
    {
        if (!release) return;
        release = false;
        player.Hold(false);
    }

    void OnGUI()
    {
        if (flow == null || (!Choosing && !flow.Won)) return;

        const float reference = 540f;
        float scale = Screen.height / reference;
        float width = Screen.width / scale;
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
        GUI.depth = -10;    // above the HUD

        if (label == null)
        {
            label = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = true };
            card = new GUIStyle(GUI.skin.button) { fontSize = 16, wordWrap = true };
        }

        var previous = GUI.color;
        GUI.color = new Color(0.04f, 0.03f, 0.08f, Choosing ? 0.92f : 0.85f);
        GUI.DrawTexture(Choosing ? new Rect(0f, 0f, width, reference) : new Rect(width * 0.5f - 280f, 100f, 560f, 340f),
                        Texture2D.whiteTexture);

        if (Choosing) DrawChoice(width);
        else DrawResult(width);
        GUI.color = previous;
    }

    void DrawChoice(float width)
    {
        var red = new Color(1f, 0.45f, 0.45f);
        Curse newest = curses[curses.Count - 1];
        Text(width, 40f, 30, Color.white, "THE DUNGEON GROWS STRONGER");
        Text(width, 105f, 26, red, news);
        Text(width, 142f, 18, red, CurseText[(int)newest]);
        Text(width, 170f, 16, red, "\"" + reasons[(int)newest] + "\"");

        if (offer.Count == 0)
        {
            Text(width, 300f, 20, Color.white, "Enter: go on");
            return;
        }

        Text(width, 230f, 22, new Color(0.55f, 0.95f, 1f), "TAKE ONE");
        float left = width * 0.5f - (offer.Count * 210f - 20f) * 0.5f;
        for (int i = 0; i < offer.Count; i++)
        {
            GUI.color = i == selected ? new Color(0.55f, 0.95f, 1f) : Color.white;
            int boon = (int)offer[i];
            if (GUI.Button(new Rect(left + i * 210f, 275f, 190f, 130f),
                           (i + 1) + "\n" + BoonNames[boon] + "\n\n" + BoonText[boon], card)
                && Time.unscaledTime - openedAt >= GameConfig.PowerPickDelay)
            {
                Pick(i);
                return;
            }
        }
        Text(width, 430f, 16, Color.white, "Press 1, 2 or 3, or click");
    }

    void DrawResult(float width)
    {
        var gold = new Color(1f, 0.85f, 0.45f);
        Text(width, 115f, 26, Color.white, "YOU BEAT THE DUNGEON MASTER");
        Text(width, 160f, 90, gold, flow.Rank);
        Text(width, 272f, 18, Color.white, "Time: " + flow.WinSeconds + " s     Deaths: " + flow.Deaths);
        Text(width, 310f, 16, new Color(0.55f, 0.95f, 1f), "Your powers: " + (Yours ?? "none"));
        Text(width, 350f, 16, new Color(1f, 0.45f, 0.45f), "His powers: " + (His ?? "none"));
        Text(width, 395f, 18, Color.white, "R: play again");
    }

    void Text(float width, float y, int size, Color color, string words)
    {
        label.fontSize = size;
        GUI.color = color;
        GUI.Label(new Rect(width * 0.5f - 270f, y, 540f, size * 1.5f + 12f), words, label);
    }
}
