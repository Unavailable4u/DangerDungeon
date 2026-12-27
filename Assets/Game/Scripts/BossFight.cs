using System.Collections.Generic;
using UnityEngine;

// The order matters: it indexes the kick counts, damage and names.
public enum Kick { Flying, Sweep, Rolling }

// The Dungeon Master steps down. Three kicks reach three spots, and he guards one at a time,
// mostly the one you like best. His attacks each need a different way out.
public class BossFight : MonoBehaviour, IResettable
{
    const float Left = 300f;
    const float Right = 322f;
    const float Middle = (Left + Right) * 0.5f;
    const float StartX = Left + 15f;

    enum State { Intro, Idle, Warn, Strike, Down, Rising, Beaten }
    enum Attack { Shockwave, Blade, Bolt }

    class Wave { public SpriteRenderer Sprite; public float X; public int Direction; }

    // Per kick: Flying, Sweep, Rolling
    static readonly string[] KickNames = { "flying kick", "leg sweep", "rolling kick" };
    static readonly string[] SpotNames = { "body", "legs", "head" };
    static readonly int[] Damage = { 2, 1, 3 };
    static readonly float[] SpotHeight = { 2.15f, 0.7f, 3.5f };   // above his feet
    static readonly float[] SpotSize = { 1.5f, 1.4f, 1.1f };

    static readonly Color Skin = new Color(0.36f, 0.2f, 0.5f);
    static readonly Color Gold = new Color(0.85f, 0.7f, 0.3f);
    static readonly Color Shield = new Color(0.55f, 0.95f, 1f);
    static readonly Color Danger = new Color(1f, 0.25f, 0.2f);

    public static Vector2 PlayerStart => new Vector2(Left + 3f, GameConfig.StandHeight * 0.5f);

    GameFlow flow;
    PlayerController player;
    PlayerHealth health;
    HabitTracker tracker;
    Camera view;
    CameraFollow follow;
    float normalSize;

    Transform boss;                 // pivot at his feet
    readonly List<SpriteRenderer> skin = new List<SpriteRenderer>();
    readonly List<SpriteRenderer> eyes = new List<SpriteRenderer>();
    readonly List<Wave> waves = new List<Wave>();
    SpriteRenderer shield;
    SpriteRenderer warning;         // where the next attack lands
    SpriteRenderer strike;          // the attack itself
    SpriteRenderer foot;            // the kicking leg

    State state;
    float stateAt;
    float idleFor;
    Attack attack;
    int life;
    float fallAngle;
    float boltX;
    Kick guard;
    float guardUntil;
    float flashUntil;
    float shakeUntil;

    readonly int[] used = new int[3];   // kept between retries: he remembers
    int tauntCount;

    bool pending;                   // jumped, not yet known whether it is a tap or a hold
    float pendingAt;
    bool kicking;
    Kick kick;
    float kickAt;
    Vector2 kickFrom;
    int kickDirection;
    float nextKickAt;
    int seenJumps;
    int sweptSlide;

    string popup;
    float popupUntil;
    string speech;
    float speechUntil;
    GUIStyle label;

    float StateTime => Time.time - stateAt;
    bool Enraged => life <= GameConfig.BossHealth / 2;
    float Pace => Enraged ? GameConfig.BossEnragedPace : 1f;
    bool Upright => state == State.Idle || state == State.Warn || state == State.Strike;
    float TorsoX => boss.TransformPoint(0f, SpotHeight[0], 0f).x;

    public void Init(GameFlow gameFlow, PlayerController controller, PlayerHealth playerHealth,
                     HabitTracker habits)
    {
        flow = gameFlow;
        player = controller;
        health = playerHealth;
        tracker = habits;
        tracker.enabled = false;    // no obstacles in here

        view = Camera.main;
        if (view != null)
        {
            follow = view.GetComponent<CameraFollow>();
            if (follow != null) follow.enabled = false;
            normalSize = view.orthographicSize;
        }

        BuildArena();
        StartRound(true);
    }

    // Gives the camera and the tracker back before the arena is destroyed
    public void Leave()
    {
        tracker.enabled = true;
        if (follow != null) follow.enabled = true;
        if (view != null)
        {
            view.orthographicSize = normalSize;
            view.transform.position = new Vector3(Dungeon.StartPosition.x, 2f, -10f);    // no long pan back
        }
        enabled = false;
    }

