using GameEngine.Core;
using GameEngine.Core.ECS;
using GameEngine.Physics;
using GameEngine.Rendering;

namespace Mario.Game.Entities;

/// <summary>
/// Interactive block that can be hit from below.
/// </summary>
public class InteractiveBlock : Component
{
    private BoxCollider _collider = null!;
    private Animator? _animator;
    
    private BlockType _blockType;
    private BlockContents _contents;
    private int _coinCount = 1;
    private bool _isEmpty;
    private bool _isBouncing;
    private float _bounceTimer;
    private float _originalY;

    /// <summary>
    /// Type of block.
    /// </summary>
    public BlockType BlockType
    {
        get => _blockType;
        set => _blockType = value;
    }

    /// <summary>
    /// Contents of the block.
    /// </summary>
    public BlockContents Contents
    {
        get => _contents;
        set => _contents = value;
    }

    /// <summary>
    /// Number of coins (for multi-coin blocks).
    /// </summary>
    public int CoinCount
    {
        get => _coinCount;
        set => _coinCount = value;
    }

    /// <summary>
    /// Whether the block has been emptied.
    /// </summary>
    public bool IsEmpty => _isEmpty;

    /// <summary>
    /// Event raised when block is hit.
    /// </summary>
    public event Action<InteractiveBlock, MarioController>? OnHit;

    /// <summary>
    /// Event raised when contents are released.
    /// </summary>
    public event Action<InteractiveBlock, BlockContents>? OnContentsReleased;

    public override void OnAttach()
    {
        _collider = Entity.GetComponent<BoxCollider>() ?? Entity.AddComponent<BoxCollider>();
        _animator = Entity.GetComponent<Animator>();
        
        _collider.Size = new Vector2D(16, 16);
        _originalY = Transform.Position.Y;
    }

    public override void Update(GameTime gameTime)
    {
        if (_isBouncing)
        {
            _bounceTimer += gameTime.DeltaTime;
            
            // Bounce animation
            float bounceHeight = 4f;
            float bounceDuration = 0.15f;
            
            if (_bounceTimer < bounceDuration)
            {
                float t = _bounceTimer / bounceDuration;
                float offset = MathF.Sin(t * MathF.PI) * bounceHeight;
                Transform.Position = new Vector2D(Transform.Position.X, _originalY - offset);
            }
            else
            {
                Transform.Position = new Vector2D(Transform.Position.X, _originalY);
                _isBouncing = false;
            }
        }
    }

    /// <summary>
    /// Called when Mario hits the block from below.
    /// </summary>
    public void Hit(MarioController mario)
    {
        if (_isEmpty && _blockType != BlockType.Brick) return;

        OnHit?.Invoke(this, mario);

        switch (_blockType)
        {
            case BlockType.Question:
            case BlockType.Hidden:
                HitQuestionBlock(mario);
                break;
                
            case BlockType.Brick:
                HitBrickBlock(mario);
                break;
        }
    }

    private void HitQuestionBlock(MarioController mario)
    {
        if (_isEmpty) return;

        _isBouncing = true;
        _bounceTimer = 0;

        // Release contents
        ReleaseContents(mario);

        // Turn into empty block
        _isEmpty = true;
        _animator?.Play("empty");
    }

    private void HitBrickBlock(MarioController mario)
    {
        if (mario.PowerState == MarioPowerState.Small)
        {
            // Just bounce
            _isBouncing = true;
            _bounceTimer = 0;
            
            if (_contents != BlockContents.None && !_isEmpty)
            {
                ReleaseContents(mario);
            }
        }
        else
        {
            if (_contents != BlockContents.None && !_isEmpty)
            {
                // Release contents
                _isBouncing = true;
                _bounceTimer = 0;
                ReleaseContents(mario);
                _isEmpty = true;
                _animator?.Play("empty");
            }
            else
            {
                // Break the block
                BreakBlock();
            }
        }
    }

