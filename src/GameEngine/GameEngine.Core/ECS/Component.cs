namespace GameEngine.Core.ECS;

/// <summary>
/// Base class for all components that can be attached to entities.
/// </summary>
public abstract class Component
{
    /// <summary>
    /// The entity this component is attached to.
    /// </summary>
    public Entity Entity { get; internal set; } = null!;

    /// <summary>
    /// Whether this component is enabled.
    /// </summary>
    public bool IsEnabled { get; set; } = true;

    /// <summary>
    /// Shortcut to get the entity's transform.
    /// </summary>
    public Transform Transform => Entity.Transform;

    /// <summary>
    /// Called when the component is first attached to an entity.
    /// </summary>
    public virtual void OnAttach() { }

    /// <summary>
    /// Called when the component is removed from an entity.
    /// </summary>
    public virtual void OnDetach() { }

    /// <summary>
    /// Called when the entity becomes active in the scene.
    /// </summary>
    public virtual void OnActivate() { }

    /// <summary>
    /// Called when the entity becomes inactive.
    /// </summary>
    public virtual void OnDeactivate() { }

    /// <summary>
    /// Called every frame to update the component.
    /// </summary>
    public virtual void Update(GameTime gameTime) { }

    /// <summary>
    /// Called at a fixed timestep for physics updates.
    /// </summary>
    public virtual void FixedUpdate(GameTime gameTime) { }

    /// <summary>
    /// Called after all Update calls have been processed.
    /// </summary>
    public virtual void LateUpdate(GameTime gameTime) { }

    /// <summary>
    /// Gets another component on the same entity.
    /// </summary>
    protected T? GetComponent<T>() where T : Component => Entity.GetComponent<T>();

    /// <summary>
    /// Gets all components of a type on the same entity.
    /// </summary>
    protected IEnumerable<T> GetComponents<T>() where T : Component => Entity.GetComponents<T>();

    /// <summary>
    /// Checks if the entity has a component of the specified type.
    /// </summary>
    protected bool HasComponent<T>() where T : Component => Entity.HasComponent<T>();
}
