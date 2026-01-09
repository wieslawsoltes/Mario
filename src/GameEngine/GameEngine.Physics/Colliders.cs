using GameEngine.Core;
using GameEngine.Core.ECS;

namespace GameEngine.Physics;

/// <summary>
/// Collision layers for filtering.
/// </summary>
[Flags]
public enum CollisionLayer
{
    None = 0,
    Default = 1,
    Player = 2,
    Enemy = 4,
    PlayerProjectile = 8,
    EnemyProjectile = 16,
    Item = 32,
    Trigger = 64,
    Platform = 128,
    Ground = 256,
    Climbable = 512,
    All = int.MaxValue
}

/// <summary>
/// Base class for all colliders.
/// </summary>
public abstract class Collider : Component
{
    /// <summary>
    /// Whether this collider is a trigger (doesn't block movement).
    /// </summary>
    public bool IsTrigger { get; set; }

    /// <summary>
    /// The collision layer this collider belongs to.
    /// </summary>
    public CollisionLayer Layer { get; set; } = CollisionLayer.Default;

    /// <summary>
    /// The collision layers this collider can interact with.
    /// </summary>
    public CollisionLayer Mask { get; set; } = CollisionLayer.All;

    /// <summary>
    /// Offset from the entity's position.
    /// </summary>
    public Vector2D Offset { get; set; }

    /// <summary>
    /// Gets the world-space bounds of the collider.
    /// </summary>
    public abstract RectangleF Bounds { get; }

    /// <summary>
    /// Gets the center of the collider in world space.
    /// </summary>
    public Vector2D Center => Bounds.Center;

    /// <summary>
    /// Event raised when collision starts.
    /// </summary>
    public event Action<Collision>? OnCollisionEnter;

    /// <summary>
    /// Event raised every frame during collision.
    /// </summary>
    public event Action<Collision>? OnCollisionStay;

    /// <summary>
    /// Event raised when collision ends.
    /// </summary>
    public event Action<Collision>? OnCollisionExit;

    /// <summary>
    /// Event raised when trigger is entered.
    /// </summary>
    public event Action<Collider>? OnTriggerEnter;

    /// <summary>
    /// Event raised every frame while in trigger.
    /// </summary>
    public event Action<Collider>? OnTriggerStay;

    /// <summary>
    /// Event raised when trigger is exited.
    /// </summary>
    public event Action<Collider>? OnTriggerExit;

    /// <summary>
    /// Checks if this collider can interact with another based on layers.
    /// </summary>
    public bool CanCollideWith(Collider other)
    {
        return (Layer & other.Mask) != 0 && (other.Layer & Mask) != 0;
    }

    /// <summary>
    /// Tests intersection with another collider.
    /// </summary>
    public abstract bool Intersects(Collider other);

    /// <summary>
    /// Tests intersection with a point.
    /// </summary>
    public abstract bool ContainsPoint(Vector2D point);

    internal void RaiseCollisionEnter(Collision collision) => OnCollisionEnter?.Invoke(collision);
    internal void RaiseCollisionStay(Collision collision) => OnCollisionStay?.Invoke(collision);
    internal void RaiseCollisionExit(Collision collision) => OnCollisionExit?.Invoke(collision);
    internal void RaiseTriggerEnter(Collider other) => OnTriggerEnter?.Invoke(other);
    internal void RaiseTriggerStay(Collider other) => OnTriggerStay?.Invoke(other);
    internal void RaiseTriggerExit(Collider other) => OnTriggerExit?.Invoke(other);
}

/// <summary>
/// Axis-aligned box collider.
/// </summary>
public class BoxCollider : Collider
{
    /// <summary>
    /// Size of the collider.
    /// </summary>
    public Vector2D Size { get; set; } = new(16, 16);

    public override RectangleF Bounds
    {
        get
        {
            var pos = Transform.WorldPosition + Offset;
            return new RectangleF(
                pos.X - Size.X / 2,
                pos.Y - Size.Y / 2,
                Size.X,
                Size.Y
            );
        }
    }

    public override bool Intersects(Collider other)
    {
        return other switch
        {
            BoxCollider box => Bounds.Intersects(box.Bounds),
            CircleCollider circle => IntersectsCircle(circle),
            _ => false
        };
    }

    public override bool ContainsPoint(Vector2D point)
    {
        return Bounds.Contains(point);
    }

    private bool IntersectsCircle(CircleCollider circle)
    {
        var bounds = Bounds;
        var circleCenter = circle.Center;
        
        // Find the closest point on the rectangle to the circle
        float closestX = Math.Clamp(circleCenter.X, bounds.Left, bounds.Right);
        float closestY = Math.Clamp(circleCenter.Y, bounds.Top, bounds.Bottom);
        
        // Calculate distance from closest point to circle center
        float distanceX = circleCenter.X - closestX;
        float distanceY = circleCenter.Y - closestY;
        float distanceSquared = distanceX * distanceX + distanceY * distanceY;
        
        return distanceSquared < circle.Radius * circle.Radius;
    }
}

/// <summary>
/// Circle collider.
/// </summary>
public class CircleCollider : Collider
{
    /// <summary>
    /// Radius of the circle.
    /// </summary>
    public float Radius { get; set; } = 8;

    public override RectangleF Bounds
    {
        get
        {
            var center = Transform.WorldPosition + Offset;
            return new RectangleF(
                center.X - Radius,
                center.Y - Radius,
                Radius * 2,
                Radius * 2
            );
        }
    }

    public new Vector2D Center => Transform.WorldPosition + Offset;

    public override bool Intersects(Collider other)
    {
        return other switch
        {
            CircleCollider circle => IntersectsCircle(circle),
            BoxCollider box => box.Intersects(this),
            _ => false
        };
    }

    public override bool ContainsPoint(Vector2D point)
    {
        return Vector2D.DistanceSquared(Center, point) < Radius * Radius;
    }

    private bool IntersectsCircle(CircleCollider other)
    {
        float combinedRadius = Radius + other.Radius;
        return Vector2D.DistanceSquared(Center, other.Center) < combinedRadius * combinedRadius;
    }
}

/// <summary>
/// Collision information.
/// </summary>
public struct Collision
{
    /// <summary>
    /// The other collider involved in the collision.
    /// </summary>
    public Collider Other { get; set; }

    /// <summary>
    /// The contact point of the collision.
    /// </summary>
    public Vector2D ContactPoint { get; set; }

    /// <summary>
    /// The collision normal (direction to push apart).
    /// </summary>
    public Vector2D Normal { get; set; }

    /// <summary>
    /// How much the colliders are penetrating.
    /// </summary>
    public float Penetration { get; set; }

    /// <summary>
    /// Which side of the collider was hit.
    /// </summary>
    public CollisionSide Side { get; set; }
}

/// <summary>
/// Which side of a collider was hit.
/// </summary>
public enum CollisionSide
{
    None,
    Top,
    Bottom,
    Left,
    Right
}

/// <summary>
/// Result of a raycast.
/// </summary>
public struct RaycastHit
{
    /// <summary>
    /// The collider that was hit.
    /// </summary>
    public Collider Collider { get; set; }

    /// <summary>
    /// The point where the ray hit.
    /// </summary>
    public Vector2D Point { get; set; }

    /// <summary>
    /// The normal of the surface at the hit point.
    /// </summary>
    public Vector2D Normal { get; set; }

    /// <summary>
    /// Distance from ray origin to hit point.
    /// </summary>
    public float Distance { get; set; }
}
