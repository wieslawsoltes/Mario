namespace Mario.Game;

/// <summary>
/// Game constants matching original Super Mario Bros.
/// </summary>
public static class GameConstants
{
    // Screen dimensions (NES resolution)
    public const int ScreenWidth = 256;
    public const int ScreenHeight = 240;
    public const int VisibleHeight = 224;

    // Tile dimensions
    public const int TileSize = 16;
    public const int TilesPerScreenWidth = ScreenWidth / TileSize;  // 16
    public const int TilesPerScreenHeight = ScreenHeight / TileSize; // 15

    // Physics (original NES values converted to pixels/second)
    public const float Gravity = 1500f;          // pixels/second^2
    public const float MaxFallSpeed = 480f;      // pixels/second
    
    // Mario movement
    public const float WalkAcceleration = 600f;
    public const float RunAcceleration = 800f;
    public const float WalkMaxSpeed = 90f;       // ~1.5 pixels/frame at 60fps
    public const float RunMaxSpeed = 150f;       // ~2.5 pixels/frame
    public const float SprintMaxSpeed = 180f;    // ~3.0 pixels/frame
    public const float Deceleration = 900f;
    public const float SkidDeceleration = 1200f;
    public const float AirDeceleration = 450f;
    
    // Jumping
    public const float JumpVelocity = -420f;     // ~-7 pixels/frame
    public const float JumpHoldGravity = 600f;   // Reduced gravity while holding jump
    public const float JumpReleaseGravity = 1800f; // Increased gravity when releasing
    public const float MinJumpVelocity = -200f;  // Minimum jump height
    
    // Swimming
    public const float SwimGravity = 200f;
    public const float SwimVelocity = -150f;
    public const float SwimMaxFallSpeed = 100f;
    
    // Enemy speeds
    public const float GoombaSpeed = 30f;
    public const float KoopaSpeed = 30f;
    public const float ShellSpeed = 240f;
    public const float PiranhaRiseSpeed = 60f;
    public const float HammerBrosJumpVelocity = -200f;
    public const float LakituSpeed = 60f;
    public const float SpinySpeed = 30f;
    public const float BulletBillSpeed = 120f;
    public const float CheepCheepSpeed = 60f;
    public const float BlooperSpeed = 90f;
    public const float BowserSpeed = 30f;
    public const float FireballSpeed = 180f;
    
    // Item speeds
    public const float MushroomSpeed = 60f;
    public const float StarSpeed = 120f;
    public const float StarBounceVelocity = -300f;
    public const float FireballPlayerSpeed = 300f;
    public const float FireballBounceVelocity = -200f;
    
    // Power-up durations
    public const float StarDuration = 10f;
    public const float InvincibilityAfterHitDuration = 2f;
    public const float GrowAnimationDuration = 1f;
    
    // Scoring
    public const int CoinPoints = 200;
    public const int EnemyStompPoints = 100;
    public const int KickChainPoints1 = 100;
    public const int KickChainPoints2 = 200;
    public const int KickChainPoints3 = 400;
    public const int KickChainPoints4 = 500;
    public const int KickChainPoints5 = 800;
    public const int KickChainPoints6 = 1000;
    public const int KickChainPoints7 = 2000;
    public const int KickChainPoints8 = 4000;
    public const int KickChainPoints9 = 5000;
    public const int KickChainPoints10 = 8000;
    public const int PowerUpPoints = 1000;
    public const int OneUpPoints = 0; // Just gives life
    public const int FlagpolePolePoints = 100;
    public const int FlagpoleMaxPoints = 5000;
    public const int BowserPoints = 5000;
    public const int TimeBonus = 50; // Per remaining second
    
    // Lives
    public const int StartingLives = 3;
    public const int CoinsForLife = 100;
    public const int MaxLives = 99;
    
    // Level
    public const int DefaultTimeLimit = 400;
    public const float TimeWarningThreshold = 100;
    
    // Camera
    public const float CameraDeadzone = 8f;
    public const float CameraLeftOffset = 80f; // Mario starts left of center
}

/// <summary>
/// Mario power state.
/// </summary>
public enum MarioPowerState
{
    Small,
    Super,
    Fire
}

/// <summary>
/// Mario action state.
/// </summary>
public enum MarioActionState
{
    Idle,
    Walking,
    Running,
    Jumping,
    Falling,
    Ducking,
    Climbing,
    Swimming,
    Sliding,
    Dead,
    Victory,
    EnteringPipe,
    ExitingPipe
}

/// <summary>
/// Direction facing.
/// </summary>
public enum FacingDirection
{
    Right = 1,
    Left = -1
}

/// <summary>
/// Level theme types.
/// </summary>
public enum LevelTheme
{
    Overworld,
    Underground,
    Underwater,
    Castle,
    Sky
}

/// <summary>
/// Block types.
/// </summary>
public enum BlockType
{
    Empty,
    Brick,
    Question,
    Hidden,
    Solid,
    Coin,
    Used
}

/// <summary>
/// Block contents.
/// </summary>
public enum BlockContents
{
    None,
    Coin,
    Mushroom,
    FireFlower,
    Star,
    OneUp,
    MultiCoin,
    Vine
}

/// <summary>
/// Enemy types.
/// </summary>
public enum EnemyType
{
    Goomba,
    KoopaGreen,
    KoopaRed,
    PiranhaPlant,
    HammerBros,
    Lakitu,
    Spiny,
    BuzzyBeetle,
    BulletBill,
    CheepCheepRed,
    CheepCheepGreen,
    Blooper,
    Bowser
}

/// <summary>
/// Koopa state.
/// </summary>
public enum KoopaState
{
    Walking,
    Shell,
    ShellMoving,
    Reviving
}
