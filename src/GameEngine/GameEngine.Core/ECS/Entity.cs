namespace GameEngine.Core.ECS;

/// <summary>
/// Represents a game object that can contain components.
/// </summary>
public class Entity
{
    private readonly List<Component> _components = new();
    private readonly Dictionary<Type, Component> _componentCache = new();
    private bool _isActive = true;
    private Scene? _scene;

    /// <summary>
    /// Unique identifier for this entity.
    /// </summary>
    public Guid Id { get; } = Guid.NewGuid();

    /// <summary>
    /// Optional tag for identifying entities.
    /// </summary>
    public string Tag { get; set; } = string.Empty;

    /// <summary>
    /// Optional name for debugging.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// The transform component (always present).
    /// </summary>
    public Transform Transform { get; } = new();

    /// <summary>
    /// Whether this entity is active and should be updated/rendered.
    /// </summary>
    public bool IsActive
    {
        get => _isActive;
        set
        {
            if (_isActive != value)
            {
                _isActive = value;
                foreach (var component in _components)
                {
                    if (value)
                        component.OnActivate();
                    else
                        component.OnDeactivate();
                }
            }
        }
    }

    /// <summary>
    /// The scene this entity belongs to.
    /// </summary>
    public Scene? Scene
    {
        get => _scene;
        internal set => _scene = value;
    }

    /// <summary>
    /// All components attached to this entity.
    /// </summary>
    public IReadOnlyList<Component> Components => _components;

    /// <summary>
    /// Layer for collision filtering and rendering order.
    /// </summary>
    public int Layer { get; set; }

    /// <summary>
    /// Z-order for rendering (higher = rendered on top).
    /// </summary>
    public int ZOrder { get; set; }

    /// <summary>
    /// Parent entity for hierarchical relationships.
    /// </summary>
    public Entity? Parent
    {
        get => _parent;
        set
        {
            if (_parent != value)
            {
                _parent?._children.Remove(this);
                _parent = value;
                _parent?._children.Add(this);
                Transform.Parent = value?.Transform;
            }
        }
    }
    private Entity? _parent;
    private readonly List<Entity> _children = new();

    /// <summary>
    /// Child entities.
    /// </summary>
    public IReadOnlyList<Entity> Children => _children;

    /// <summary>
    /// Adds a new component of the specified type.
    /// </summary>
    public T AddComponent<T>() where T : Component, new()
    {
        var component = new T();
        AddComponent(component);
        return component;
    }

    /// <summary>
    /// Adds an existing component instance.
    /// </summary>
    public void AddComponent(Component component)
    {
        if (component.Entity != null!)
        {
            throw new InvalidOperationException("Component is already attached to an entity.");
        }

        component.Entity = this;
        _components.Add(component);
        
        // Cache by type for quick lookup
        var type = component.GetType();
        _componentCache[type] = component;
        
        component.OnAttach();
        
        if (_isActive)
        {
            component.OnActivate();
        }
    }

    /// <summary>
    /// Gets a component of the specified type.
    /// </summary>
    public T? GetComponent<T>() where T : Component
    {
        var type = typeof(T);
        
        // Check cache first
        if (_componentCache.TryGetValue(type, out var cached))
        {
            return (T)cached;
        }

        // Search through components (for inheritance)
        foreach (var component in _components)
        {
            if (component is T typedComponent)
            {
                _componentCache[type] = component;
                return typedComponent;
            }
        }

        return null;
    }

    /// <summary>
    /// Gets all components of the specified type.
    /// </summary>
    public IEnumerable<T> GetComponents<T>() where T : Component
    {
        foreach (var component in _components)
        {
            if (component is T typedComponent)
            {
                yield return typedComponent;
            }
        }
    }

    /// <summary>
    /// Checks if the entity has a component of the specified type.
    /// </summary>
    public bool HasComponent<T>() where T : Component
    {
        return GetComponent<T>() != null;
    }

    /// <summary>
    /// Removes a component of the specified type.
    /// </summary>
    public bool RemoveComponent<T>() where T : Component
    {
        var component = GetComponent<T>();
        if (component != null)
        {
            return RemoveComponent(component);
        }
        return false;
    }

    /// <summary>
    /// Removes a specific component instance.
    /// </summary>
    public bool RemoveComponent(Component component)
    {
        if (component.Entity != this)
        {
            return false;
        }

        component.OnDeactivate();
        component.OnDetach();
        
        _components.Remove(component);
        _componentCache.Remove(component.GetType());
        component.Entity = null!;
        
        return true;
    }

    /// <summary>
    /// Updates all components.
    /// </summary>
    internal void Update(GameTime gameTime)
    {
        if (!_isActive) return;

        foreach (var component in _components)
        {
            if (component.IsEnabled)
            {
                component.Update(gameTime);
            }
        }
    }

    /// <summary>
    /// Fixed update for all components.
    /// </summary>
    internal void FixedUpdate(GameTime gameTime)
    {
        if (!_isActive) return;

        foreach (var component in _components)
        {
            if (component.IsEnabled)
            {
                component.FixedUpdate(gameTime);
            }
        }
    }

    /// <summary>
    /// Late update for all components.
    /// </summary>
    internal void LateUpdate(GameTime gameTime)
    {
        if (!_isActive) return;

        foreach (var component in _components)
        {
            if (component.IsEnabled)
            {
                component.LateUpdate(gameTime);
            }
        }
    }

    /// <summary>
    /// Destroys this entity and removes it from the scene.
    /// </summary>
    public void Destroy()
    {
        // Destroy children first
        foreach (var child in _children.ToList())
        {
            child.Destroy();
        }

        // Remove from parent
        Parent = null;

        // Detach all components
        foreach (var component in _components.ToList())
        {
            RemoveComponent(component);
        }

        // Remove from scene
        _scene?.RemoveEntity(this);
    }

    /// <summary>
    /// Finds a child entity by name.
    /// </summary>
    public Entity? FindChild(string name)
    {
        foreach (var child in _children)
        {
            if (child.Name == name)
                return child;
        }
        return null;
    }

    /// <summary>
    /// Finds a child entity by name recursively.
    /// </summary>
    public Entity? FindChildRecursive(string name)
    {
        foreach (var child in _children)
        {
            if (child.Name == name)
                return child;
            
            var found = child.FindChildRecursive(name);
            if (found != null)
                return found;
        }
        return null;
    }

    public override string ToString()
    {
        return string.IsNullOrEmpty(Name) ? $"Entity({Id})" : $"Entity({Name})";
    }
}
