namespace GameEngine.Core.ECS;

/// <summary>
/// Represents a game scene containing entities.
/// </summary>
public class Scene
{
    private readonly List<Entity> _entities = new();
    private readonly List<Entity> _entitiesToAdd = new();
    private readonly List<Entity> _entitiesToRemove = new();
    private bool _isUpdating;

    /// <summary>
    /// Name of the scene.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Whether the scene is currently active.
    /// </summary>
    public bool IsActive { get; private set; }

    /// <summary>
    /// All entities in the scene.
    /// </summary>
    public IReadOnlyList<Entity> Entities => _entities;

    /// <summary>
    /// Called when the scene is loaded.
    /// </summary>
    public virtual void OnLoad() { }

    /// <summary>
    /// Called when the scene is unloaded.
    /// </summary>
    public virtual void OnUnload() { }

    /// <summary>
    /// Called when the scene becomes active.
    /// </summary>
    public virtual void OnActivate()
    {
        IsActive = true;
    }

    /// <summary>
    /// Called when the scene becomes inactive.
    /// </summary>
    public virtual void OnDeactivate()
    {
        IsActive = false;
    }

    /// <summary>
    /// Creates a new entity and adds it to the scene.
    /// </summary>
    public Entity CreateEntity(string? name = null, string? tag = null)
    {
        var entity = new Entity
        {
            Name = name ?? string.Empty,
            Tag = tag ?? string.Empty
        };
        AddEntity(entity);
        return entity;
    }

    /// <summary>
    /// Adds an existing entity to the scene.
    /// </summary>
    public void AddEntity(Entity entity)
    {
        if (entity.Scene != null)
        {
            throw new InvalidOperationException("Entity is already in a scene.");
        }

        entity.Scene = this;

        if (_isUpdating)
        {
            _entitiesToAdd.Add(entity);
        }
        else
        {
            _entities.Add(entity);
        }
    }

    /// <summary>
    /// Removes an entity from the scene.
    /// </summary>
    public void RemoveEntity(Entity entity)
    {
        if (entity.Scene != this)
        {
            return;
        }

        entity.Scene = null;

        if (_isUpdating)
        {
            _entitiesToRemove.Add(entity);
        }
        else
        {
            _entities.Remove(entity);
        }
    }

    /// <summary>
    /// Finds an entity by name.
    /// </summary>
    public Entity? FindEntity(string name)
    {
        foreach (var entity in _entities)
        {
            if (entity.Name == name)
                return entity;
        }
        return null;
    }

    /// <summary>
    /// Finds all entities with the specified tag.
    /// </summary>
    public IEnumerable<Entity> FindEntitiesByTag(string tag)
    {
        foreach (var entity in _entities)
        {
            if (entity.Tag == tag)
                yield return entity;
        }
    }

    /// <summary>
    /// Finds the first entity with the specified tag.
    /// </summary>
    public Entity? FindEntityByTag(string tag)
    {
        foreach (var entity in _entities)
        {
            if (entity.Tag == tag)
                return entity;
        }
        return null;
    }

    /// <summary>
    /// Finds all entities with a specific component type.
    /// </summary>
    public IEnumerable<Entity> FindEntitiesWithComponent<T>() where T : Component
    {
        foreach (var entity in _entities)
        {
            if (entity.HasComponent<T>())
                yield return entity;
        }
    }

    /// <summary>
    /// Gets all components of a type in the scene.
    /// </summary>
    public IEnumerable<T> GetAllComponents<T>() where T : Component
    {
        foreach (var entity in _entities)
        {
            foreach (var component in entity.GetComponents<T>())
            {
                yield return component;
            }
        }
    }

    /// <summary>
    /// Updates the scene and all entities.
    /// </summary>
    public virtual void Update(GameTime gameTime)
    {
        if (!IsActive) return;

        _isUpdating = true;

        foreach (var entity in _entities)
        {
            entity.Update(gameTime);
        }

        _isUpdating = false;

        ProcessPendingEntityChanges();
    }

    /// <summary>
    /// Fixed update for physics.
    /// </summary>
    public virtual void FixedUpdate(GameTime gameTime)
    {
        if (!IsActive) return;

        _isUpdating = true;

        foreach (var entity in _entities)
        {
            entity.FixedUpdate(gameTime);
        }

        _isUpdating = false;

        ProcessPendingEntityChanges();
    }

    /// <summary>
    /// Late update after all regular updates.
    /// </summary>
    public virtual void LateUpdate(GameTime gameTime)
    {
        if (!IsActive) return;

        _isUpdating = true;

        foreach (var entity in _entities)
        {
            entity.LateUpdate(gameTime);
        }

        _isUpdating = false;

        ProcessPendingEntityChanges();
    }

    private void ProcessPendingEntityChanges()
    {
        foreach (var entity in _entitiesToAdd)
        {
            _entities.Add(entity);
        }
        _entitiesToAdd.Clear();

        foreach (var entity in _entitiesToRemove)
        {
            _entities.Remove(entity);
        }
        _entitiesToRemove.Clear();
    }

    /// <summary>
    /// Clears all entities from the scene.
    /// </summary>
    public void Clear()
    {
        foreach (var entity in _entities.ToList())
        {
            entity.Destroy();
        }
        _entities.Clear();
        _entitiesToAdd.Clear();
        _entitiesToRemove.Clear();
    }
}