    // After a death
    public void ResetState() => StartRound(false);

    void StartRound(bool intro)
    {
        life = GameConfig.BossHealth;
        kicking = pending = false;
        nextKickAt = 0f;
        seenJumps = player.JumpCount;
        sweptSlide = player.SlideCount;
        popupUntil = speechUntil = shakeUntil = flashUntil = 0f;
        ClearAttacks();
        foot.enabled = false;

        boss.position = new Vector2(StartX, intro ? 10f : 0f);
        boss.rotation = Quaternion.identity;
        boss.localScale = Vector3.one;
        foreach (var part in eyes) part.color = Danger;
        ChooseGuard();
        shield.enabled = false;

        idleFor = 1.5f;
        Enter(intro ? State.Intro : State.Idle);
        if (intro)
        {
            player.Hold(true);
            Say("Enough watching. Let me teach you myself.", GameConfig.BossIntroTime);
        }
    }

    void Enter(State next)
    {
        state = next;
        stateAt = Time.time;
    }

    void Update()
    {
        if (player.Frozen) return;      // the death screen is up

        Paint();
        if (state == State.Intro)
        {
            Intro();
            return;
        }
        if (state == State.Beaten)
        {
            boss.rotation = Quaternion.RotateTowards(boss.rotation, Quaternion.Euler(0f, 0f, fallAngle),
                                                     180f * Time.deltaTime);
            boss.position = new Vector2(boss.position.x, Mathf.MoveTowards(boss.position.y, 1f, 3f * Time.deltaTime));
            return;
        }

        UpdateKicks();
        if (state == State.Beaten) return;
        UpdateBoss();
        UpdateWaves();
        UpdateGuard();
    }

    void Intro()
    {
        float t = StateTime;
        float drop = Mathf.Clamp01((t - 0.3f) / 0.5f);
        boss.position = new Vector2(StartX, 10f * (1f - drop * drop));

        bool skip = t > 0.6f && PlayerInput2D.Read().SkipPressed;
        if (t < GameConfig.BossIntroTime && !skip) return;

        boss.position = new Vector2(StartX, 0f);
        player.Hold(false);
        seenJumps = player.JumpCount;
        speechUntil = 0f;
        Enter(State.Idle);
    }

    // ---- Your kicks ----

    void UpdateKicks()
    {
        if (kicking)
        {
            Fly();
            return;
        }
        foot.enabled = false;

        // Leg sweep: a ground slide that reaches his legs
        if (player.Sliding && player.SlideCount != sweptSlide && Upright
            && Mathf.Abs(boss.position.x - player.Center.x) < 1.45f
            && (boss.position.x - player.Center.x) * player.Facing > -0.4f)
        {
            sweptSlide = player.SlideCount;
            pending = false;
            Land(Kick.Sweep, player.Facing);
            return;
        }

        if (player.JumpCount != seenJumps)
        {
            seenJumps = player.JumpCount;
            pending = CanKick();
            pendingAt = Time.time;
        }
        if (!pending) return;

        if (!CanKick()) pending = false;
        else if (!PlayerInput2D.Read().JumpHeld) StartKick(Kick.Flying);
        else if (Time.time - pendingAt >= GameConfig.KickHoldTime) StartKick(Kick.Rolling);
    }

    // Close enough and facing him. Otherwise a jump is only a jump, so it can be used to escape.
    bool CanKick()
    {
        if (!Upright && state != State.Down) return false;
        if (Time.time < nextKickAt || !player.BlinkReady || player.Sliding) return false;
        float gap = TorsoX - player.Center.x;
        if (Mathf.Abs(gap) > GameConfig.KickRange) return false;
        return Mathf.Abs(gap) < 1.5f || (gap > 0f ? 1 : -1) == player.Facing;
    }

    void StartKick(Kick type)
    {
        pending = false;
        kicking = true;
        kick = type;
        kickAt = Time.time;
        kickFrom = player.Center;
        kickDirection = TorsoX >= kickFrom.x ? 1 : -1;
        player.BeginMove();
        player.Face(kickDirection);
    }

