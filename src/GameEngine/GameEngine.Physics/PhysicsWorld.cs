using GameEngine.Core;
using GameEngine.Core.ECS;
using GameEngine.Rendering;

namespace GameEngine.Physics;

/// <summary>
/// Physics world managing collision detection and resolution.
/// </summary>
public class PhysicsWorld
{
    private readonly List<RigidBody> _bodies = new();
    private readonly List<Collider> _colliders = new();
    private readonly Dictionary<(Collider, Collider), bool> _previousCollisions = new();
    private readonly Dictionary<(Collider, Collider), bool> _currentCollisions = new();
    private TileMap? _tileMap;

    /// <summary>
    /// Gravity applied to all bodies.
    /// </summary>
    public Vector2D Gravity { get; set; } = new(0, 980f); // pixels per second squared

    /// <summary>
    /// Fixed timestep for physics simulation.
    /// </summary>
    public float FixedTimeStep { get; set; } = 1f / 60f;

    /// <summary>
    /// Number of collision iterations.
    /// </summary>
    public int CollisionIterations { get; set; } = 4;

    /// <summary>
    /// The tile map for tile collision.
    /// </summary>
    public TileMap? TileMap
    {
        get => _tileMap;
        set => _tileMap = value;
    }

    /// <summary>
    /// Registers a rigid body.
    /// </summary>
    public void AddBody(RigidBody body)
    {
        if (!_bodies.Contains(body))
        {
            _bodies.Add(body);
        }
    }

    /// <summary>
    /// Unregisters a rigid body.
    /// </summary>
    public void RemoveBody(RigidBody body)
    {
        _bodies.Remove(body);
    }

    /// <summary>
    /// Registers a collider.
    /// </summary>
    public void AddCollider(Collider collider)
    {
        if (!_colliders.Contains(collider))
        {
            _colliders.Add(collider);
        }
    }

    /// <summary>
    /// Unregisters a collider.
    /// </summary>
    public void RemoveCollider(Collider collider)
    {
        _colliders.Remove(collider);
    }

    /// <summary>
    /// Performs a physics step.
    /// </summary>
    public void Step(float deltaTime)
    {
        // Apply forces and integrate velocity
        foreach (var body in _bodies)
        {
            if (!body.IsEnabled || body.IsKinematic) continue;

            // Apply gravity
            if (body.UseGravity)
            {
                var gravity = body.GravityOverride ?? Gravity;
                body.Velocity += gravity * deltaTime;
            }

            // Apply acceleration
            body.Velocity += body.Acceleration * deltaTime;
            body.Acceleration = Vector2D.Zero;

            // Apply drag
            if (body.Drag < 1.0f)
            {
                body.Velocity *= MathF.Pow(body.Drag, deltaTime);
            }

            // Clamp fall speed
            if (body.Velocity.Y > body.MaxFallSpeed)
            {
                body.SetVelocityY(body.MaxFallSpeed);
            }

            // Clamp max speed
            if (body.MaxSpeed < float.MaxValue)
            {
                float speed = body.Velocity.Length();
                if (speed > body.MaxSpeed)
                {
                    body.Velocity = body.Velocity.Normalized() * body.MaxSpeed;
                }
            }

            // Apply freeze constraints
            if (body.FreezeX) body.SetVelocityX(0);
            if (body.FreezeY) body.SetVelocityY(0);

            // Reset grounded state
            body.ResetGroundedState();

            // Move and collide
            MoveAndCollide(body, deltaTime);
        }

        // Detect collisions between colliders
        DetectCollisions();
    }

