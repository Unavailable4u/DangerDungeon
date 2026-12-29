using System.Collections.Generic;
using UnityEngine;

// The order matters: it indexes the kick counts, damage and names.
public enum Kick { Flying, Sweep, Rolling }

// The Dungeon Master steps down. Three kicks reach three spots, and he guards one at a time,
// mostly the one you like best. Each swing of his axe needs a different way out, and each has its
// own wind-up: overhead (jump), drawn back (slide), thrown (move), raised beside you (get back).
public class BossFight : MonoBehaviour, IResettable
{
    const float Left = 300f;
    const float Right = 322f;
    const float Middle = (Left + Right) * 0.5f;
    const float StartX = Left + 15f;
    const float BossSize = 1.2f;        // how large he is drawn
    const float ChopRange = 4.7f;       // this close in front of him and the axe comes straight down

    enum State { Intro, Idle, Warn, Strike, Down, Rising, Beaten }
    enum Attack { Shockwave, Blade, Bolt, Chop }

    class Wave { public SpriteRenderer Sprite; public float X; public int Direction; }

    // Per kick: Flying, Sweep, Rolling
    static readonly string[] KickNames = { "flying kick", "leg sweep", "rolling kick" };
    static readonly string[] SpotNames = { "body", "legs", "head" };
    static readonly int[] Damage = { 2, 1, 3 };
    static readonly float[] SpotHeight = { 2.8f, 0.85f, 4.1f };   // above his feet: where the guard hangs
    static readonly float[] SpotSize = { 1.5f, 1.4f, 1.1f };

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
    BossArt art;
    PlayerAttack sword;
    int seenSwings;
    int face = -1;                  // the way he looks: -1 left, 1 right
    bool walking;
    bool landed;
    float blockedAt = -10f;
    readonly List<Wave> waves = new List<Wave>();
    Transform shield;               // the iron guard and its barrier
    SpriteRenderer barrier;
    SpriteRenderer warning;         // where the next attack lands
    SpriteRenderer strike;          // the attack itself
    SpriteRenderer foot;            // the kicking leg

    State state;
    float stateAt;
    float idleFor;
    Attack attack;
    int life;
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
    float TorsoX => boss.position.x;

    public void Init(GameFlow gameFlow, PlayerController controller, PlayerHealth playerHealth,
                     HabitTracker habits)
    {
        flow = gameFlow;
        player = controller;
        sword = controller.GetComponent<PlayerAttack>();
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
        face = -1;
        art.Facing = face;
        art.DropThrow();
        art.Paint(false, false, false);
        art.Show(intro ? BossMove.Fall : BossMove.Idle);
        landed = !intro;
        seenSwings = sword != null ? sword.SwingCount : 0;
        ChooseGuard();
        shield.gameObject.SetActive(false);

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
        if (player.Frozen || Time.timeScale == 0f) return;     // death screen or power screen

        Paint();
        if (state == State.Intro)
        {
            Intro();
            return;
        }
        if (state == State.Beaten) return;

        UpdateKicks();
        if (state == State.Beaten) return;
        UpdateSword();
        walking = false;
        UpdateBoss();
        Pose();
        UpdateWaves();
        UpdateGuard();
    }

    // Steel does nothing to him, but it should still ring
    void UpdateSword()
    {
        if (sword == null || sword.SwingCount == seenSwings) return;
        seenSwings = sword.SwingCount;
        float gap = boss.position.x - player.Center.x;
        if (!Upright || Mathf.Abs(gap) > 3.2f || (gap > 0f ? 1 : -1) != player.Facing) return;

        var spot = new Vector2(boss.position.x - player.Facing * 1.4f, player.Center.y + 0.2f);
        Fx.Impact(spot, Palette.Moonlight, 1.1f, 0.03f);
        Popup("HIS ARMOUR HOLDS. KICK HIM!");
    }