    // The body follows a set path to the spot: straight for a flying kick, over the top for a roll
    void Fly()
    {
        if (!player.Scripted)       // an attack knocked you out of it
        {
            kicking = false;
            foot.enabled = false;
            return;
        }

        bool rolling = kick == Kick.Rolling;
        float progress = Mathf.Clamp01((Time.time - kickAt)
                                       / (rolling ? GameConfig.RollingKickTime : GameConfig.FlyingKickTime));
        Vector2 spot = boss.TransformPoint(0f, SpotHeight[(int)kick], 0f);
        var target = spot + (rolling ? new Vector2(-kickDirection * 0.3f, 0.9f)
                                     : new Vector2(-kickDirection * 1.2f, 0f));
        target.y = Mathf.Max(target.y, GameConfig.StandHeight * 0.5f + 0.1f);

        var position = Vector2.Lerp(kickFrom, target, progress);
        if (rolling) position.y += Mathf.Sin(progress * Mathf.PI) * 2.6f;
        position.x = Mathf.Clamp(position.x, Left + 0.5f, Right - 0.5f);

        player.MoveTo(position);
        player.SetPose(rolling ? -kickDirection * progress * 1080f : kickDirection * 60f, rolling);

        foot.enabled = !rolling;
        foot.transform.position = position + new Vector2(kickDirection * 0.9f, -0.35f);

        if (progress < 1f) return;
        kicking = false;
        foot.enabled = false;
        Land(kick, kickDirection);
    }

    void Land(Kick type, int direction)
    {
        int index = (int)type;
        used[index]++;
        nextKickAt = Time.time + (type == Kick.Rolling ? 0.6f : 0.3f);
        player.Launch(new Vector2(-direction * 9f, type == Kick.Sweep ? 4f : 9f), 0.22f);

        bool down = state == State.Down;
        if (!down && type == guard)
        {
            Popup("BLOCKED");
            guardUntil = Time.time + 0.6f;
            if (state == State.Idle) idleFor = Mathf.Min(idleFor, StateTime + 0.25f);    // he answers fast
            Debug.Log("Boss: " + KickNames[index] + " blocked");
            return;
        }

        bool wasEnraged = Enraged;
        life = Mathf.Max(0, life - Damage[index] - (down ? 1 : 0));
        flashUntil = Time.time + 0.15f;
        shakeUntil = Time.time + (type == Kick.Rolling ? 0.25f : 0.1f);
        guardUntil = Time.time + 0.45f;
        Popup(KickNames[index].ToUpperInvariant() + (down ? "  +1" : "!"));
        Debug.Log("Boss: " + KickNames[index] + " hit, " + life + " left");

        if (life == 0)
        {
            Beaten(direction);
            return;
        }
        if (Enraged && !wasEnraged) Say("Now you have my attention.", 2.5f);

        if (down) Enter(State.Rising);      // one free hit for each fall
        else if (type == Kick.Sweep) Fall(direction);
    }

    // His head comes down on the side the sweep came from
    void Fall(int direction)
    {
        warning.enabled = strike.enabled = false;
        boss.localScale = Vector3.one;
        fallAngle = direction * 90f;
        float headX = boss.position.x - direction * 4f;
        if (headX < Left + 0.5f || headX > Right - 0.5f) fallAngle = -fallAngle;
        Enter(State.Down);
    }

    void Beaten(int direction)
    {
        ClearAttacks();
        shield.enabled = false;
        foot.enabled = false;
        boss.localScale = Vector3.one;
        fallAngle = -direction * 90f;
        Say("Impossible... I watched everything...", 3600f);
        Enter(State.Beaten);
        flow.BossBeaten();
    }

    // ---- His attacks ----

