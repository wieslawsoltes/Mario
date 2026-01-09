using GameEngine.Core;
using GameEngine.Core.ECS;
using GameEngine.Physics;
using GameEngine.Rendering;

namespace Mario.Game.Entities;

/// <summary>
/// Base class for all enemies.
/// </summary>
public abstract class Enemy : Component
{
    protected RigidBody RigidBody = null!;
    protected BoxCollider Collider = null!;
    protected Animator? Animator;
    
    protected FacingDirection Facing = FacingDirection.Left;
    protected bool IsActive = true;
    protected bool IsDead;
    protected float DeathTimer;

    /// <summary>
    /// Points awarded when this enemy is defeated.
    /// </summary>
    public int Points { get; protected set; } = GameConstants.EnemyStompPoints;

    /// <summary>
    /// Whether this enemy can be stomped.
    /// </summary>
    public virtual bool CanBeStopped => true;

    /// <summary>
    /// Whether this enemy can be killed by fireballs.
    /// </summary>
    public virtual bool CanBeFireballed => true;

    /// <summary>
    /// Whether this enemy is active.
    /// </summary>
    public bool Active => IsActive && !IsDead;

    public override void OnAttach()
    {
        RigidBody = Entity.GetComponent<RigidBody>() ?? Entity.AddComponent<RigidBody>();
        Collider = Entity.GetComponent<BoxCollider>() ?? Entity.AddComponent<BoxCollider>();
        Animator = Entity.GetComponent<Animator>();

        Collider.Layer = CollisionLayer.Enemy;
        Initialize();
    }

    /// <summary>
    /// Called to initialize enemy-specific properties.
    /// </summary>
    protected abstract void Initialize();

    /// <summary>
    /// Called when the enemy is stomped by Mario.
    /// </summary>
    public virtual void OnStomp(MarioController mario)
    {
        if (!CanBeStopped) return;
        
        Die();
        mario.BounceOffEnemy();
    }

    /// <summary>
    /// Called when the enemy is hit by a fireball.
    /// </summary>
    public virtual void OnFireballHit()
    {
        if (!CanBeFireballed) return;
        
        Die();
    }

    /// <summary>
    /// Called when the enemy is hit by a shell.
    /// </summary>
    public virtual void OnShellHit()
    {
        Die();
    }

    /// <summary>
    /// Called when the enemy is hit by star-powered Mario.
    /// </summary>
    public virtual void OnStarHit()
    {
        Die();
    }

    /// <summary>
    /// Kills the enemy.
    /// </summary>
    protected virtual void Die()
    {
        IsDead = true;
        DeathTimer = 0;
        
        // Flip sprite and fall
        if (Animator != null)
        {
            Animator.FlipY = true;
        }
        
        RigidBody.SetVelocityY(-200);
        Collider.IsEnabled = false;
    }

    /// <summary>
    /// Reverses the enemy's direction.
    /// </summary>
    protected void ReverseDirection()
    {
        Facing = Facing == FacingDirection.Left ? FacingDirection.Right : FacingDirection.Left;
        RigidBody.SetVelocityX(-RigidBody.Velocity.X);
    }
}

/// <summary>
/// Goomba enemy.
/// </summary>
public class Goomba : Enemy
{
    protected override void Initialize()
    {
        Collider.Size = new Vector2D(16, 16);
        RigidBody.UseGravity = true;
        Points = 100;
    }

    public override void Update(GameTime gameTime)
    {
        if (IsDead)
        {
            DeathTimer += gameTime.DeltaTime;
            if (DeathTimer > 2f)
            {
                Entity.Destroy();
            }
            return;
        }

        if (!IsActive) return;

        // Move in current direction
        float speed = GameConstants.GoombaSpeed * (int)Facing;
        RigidBody.SetVelocityX(speed);

        // Update animation
        Animator?.Play("walk");
        if (Animator != null)
        {
            Animator.FlipX = Facing == FacingDirection.Right;
        }
    }

