using GameEngine.Core;
using GameEngine.Core.ECS;
using GameEngine.Physics;
using GameEngine.Rendering;
using GameEngine.Input;

namespace Mario.Game.Entities;

/// <summary>
/// Mario player controller.
/// </summary>
public class MarioController : Component
{
    private RigidBody _rigidBody = null!;
    private BoxCollider _collider = null!;
    private Animator _animator = null!;
    private InputManager _input = null!;

    // State
    private MarioPowerState _powerState = MarioPowerState.Small;
    private MarioActionState _actionState = MarioActionState.Idle;
    private FacingDirection _facing = FacingDirection.Right;
    
    // Jump state
    private bool _isJumping;
    private bool _jumpHeld;
    private float _jumpTime;
    private bool _canJump = true;
    
    // Invincibility
    private bool _isInvincible;
    private float _invincibilityTimer;
    private bool _hasStar;
    private float _starTimer;
    
    // Animation
    private float _blinkTimer;
    private bool _isVisible = true;
    
    // Growing/Shrinking animation
    private bool _isTransforming;
    private float _transformTimer;
    private MarioPowerState _targetPowerState;
    
    // Death
    private bool _isDead;
    private float _deathTimer;
    
    // Pipe travel
    private bool _isInPipe;
    private Vector2D _pipeDirection;
    private float _pipeTimer;

    public MarioPowerState PowerState
    {
        get => _powerState;
        set
        {
            if (_powerState != value)
            {
                _targetPowerState = value;
                _isTransforming = true;
                _transformTimer = 0;
            }
        }
    }

    public MarioActionState ActionState => _actionState;
    public FacingDirection Facing => _facing;
    public bool IsGrounded => _rigidBody?.IsGrounded ?? false;
    public bool IsDead => _isDead;
    public bool IsInvincible => _isInvincible || _hasStar;
    public bool HasStar => _hasStar;
    public bool IsTransforming => _isTransforming;

    /// <summary>
    /// Sets the input manager reference.
    /// </summary>
    public void SetInput(InputManager input)
    {
        _input = input;
    }

    public override void OnAttach()
    {
        _rigidBody = Entity.GetComponent<RigidBody>() ?? Entity.AddComponent<RigidBody>();
        _collider = Entity.GetComponent<BoxCollider>() ?? Entity.AddComponent<BoxCollider>();
        _animator = Entity.GetComponent<Animator>() ?? Entity.AddComponent<Animator>();

        _rigidBody.UseGravity = true;
        _rigidBody.MaxFallSpeed = GameConstants.MaxFallSpeed;
        
        UpdateColliderSize();
    }

    public override void Update(GameTime gameTime)
    {
        if (_input == null || _isDead) return;
        
        float dt = gameTime.DeltaTime;

        // Handle transforming state
        if (_isTransforming)
        {
            UpdateTransformation(dt);
            return;
        }

        // Handle pipe travel
        if (_isInPipe)
        {
            UpdatePipeTravel(dt);
            return;
        }

        // Update invincibility
        UpdateInvincibility(dt);

        // Handle input
        HandleMovement(dt);
        HandleJump(dt);

        // Update action state
        UpdateActionState();

        // Update animation
        UpdateAnimation();
    }

    private void HandleMovement(float dt)
    {
        float horizontal = _input.GetHorizontalAxis();
        bool isRunning = _input.IsActionDown("Run");
        
        float maxSpeed = isRunning ? GameConstants.RunMaxSpeed : GameConstants.WalkMaxSpeed;
        float acceleration = isRunning ? GameConstants.RunAcceleration : GameConstants.WalkAcceleration;
        float deceleration = IsGrounded ? GameConstants.Deceleration : GameConstants.AirDeceleration;

        if (horizontal != 0)
        {
            // Update facing direction
            _facing = horizontal > 0 ? FacingDirection.Right : FacingDirection.Left;
            
            // Check for skidding (trying to go opposite direction while moving)
            bool isSkidding = IsGrounded && 
                ((horizontal > 0 && _rigidBody.Velocity.X < -10) ||
                 (horizontal < 0 && _rigidBody.Velocity.X > 10));

            if (isSkidding)
            {
                deceleration = GameConstants.SkidDeceleration;
            }

            // Accelerate
            float targetVelocity = horizontal * maxSpeed;
            float velocityDiff = targetVelocity - _rigidBody.Velocity.X;
            float accel = MathF.Sign(velocityDiff) * acceleration * dt;
            
            if (MathF.Abs(accel) > MathF.Abs(velocityDiff))
            {
                _rigidBody.SetVelocityX(targetVelocity);
            }
            else
            {
                _rigidBody.SetVelocityX(_rigidBody.Velocity.X + accel);
            }
        }
        else
        {
            // Decelerate
            if (MathF.Abs(_rigidBody.Velocity.X) > 0.1f)
            {
                float decel = deceleration * dt;
                if (MathF.Abs(_rigidBody.Velocity.X) < decel)
                {
                    _rigidBody.SetVelocityX(0);
                }
                else
                {
                    _rigidBody.SetVelocityX(_rigidBody.Velocity.X - MathF.Sign(_rigidBody.Velocity.X) * decel);
                }
            }
            else
            {
                _rigidBody.SetVelocityX(0);
            }
        }

        // Handle ducking (Super/Fire only)
        if (_powerState != MarioPowerState.Small && _input.IsActionDown("Down") && IsGrounded)
        {
            _actionState = MarioActionState.Ducking;
            // Reduce collider height when ducking
            _collider.Size = new Vector2D(14, 16);
            _collider.Offset = new Vector2D(0, 8);
        }
        else if (_actionState == MarioActionState.Ducking)
        {
            UpdateColliderSize();
        }
    }