    void UpdateBoss()
    {
        float t = StateTime;
        float playerX = player.Center.x;

        switch (state)
        {
            case State.Idle:
                if (!kicking && !pending && Mathf.Abs(playerX - boss.position.x) > 5f)
                {
                    float x = Mathf.MoveTowards(boss.position.x, playerX, GameConfig.BossSpeed * Time.deltaTime);
                    boss.position = new Vector2(Mathf.Clamp(x, Left + 4f, Right - 4f), 0f);
                }
                if (t >= idleFor) StartWarning();
                break;

            case State.Warn:
                Warn(t / (WarnTime(attack) * Pace));
                break;

            case State.Strike:
                if (attack != Attack.Shockwave && Touches(strike)) Hurt(strike.transform.position.x);
                if (t < GameConfig.StrikeTime) return;
                strike.enabled = false;
                idleFor = GameConfig.BossRestTime * Pace;
                Enter(State.Idle);
                break;

            case State.Down:
                boss.rotation = Quaternion.RotateTowards(boss.rotation, Quaternion.Euler(0f, 0f, fallAngle),
                                                         540f * Time.deltaTime);
                boss.position = new Vector2(boss.position.x, Mathf.Abs(Mathf.Sin(boss.eulerAngles.z * Mathf.Deg2Rad)));
                if (t >= GameConfig.BossDownTime) Enter(State.Rising);
                break;

            case State.Rising:
                boss.rotation = Quaternion.RotateTowards(boss.rotation, Quaternion.identity, 270f * Time.deltaTime);
                boss.position = new Vector2(boss.position.x, Mathf.Abs(Mathf.Sin(boss.eulerAngles.z * Mathf.Deg2Rad)));
                if (t < 0.6f) return;
                boss.rotation = Quaternion.identity;
                boss.position = new Vector2(boss.position.x, 0f);
                idleFor = 0.6f;
                ChooseGuard();
                Enter(State.Idle);
                break;
        }

        // Walking into him just bumps you back
        float gap = player.Center.x - boss.position.x;
        float feet = player.Center.y - GameConfig.StandHeight * 0.5f;
        if (Upright && !kicking && !player.Sliding && !player.Frozen && Mathf.Abs(gap) < 1.2f && feet < 4f)
            player.Launch(new Vector2(gap >= 0f ? 8f : -8f, 3f), 0.12f);
    }

    static float WarnTime(Attack type) =>
        type == Attack.Shockwave ? 0.75f : type == Attack.Blade ? 0.8f : 0.9f;

    void StartWarning()
    {
        attack = (Attack)(((int)attack + Random.Range(1, 3)) % 3);     // never the same twice
        boltX = player.Center.x;
        Enter(State.Warn);
    }

    void Warn(float progress)
    {
        float blink = (int)(Time.time * 12f) % 2 == 0 ? 0.75f : 0.35f;
        warning.enabled = true;
        warning.color = new Color(Danger.r, Danger.g, Danger.b, blink);

        if (attack == Attack.Shockwave)
        {
            boss.localScale = new Vector3(1f, 1f - 0.2f * Mathf.Clamp01(progress), 1f);
            Show(warning, Middle, 0.1f, Right - Left, 0.2f);
        }
        else if (attack == Attack.Blade)
        {
            // Thickens until it cuts, so the slide can be timed
            Show(warning, Middle, 1.8f, Right - Left, Mathf.Lerp(0.06f, 0.6f, progress));
        }
        else
        {
            if (progress < 0.55f) boltX = player.Center.x;      // then it stays put
            Show(warning, boltX, 0.15f, 2.2f, 0.3f);
        }

        if (progress < 1f) return;
        warning.enabled = false;
        boss.localScale = Vector3.one;
        Enter(State.Strike);

        if (attack == Attack.Shockwave)
        {
            AddWave(-1);
            AddWave(1);
            shakeUntil = Time.time + 0.2f;
            return;
        }
        strike.enabled = true;
        if (attack == Attack.Blade) Show(strike, Middle, 1.8f, Right - Left, 1.6f);
        else Show(strike, boltX, 7f, 2.2f, 14f);
    }

    void AddWave(int direction)
    {
        var sprite = Shapes.Rectangle("Shockwave", transform, Vector2.zero, new Vector2(0.6f, 0.8f),
                                      new Color(1f, 0.55f, 0.2f), 6);
        var wave = new Wave { Sprite = sprite, Direction = direction, X = boss.position.x + direction * 1.3f };
        sprite.transform.position = new Vector2(wave.X, 0.4f);
        waves.Add(wave);
    }

    void UpdateWaves()
    {
        for (int i = waves.Count - 1; i >= 0; i--)
        {
            var wave = waves[i];
            wave.X += wave.Direction * GameConfig.ShockwaveSpeed * Time.deltaTime;
            wave.Sprite.transform.position = new Vector2(wave.X, 0.4f);

            if (Touches(wave.Sprite)) Hurt(wave.X);
            if (wave.X > Left && wave.X < Right) continue;
            Destroy(wave.Sprite.gameObject);
            waves.RemoveAt(i);
        }
    }