    void Intro()
    {
        float t = StateTime;
        float drop = Mathf.Clamp01((t - 0.3f) / 0.5f);
        boss.position = new Vector2(StartX, 10f * (1f - drop * drop));

        if (drop >= 1f && !landed)
        {
            landed = true;
            Land(new Vector2(StartX + face * 2.2f, 0f), 5f, 0.4f);
        }
        art.Show(drop < 1f ? BossMove.Fall : t < 1.35f ? BossMove.SlamHit : BossMove.Roar);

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
            && Mathf.Abs(boss.position.x - player.Center.x) < 2.1f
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
        Vector2 spot = art.Spot((int)kick);
        var target = spot + (rolling ? new Vector2(-kickDirection * 0.3f, 0.9f)
                                     : new Vector2(-kickDirection * 1.4f, 0f));
        target.y = Mathf.Max(target.y, GameConfig.StandHeight * 0.5f + 0.1f);

        var position = Vector2.Lerp(kickFrom, target, progress);
        if (rolling) position.y += Mathf.Sin(progress * Mathf.PI) * 2.6f;
        position.x = Mathf.Clamp(position.x, Left + 0.5f, Right - 0.5f);

        player.MoveTo(position);
        player.SetPose(rolling ? -kickDirection * progress * 1080f : kickDirection * 60f, rolling);

        foot.enabled = !rolling;
        foot.flipX = kickDirection < 0;
        foot.transform.position = position + new Vector2(kickDirection * 0.45f, -0.3f);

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
            blockedAt = Time.time;
            Fx.Impact(shield.position, Shield, 2f, 0.05f);
            guardUntil = Time.time + 0.6f;
            if (state == State.Idle) idleFor = Mathf.Min(idleFor, StateTime + 0.25f);    // he answers fast
            Debug.Log("Boss: " + KickNames[index] + " blocked");
            return;
        }