    private void ReleaseContents(MarioController mario)
    {
        BlockContents toRelease = _contents;
        
        // Mushroom vs Fire Flower depends on Mario's state
        if (_contents == BlockContents.Mushroom || _contents == BlockContents.FireFlower)
        {
            toRelease = mario.PowerState == MarioPowerState.Small 
                ? BlockContents.Mushroom 
                : BlockContents.FireFlower;
        }

        if (_contents == BlockContents.MultiCoin)
        {
            _coinCount--;
            if (_coinCount <= 0)
            {
                _isEmpty = true;
                _animator?.Play("empty");
            }
            toRelease = BlockContents.Coin;
        }
        else
        {
            _isEmpty = true;
        }

        OnContentsReleased?.Invoke(this, toRelease);
        
        // TODO: Spawn the actual item entity
    }

    private void BreakBlock()
    {
        // TODO: Spawn brick debris particles
        // TODO: Play break sound
        Entity.Destroy();
    }
}

/// <summary>
/// Collectible coin.
/// </summary>
public class Coin : Component
{
    private Animator? _animator;
    private bool _isCollected;
    private bool _isBlockCoin; // Coin that pops out of block
    private float _timer;
    private float _startY;

    /// <summary>
    /// Whether this coin came from a block.
    /// </summary>
    public bool IsBlockCoin
    {
        get => _isBlockCoin;
        set => _isBlockCoin = value;
    }

    /// <summary>
    /// Event raised when coin is collected.
    /// </summary>
    public event Action<Coin>? OnCollected;

    public override void OnAttach()
    {
        _animator = Entity.GetComponent<Animator>();
        _startY = Transform.Position.Y;
    }

    public override void Update(GameTime gameTime)
    {
        if (_isBlockCoin)
        {
            // Pop-up animation for block coins
            _timer += gameTime.DeltaTime;
            
            float popHeight = 48f;
            float popDuration = 0.3f;
            
            if (_timer < popDuration)
            {
                float t = _timer / popDuration;
                float offset = MathF.Sin(t * MathF.PI) * popHeight;
                Transform.Position = new Vector2D(Transform.Position.X, _startY - offset);
            }
            else
            {
                Entity.Destroy();
            }
        }
    }

    /// <summary>
    /// Collects the coin.
    /// </summary>
    public void Collect()
    {
        if (_isCollected) return;
        
        _isCollected = true;
        OnCollected?.Invoke(this);
        
        // TODO: Play coin sound
        // TODO: Add score
        
        Entity.Destroy();
    }
}

/// <summary>
/// Power-up item (mushroom, fire flower, star).
/// </summary>
public class PowerUp : Component
{
    private RigidBody _rigidBody = null!;
    private BoxCollider _collider = null!;
    private Animator? _animator;
    
    private BlockContents _type;
    private bool _isRising;
    private float _riseTimer;
    private float _startY;
    private bool _isCollected;

    /// <summary>
    /// Type of power-up.
    /// </summary>
    public BlockContents Type
    {
        get => _type;
        set => _type = value;
    }

    /// <summary>
    /// Event raised when power-up is collected.
    /// </summary>
    public event Action<PowerUp, MarioController>? OnCollected;

    public override void OnAttach()
    {
        _rigidBody = Entity.GetComponent<RigidBody>() ?? Entity.AddComponent<RigidBody>();
        _collider = Entity.GetComponent<BoxCollider>() ?? Entity.AddComponent<BoxCollider>();
        _animator = Entity.GetComponent<Animator>();

        _collider.Size = new Vector2D(16, 16);
        _collider.Layer = CollisionLayer.Item;
        _collider.IsTrigger = true;

        _startY = Transform.Position.Y;
        _isRising = true;
        _rigidBody.UseGravity = false;
    }