    public override void OnStomp(MarioController mario)
    {
        // Goomba gets squished
        IsDead = true;
        Animator?.Play("squish");
        Collider.IsEnabled = false;
        RigidBody.SetVelocityX(0);
        RigidBody.UseGravity = false;
        
        mario.BounceOffEnemy();
    }
}

/// <summary>
/// Koopa Troopa enemy.
/// </summary>
public class KoopaTroopa : Enemy
{
    private KoopaState _state = KoopaState.Walking;
    private float _reviveTimer;
    private bool _isRed;

    public bool IsRed
    {
        get => _isRed;
        set => _isRed = value;
    }

    public KoopaState State => _state;

    protected override void Initialize()
    {
        Collider.Size = new Vector2D(16, 24);
        Collider.Offset = new Vector2D(0, -4);
        RigidBody.UseGravity = true;
        Points = 100;
    }

    public override void Update(GameTime gameTime)
    {
        if (IsDead)
        {
            DeathTimer += gameTime.DeltaTime;
            if (DeathTimer > 2f)
            {
                Entity.Destroy();
            }
            return;
        }

        if (!IsActive) return;

        float dt = gameTime.DeltaTime;

        switch (_state)
        {
            case KoopaState.Walking:
                UpdateWalking(dt);
                break;
            case KoopaState.Shell:
                UpdateShellIdle(dt);
                break;
            case KoopaState.ShellMoving:
                UpdateShellMoving(dt);
                break;
            case KoopaState.Reviving:
                UpdateReviving(dt);
                break;
        }
    }

    private void UpdateWalking(float dt)
    {
        float speed = GameConstants.KoopaSpeed * (int)Facing;
        RigidBody.SetVelocityX(speed);

        // Red Koopas turn at edges
        if (_isRed && RigidBody.IsGrounded)
        {
            // TODO: Check for ledge and turn around
        }

        Animator?.Play("walk");
        if (Animator != null)
        {
            Animator.FlipX = Facing == FacingDirection.Right;
        }
    }

    private void UpdateShellIdle(float dt)
    {
        _reviveTimer += dt;
        
        if (_reviveTimer > 5f)
        {
            _state = KoopaState.Reviving;
            _reviveTimer = 0;
            Animator?.Play("revive");
        }
    }

    private void UpdateShellMoving(float dt)
    {
        float speed = GameConstants.ShellSpeed * (int)Facing;
        RigidBody.SetVelocityX(speed);
        
        Animator?.Play("shell");
    }

    private void UpdateReviving(float dt)
    {
        _reviveTimer += dt;
        
        if (_reviveTimer > 2f)
        {
            _state = KoopaState.Walking;
            Collider.Size = new Vector2D(16, 24);
            Collider.Offset = new Vector2D(0, -4);
        }
    }

    public override void OnStomp(MarioController mario)
    {
        switch (_state)
        {
            case KoopaState.Walking:
                // Go into shell
                _state = KoopaState.Shell;
                _reviveTimer = 0;
                Collider.Size = new Vector2D(16, 16);
                Collider.Offset = Vector2D.Zero;
                RigidBody.SetVelocityX(0);
                Animator?.Play("shell");
                break;
                
            case KoopaState.Shell:
                // Kick shell
                _state = KoopaState.ShellMoving;
                Facing = mario.Facing;
                break;
                
            case KoopaState.ShellMoving:
                // Stop shell
                _state = KoopaState.Shell;
                _reviveTimer = 0;
                RigidBody.SetVelocityX(0);
                break;
        }
        
        mario.BounceOffEnemy();
    }

    /// <summary>
    /// Kicks the shell in a direction.
    /// </summary>
    public void Kick(FacingDirection direction)
    {
        if (_state == KoopaState.Shell)
        {
            _state = KoopaState.ShellMoving;
            Facing = direction;
        }
    }
}

/// <summary>
/// Piranha Plant enemy.
/// </summary>
public class PiranhaPlant : Enemy
{
    private float _timer;
    private float _startY;
    private bool _isRising;
    private bool _isWaiting;
    private const float HideTime = 1.5f;
    private const float ShowTime = 2f;
    private const float Height = 24f;