        bool wasEnraged = Enraged;
        int boots = flow.Powers.Has(Boon.IronBoots) ? 1 : 0;
        life = Mathf.Max(0, life - Damage[index] - boots - (down ? 1 : 0));
        var struck = art.Spot(index);
        Fx.Impact(struck, new Color(1f, 0.55f, 0.2f), type == Kick.Rolling ? 3.2f : 2.2f,
                  type == Kick.Rolling ? 0.11f : 0.07f);
        Fx.Cut(struck, type == Kick.Rolling ? -70f * direction : type == Kick.Sweep ? 8f : 25f * direction, 3f);
        art.Hurt();
        // He is driven back a step
        boss.position = new Vector2(Mathf.Clamp(boss.position.x + direction * 0.35f, Left + 3f, Right - 3f), 0f);
        flashUntil = Time.time + 0.15f;
        shakeUntil = Time.time + (type == Kick.Rolling ? 0.3f : 0.15f);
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
        else if (type == Kick.Sweep) Fall();
    }

    // A sweep takes his legs from under him: he drops to one knee, head low
    void Fall()
    {
        warning.enabled = strike.enabled = false;
        art.DropThrow();
        shakeUntil = Time.time + 0.25f;
        Fx.Dust(boss.position, 18, 6f);
        Enter(State.Down);
    }

    void Beaten(int direction)
    {
        ClearAttacks();
        shield.gameObject.SetActive(false);
        foot.enabled = false;
        boss.position = new Vector2(boss.position.x, 0f);
        art.Show(BossMove.Dead);
        art.Paint(false, false, false);
        Say("Impossible... I watched everything...", 3600f);
        Fx.Soul(art.Spot(0));
        Fx.Impact(art.Spot(0), Danger, 4f, 0.25f);
        Enter(State.Beaten);
        flow.BossBeaten();
    }

    // ---- His attacks ----

    void UpdateBoss()
    {
        float t = StateTime;
        float playerX = player.Center.x;

        if (state == State.Idle && !kicking && Mathf.Abs(playerX - boss.position.x) > 0.3f)
            face = playerX > boss.position.x ? 1 : -1;

        switch (state)
        {
            case State.Idle:
                if (!kicking && !pending && Mathf.Abs(playerX - boss.position.x) > 4f)
                {
                    walking = true;
                    float x = Mathf.MoveTowards(boss.position.x, playerX, GameConfig.BossSpeed * Time.deltaTime);
                    boss.position = new Vector2(Mathf.Clamp(x, Left + 4f, Right - 4f), 0f);
                }
                if (t >= idleFor) StartWarning();
                break;

            case State.Warn:
                Warn(t / (WarnTime(attack) * Pace));
                break;

            case State.Strike:
                if (attack != Attack.Shockwave && player.Touches(strike)) Hurt(strike.transform.position.x);
                if (t < GameConfig.StrikeTime) return;
                strike.enabled = false;
                art.Recall();
                idleFor = GameConfig.BossRestTime * Pace
                        * (flow.Powers.Has(Curse.BloodRage) ? 0.7f : 1f);
                Enter(State.Idle);
                break;

            case State.Down:
                if (t >= GameConfig.BossDownTime) Enter(State.Rising);
                break;

            case State.Rising:
                if (t < 0.6f) return;
                idleFor = 0.6f;
                ChooseGuard();
                Enter(State.Idle);
                break;
        }

        // Walking into him just bumps you back
        float gap = player.Center.x - boss.position.x;
        float feet = player.Center.y - GameConfig.StandHeight * 0.5f;
        if (Upright && !kicking && !player.Sliding && !player.Frozen && Mathf.Abs(gap) < 1.6f && feet < 4.5f)
            player.Launch(new Vector2(gap >= 0f ? 8f : -8f, 3f), 0.12f);
    }

    static float WarnTime(Attack type) =>
        type == Attack.Shockwave ? 0.75f : type == Attack.Blade ? 0.8f : type == Attack.Chop ? 0.65f : 0.9f;

    void StartWarning()
    {
        float gap = (player.Center.x - boss.position.x) * face;
        if (attack != Attack.Chop && gap > 0f && gap < ChopRange && Random.value < 0.6f) attack = Attack.Chop;
        else attack = (Attack)(((int)attack % 3 + Random.Range(1, 3)) % 3);     // never the same twice
        boltX = player.Center.x;
        Enter(State.Warn);
    }

    // The floor breaking where something heavy lands
    void Land(Vector2 at, float width, float shake)
    {
        Fx.Mark(HazardArt.Crack, at + new Vector2(0f, -0.42f), new Vector2(width, 1.1f),
                new Color(1f, 0.55f, 0.2f, 0.95f), 1.1f, Layer.Ground + 4);
        Fx.Dust(at, 18, 7f);
        Fx.Burst(at + new Vector2(0f, 0.2f), new Color(0.35f, 0.25f, 0.25f), 16, 9f);
        shakeUntil = Time.time + shake;
    }

    void Warn(float progress)
    {
        float blink = (int)(Time.time * 12f) % 2 == 0 ? 0.75f : 0.35f;
        warning.enabled = true;
        warning.color = new Color(1f, 0.8f, 0.25f, blink);      // amber, clear against the red hall

        float chopX = boss.position.x + face * 2.8f;
        if (attack == Attack.Shockwave) Show(warning, Middle, 0.1f, Right - Left, 0.2f);
        else if (attack == Attack.Chop)
        {
            Show(warning, chopX, 0.14f, 3.6f, Mathf.Lerp(0.15f, 0.4f, progress));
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
        Enter(State.Strike);

        if (attack == Attack.Shockwave)
        {
            AddWave(-1);
            AddWave(1);
            Land(new Vector2(boss.position.x + face * 2.9f, 0f), 4.5f, 0.3f);
            Fx.HitStop(0.05f);
            return;
        }
        strike.enabled = true;
        strike.flipX = face < 0;
        if (attack == Attack.Blade)
        {
            strike.sprite = HazardArt.Blade;
            strike.color = new Color(1f, 0.74f, 0.6f, 1f);
            Show(strike, Middle, 1.8f, Right - Left, 1.6f);
            Fx.Mark(HazardArt.Slash, new Vector2(boss.position.x + face * 2.3f, 2f),
                    new Vector2(face * 4.6f, 2.2f), new Color(1f, 0.85f, 0.6f, 0.55f), 0.25f, Layer.Effect + 1);
            shakeUntil = Time.time + 0.15f;
        }
        else if (attack == Attack.Chop)
        {
            strike.sprite = HazardArt.Slash;
            strike.color = new Color(1f, 0.72f, 0.45f, 1f);
            Show(strike, chopX, 1.6f, 3.6f, 3.2f);
            Land(new Vector2(boss.position.x + face * 3.4f, 0f), 3f, 0.25f);
            Fx.HitStop(0.04f);
        }
        else
        {
            strike.sprite = HazardArt.Bolt;
            strike.color = new Color(1f, 0.55f, 0.2f, 1f);
            Show(strike, boltX, 7f, 2.2f, 14f);
            Land(new Vector2(boltX, 0f), 3.2f, 0.3f);
            Fx.Impact(new Vector2(boltX, 0.7f), new Color(1f, 0.55f, 0.2f), 2.6f, 0.04f);
        }
    }

    // Tells the drawing which move he is in
    void Pose()
    {
        art.Facing = face;
        float progress = state == State.Warn ? StateTime / (WarnTime(attack) * Pace) : 1f;
        var target = new Vector2(boltX, 0f);
        switch (state)
        {
            case State.Warn:
                // The swing starts just before the warning ends, so the blade lands with the damage
                bool release = progress > 0.88f;
                if (attack == Attack.Shockwave) art.Show(release ? BossMove.SlamHit : BossMove.SlamWind, progress);
                else if (attack == Attack.Blade) art.Show(release ? BossMove.SweepHit : BossMove.SweepWind, progress);
                else if (attack == Attack.Chop) art.Show(release ? BossMove.ChopHit : BossMove.ChopWind, progress);
                else if (progress < 0.55f) art.Show(BossMove.ThrowWind, progress * 1.6f);
                else
                {
                    // Thrown so that it lands as the warning ends
                    art.Show(BossMove.ThrowRelease);
                    art.Throw(target, (progress - 0.55f) / 0.45f);
                }
                break;

            case State.Strike:
                if (attack == Attack.Bolt) art.Throw(target, 1f);
                art.Show(attack == Attack.Shockwave ? BossMove.SlamHit : attack == Attack.Blade ? BossMove.SweepHit
                         : attack == Attack.Chop ? BossMove.ChopHit : BossMove.ThrowRelease);
                break;

            case State.Down:
                art.Show(BossMove.Kneel);
                break;

            default:
                art.Show(walking ? BossMove.Walk : BossMove.Idle);
                break;
        }
    }

    void AddWave(int direction)
    {
        var sprite = Shapes.Rectangle("Shockwave", transform, Vector2.zero, new Vector2(0.6f, 0.8f),
                                      new Color(1f, 0.62f, 0.25f), Layer.Effect);
        sprite.sprite = HazardArt.Wave;
        sprite.flipX = direction < 0;
        // A larger, fainter crest behind: looks only, the hit box stays the sprite above
        var crest = Art.Scaled(sprite.transform, "Crest", HazardArt.Wave, new Vector2(-0.2f * direction, 0.2f),
                               new Vector2(1.6f, 1.45f), new Color(1f, 0.3f, 0.2f, 0.6f), Layer.Effect - 1);
        crest.flipX = direction < 0;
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

            if (player.Touches(wave.Sprite)) Hurt(wave.X);
            if (wave.X > Left && wave.X < Right) continue;
            Destroy(wave.Sprite.gameObject);
            waves.RemoveAt(i);
        }
    }

    void Hurt(float fromX)
    {
        string cause = attack == Attack.Shockwave ? "His shockwave caught you."
                     : attack == Attack.Blade ? "His axe cut you down."
                     : attack == Attack.Chop ? "His axe split you." : "His thrown axe struck you.";
        health.Damage(1, player.Center.x >= fromX ? 1 : -1, cause);
    }

    void ClearAttacks()
    {
        warning.enabled = strike.enabled = false;
        art.DropThrow();
        foreach (var wave in waves) Destroy(wave.Sprite.gameObject);
        waves.Clear();
    }

    // ---- His guard ----

    void UpdateGuard()
    {
        // Never changes while a kick of yours is on its way
        if (!kicking && !pending && !player.Sliding && Time.time >= guardUntil) ChooseGuard();

        shield.gameObject.SetActive(Upright);
        int index = (int)guard;
        int side = player.Center.x >= boss.position.x ? 1 : -1;
        float flare = Mathf.Clamp01(1f - (Time.time - blockedAt) * 4f);
        float bob = Mathf.Sin(Time.time * 3f) * 0.08f;
        var target = new Vector2(boss.position.x + side * (index == 0 ? 2.4f : 2.2f), SpotHeight[index] + bob);
        // It swings across to the next spot rather than jumping there
        shield.position = Vector2.Lerp(shield.position, target, 1f - Mathf.Exp(-18f * Time.deltaTime));
        float size = SpotSize[index] * 0.82f * (1f + flare * 0.3f);
        shield.localScale = new Vector3(side * size, size, 1f);
        barrier.color = Color.Lerp(Art.Fade(Shield, 0.75f + 0.25f * Mathf.Sin(Time.time * 6f)), Color.white, flare);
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
        for (int i = 0; i < 9; i++)
        {
            var shard = Art.Add(transform, "Mirror shard", ThroneArt.Splinter,
                                new Vector2(Middle - 6f + i * 1.5f, 4.5f + (i * 7 % 5) * 0.5f), -30);
            shard.transform.localRotation = Quaternion.Euler(0f, 0f, (i * 47 % 60) - 30);
        }

        boss = new GameObject("Dungeon Master").transform;
        boss.SetParent(transform, false);
        art = boss.gameObject.AddComponent<BossArt>();
        art.Size = BossSize;
        art.Init();
        shield = new GameObject("Guard").transform;
        shield.SetParent(transform, false);
        Art.Scaled(shield, "Glow", Fx.Dot, Vector2.zero, new Vector2(2f, 2.4f), Art.Fade(Shield, 0.28f),
                   Layer.Shield - 1);
        Art.Add(shield, "Iron", OrcParts.Guard, Vector2.zero, Layer.Shield);
        barrier = Art.Scaled(shield, "Barrier", HazardArt.Shield, new Vector2(0.35f, 0f), new Vector2(1.1f, 2.1f),
                             Shield, Layer.Shield + 1);

        warning = Shapes.Rectangle("Warning", transform, Vector2.zero, Vector2.one, Danger, Layer.Warning);
        warning.sprite = HazardArt.Band;
        strike = Shapes.Rectangle("Strike", transform, Vector2.zero, Vector2.one,
                                  new Color(1f, 0.74f, 0.66f, 1f), Layer.Effect);
        foot = Art.Scaled(transform, "Kick", HazardArt.Streak, Vector2.zero, new Vector2(2.6f, 1.2f),
                          Color.white, Layer.Effect - 1);
        warning.enabled = strike.enabled = foot.enabled = false;
    }

    static void Show(SpriteRenderer sprite, float x, float y, float width, float height)
    {
        sprite.transform.position = new Vector2(x, y);
        sprite.transform.localScale = new Vector3(width, height, 1f);
    }

    void Paint() => art.Paint(Time.time < flashUntil, Enraged && state != State.Beaten, state == State.Warn);

    // The whole arena stays on screen, whatever its shape
    void LateUpdate()
    {
        if (view == null) return;
        view.orthographicSize = Mathf.Max(GameConfig.CameraSize, (Right - Left + 1f) * 0.5f / view.aspect);
        Vector2 shake = Time.time < shakeUntil ? Random.insideUnitCircle * 0.24f : Vector2.zero;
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
            string way = attack == Attack.Shockwave ? "JUMP!" : attack == Attack.Blade ? "SLIDE!"
                         : attack == Attack.Chop ? "GET BACK!" : "MOVE!";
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
        GUI.color = new Color(0f, 0f, 0f, 0.85f);      // a shadow, to stand out from the hall
        GUI.Label(new Rect(2f, y + 2f, width, size + 12f), words, label);
        GUI.color = color;
        GUI.Label(new Rect(0f, y, width, size + 12f), words, label);
    }
}