    public override void Update(GameTime gameTime)
    {
        if (_isCollected) return;

        float dt = gameTime.DeltaTime;

        if (_isRising)
        {
            // Rise out of block
            _riseTimer += dt;
            float riseHeight = 16f;
            float riseDuration = 0.5f;

            if (_riseTimer < riseDuration)
            {
                float t = _riseTimer / riseDuration;
                Transform.Position = new Vector2D(Transform.Position.X, _startY - t * riseHeight);
            }
            else
            {
                _isRising = false;
                _rigidBody.UseGravity = true;
                StartMovement();
            }
        }
        else
        {
            UpdateMovement(dt);
        }
    }

    private void StartMovement()
    {
        switch (_type)
        {
            case BlockContents.Mushroom:
            case BlockContents.OneUp:
                // Move right
                _rigidBody.SetVelocityX(GameConstants.MushroomSpeed);
                break;
                
            case BlockContents.Star:
                // Bounce erratically
                _rigidBody.SetVelocityX(GameConstants.StarSpeed);
                _rigidBody.SetVelocityY(GameConstants.StarBounceVelocity);
                _rigidBody.Bounciness = 1.0f;
                break;
                
            case BlockContents.FireFlower:
                // Stay in place
                _rigidBody.SetVelocityX(0);
                break;
        }
    }

    private void UpdateMovement(float dt)
    {
        // Mushrooms and stars bounce off walls
        if (_type == BlockContents.Mushroom || _type == BlockContents.OneUp || _type == BlockContents.Star)
        {
            if (_rigidBody.IsTouchingWallLeft || _rigidBody.IsTouchingWallRight)
            {
                _rigidBody.SetVelocityX(-_rigidBody.Velocity.X);
            }
        }

        // Star bounces when hitting ground
        if (_type == BlockContents.Star && _rigidBody.IsGrounded)
        {
            _rigidBody.SetVelocityY(GameConstants.StarBounceVelocity);
        }
    }

    /// <summary>
    /// Collects the power-up.
    /// </summary>
    public void Collect(MarioController mario)
    {
        if (_isCollected) return;
        
        _isCollected = true;
        OnCollected?.Invoke(this, mario);
        
        // Apply effect
        mario.CollectPowerUp(_type);
        
        // TODO: Play power-up sound
        // TODO: Add score
        
        Entity.Destroy();
    }
}

/// <summary>
/// Fireball projectile shot by Fire Mario.
/// </summary>
public class Fireball : Component
{
    private RigidBody _rigidBody = null!;
    private BoxCollider _collider = null!;
    private int _bounceCount;
    private const int MaxBounces = 4;

    public override void OnAttach()
    {
        _rigidBody = Entity.GetComponent<RigidBody>() ?? Entity.AddComponent<RigidBody>();
        _collider = Entity.GetComponent<BoxCollider>() ?? Entity.AddComponent<BoxCollider>();

        _collider.Size = new Vector2D(8, 8);
        _collider.Layer = CollisionLayer.PlayerProjectile;
        
        _rigidBody.UseGravity = true;
        _rigidBody.Bounciness = 0;
    }

    /// <summary>
    /// Launches the fireball.
    /// </summary>
    public void Launch(FacingDirection direction)
    {
        float speed = GameConstants.FireballPlayerSpeed * (int)direction;
        _rigidBody.SetVelocityX(speed);
        _rigidBody.SetVelocityY(0);
    }

    public override void Update(GameTime gameTime)
    {
        // Bounce off ground
        if (_rigidBody.IsGrounded)
        {
            _rigidBody.SetVelocityY(GameConstants.FireballBounceVelocity);
            _bounceCount++;
            
            if (_bounceCount >= MaxBounces)
            {
                Explode();
            }
        }

        // Explode on wall hit
        if (_rigidBody.IsTouchingWallLeft || _rigidBody.IsTouchingWallRight)
        {
            Explode();
        }
    }

    /// <summary>
    /// Called when fireball hits an enemy.
    /// </summary>
    public void OnHitEnemy(Enemy enemy)
    {
        enemy.OnFireballHit();
        Explode();
    }

    private void Explode()
    {
        // TODO: Spawn explosion particle
        // TODO: Play explosion sound
        Entity.Destroy();
    }
}