    public override bool CanBeStopped => false;

    protected override void Initialize()
    {
        Collider.Size = new Vector2D(16, 24);
        RigidBody.UseGravity = false;
        RigidBody.IsKinematic = true;
        Points = 200;
        
        _startY = Transform.Position.Y;
    }

    public override void Update(GameTime gameTime)
    {
        if (IsDead) return;

        float dt = gameTime.DeltaTime;
        _timer += dt;

        if (_isWaiting)
        {
            if (_timer >= HideTime)
            {
                // TODO: Check if Mario is near pipe - don't rise if so
                _isRising = true;
                _isWaiting = false;
                _timer = 0;
            }
        }
        else if (_isRising)
        {
            float progress = _timer / 0.5f;
            if (progress >= 1)
            {
                progress = 1;
                _isRising = false;
                _timer = 0;
            }
            Transform.Position = new Vector2D(Transform.Position.X, _startY - Height * progress);
        }
        else
        {
            if (_timer >= ShowTime)
            {
                // Go back down
                float progress = (_timer - ShowTime) / 0.5f;
                if (progress >= 1)
                {
                    progress = 1;
                    _isWaiting = true;
                    _timer = 0;
                }
                Transform.Position = new Vector2D(Transform.Position.X, _startY - Height * (1 - progress));
            }
        }
    }
}

/// <summary>
/// Bullet Bill enemy.
/// </summary>
public class BulletBill : Enemy
{
    public override bool CanBeStopped => true;

    protected override void Initialize()
    {
        Collider.Size = new Vector2D(16, 14);
        RigidBody.UseGravity = false;
        RigidBody.IsKinematic = true;
        Points = 200;
    }

    public override void Update(GameTime gameTime)
    {
        if (IsDead)
        {
            // Fall when dead
            RigidBody.IsKinematic = false;
            RigidBody.UseGravity = true;
            DeathTimer += gameTime.DeltaTime;
            if (DeathTimer > 2f)
            {
                Entity.Destroy();
            }
            return;
        }

        // Move in facing direction
        float speed = GameConstants.BulletBillSpeed * (int)Facing;
        Transform.Position += new Vector2D(speed * gameTime.DeltaTime, 0);

        if (Animator != null)
        {
            Animator.FlipX = Facing == FacingDirection.Right;
        }

        // Destroy if off screen
        // TODO: Check if off camera bounds
    }
}

/// <summary>
/// Cheep Cheep fish enemy.
/// </summary>
public class CheepCheep : Enemy
{
    private bool _isJumping;

    /// <summary>
    /// Whether this is a jumping variant that leaps out of water.
    /// </summary>
    public bool IsJumpingVariant { get; set; }

    public override bool CanBeStopped => true;

    protected override void Initialize()
    {
        Collider.Size = new Vector2D(16, 16);
        RigidBody.UseGravity = false;
        Points = 200;
    }

    public override void Update(GameTime gameTime)
    {
        if (IsDead)
        {
            RigidBody.UseGravity = true;
            DeathTimer += gameTime.DeltaTime;
            if (DeathTimer > 2f)
            {
                Entity.Destroy();
            }
            return;
        }

        float dt = gameTime.DeltaTime;

        if (_isJumping)
        {
            // Arc motion for jumping Cheep Cheeps
            RigidBody.UseGravity = true;
        }
        else
        {
            // Swimming pattern
            float speed = GameConstants.CheepCheepSpeed * (int)Facing;
            RigidBody.SetVelocityX(speed);
        }

        if (Animator != null)
        {
            Animator.FlipX = Facing == FacingDirection.Right;
        }
    }

    /// <summary>
    /// Makes the fish jump out of water.
    /// </summary>
    public void Jump(Vector2D velocity)
    {
        _isJumping = true;
        RigidBody.Velocity = velocity;
        RigidBody.UseGravity = true;
    }
}

/// <summary>
/// Blooper (squid) enemy.
/// </summary>
public class Blooper : Enemy
{
    private float _moveTimer;
    private bool _isMoving;
    private Vector2D _targetPosition;

