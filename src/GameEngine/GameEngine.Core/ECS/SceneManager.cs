namespace GameEngine.Core.ECS;

/// <summary>
/// Manages scene loading and transitions.
/// </summary>
public class SceneManager
{
    private readonly Dictionary<string, Scene> _scenes = new();
    private Scene? _currentScene;
    private Scene? _nextScene;
    private bool _isTransitioning;

    /// <summary>
    /// Event raised when a scene is loaded.
    /// </summary>
    public event Action<Scene>? SceneLoaded;

    /// <summary>
    /// Event raised when a scene is unloaded.
    /// </summary>
    public event Action<Scene>? SceneUnloaded;

    /// <summary>
    /// The currently active scene.
    /// </summary>
    public Scene? CurrentScene => _currentScene;

    /// <summary>
    /// Registers a scene with a name.
    /// </summary>
    public void RegisterScene(string name, Scene scene)
    {
        scene.Name = name;
        _scenes[name] = scene;
    }

    /// <summary>
    /// Unregisters a scene.
    /// </summary>
    public bool UnregisterScene(string name)
    {
        return _scenes.Remove(name);
    }

    /// <summary>
    /// Gets a registered scene by name.
    /// </summary>
    public Scene? GetScene(string name)
    {
        _scenes.TryGetValue(name, out var scene);
        return scene;
    }

    /// <summary>
    /// Loads a scene by name.
    /// </summary>
    public void LoadScene(string name)
    {
        if (!_scenes.TryGetValue(name, out var scene))
        {
            throw new ArgumentException($"Scene '{name}' is not registered.", nameof(name));
        }
        LoadScene(scene);
    }

    /// <summary>
    /// Loads a scene directly.
    /// </summary>
    public void LoadScene(Scene scene)
    {
        if (_isTransitioning)
        {
            // Queue the scene for loading after current transition
            _nextScene = scene;
            return;
        }

        _isTransitioning = true;

        // Unload current scene
        if (_currentScene != null)
        {
            _currentScene.OnDeactivate();
            _currentScene.OnUnload();
            SceneUnloaded?.Invoke(_currentScene);
        }

        // Load new scene
        _currentScene = scene;
        _currentScene.OnLoad();
        _currentScene.OnActivate();
        SceneLoaded?.Invoke(_currentScene);

        _isTransitioning = false;

        // Process queued scene if any
        if (_nextScene != null)
        {
            var next = _nextScene;
            _nextScene = null;
            LoadScene(next);
        }
    }

    /// <summary>
    /// Reloads the current scene.
    /// </summary>
    public void ReloadCurrentScene()
    {
        if (_currentScene != null)
        {
            LoadScene(_currentScene);
        }
    }

    /// <summary>
    /// Updates the current scene.
    /// </summary>
    public void Update(GameTime gameTime)
    {
        _currentScene?.Update(gameTime);
    }

    /// <summary>
    /// Fixed update for the current scene.
    /// </summary>
    public void FixedUpdate(GameTime gameTime)
    {
        _currentScene?.FixedUpdate(gameTime);
    }

    /// <summary>
    /// Late update for the current scene.
    /// </summary>
    public void LateUpdate(GameTime gameTime)
    {
        _currentScene?.LateUpdate(gameTime);
    }

    /// <summary>
    /// Checks if a scene is registered.
    /// </summary>
    public bool HasScene(string name)
    {
        return _scenes.ContainsKey(name);
    }

    /// <summary>
    /// Gets all registered scene names.
    /// </summary>
    public IEnumerable<string> GetSceneNames()
    {
        return _scenes.Keys;
    }
}