/// <summary>
/// Flagpole at the end of levels.
/// </summary>
public class Flagpole : Component
{
    private float _flagY;
    private float _flagTargetY;
    private bool _isDescending;

    /// <summary>
    /// Height of the pole (for score calculation).
    /// </summary>
    public float Height { get; set; } = 160f;

    /// <summary>
    /// Called when Mario grabs the flagpole.
    /// </summary>
    public void Grab(MarioController mario, float grabHeight)
    {
        _isDescending = true;
        _flagY = 0;
        _flagTargetY = Height - grabHeight;

        mario.Victory();
        
        // Calculate score based on grab height
        int score = CalculateScore(grabHeight);
        // TODO: Award score
    }

    public override void Update(GameTime gameTime)
    {
        if (_isDescending)
        {
            _flagY += 120f * gameTime.DeltaTime;
            if (_flagY >= _flagTargetY)
            {
                _flagY = _flagTargetY;
                _isDescending = false;
                // TODO: Trigger level complete sequence
            }
        }
    }

    private int CalculateScore(float grabHeight)
    {
        float ratio = grabHeight / Height;
        
        if (ratio > 0.95f) return 5000;
        if (ratio > 0.75f) return 2000;
        if (ratio > 0.5f) return 800;
        if (ratio > 0.25f) return 400;
        return 100;
    }
}

/// <summary>
/// Pipe that can be entered.
/// </summary>
public class WarpPipe : Component
{
    private BoxCollider _collider = null!;
    
    /// <summary>
    /// Direction to enter the pipe.
    /// </summary>
    public Vector2D EnterDirection { get; set; } = Vector2D.Down;

    /// <summary>
    /// Target level or area.
    /// </summary>
    public string? TargetLevel { get; set; }

    /// <summary>
    /// Target position in the destination.
    /// </summary>
    public Vector2D TargetPosition { get; set; }

    /// <summary>
    /// Whether Mario is on top of this pipe.
    /// </summary>
    public bool IsMarioOnTop { get; private set; }

    public override void OnAttach()
    {
        _collider = Entity.GetComponent<BoxCollider>() ?? Entity.AddComponent<BoxCollider>();
        _collider.IsTrigger = true;
    }

    /// <summary>
    /// Attempts to enter the pipe.
    /// </summary>
    public bool TryEnter(MarioController mario, Vector2D inputDirection)
    {
        // Check if input matches enter direction
        if (Vector2D.Dot(inputDirection.Normalized(), EnterDirection.Normalized()) < 0.7f)
        {
            return false;
        }

        mario.EnterPipe(EnterDirection);
        // TODO: Trigger warp/level transition
        return true;
    }
}

/// <summary>
/// Moving platform that carries Mario.
/// </summary>
public class MovingPlatform : Component
{
    private RigidBody _rigidBody = null!;
    private BoxCollider _collider = null!;
    
    private Vector2D _startPosition;
    private Vector2D _endPosition;
    private float _progress;
    private bool _movingForward = true;
    private PlatformMovementType _movementType;
    private float _speed;
    private float _pauseTimer;
    private bool _isPaused;

    /// <summary>
    /// Starting position of the platform.
    /// </summary>
    public Vector2D StartPosition
    {
        get => _startPosition;
        set => _startPosition = value;
    }

    /// <summary>
    /// Ending position of the platform.
    /// </summary>
    public Vector2D EndPosition
    {
        get => _endPosition;
        set => _endPosition = value;
    }

    /// <summary>
    /// Movement type (back-and-forth, loop, one-way, fall).
    /// </summary>
    public PlatformMovementType MovementType
    {
        get => _movementType;
        set => _movementType = value;
    }

    /// <summary>
    /// Speed of the platform.
    /// </summary>
    public float Speed
    {
        get => _speed;
        set => _speed = value;
    }

    /// <summary>
    /// Time to pause at endpoints (for back-and-forth).
    /// </summary>
    public float PauseTime { get; set; } = 0.5f;