    public override bool CanBeStopped => false; // Can only be killed with fireball/star

    protected override void Initialize()
    {
        Collider.Size = new Vector2D(16, 24);
        RigidBody.UseGravity = false;
        RigidBody.IsKinematic = true;
        Points = 200;
    }

    public override void Update(GameTime gameTime)
    {
        if (IsDead)
        {
            RigidBody.IsKinematic = false;
            RigidBody.UseGravity = true;
            DeathTimer += gameTime.DeltaTime;
            if (DeathTimer > 2f)
            {
                Entity.Destroy();
            }
            return;
        }

        float dt = gameTime.DeltaTime;
        _moveTimer += dt;

        // Blooper moves in pulses toward Mario
        if (_moveTimer >= 0.5f)
        {
            _moveTimer = 0;
            // TODO: Get Mario position and set target
            // _targetPosition = marioPosition + random offset
        }

        // Move toward target
        Vector2D direction = (_targetPosition - Transform.Position).Normalized();
        Transform.Position += direction * GameConstants.BlooperSpeed * dt;
    }
}

/// <summary>
/// Spiny enemy (thrown by Lakitu).
/// </summary>
public class Spiny : Enemy
{
    public override bool CanBeStopped => false;

    protected override void Initialize()
    {
        Collider.Size = new Vector2D(16, 16);
        RigidBody.UseGravity = true;
        Points = 200;
    }

    public override void Update(GameTime gameTime)
    {
        if (IsDead)
        {
            DeathTimer += gameTime.DeltaTime;
            if (DeathTimer > 2f)
            {
                Entity.Destroy();
            }
            return;
        }

        if (!IsActive) return;

        // Walk like Goomba
        float speed = GameConstants.SpinySpeed * (int)Facing;
        RigidBody.SetVelocityX(speed);

        if (Animator != null)
        {
            Animator.FlipX = Facing == FacingDirection.Right;
        }
    }

    public override void OnStomp(MarioController mario)
    {
        // Spiny damages Mario when stomped!
        mario.TakeDamage();
    }
}

/// <summary>
/// Buzzy Beetle enemy (fireproof Koopa variant).
/// </summary>
public class BuzzyBeetle : KoopaTroopa
{
    public override bool CanBeFireballed => false;

    protected override void Initialize()
    {
        base.Initialize();
        Collider.Size = new Vector2D(16, 16);
        Collider.Offset = Vector2D.Zero;
    }
}

/// <summary>
/// Hammer Brother enemy - throws hammers at Mario.
/// </summary>
public class HammerBro : Enemy
{
    private float _jumpTimer;
    private float _throwTimer;
    private float _moveTimer;
    private int _hammerCount;
    private bool _isJumping;
    private float _platformY;
    private bool _onUpperPlatform;

    private const float JumpInterval = 2.5f;
    private const float ThrowInterval = 0.8f;
    private const float MoveInterval = 4.0f;
    private const int HammersPerBurst = 3;
    private const float JumpVelocity = -250f;
    private const float PlatformHeight = 48f;

    public override bool CanBeStopped => true;
    public override bool CanBeFireballed => true;

    protected override void Initialize()
    {
        Collider.Size = new Vector2D(16, 24);
        Collider.Offset = new Vector2D(0, -4);
        RigidBody.UseGravity = true;
        Points = 1000;
        
        _platformY = Transform.Position.Y;
        _hammerCount = HammersPerBurst;
    }