    private void MoveAndCollide(RigidBody body, float deltaTime)
    {
        var collider = body.Entity.GetComponent<BoxCollider>();
        if (collider == null)
        {
            // No collider, just move
            body.Transform.Position += body.Velocity * deltaTime;
            return;
        }

        // Move in steps for better collision detection
        Vector2D totalMovement = body.Velocity * deltaTime;
        Vector2D remainingMovement = totalMovement;

        for (int i = 0; i < CollisionIterations && remainingMovement.LengthSquared() > 0.0001f; i++)
        {
            Vector2D step = remainingMovement / (CollisionIterations - i);

            // Try moving on X axis
            if (step.X != 0)
            {
                body.Transform.Position += new Vector2D(step.X, 0);
                
                if (CheckTileCollision(collider, out var hitX))
                {
                    // Resolve collision
                    body.Transform.Position -= new Vector2D(step.X, 0);
                    
                    // Snap to tile edge
                    if (step.X > 0)
                    {
                        body.Transform.Position = new Vector2D(
                            hitX.Left - collider.Size.X / 2 - collider.Offset.X - 0.01f,
                            body.Transform.Position.Y
                        );
                        body.IsTouchingWallRight = true;
                    }
                    else
                    {
                        body.Transform.Position = new Vector2D(
                            hitX.Right + collider.Size.X / 2 - collider.Offset.X + 0.01f,
                            body.Transform.Position.Y
                        );
                        body.IsTouchingWallLeft = true;
                    }
                    
                    body.SetVelocityX(0);
                    remainingMovement.X = 0;
                }
            }

            // Try moving on Y axis
            if (step.Y != 0)
            {
                body.Transform.Position += new Vector2D(0, step.Y);
                
                if (CheckTileCollision(collider, out var hitY))
                {
                    body.Transform.Position -= new Vector2D(0, step.Y);
                    
                    if (step.Y > 0)
                    {
                        body.Transform.Position = new Vector2D(
                            body.Transform.Position.X,
                            hitY.Top - collider.Size.Y / 2 - collider.Offset.Y - 0.01f
                        );
                        body.IsGrounded = true;
                    }
                    else
                    {
                        body.Transform.Position = new Vector2D(
                            body.Transform.Position.X,
                            hitY.Bottom + collider.Size.Y / 2 - collider.Offset.Y + 0.01f
                        );
                        body.IsTouchingCeiling = true;
                    }
                    
                    body.SetVelocityY(0);
                    remainingMovement.Y = 0;
                }
            }

            remainingMovement -= step;
        }
    }

    private bool CheckTileCollision(BoxCollider collider, out RectangleF hitTile)
    {
        hitTile = RectangleF.Empty;
        
        if (_tileMap?.TileSet == null) return false;

        var bounds = collider.Bounds;
        var (startX, startY) = _tileMap.WorldToTile(bounds.TopLeft);
        var (endX, endY) = _tileMap.WorldToTile(bounds.BottomRight);

        startX = Math.Max(0, startX);
        startY = Math.Max(0, startY);
        endX = Math.Min(_tileMap.Width - 1, endX);
        endY = Math.Min(_tileMap.Height - 1, endY);

        for (int y = startY; y <= endY; y++)
        {
            for (int x = startX; x <= endX; x++)
            {
                // Check all layers
                foreach (var layer in _tileMap.Layers)
                {
                    int tileId = layer.GetTile(x, y);
                    if (tileId < 0) continue;

                    var tileDef = _tileMap.TileSet.Tiles.GetValueOrDefault(tileId);
                    if (tileDef == null || !tileDef.IsSolid) continue;

                    var tileBounds = _tileMap.GetTileBounds(x, y);
                    if (bounds.Intersects(tileBounds))
                    {
                        hitTile = tileBounds;
                        return true;
                    }
                }
            }
        }

        return false;
    }