    /// <summary>
    /// Event raised when the platform reaches an endpoint.
    /// </summary>
    public event Action<MovingPlatform>? OnEndpointReached;

    public override void OnAttach()
    {
        _rigidBody = Entity.GetComponent<RigidBody>() ?? Entity.AddComponent<RigidBody>();
        _collider = Entity.GetComponent<BoxCollider>() ?? Entity.AddComponent<BoxCollider>();

        _collider.Size = new Vector2D(48, 8);
        _collider.Layer = CollisionLayer.Ground;
        
        _rigidBody.UseGravity = false;
        _rigidBody.IsKinematic = true;
        
        _startPosition = Transform.Position;
        _speed = 50f;
    }

    public override void Update(GameTime gameTime)
    {
        if (_isPaused)
        {
            _pauseTimer -= gameTime.DeltaTime;
            if (_pauseTimer <= 0)
            {
                _isPaused = false;
            }
            return;
        }

        float dt = gameTime.DeltaTime;
        Vector2D previousPosition = Transform.Position;

        switch (_movementType)
        {
            case PlatformMovementType.BackAndForth:
                UpdateBackAndForth(dt);
                break;
            case PlatformMovementType.Loop:
                UpdateLoop(dt);
                break;
            case PlatformMovementType.OneWay:
                UpdateOneWay(dt);
                break;
            case PlatformMovementType.FallOnTouch:
                // Handled by touch detection
                break;
            case PlatformMovementType.BalanceScale:
                // Handled by paired platforms
                break;
        }

        // Calculate velocity for rider movement
        Vector2D velocity = (Transform.Position - previousPosition) / dt;
        _rigidBody.Velocity = velocity;
    }

    private void UpdateBackAndForth(float dt)
    {
        float distance = Vector2D.Distance(_startPosition, _endPosition);
        float progressDelta = (_speed / distance) * dt;

        if (_movingForward)
        {
            _progress += progressDelta;
            if (_progress >= 1f)
            {
                _progress = 1f;
                _movingForward = false;
                PauseAtEndpoint();
            }
        }
        else
        {
            _progress -= progressDelta;
            if (_progress <= 0f)
            {
                _progress = 0f;
                _movingForward = true;
                PauseAtEndpoint();
            }
        }

        Transform.Position = Vector2D.Lerp(_startPosition, _endPosition, _progress);
    }

    private void UpdateLoop(float dt)
    {
        float distance = Vector2D.Distance(_startPosition, _endPosition);
        float progressDelta = (_speed / distance) * dt;

        _progress += progressDelta;
        if (_progress >= 1f)
        {
            _progress = 0f;
            Transform.Position = _startPosition;
            OnEndpointReached?.Invoke(this);
        }
        else
        {
            Transform.Position = Vector2D.Lerp(_startPosition, _endPosition, _progress);
        }
    }

    private void UpdateOneWay(float dt)
    {
        if (_progress >= 1f) return;

        float distance = Vector2D.Distance(_startPosition, _endPosition);
        float progressDelta = (_speed / distance) * dt;

        _progress += progressDelta;
        if (_progress >= 1f)
        {
            _progress = 1f;
            OnEndpointReached?.Invoke(this);
        }

        Transform.Position = Vector2D.Lerp(_startPosition, _endPosition, _progress);
    }

    private void PauseAtEndpoint()
    {
        if (PauseTime > 0)
        {
            _isPaused = true;
            _pauseTimer = PauseTime;
        }
        OnEndpointReached?.Invoke(this);
    }

    /// <summary>
    /// Makes the platform start falling (for FallOnTouch type).
    /// </summary>
    public void StartFalling()
    {
        if (_movementType == PlatformMovementType.FallOnTouch)
        {
            _rigidBody.IsKinematic = false;
            _rigidBody.UseGravity = true;
        }
    }

    /// <summary>
    /// Resets the platform to its start position.
    /// </summary>
    public void Reset()
    {
        _progress = 0f;
        _movingForward = true;
        _isPaused = false;
        Transform.Position = _startPosition;
        _rigidBody.IsKinematic = true;
        _rigidBody.UseGravity = false;
        _rigidBody.Velocity = Vector2D.Zero;
    }
}