    private void HandleJump(float dt)
    {
        bool jumpPressed = _input.IsActionPressed("Jump");
        bool jumpHeld = _input.IsActionDown("Jump");

        // Start jump
        if (jumpPressed && IsGrounded && _canJump && !_isJumping)
        {
            _isJumping = true;
            _jumpHeld = true;
            _jumpTime = 0;
            _rigidBody.SetVelocityY(GameConstants.JumpVelocity);
            _canJump = false;
            
            // TODO: Play jump sound
        }

        // Variable jump height
        if (_isJumping)
        {
            _jumpTime += dt;
            
            if (jumpHeld && _jumpTime < 0.25f)
            {
                // Lower gravity while holding jump
                _rigidBody.GravityOverride = new Vector2D(0, GameConstants.JumpHoldGravity);
            }
            else
            {
                // Normal/increased gravity
                _rigidBody.GravityOverride = new Vector2D(0, GameConstants.JumpReleaseGravity);
                _jumpHeld = false;
            }

            // End jump when landing
            if (IsGrounded && _rigidBody.Velocity.Y >= 0)
            {
                _isJumping = false;
                _rigidBody.GravityOverride = null;
            }
        }

        // Reset jump ability when landing
        if (IsGrounded && !jumpHeld)
        {
            _canJump = true;
        }
    }

    private void UpdateActionState()
    {
        if (_actionState == MarioActionState.Ducking) return;

        if (!IsGrounded)
        {
            _actionState = _rigidBody.Velocity.Y < 0 ? MarioActionState.Jumping : MarioActionState.Falling;
        }
        else if (MathF.Abs(_rigidBody.Velocity.X) > 10)
        {
            bool isRunning = _input?.IsActionDown("Run") ?? false;
            _actionState = isRunning && MathF.Abs(_rigidBody.Velocity.X) > GameConstants.WalkMaxSpeed * 0.9f
                ? MarioActionState.Running
                : MarioActionState.Walking;
        }
        else
        {
            _actionState = MarioActionState.Idle;
        }
    }

    private void UpdateAnimation()
    {
        string animationName = GetAnimationName();
        
        if (_animator.CurrentClip?.Name != animationName)
        {
            _animator.Play(animationName);
        }

        // Update flip based on facing
        _animator.FlipX = _facing == FacingDirection.Left;
    }

    private string GetAnimationName()
    {
        string prefix = _powerState switch
        {
            MarioPowerState.Small => "small_",
            MarioPowerState.Super => "super_",
            MarioPowerState.Fire => "fire_",
            _ => "small_"
        };

        return _actionState switch
        {
            MarioActionState.Idle => prefix + "idle",
            MarioActionState.Walking => prefix + "walk",
            MarioActionState.Running => prefix + "run",
            MarioActionState.Jumping => prefix + "jump",
            MarioActionState.Falling => prefix + "jump",
            MarioActionState.Ducking => prefix + "duck",
            MarioActionState.Climbing => prefix + "climb",
            MarioActionState.Swimming => prefix + "swim",
            MarioActionState.Sliding => prefix + "slide",
            MarioActionState.Dead => "dead",
            _ => prefix + "idle"
        };
    }

    private void UpdateColliderSize()
    {
        if (_powerState == MarioPowerState.Small)
        {
            _collider.Size = new Vector2D(14, 16);
            _collider.Offset = Vector2D.Zero;
        }
        else
        {
            _collider.Size = new Vector2D(14, 32);
            _collider.Offset = new Vector2D(0, -8);
        }
    }

    private void UpdateTransformation(float dt)
    {
        _transformTimer += dt;
        
        // Blink during transformation
        _blinkTimer += dt;
        if (_blinkTimer > 0.05f)
        {
            _blinkTimer = 0;
            _isVisible = !_isVisible;
        }

        if (_transformTimer >= GameConstants.GrowAnimationDuration)
        {
            _isTransforming = false;
            _powerState = _targetPowerState;
            _isVisible = true;
            UpdateColliderSize();
        }
    }