    public override void Update(GameTime gameTime)
    {
        if (IsDead)
        {
            DeathTimer += gameTime.DeltaTime;
            if (DeathTimer > 2f)
            {
                Entity.Destroy();
            }
            return;
        }

        if (!IsActive) return;

        float dt = gameTime.DeltaTime;
        
        // Update timers
        _jumpTimer += dt;
        _throwTimer += dt;
        _moveTimer += dt;

        // Throw hammers
        if (_throwTimer >= ThrowInterval && _hammerCount > 0)
        {
            ThrowHammer();
            _throwTimer = 0;
            _hammerCount--;
            
            if (_hammerCount <= 0)
            {
                _hammerCount = HammersPerBurst;
            }
        }

        // Jump between platforms
        if (_jumpTimer >= JumpInterval && RigidBody.IsGrounded)
        {
            Jump();
            _jumpTimer = 0;
        }

        // Move forward occasionally (toward Mario)
        if (_moveTimer >= MoveInterval && RigidBody.IsGrounded)
        {
            _moveTimer = 0;
            // Move in facing direction
            float moveDistance = 16f * (int)Facing;
            Transform.Position += new Vector2D(moveDistance, 0);
        }

        // Update animation
        if (Animator != null)
        {
            Animator.FlipX = Facing == FacingDirection.Right;
            Animator.Play(RigidBody.IsGrounded ? "idle" : "jump");
        }
    }

    private void ThrowHammer()
    {
        // Create hammer entity
        var hammer = Entity.Scene?.CreateEntity("Hammer");
        if (hammer != null)
        {
            hammer.Transform.Position = Transform.Position + new Vector2D(8 * (int)Facing, -16);
            var hammerComponent = hammer.AddComponent<Hammer>();
            hammerComponent.Launch(Facing);
        }
        
        Animator?.Play("throw");
    }

    private void Jump()
    {
        // Alternate between jumping up and down
        if (_onUpperPlatform)
        {
            // Jump down
            RigidBody.SetVelocityY(JumpVelocity * 0.5f);
        }
        else
        {
            // Jump up
            RigidBody.SetVelocityY(JumpVelocity);
        }
        
        _onUpperPlatform = !_onUpperPlatform;
        _isJumping = true;
    }

    /// <summary>
    /// Face toward a target position (usually Mario).
    /// </summary>
    public void FaceTarget(Vector2D targetPosition)
    {
        Facing = targetPosition.X < Transform.Position.X 
            ? FacingDirection.Left 
            : FacingDirection.Right;
    }
}

/// <summary>
/// Hammer projectile thrown by Hammer Bros.
/// </summary>
public class Hammer : Component
{
    private RigidBody _rigidBody = null!;
    private BoxCollider _collider = null!;
    private float _rotationAngle;
    private float _lifetime;

    private const float ThrowSpeed = 100f;
    private const float ThrowVelocityY = -300f;
    private const float RotationSpeed = 720f; // degrees per second
    private const float MaxLifetime = 3f;

    public override void OnAttach()
    {
        _rigidBody = Entity.GetComponent<RigidBody>() ?? Entity.AddComponent<RigidBody>();
        _collider = Entity.GetComponent<BoxCollider>() ?? Entity.AddComponent<BoxCollider>();

        _collider.Size = new Vector2D(12, 12);
        _collider.Layer = CollisionLayer.EnemyProjectile;
        
        _rigidBody.UseGravity = true;
    }

    /// <summary>
    /// Launches the hammer in a direction.
    /// </summary>
    public void Launch(FacingDirection direction)
    {
        float speed = ThrowSpeed * (int)direction;
        _rigidBody.Velocity = new Vector2D(speed, ThrowVelocityY);
    }

    public override void Update(GameTime gameTime)
    {
        float dt = gameTime.DeltaTime;
        
        // Rotate the hammer
        _rotationAngle += RotationSpeed * dt;
        Transform.Rotation = _rotationAngle;
        
        // Lifetime check
        _lifetime += dt;
        if (_lifetime > MaxLifetime)
        {
            Entity.Destroy();
        }
    }
}

/// <summary>
/// Lakitu enemy - cloud-riding enemy that throws Spinies.
/// </summary>
public class Lakitu : Enemy
{
    private float _throwTimer;
    private float _moveTimer;
    private float _targetX;
    private float _hoverY;
    private bool _isRespawning;
    private float _respawnTimer;

    private const float ThrowInterval = 2.0f;
    private const float MoveSpeed = 80f;
    private const float HoverHeight = 48f;
    private const float RespawnTime = 5f;
    private const float FollowDistance = 48f;

    public override bool CanBeStopped => true;
    public override bool CanBeFireballed => true;