/// <summary>
/// Balance scale platform - two platforms connected that move in opposite directions.
/// </summary>
public class BalanceScale : Component
{
    private MovingPlatform _leftPlatform = null!;
    private MovingPlatform _rightPlatform = null!;
    private Entity? _leftEntity;
    private Entity? _rightEntity;
    
    private float _leftWeight;
    private float _rightWeight;
    private float _balance; // -1 to 1, 0 is balanced
    private float _maxDrop = 64f;

    /// <summary>
    /// Reference to the left platform entity.
    /// </summary>
    public Entity? LeftPlatform
    {
        get => _leftEntity;
        set
        {
            _leftEntity = value;
            if (value != null)
            {
                _leftPlatform = value.GetComponent<MovingPlatform>()!;
            }
        }
    }

    /// <summary>
    /// Reference to the right platform entity.
    /// </summary>
    public Entity? RightPlatform
    {
        get => _rightEntity;
        set
        {
            _rightEntity = value;
            if (value != null)
            {
                _rightPlatform = value.GetComponent<MovingPlatform>()!;
            }
        }
    }

    public override void Update(GameTime gameTime)
    {
        if (_leftEntity == null || _rightEntity == null) return;

        // Detect weight on each platform (entities standing on them)
        _leftWeight = GetWeightOn(_leftPlatform);
        _rightWeight = GetWeightOn(_rightPlatform);

        // Calculate new balance
        float weightDiff = _rightWeight - _leftWeight;
        float targetBalance = MathF.Max(-1f, MathF.Min(1f, weightDiff * 0.1f));
        
        // Smoothly adjust balance
        float t = 5f * gameTime.DeltaTime;
        _balance = _balance + (targetBalance - _balance) * t;

        // Update platform positions
        float leftOffset = _balance * _maxDrop;
        float rightOffset = -_balance * _maxDrop;

        var leftStart = _leftPlatform.StartPosition;
        var rightStart = _rightPlatform.StartPosition;

        _leftEntity.Transform.Position = leftStart + new Vector2D(0, leftOffset);
        _rightEntity.Transform.Position = rightStart + new Vector2D(0, rightOffset);
    }

    private float GetWeightOn(MovingPlatform platform)
    {
        // TODO: Check for entities standing on the platform
        return 0f;
    }
}

/// <summary>
/// Vine that Mario can climb.
/// </summary>
public class Vine : Component
{
    private BoxCollider _collider = null!;
    
    private float _growthProgress;
    private float _targetHeight;
    private float _currentHeight;
    private bool _isGrowing;
    private bool _fullyGrown;

    /// <summary>
    /// Target height when fully grown.
    /// </summary>
    public float TargetHeight
    {
        get => _targetHeight;
        set => _targetHeight = value;
    }

    /// <summary>
    /// Growth speed in pixels per second.
    /// </summary>
    public float GrowthSpeed { get; set; } = 60f;

    /// <summary>
    /// Whether the vine is fully grown.
    /// </summary>
    public bool IsFullyGrown => _fullyGrown;

    /// <summary>
    /// Event raised when vine finishes growing.
    /// </summary>
    public event Action<Vine>? OnGrowthComplete;

    public override void OnAttach()
    {
        _collider = Entity.GetComponent<BoxCollider>() ?? Entity.AddComponent<BoxCollider>();
        
        _collider.Size = new Vector2D(8, 0);
        _collider.Layer = CollisionLayer.Climbable;
        _collider.IsTrigger = true;
        
        _targetHeight = 160f; // Default height
    }

    /// <summary>
    /// Starts the vine growing animation.
    /// </summary>
    public void StartGrowing()
    {
        _isGrowing = true;
        _growthProgress = 0f;
        _currentHeight = 0f;
    }