    private void DetectCollisions()
    {
        _currentCollisions.Clear();

        // Check all collider pairs
        for (int i = 0; i < _colliders.Count; i++)
        {
            var a = _colliders[i];
            if (!a.IsEnabled) continue;

            for (int j = i + 1; j < _colliders.Count; j++)
            {
                var b = _colliders[j];
                if (!b.IsEnabled) continue;

                if (!a.CanCollideWith(b)) continue;

                if (a.Intersects(b))
                {
                    var key = (a, b);
                    _currentCollisions[key] = true;

                    bool wasColliding = _previousCollisions.ContainsKey(key);

                    if (a.IsTrigger || b.IsTrigger)
                    {
                        // Trigger collision
                        if (!wasColliding)
                        {
                            a.RaiseTriggerEnter(b);
                            b.RaiseTriggerEnter(a);
                        }
                        else
                        {
                            a.RaiseTriggerStay(b);
                            b.RaiseTriggerStay(a);
                        }
                    }
                    else
                    {
                        // Physical collision
                        var collision = CalculateCollision(a, b);
                        var reverseCollision = new Collision
                        {
                            Other = a,
                            ContactPoint = collision.ContactPoint,
                            Normal = -collision.Normal,
                            Penetration = collision.Penetration,
                            Side = GetOppositeSide(collision.Side)
                        };

                        if (!wasColliding)
                        {
                            a.RaiseCollisionEnter(collision);
                            b.RaiseCollisionEnter(reverseCollision);
                        }
                        else
                        {
                            a.RaiseCollisionStay(collision);
                            b.RaiseCollisionStay(reverseCollision);
                        }
                    }
                }
            }
        }

        // Check for ended collisions
        foreach (var key in _previousCollisions.Keys)
        {
            if (!_currentCollisions.ContainsKey(key))
            {
                var (a, b) = key;
                if (a.IsTrigger || b.IsTrigger)
                {
                    a.RaiseTriggerExit(b);
                    b.RaiseTriggerExit(a);
                }
                else
                {
                    a.RaiseCollisionExit(new Collision { Other = b });
                    b.RaiseCollisionExit(new Collision { Other = a });
                }
            }
        }

        // Swap collision sets
        _previousCollisions.Clear();
        foreach (var kvp in _currentCollisions)
        {
            _previousCollisions[kvp.Key] = kvp.Value;
        }
    }

    private Collision CalculateCollision(Collider a, Collider b)
    {
        var boundsA = a.Bounds;
        var boundsB = b.Bounds;

        // Calculate overlap
        float overlapX = Math.Min(boundsA.Right, boundsB.Right) - Math.Max(boundsA.Left, boundsB.Left);
        float overlapY = Math.Min(boundsA.Bottom, boundsB.Bottom) - Math.Max(boundsA.Top, boundsB.Top);

        Vector2D normal;
        float penetration;
        CollisionSide side;

        if (overlapX < overlapY)
        {
            penetration = overlapX;
            if (boundsA.Center.X < boundsB.Center.X)
            {
                normal = Vector2D.Right;
                side = CollisionSide.Right;
            }
            else
            {
                normal = Vector2D.Left;
                side = CollisionSide.Left;
            }
        }
        else
        {
            penetration = overlapY;
            if (boundsA.Center.Y < boundsB.Center.Y)
            {
                normal = Vector2D.Down;
                side = CollisionSide.Bottom;
            }
            else
            {
                normal = Vector2D.Up;
                side = CollisionSide.Top;
            }
        }

        return new Collision
        {
            Other = b,
            Normal = normal,
            Penetration = penetration,
            Side = side,
            ContactPoint = (boundsA.Center + boundsB.Center) / 2
        };
    }

    private CollisionSide GetOppositeSide(CollisionSide side) => side switch
    {
        CollisionSide.Top => CollisionSide.Bottom,
        CollisionSide.Bottom => CollisionSide.Top,
        CollisionSide.Left => CollisionSide.Right,
        CollisionSide.Right => CollisionSide.Left,
        _ => CollisionSide.None
    };

    /// <summary>
    /// Performs a raycast.
    /// </summary>
    public RaycastHit? Raycast(Vector2D origin, Vector2D direction, float maxDistance, CollisionLayer mask = CollisionLayer.All)
    {
        direction = direction.Normalized();
        RaycastHit? closestHit = null;
        float closestDistance = maxDistance;

        foreach (var collider in _colliders)
        {
            if (!collider.IsEnabled) continue;
            if ((collider.Layer & mask) == 0) continue;

            var hit = RaycastCollider(origin, direction, maxDistance, collider);
            if (hit.HasValue && hit.Value.Distance < closestDistance)
            {
                closestHit = hit;
                closestDistance = hit.Value.Distance;
            }
        }

        return closestHit;
    }