    protected override void Initialize()
    {
        Collider.Size = new Vector2D(16, 24);
        RigidBody.UseGravity = false;
        RigidBody.IsKinematic = true;
        Points = 800;
        
        _hoverY = Transform.Position.Y;
    }

    public override void Update(GameTime gameTime)
    {
        if (IsDead)
        {
            RigidBody.IsKinematic = false;
            RigidBody.UseGravity = true;
            DeathTimer += gameTime.DeltaTime;
            if (DeathTimer > 2f)
            {
                // Lakitu respawns after death
                if (!_isRespawning)
                {
                    _isRespawning = true;
                    _respawnTimer = 0;
                }
            }
            return;
        }

        if (_isRespawning)
        {
            _respawnTimer += gameTime.DeltaTime;
            if (_respawnTimer >= RespawnTime)
            {
                Respawn();
            }
            return;
        }

        if (!IsActive) return;

        float dt = gameTime.DeltaTime;
        
        // Update timers
        _throwTimer += dt;
        _moveTimer += dt;

        // Throw Spinies periodically
        if (_throwTimer >= ThrowInterval)
        {
            ThrowSpiny();
            _throwTimer = 0;
        }

        // Follow Mario horizontally
        MoveTowardTarget(dt);

        // Slight vertical bobbing motion
        float bobOffset = MathF.Sin(_moveTimer * 2f) * 4f;
        Transform.Position = new Vector2D(Transform.Position.X, _hoverY + bobOffset);

        // Update animation
        if (Animator != null)
        {
            Animator.FlipX = Facing == FacingDirection.Right;
        }
    }

    private void MoveTowardTarget(float dt)
    {
        float diff = _targetX - Transform.Position.X;
        
        if (MathF.Abs(diff) > FollowDistance)
        {
            // Move toward target
            float direction = diff > 0 ? 1 : -1;
            float move = MoveSpeed * direction * dt;
            Transform.Position += new Vector2D(move, 0);
            
            Facing = direction > 0 ? FacingDirection.Right : FacingDirection.Left;
        }
    }

    private void ThrowSpiny()
    {
        var spinyEgg = Entity.Scene?.CreateEntity("SpinyEgg");
        if (spinyEgg != null)
        {
            spinyEgg.Transform.Position = Transform.Position + new Vector2D(0, 8);
            var egg = spinyEgg.AddComponent<SpinyEgg>();
        }
        
        Animator?.Play("throw");
    }

    private void Respawn()
    {
        IsDead = false;
        _isRespawning = false;
        RigidBody.IsKinematic = true;
        RigidBody.UseGravity = false;
        Collider.IsEnabled = true;
        
        if (Animator != null)
        {
            Animator.FlipY = false;
        }
        
        // Respawn at top of screen near target
        Transform.Position = new Vector2D(_targetX, _hoverY - 100);
    }

    /// <summary>
    /// Sets the horizontal target position (usually Mario's X position).
    /// </summary>
    public void SetTarget(float x, float screenTopY)
    {
        _targetX = x;
        _hoverY = screenTopY + HoverHeight;
    }
}

/// <summary>
/// Spiny egg thrown by Lakitu - hatches into Spiny on landing.
/// </summary>
public class SpinyEgg : Component
{
    private RigidBody _rigidBody = null!;
    private BoxCollider _collider = null!;
    private bool _hasLanded;

    public override void OnAttach()
    {
        _rigidBody = Entity.GetComponent<RigidBody>() ?? Entity.AddComponent<RigidBody>();
        _collider = Entity.GetComponent<BoxCollider>() ?? Entity.AddComponent<BoxCollider>();

        _collider.Size = new Vector2D(8, 8);
        _collider.Layer = CollisionLayer.Enemy;
        
        _rigidBody.UseGravity = true;
    }

    public override void Update(GameTime gameTime)
    {
        if (!_hasLanded && _rigidBody.IsGrounded)
        {
            _hasLanded = true;
            HatchIntoSpiny();
        }
    }