    public override void Update(GameTime gameTime)
    {
        if (_isGrowing && !_fullyGrown)
        {
            _currentHeight += GrowthSpeed * gameTime.DeltaTime;
            
            if (_currentHeight >= _targetHeight)
            {
                _currentHeight = _targetHeight;
                _fullyGrown = true;
                _isGrowing = false;
                OnGrowthComplete?.Invoke(this);
            }

            // Update collider to match growth
            _collider.Size = new Vector2D(8, _currentHeight);
            _collider.Offset = new Vector2D(0, -_currentHeight / 2);
        }
    }

    /// <summary>
    /// Attaches Mario to the vine for climbing.
    /// </summary>
    public void AttachMario(MarioController mario)
    {
        mario.GrabVine(this);
    }

    /// <summary>
    /// Gets the climb boundaries (top and bottom Y positions).
    /// </summary>
    public (float top, float bottom) GetClimbBounds()
    {
        float baseY = Transform.Position.Y;
        return (baseY - _currentHeight, baseY);
    }
}

/// <summary>
/// Springboard that launches Mario upward.
/// </summary>
public class Spring : Component
{
    private RigidBody _rigidBody = null!;
    private BoxCollider _collider = null!;
    private Animator? _animator;
    
    private bool _isCompressed;
    private float _compressionTimer;
    private bool _hasLaunched;

    /// <summary>
    /// Jump velocity when Mario bounces on the spring.
    /// </summary>
    public float LaunchVelocity { get; set; } = -450f;

    /// <summary>
    /// Jump velocity when Mario holds jump button.
    /// </summary>
    public float SuperLaunchVelocity { get; set; } = -550f;

    /// <summary>
    /// Event raised when spring launches Mario.
    /// </summary>
    public event Action<Spring, MarioController>? OnLaunch;

    public override void OnAttach()
    {
        _rigidBody = Entity.GetComponent<RigidBody>() ?? Entity.AddComponent<RigidBody>();
        _collider = Entity.GetComponent<BoxCollider>() ?? Entity.AddComponent<BoxCollider>();
        _animator = Entity.GetComponent<Animator>();

        _collider.Size = new Vector2D(16, 16);
        _collider.Layer = CollisionLayer.Ground;
        
        _rigidBody.UseGravity = false;
        _rigidBody.IsKinematic = true;
    }

    public override void Update(GameTime gameTime)
    {
        if (_isCompressed)
        {
            _compressionTimer += gameTime.DeltaTime;
            
            // Spring compression animation
            if (_compressionTimer >= 0.1f && !_hasLaunched)
            {
                _animator?.Play("compressed");
            }
            
            if (_compressionTimer >= 0.2f)
            {
                // Release spring
                _animator?.Play("release");
                _isCompressed = false;
                _hasLaunched = false;
                _compressionTimer = 0;
            }
        }
        else
        {
            _animator?.Play("idle");
        }
    }

    /// <summary>
    /// Called when Mario lands on the spring.
    /// </summary>
    public void OnMarioLand(MarioController mario, bool holdingJump)
    {
        _isCompressed = true;
        _hasLaunched = true;
        _compressionTimer = 0;
        
        _animator?.Play("compress");

        // Launch Mario with appropriate velocity
        float velocity = holdingJump ? SuperLaunchVelocity : LaunchVelocity;
        mario.LaunchFromSpring(velocity);
        
        OnLaunch?.Invoke(this, mario);
    }
}

/// <summary>
/// Trampoline note block that bounces Mario.
/// </summary>
public class NoteBlock : Component
{
    private BoxCollider _collider = null!;
    private Animator? _animator;
    
    private bool _isBouncing;
    private float _bounceTimer;
    private float _originalY;

    /// <summary>
    /// Bounce velocity when Mario lands on the block.
    /// </summary>
    public float BounceVelocity { get; set; } = -300f;

    /// <summary>
    /// Contents to release (can contain power-ups like regular blocks).
    /// </summary>
    public BlockContents Contents { get; set; } = BlockContents.None;