    bool Touches(SpriteRenderer area)
    {
        Vector2 center = area.transform.position;
        Vector2 size = area.transform.localScale;
        float bottom = player.Center.y - GameConfig.StandHeight * 0.5f;
        float top = bottom + (player.Sliding ? GameConfig.SlideHeight : GameConfig.StandHeight);
        return Mathf.Abs(player.Center.x - center.x) < (size.x + GameConfig.BodyWidth) * 0.5f
               && bottom < center.y + size.y * 0.5f && top > center.y - size.y * 0.5f;
    }

    void Hurt(float fromX)
    {
        string cause = attack == Attack.Shockwave ? "His shockwave caught you."
                     : attack == Attack.Blade ? "His blade cut you down." : "His magic struck you.";
        health.Damage(1, player.Center.x >= fromX ? 1 : -1, cause);
    }

    void ClearAttacks()
    {
        warning.enabled = strike.enabled = false;
        foreach (var wave in waves) Destroy(wave.Sprite.gameObject);
        waves.Clear();
    }

    // ---- His guard ----

    void UpdateGuard()
    {
        // Never changes while a kick of yours is on its way
        if (!kicking && !pending && !player.Sliding && Time.time >= guardUntil) ChooseGuard();

        shield.enabled = Upright;
        int index = (int)guard;
        float side = player.Center.x >= boss.position.x ? 1.25f : -1.25f;
        shield.transform.localPosition = new Vector2(side, SpotHeight[index]);
        shield.transform.localScale = new Vector3(0.3f, SpotSize[index], 1f);
    }

    void ChooseGuard()
    {
        int favourite = Favourite();
        // Before your first kick he goes by how you crossed the dungeon
        if (used[favourite] == 0) favourite = tracker.Slides > tracker.Jumps ? (int)Kick.Sweep : (int)Kick.Flying;
        if (Random.value > GameConfig.GuardFavourite) favourite = (favourite + Random.Range(1, 3)) % 3;
        guard = (Kick)favourite;
        guardUntil = Time.time + GameConfig.GuardTime;
    }

    int Favourite()
    {
        int best = 0;
        for (int i = 1; i < used.Length; i++)
        {
            if (used[i] > used[best]) best = i;
        }
        return best;
    }

    // Only real counts go into what he says
    public string DeathTaunt()
    {
        int total = used[0] + used[1] + used[2];
        if (total < 3) return "Barely a kick out of you. Did you come to watch?";

        int favourite = Favourite();
        string count = used[favourite] + " of your " + total + " kicks";
        switch (tauntCount++ % 3)
        {
            case 0: return count + " were the " + KickNames[favourite] + ". I saw every one.";
            case 1: return "You watch my hands. I watch your feet.";
            default: return "The " + KickNames[favourite] + " again? My " + SpotNames[favourite] + " is ready.";
        }
    }

    // ---- Looks ----

    void BuildArena()
    {
        var stone = new Color(0.2f, 0.18f, 0.27f);
        Dungeon.Block(transform, "Arena floor", Left - 1f, Right + 1f, -5f, 0f, stone);
        Dungeon.Block(transform, "Arena left wall", Left - 1f, Left, 0f, 14f, stone);
        Dungeon.Block(transform, "Arena right wall", Right, Right + 1f, 0f, 14f, stone);

        // The broken mirror behind him
        var glass = new Color(0.12f, 0.1f, 0.24f);
        for (int i = 0; i < 9; i++)
        {
            var shard = Shapes.Rectangle("Mirror shard", transform,
                                         new Vector2(Middle - 6f + i * 1.5f, 4.5f + (i * 7 % 5) * 0.5f),
                                         new Vector2(0.9f, 2.4f), glass, -5);
            shard.transform.localRotation = Quaternion.Euler(0f, 0f, (i * 47 % 60) - 30);
        }

        boss = new GameObject("Dungeon Master").transform;
        boss.SetParent(transform, false);
        skin.Add(BossPart(-0.5f, 0.7f, 0.6f, 1.4f, Skin, 2));
        skin.Add(BossPart(0.5f, 0.7f, 0.6f, 1.4f, Skin, 2));
        skin.Add(BossPart(0f, 2.15f, 2f, 1.5f, Skin, 2));
        skin.Add(BossPart(0f, 3.45f, 1.4f, 1.1f, Skin, 3));
        BossPart(0f, 1.5f, 2.1f, 0.25f, Gold, 3);
        BossPart(-0.7f, 4.15f, 0.35f, 0.6f, Gold, 2);
        BossPart(0.7f, 4.15f, 0.35f, 0.6f, Gold, 2);
        eyes.Add(BossPart(-0.3f, 3.55f, 0.3f, 0.16f, Danger, 4));
        eyes.Add(BossPart(0.3f, 3.55f, 0.3f, 0.16f, Danger, 4));
        shield = BossPart(1.25f, 2.15f, 0.3f, 1.5f, Shield, 6);

        warning = Shapes.Rectangle("Warning", transform, Vector2.zero, Vector2.one, Danger, 1);
        strike = Shapes.Rectangle("Strike", transform, Vector2.zero, Vector2.one,
                                  new Color(1f, 0.35f, 0.3f, 0.85f), 6);
        foot = Shapes.Rectangle("Kick", transform, Vector2.zero, new Vector2(0.9f, 0.3f), Color.white, 8);
        warning.enabled = strike.enabled = foot.enabled = false;
    }