    private void HatchIntoSpiny()
    {
        // Create Spiny at this position
        var spiny = Entity.Scene?.CreateEntity("Spiny");
        if (spiny != null)
        {
            spiny.Transform.Position = Transform.Position;
            spiny.AddComponent<Spiny>();
        }
        
        Entity.Destroy();
    }
}

/// <summary>
/// Bowser - the final boss.
/// </summary>
public class Bowser : Enemy
{
    private BowserState _state = BowserState.Walking;
    private float _stateTimer;
    private float _fireTimer;
    private float _hammerTimer;
    private float _jumpTimer;
    private int _hitCount;
    private bool _isFakeBowser;

    private const float WalkSpeed = 30f;
    private const float FireInterval = 2.5f;
    private const float HammerInterval = 0.6f;
    private const float JumpInterval = 4f;
    private const float JumpVelocity = -280f;
    private const int HitsToDefeat = 5; // Fireball hits needed

    /// <summary>
    /// Whether this is a fake Bowser (transforms into another enemy when defeated).
    /// </summary>
    public bool IsFakeBowser
    {
        get => _isFakeBowser;
        set => _isFakeBowser = value;
    }

    /// <summary>
    /// Type of enemy this fake Bowser transforms into (for worlds 1-7).
    /// </summary>
    public string? FakeEnemyType { get; set; }

    public override bool CanBeStopped => false;
    public override bool CanBeFireballed => true;

    protected override void Initialize()
    {
        Collider.Size = new Vector2D(32, 32);
        Collider.Offset = new Vector2D(0, 0);
        RigidBody.UseGravity = true;
        Points = 5000;
    }

    public override void Update(GameTime gameTime)
    {
        if (IsDead)
        {
            DeathTimer += gameTime.DeltaTime;
            if (DeathTimer > 0.5f)
            {
                if (_isFakeBowser && !string.IsNullOrEmpty(FakeEnemyType))
                {
                    // Transform into the hidden enemy
                    TransformIntoEnemy();
                }
                else
                {
                    Entity.Destroy();
                }
            }
            return;
        }

        if (!IsActive) return;

        float dt = gameTime.DeltaTime;
        _stateTimer += dt;
        _fireTimer += dt;
        _jumpTimer += dt;

        // World 6+ Bowser throws hammers
        _hammerTimer += dt;

        switch (_state)
        {
            case BowserState.Walking:
                UpdateWalking(dt);
                break;
            case BowserState.Breathing:
                UpdateBreathing(dt);
                break;
            case BowserState.Jumping:
                UpdateJumping(dt);
                break;
        }

        // Fire breath attack
        if (_fireTimer >= FireInterval)
        {
            _fireTimer = 0;
            BreatheFire();
        }

        // Jump attack
        if (_jumpTimer >= JumpInterval && RigidBody.IsGrounded)
        {
            _jumpTimer = 0;
            Jump();
        }

        // Update animation
        if (Animator != null)
        {
            Animator.FlipX = Facing == FacingDirection.Right;
        }
    }

    private void UpdateWalking(float dt)
    {
        // Patrol back and forth
        float speed = WalkSpeed * (int)Facing;
        RigidBody.SetVelocityX(speed);

        Animator?.Play("walk");

        // Reverse at edges of platform
        if (_stateTimer > 2f)
        {
            ReverseDirection();
            _stateTimer = 0;
        }
    }

    private void UpdateBreathing(float dt)
    {
        RigidBody.SetVelocityX(0);
        Animator?.Play("breathe");

        if (_stateTimer > 1f)
        {
            _state = BowserState.Walking;
            _stateTimer = 0;
        }
    }

    private void UpdateJumping(float dt)
    {
        if (RigidBody.IsGrounded)
        {
            _state = BowserState.Walking;
            _stateTimer = 0;
        }
        
        Animator?.Play("jump");
    }

    private void BreatheFire()
    {
        _state = BowserState.Breathing;
        _stateTimer = 0;

        // Create fire projectile
        var fire = Entity.Scene?.CreateEntity("BowserFire");
        if (fire != null)
        {
            fire.Transform.Position = Transform.Position + new Vector2D(16 * (int)Facing, 8);
            var fireComponent = fire.AddComponent<BowserFire>();
            fireComponent.Launch(Facing);
        }
    }

