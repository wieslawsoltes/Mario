namespace GameEngine.Core.ECS;

/// <summary>
/// Transform component representing position, rotation, and scale in 2D space.
/// </summary>
public class Transform
{
    private Vector2D _position;
    private float _rotation;
    private Vector2D _scale = Vector2D.One;
    private Transform? _parent;
    private readonly List<Transform> _children = new();
    private bool _isDirty = true;
    private Vector2D _worldPosition;
    private float _worldRotation;
    private Vector2D _worldScale;

    /// <summary>
    /// Local position relative to parent.
    /// </summary>
    public Vector2D Position
    {
        get => _position;
        set
        {
            if (_position != value)
            {
                _position = value;
                SetDirty();
            }
        }
    }

    /// <summary>
    /// Local rotation in radians.
    /// </summary>
    public float Rotation
    {
        get => _rotation;
        set
        {
            if (_rotation != value)
            {
                _rotation = value;
                SetDirty();
            }
        }
    }

    /// <summary>
    /// Local scale.
    /// </summary>
    public Vector2D Scale
    {
        get => _scale;
        set
        {
            if (_scale != value)
            {
                _scale = value;
                SetDirty();
            }
        }
    }

    /// <summary>
    /// Parent transform.
    /// </summary>
    public Transform? Parent
    {
        get => _parent;
        set
        {
            if (_parent != value)
            {
                _parent?._children.Remove(this);
                _parent = value;
                _parent?._children.Add(this);
                SetDirty();
            }
        }
    }

    /// <summary>
    /// Child transforms.
    /// </summary>
    public IReadOnlyList<Transform> Children => _children;

    /// <summary>
    /// World position (accumulated from parent chain).
    /// </summary>
    public Vector2D WorldPosition
    {
        get
        {
            UpdateWorldTransform();
            return _worldPosition;
        }
        set
        {
            if (_parent != null)
            {
                Position = value - _parent.WorldPosition;
            }
            else
            {
                Position = value;
            }
        }
    }

    /// <summary>
    /// World rotation in radians (accumulated from parent chain).
    /// </summary>
    public float WorldRotation
    {
        get
        {
            UpdateWorldTransform();
            return _worldRotation;
        }
        set
        {
            if (_parent != null)
            {
                Rotation = value - _parent.WorldRotation;
            }
            else
            {
                Rotation = value;
            }
        }
    }

    /// <summary>
    /// World scale (accumulated from parent chain).
    /// </summary>
    public Vector2D WorldScale
    {
        get
        {
            UpdateWorldTransform();
            return _worldScale;
        }
    }

    /// <summary>
    /// Forward direction (right vector for 2D).
    /// </summary>
    public Vector2D Forward => Vector2D.FromAngle(WorldRotation);

    /// <summary>
    /// Right direction perpendicular to forward.
    /// </summary>
    public Vector2D Right => Vector2D.Perpendicular(Forward);

    private void SetDirty()
    {
        _isDirty = true;
        foreach (var child in _children)
        {
            child.SetDirty();
        }
    }

    private void UpdateWorldTransform()
    {
        if (!_isDirty) return;

        if (_parent != null)
        {
            _parent.UpdateWorldTransform();
            
            // Apply parent's rotation to our local position
            float cos = MathF.Cos(_parent._worldRotation);
            float sin = MathF.Sin(_parent._worldRotation);
            
            Vector2D rotatedPos = new(
                _position.X * cos - _position.Y * sin,
                _position.X * sin + _position.Y * cos
            );
            
            _worldPosition = _parent._worldPosition + rotatedPos * _parent._worldScale;
            _worldRotation = _parent._worldRotation + _rotation;
            _worldScale = _parent._worldScale * _scale;
        }
        else
        {
            _worldPosition = _position;
            _worldRotation = _rotation;
            _worldScale = _scale;
        }

        _isDirty = false;
    }

    /// <summary>
    /// Translate by an offset in world space.
    /// </summary>
    public void Translate(Vector2D offset)
    {
        Position += offset;
    }

    /// <summary>
    /// Rotate by an angle in radians.
    /// </summary>
    public void Rotate(float angle)
    {
        Rotation += angle;
    }

    /// <summary>
    /// Look at a target position.
    /// </summary>
    public void LookAt(Vector2D target)
    {
        Vector2D direction = target - WorldPosition;
        WorldRotation = direction.Angle();
    }

    /// <summary>
    /// Transform a point from local space to world space.
    /// </summary>
    public Vector2D TransformPoint(Vector2D localPoint)
    {
        UpdateWorldTransform();
        
        float cos = MathF.Cos(_worldRotation);
        float sin = MathF.Sin(_worldRotation);
        
        Vector2D scaled = localPoint * _worldScale;
        Vector2D rotated = new(
            scaled.X * cos - scaled.Y * sin,
            scaled.X * sin + scaled.Y * cos
        );
        
        return _worldPosition + rotated;
    }

    /// <summary>
    /// Transform a point from world space to local space.
    /// </summary>
    public Vector2D InverseTransformPoint(Vector2D worldPoint)
    {
        UpdateWorldTransform();
        
        Vector2D offset = worldPoint - _worldPosition;
        
        float cos = MathF.Cos(-_worldRotation);
        float sin = MathF.Sin(-_worldRotation);
        
        Vector2D rotated = new(
            offset.X * cos - offset.Y * sin,
            offset.X * sin + offset.Y * cos
        );
        
        return rotated / _worldScale;
    }

    /// <summary>
    /// Transform a direction from local space to world space (ignores position).
    /// </summary>
    public Vector2D TransformDirection(Vector2D localDirection)
    {
        UpdateWorldTransform();
        
        float cos = MathF.Cos(_worldRotation);
        float sin = MathF.Sin(_worldRotation);
        
        return new Vector2D(
            localDirection.X * cos - localDirection.Y * sin,
            localDirection.X * sin + localDirection.Y * cos
        );
    }
}
