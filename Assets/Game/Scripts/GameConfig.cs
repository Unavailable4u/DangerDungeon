// All tuning numbers live here. Change a value, press Play, feel the difference.
public static class GameConfig
{
    // Run
    public const float RunSpeed = 8f;
    public const float GroundAcceleration = 90f;
    public const float AirAcceleration = 60f;

    // Jump
    public const float GravityScale = 4.5f;
    public const float FallGravityMultiplier = 1.5f;
    public const float MaxFallSpeed = 22f;
    public const float JumpHeight = 3f;
    public const float JumpCutMultiplier = 0.5f;   // releasing jump early = shorter jump
    public const float CoyoteTime = 0.1f;          // can still jump just after leaving a ledge
    public const float JumpBufferTime = 0.12f;     // a slightly early press still counts

    // Dash: slide on the ground, blink in the air
    public const float DashCooldown = 0.45f;
    public const float SlideSpeed = 13f;
    public const float SlideDuration = 0.35f;
    public const float LongSlide = 1.4f;           // Iron Boots: the slide lasts this much longer
    public const float BlinkDistance = 4f;

    // Body size in world units
    public const float BodyWidth = 0.8f;
    public const float StandHeight = 1.6f;
    public const float SlideHeight = 0.8f;

    // Health and death
    public const int MaxHealth = 3;                // monster hits you can take; spikes and pits kill at once
    public const float InvulnerableTime = 0.8f;
    public const float KnockbackSpeed = 9f;
    public const float KnockbackTime = 0.18f;
    public const float RespawnDelay = 0.9f;
    public const float RespawnSkipAfter = 0.25f;   // press jump after this to respawn sooner

    // Attack
    public const float AttackCooldown = 0.3f;
    public const float AttackShowTime = 0.1f;
    public const float AttackReach = 1.2f;
    public const float AttackHeight = 1.2f;
    public const float ComboWindow = 0.65f;        // swing again this soon for the next cut of the combo

    // Monster
    public const int MonsterHealth = 2;
    public const float MonsterSpeed = 2f;
    public const float MonsterPushBack = 0.6f;
    public const float MonsterStunTime = 0.25f;
    public const float MonsterSightAhead = 8f;     // how far it sees the way it walks
    public const float MonsterSightBehind = 2.5f;  // and how close it hears you behind it
    public const float MonsterNoticeTime = 0.35f;  // pause after spotting you, before it charges
    public const float MonsterGiveUp = 12f;
    public const float MonsterLeash = 7f;          // how far past its post it will chase
    public const float GoblinChaseSpeed = 4.6f;
    public const float DemonChaseSpeed = 3.8f;
    public const float SkeletonChaseSpeed = 3.1f;
    public const float KnightChaseSpeed = 2.6f;

    // Ferry (moving platform)
    public const float FerrySpeed = 2.8f;
    public const float FerryPause = 0.7f;

    // Habits: act only after enough samples and a clear majority
    public const int HabitMinSamples = 3;
    public const float HabitShare = 0.5f;
    public const int HabitRecent = 3;              // gate 2 judges only this many latest choices

    // Armoured monster (answer to a fighting habit)
    public const int ArmouredHealth = 4;

    // Spiked armour (segment 3): hit it while the spikes are in
    public const int SpikedHealth = 3;
    public const float SpikesOutTime = 1.3f;
    public const float SpikesInTime = 1f;

    // Longer death screen when the dungeon has something to say
    public const float TauntTime = 2.4f;
    public const float TauntSkipAfter = 0.9f;

    // AI Dungeon Master. Paste your Worker's address between the quotes (see server/README.md).
    // Left empty, the game runs on its rules alone.
    public const string AiServerUrl = "https://dangerdungeon-dm.unavailablesayad.workers.dev";
    public const float AiTimeout = 8f;             // then the rules decide

    // Boss fight
    public const int BossHealth = 24;              // flying kick 2, leg sweep 1, rolling kick 3
    public const float BossSpeed = 2f;
    public const float BossRestTime = 1.4f;        // between attacks
    public const float BossDownTime = 2.2f;        // on the floor after a sweep
    public const float BossEnragedPace = 0.8f;     // below half health: shorter warnings and rests
    public const float BossIntroTime = 2.8f;
    public const float GuardFavourite = 0.7f;      // how often he guards your favourite spot
    public const float GuardTime = 3f;
    public const float StrikeTime = 0.15f;
    public const float ShockwaveSpeed = 11f;

    // Kicks
    public const float KickHoldTime = 0.16f;       // jump held this long is a rolling kick
    public const float KickRange = 7f;
    public const float FlyingKickTime = 0.18f;
    public const float RollingKickTime = 0.5f;

    // Every few deaths both sides get a power
    public const int DeathsPerTier = 3;
    public const int MaxTiers = 3;                 // after that he swaps, and you get no more
    public const float PowerPickDelay = 0.6f;      // so a mashed key does not choose for you
    public const float CurseWarnTime = 0.6f;
    public const float CurseCooldown = 2.5f;

    // Rank by deaths; anything above A is B
    public const int RankSDeaths = 2;
    public const int RankADeaths = 5;

    public const float FallResetY = -7f;
    public const float CameraSize = 6f;
}