    private RaycastHit? RaycastCollider(Vector2D origin, Vector2D direction, float maxDistance, Collider collider)
    {
        if (collider is BoxCollider box)
        {
            return RaycastAABB(origin, direction, maxDistance, box.Bounds, collider);
        }
        return null;
    }

    private RaycastHit? RaycastAABB(Vector2D origin, Vector2D direction, float maxDistance, RectangleF bounds, Collider collider)
    {
        float tMin = 0;
        float tMax = maxDistance;
        Vector2D normal = Vector2D.Zero;

        // X axis
        if (MathF.Abs(direction.X) < 0.0001f)
        {
            if (origin.X < bounds.Left || origin.X > bounds.Right)
                return null;
        }
        else
        {
            float t1 = (bounds.Left - origin.X) / direction.X;
            float t2 = (bounds.Right - origin.X) / direction.X;
            
            if (t1 > t2) (t1, t2) = (t2, t1);
            
            if (t1 > tMin) { tMin = t1; normal = direction.X > 0 ? Vector2D.Left : Vector2D.Right; }
            tMax = MathF.Min(tMax, t2);
            
            if (tMin > tMax) return null;
        }

        // Y axis
        if (MathF.Abs(direction.Y) < 0.0001f)
        {
            if (origin.Y < bounds.Top || origin.Y > bounds.Bottom)
                return null;
        }
        else
        {
            float t1 = (bounds.Top - origin.Y) / direction.Y;
            float t2 = (bounds.Bottom - origin.Y) / direction.Y;
            
            if (t1 > t2) (t1, t2) = (t2, t1);
            
            if (t1 > tMin) { tMin = t1; normal = direction.Y > 0 ? Vector2D.Up : Vector2D.Down; }
            tMax = MathF.Min(tMax, t2);
            
            if (tMin > tMax) return null;
        }

        if (tMin < 0) return null;

        return new RaycastHit
        {
            Collider = collider,
            Point = origin + direction * tMin,
            Normal = normal,
            Distance = tMin
        };
    }

    /// <summary>
    /// Gets all colliders overlapping a box.
    /// </summary>
    public List<Collider> OverlapBox(RectangleF bounds, CollisionLayer mask = CollisionLayer.All)
    {
        var results = new List<Collider>();
        
        foreach (var collider in _colliders)
        {
            if (!collider.IsEnabled) continue;
            if ((collider.Layer & mask) == 0) continue;
            
            if (collider.Bounds.Intersects(bounds))
            {
                results.Add(collider);
            }
        }

        return results;
    }

    /// <summary>
    /// Gets all colliders overlapping a circle.
    /// </summary>
    public List<Collider> OverlapCircle(Vector2D center, float radius, CollisionLayer mask = CollisionLayer.All)
    {
        var results = new List<Collider>();
        
        foreach (var collider in _colliders)
        {
            if (!collider.IsEnabled) continue;
            if ((collider.Layer & mask) == 0) continue;

            // Simple bounds check first
            var bounds = collider.Bounds;
            var closestX = Math.Clamp(center.X, bounds.Left, bounds.Right);
            var closestY = Math.Clamp(center.Y, bounds.Top, bounds.Bottom);
            
            float distanceSquared = Vector2D.DistanceSquared(center, new Vector2D(closestX, closestY));
            if (distanceSquared < radius * radius)
            {
                results.Add(collider);
            }
        }

        return results;
    }

    /// <summary>
    /// Clears all bodies and colliders.
    /// </summary>
    public void Clear()
    {
        _bodies.Clear();
        _colliders.Clear();
        _previousCollisions.Clear();
        _currentCollisions.Clear();
    }
}