    private void Jump()
    {
        _state = BowserState.Jumping;
        _stateTimer = 0;
        RigidBody.SetVelocityY(JumpVelocity);
    }

    public override void OnFireballHit()
    {
        _hitCount++;
        
        if (_hitCount >= HitsToDefeat)
        {
            Die();
        }
    }

    /// <summary>
    /// Called when the bridge collapses (axe is triggered).
    /// </summary>
    public void OnBridgeCollapse()
    {
        Die();
    }

    protected override void Die()
    {
        IsDead = true;
        DeathTimer = 0;
        Collider.IsEnabled = false;
        RigidBody.SetVelocityY(-200);
        
        if (Animator != null)
        {
            Animator.FlipY = true;
        }
    }

    private void TransformIntoEnemy()
    {
        // Spawn the real enemy that was disguised as Bowser
        var realEnemy = Entity.Scene?.CreateEntity(FakeEnemyType!);
        if (realEnemy != null)
        {
            realEnemy.Transform.Position = Transform.Position;
            // Add appropriate component based on FakeEnemyType
            switch (FakeEnemyType)
            {
                case "Goomba":
                    realEnemy.AddComponent<Goomba>();
                    break;
                case "KoopaTroopa":
                    realEnemy.AddComponent<KoopaTroopa>();
                    break;
                case "BuzzyBeetle":
                    realEnemy.AddComponent<BuzzyBeetle>();
                    break;
                case "Spiny":
                    realEnemy.AddComponent<Spiny>();
                    break;
                case "Blooper":
                    realEnemy.AddComponent<Blooper>();
                    break;
                case "HammerBro":
                    realEnemy.AddComponent<HammerBro>();
                    break;
                case "Lakitu":
                    realEnemy.AddComponent<Lakitu>();
                    break;
            }
        }
        
        Entity.Destroy();
    }

    /// <summary>
    /// Sets the target to face (usually Mario).
    /// </summary>
    public void FaceTarget(Vector2D targetPosition)
    {
        Facing = targetPosition.X < Transform.Position.X 
            ? FacingDirection.Left 
            : FacingDirection.Right;
    }
}

/// <summary>
/// Bowser's fire breath projectile.
/// </summary>
public class BowserFire : Component
{
    private RigidBody _rigidBody = null!;
    private BoxCollider _collider = null!;
    private float _lifetime;
    private float _waveOffset;

    private const float Speed = 120f;
    private const float WaveAmplitude = 2f;
    private const float WaveFrequency = 8f;
    private const float MaxLifetime = 4f;

    public override void OnAttach()
    {
        _rigidBody = Entity.GetComponent<RigidBody>() ?? Entity.AddComponent<RigidBody>();
        _collider = Entity.GetComponent<BoxCollider>() ?? Entity.AddComponent<BoxCollider>();

        _collider.Size = new Vector2D(24, 8);
        _collider.Layer = CollisionLayer.EnemyProjectile;
        
        _rigidBody.UseGravity = false;
        _rigidBody.IsKinematic = true;
    }

    /// <summary>
    /// Launches the fire in a direction.
    /// </summary>
    public void Launch(FacingDirection direction)
    {
        float speed = Speed * (int)direction;
        _rigidBody.Velocity = new Vector2D(speed, 0);
    }

    public override void Update(GameTime gameTime)
    {
        float dt = gameTime.DeltaTime;
        
        // Move with wave pattern
        _lifetime += dt;
        _waveOffset += dt * WaveFrequency;
        
        float waveY = MathF.Sin(_waveOffset) * WaveAmplitude;
        Transform.Position += new Vector2D(_rigidBody.Velocity.X * dt, waveY);

        // Lifetime check
        if (_lifetime > MaxLifetime)
        {
            Entity.Destroy();
        }
    }
}

/// <summary>
/// State for Bowser boss.
/// </summary>
public enum BowserState
{
    Walking,
    Breathing,
    Jumping
}
