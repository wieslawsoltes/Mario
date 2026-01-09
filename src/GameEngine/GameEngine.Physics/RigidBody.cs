using GameEngine.Core;
using GameEngine.Core.ECS;

namespace GameEngine.Physics;

/// <summary>
/// Rigid body component for physics simulation.
/// </summary>
public class RigidBody : Component
{
    /// <summary>
    /// Current velocity.
    /// </summary>
    public Vector2D Velocity { get; set; }

    /// <summary>
    /// Acceleration applied each frame.
    /// </summary>
    public Vector2D Acceleration { get; set; }

    /// <summary>
    /// Mass of the body (used for momentum calculations).
    /// </summary>
    public float Mass { get; set; } = 1.0f;

    /// <summary>
    /// Friction coefficient (0 = no friction, 1 = max friction).
    /// </summary>
    public float Friction { get; set; } = 0.0f;

    /// <summary>
    /// Drag/air resistance (velocity multiplier per second, 1 = no drag).
    /// </summary>
    public float Drag { get; set; } = 1.0f;

    /// <summary>
    /// Bounciness (0 = no bounce, 1 = perfect bounce).
    /// </summary>
    public float Bounciness { get; set; } = 0.0f;

    /// <summary>
    /// Whether gravity affects this body.
    /// </summary>
    public bool UseGravity { get; set; } = true;

    /// <summary>
    /// Custom gravity override (null = use world gravity).
    /// </summary>
    public Vector2D? GravityOverride { get; set; }

    /// <summary>
    /// Whether this is a kinematic body (not affected by physics).
    /// </summary>
    public bool IsKinematic { get; set; }

    /// <summary>
    /// Whether to freeze X-axis movement.
    /// </summary>
    public bool FreezeX { get; set; }

    /// <summary>
    /// Whether to freeze Y-axis movement.
    /// </summary>
    public bool FreezeY { get; set; }

    /// <summary>
    /// Maximum velocity magnitude.
    /// </summary>
    public float MaxSpeed { get; set; } = float.MaxValue;

    /// <summary>
    /// Maximum fall speed.
    /// </summary>
    public float MaxFallSpeed { get; set; } = 20f;

    /// <summary>
    /// Whether the body is currently on the ground.
    /// </summary>
    public bool IsGrounded { get; set; }

    /// <summary>
    /// Whether the body is touching a ceiling.
    /// </summary>
    public bool IsTouchingCeiling { get; set; }

    /// <summary>
    /// Whether the body is touching a wall on the left.
    /// </summary>
    public bool IsTouchingWallLeft { get; set; }

    /// <summary>
    /// Whether the body is touching a wall on the right.
    /// </summary>
    public bool IsTouchingWallRight { get; set; }

    /// <summary>
    /// The ground normal (for slopes).
    /// </summary>
    public Vector2D GroundNormal { get; set; } = Vector2D.Up;

    /// <summary>
    /// Adds a force to the body.
    /// </summary>
    public void AddForce(Vector2D force)
    {
        if (IsKinematic || Mass <= 0) return;
        Acceleration += force / Mass;
    }

    /// <summary>
    /// Adds an instantaneous impulse to the body.
    /// </summary>
    public void AddImpulse(Vector2D impulse)
    {
        if (IsKinematic || Mass <= 0) return;
        Velocity += impulse / Mass;
    }

    /// <summary>
    /// Sets the velocity directly.
    /// </summary>
    public void SetVelocity(Vector2D velocity)
    {
        Velocity = velocity;
    }

    /// <summary>
    /// Sets only the X velocity.
    /// </summary>
    public void SetVelocityX(float x)
    {
        Velocity = new Vector2D(x, Velocity.Y);
    }

    /// <summary>
    /// Sets only the Y velocity.
    /// </summary>
    public void SetVelocityY(float y)
    {
        Velocity = new Vector2D(Velocity.X, y);
    }

    /// <summary>
    /// Stops all movement.
    /// </summary>
    public void Stop()
    {
        Velocity = Vector2D.Zero;
        Acceleration = Vector2D.Zero;
    }

    /// <summary>
    /// Resets grounded states.
    /// </summary>
    public void ResetGroundedState()
    {
        IsGrounded = false;
        IsTouchingCeiling = false;
        IsTouchingWallLeft = false;
        IsTouchingWallRight = false;
    }
}