    SpriteRenderer BossPart(float x, float y, float width, float height, Color color, int order)
    {
        return Shapes.Rectangle("Part", boss, new Vector2(x, y), new Vector2(width, height), color, order);
    }

    static void Show(SpriteRenderer sprite, float x, float y, float width, float height)
    {
        sprite.transform.position = new Vector2(x, y);
        sprite.transform.localScale = new Vector3(width, height, 1f);
    }

    void Paint()
    {
        var color = Time.time < flashUntil ? Color.white
                  : Enraged ? new Color(0.55f, 0.16f, 0.3f) : Skin;
        foreach (var part in skin) part.color = color;
        foreach (var part in eyes) part.color = state == State.Warn ? Color.yellow : Danger;
    }

    // The whole arena stays on screen, whatever its shape
    void LateUpdate()
    {
        if (view == null) return;
        view.orthographicSize = Mathf.Max(GameConfig.CameraSize, (Right - Left + 1f) * 0.5f / view.aspect);
        Vector2 shake = Time.time < shakeUntil ? Random.insideUnitCircle * 0.18f : Vector2.zero;
        view.transform.position = new Vector3(Middle + shake.x, 3f + shake.y, -10f);
    }

    void Popup(string words)
    {
        popup = words;
        popupUntil = Time.time + 0.8f;
    }

    void Say(string words, float seconds)
    {
        speech = words;
        speechUntil = Time.time + seconds;
    }

    void OnGUI()
    {
        if (flow == null || flow.Dead) return;

        const float reference = 540f;
        float scale = Screen.height / reference;
        float width = Screen.width / scale;
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
        if (label == null) label = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter };

        var previous = GUI.color;
        if (state != State.Intro)
        {
            var bar = new Rect(width * 0.5f - 160f, 58f, 320f, 14f);
            GUI.color = new Color(0.25f, 0.22f, 0.3f);
            GUI.DrawTexture(bar, Texture2D.whiteTexture);
            GUI.color = new Color(0.9f, 0.25f, 0.35f);
            bar.width *= (float)life / GameConfig.BossHealth;
            GUI.DrawTexture(bar, Texture2D.whiteTexture);
        }
        if (Upright) Text(width, 74f, 16, Shield, "He guards his " + SpotNames[(int)guard].ToUpperInvariant());

        if (state == State.Warn)
        {
            string way = attack == Attack.Shockwave ? "JUMP!" : attack == Attack.Blade ? "SLIDE!" : "MOVE!";
            Text(width, 135f, 30, Danger, way);
        }
        if (Time.time < popupUntil) Text(width, 170f, 24, Color.white, popup);
        if (Time.time < speechUntil) Text(width, 465f, 22, new Color(1f, 0.55f, 0.55f), "\"" + speech + "\"");

        Text(width, 505f, 16, Color.white,
             "TAP jump: flying kick (body)     DASH: leg sweep (legs)     HOLD jump: rolling kick (head)");
        GUI.color = previous;
    }

    void Text(float width, float y, int size, Color color, string words)
    {
        label.fontSize = size;
        GUI.color = color;
        GUI.Label(new Rect(0f, y, width, size + 12f), words, label);
    }
}