    private void UpdateInvincibility(float dt)
    {
        if (_isInvincible && !_hasStar)
        {
            _invincibilityTimer -= dt;
            
            // Blink while invincible
            _blinkTimer += dt;
            if (_blinkTimer > 0.1f)
            {
                _blinkTimer = 0;
                _isVisible = !_isVisible;
            }

            if (_invincibilityTimer <= 0)
            {
                _isInvincible = false;
                _isVisible = true;
            }
        }

        if (_hasStar)
        {
            _starTimer -= dt;
            if (_starTimer <= 0)
            {
                _hasStar = false;
            }
        }
    }

    private void UpdatePipeTravel(float dt)
    {
        _pipeTimer += dt;
        
        // Move in pipe direction
        Transform.Position += _pipeDirection * 60f * dt;

        if (_pipeTimer >= 1f)
        {
            _isInPipe = false;
            // TODO: Trigger level transition or warp
        }
    }

    /// <summary>
    /// Called when Mario takes damage.
    /// </summary>
    public void TakeDamage()
    {
        if (_isInvincible || _isDead) return;

        if (_powerState == MarioPowerState.Small)
        {
            Die();
        }
        else
        {
            // Power down
            _targetPowerState = MarioPowerState.Small;
            _isTransforming = true;
            _transformTimer = 0;
            
            _isInvincible = true;
            _invincibilityTimer = GameConstants.InvincibilityAfterHitDuration;
            
            // TODO: Play damage sound
        }
    }

    /// <summary>
    /// Called when Mario collects a power-up.
    /// </summary>
    public void CollectPowerUp(BlockContents powerUp)
    {
        switch (powerUp)
        {
            case BlockContents.Mushroom:
                if (_powerState == MarioPowerState.Small)
                {
                    PowerState = MarioPowerState.Super;
                }
                break;
                
            case BlockContents.FireFlower:
                if (_powerState == MarioPowerState.Small)
                {
                    PowerState = MarioPowerState.Super;
                }
                else
                {
                    PowerState = MarioPowerState.Fire;
                }
                break;
                
            case BlockContents.Star:
                _hasStar = true;
                _starTimer = GameConstants.StarDuration;
                break;
        }
    }

    /// <summary>
    /// Performs a stomp on an enemy.
    /// </summary>
    public void BounceOffEnemy()
    {
        _rigidBody.SetVelocityY(GameConstants.JumpVelocity * 0.7f);
        _isJumping = true;
        _jumpTime = 0;
    }

    /// <summary>
    /// Kills Mario.
    /// </summary>
    public void Die()
    {
        if (_isDead) return;
        
        _isDead = true;
        _actionState = MarioActionState.Dead;
        _rigidBody.Velocity = new Vector2D(0, GameConstants.JumpVelocity);
        _rigidBody.UseGravity = true;
        _rigidBody.GravityOverride = null;
        
        // Disable collision
        if (_collider != null)
        {
            _collider.IsEnabled = false;
        }

        // TODO: Play death sound
        // TODO: Trigger game over after animation
    }

    /// <summary>
    /// Enters a pipe.
    /// </summary>
    public void EnterPipe(Vector2D direction)
    {
        _isInPipe = true;
        _pipeDirection = direction;
        _pipeTimer = 0;
        _actionState = MarioActionState.EnteringPipe;
        _rigidBody.Velocity = Vector2D.Zero;
    }

    /// <summary>
    /// Triggers victory animation (flagpole grab).
    /// </summary>
    public void Victory()
    {
        _actionState = MarioActionState.Victory;
        _rigidBody.Velocity = Vector2D.Zero;
        _rigidBody.UseGravity = false;
    }

    /// <summary>
    /// Grabs a vine for climbing.
    /// </summary>
    public void GrabVine(Vine vine)
    {
        _actionState = MarioActionState.Climbing;
        _rigidBody.Velocity = Vector2D.Zero;
        _rigidBody.UseGravity = false;
        
        // Center Mario on the vine
        Transform.Position = new Vector2D(vine.Transform.Position.X, Transform.Position.Y);
    }

    /// <summary>
    /// Launches Mario from a spring.
    /// </summary>
    public void LaunchFromSpring(float velocity)
    {
        _rigidBody.SetVelocityY(velocity);
        _isJumping = true;
        _jumpTime = 0;
        _actionState = MarioActionState.Jumping;
    }

    /// <summary>
    /// Bounces Mario from a note block.
    /// </summary>
    public void BounceFromBlock(float velocity)
    {
        _rigidBody.SetVelocityY(velocity);
        _isJumping = true;
        _jumpTime = 0;
        _actionState = MarioActionState.Jumping;
    }
}