    /// <summary>
    /// Whether the contents have been released.
    /// </summary>
    public bool IsEmpty { get; private set; }

    public override void OnAttach()
    {
        _collider = Entity.GetComponent<BoxCollider>() ?? Entity.AddComponent<BoxCollider>();
        _animator = Entity.GetComponent<Animator>();

        _collider.Size = new Vector2D(16, 16);
        _collider.Layer = CollisionLayer.Ground;
        
        _originalY = Transform.Position.Y;
    }

    public override void Update(GameTime gameTime)
    {
        if (_isBouncing)
        {
            _bounceTimer += gameTime.DeltaTime;
            
            // Bounce animation
            float bounceHeight = 4f;
            float bounceDuration = 0.15f;
            
            if (_bounceTimer < bounceDuration)
            {
                float t = _bounceTimer / bounceDuration;
                float offset = MathF.Sin(t * MathF.PI) * bounceHeight;
                Transform.Position = new Vector2D(Transform.Position.X, _originalY - offset);
            }
            else
            {
                Transform.Position = new Vector2D(Transform.Position.X, _originalY);
                _isBouncing = false;
            }
        }
    }

    /// <summary>
    /// Called when Mario lands on the note block.
    /// </summary>
    public void OnMarioLand(MarioController mario, bool holdingJump)
    {
        _isBouncing = true;
        _bounceTimer = 0;
        
        // Bounce Mario
        float velocity = holdingJump ? BounceVelocity * 1.5f : BounceVelocity;
        mario.BounceFromBlock(velocity);

        // Release contents if any
        if (Contents != BlockContents.None && !IsEmpty)
        {
            ReleaseContents();
        }
    }

    private void ReleaseContents()
    {
        IsEmpty = true;
        // TODO: Spawn power-up entity
    }
}

/// <summary>
/// Axe that destroys the bridge when touched (end of castle levels).
/// </summary>
public class Axe : Component
{
    private BoxCollider _collider = null!;
    private bool _isActivated;

    /// <summary>
    /// Reference to the bridge entity to destroy.
    /// </summary>
    public Entity? Bridge { get; set; }

    /// <summary>
    /// Reference to Bowser entity to defeat.
    /// </summary>
    public Entity? Bowser { get; set; }

    /// <summary>
    /// Event raised when axe is triggered.
    /// </summary>
    public event Action<Axe>? AxeActivated;

    public override void OnAttach()
    {
        _collider = Entity.GetComponent<BoxCollider>() ?? Entity.AddComponent<BoxCollider>();

        _collider.Size = new Vector2D(16, 16);
        _collider.IsTrigger = true;
    }

    /// <summary>
    /// Called when Mario touches the axe.
    /// </summary>
    public void Activate(MarioController mario)
    {
        if (_isActivated) return;
        
        _isActivated = true;
        AxeActivated?.Invoke(this);

        // Destroy the bridge
        if (Bridge != null)
        {
            StartBridgeCollapse();
        }

        // Defeat Bowser
        if (Bowser != null)
        {
            var bowserComponent = Bowser.GetComponent<Mario.Game.Entities.Bowser>();
            bowserComponent?.OnBridgeCollapse();
        }

        mario.Victory();
    }

    private void StartBridgeCollapse()
    {
        // TODO: Animate bridge blocks falling one by one
        Bridge?.Destroy();
    }
}

/// <summary>
/// Movement type for moving platforms.
/// </summary>
public enum PlatformMovementType
{
    /// <summary>
    /// Moves back and forth between start and end positions.
    /// </summary>
    BackAndForth,
    
    /// <summary>
    /// Moves in a continuous loop, teleporting back to start.
    /// </summary>
    Loop,
    
    /// <summary>
    /// Moves one way and stops.
    /// </summary>
    OneWay,
    
    /// <summary>
    /// Falls when Mario stands on it.
    /// </summary>
    FallOnTouch,
    
    /// <summary>
    /// Part of a balance scale system.
    /// </summary>
    BalanceScale
}
