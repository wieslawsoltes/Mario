using Avalonia.Input;

namespace GameEngine.Input;

/// <summary>
/// Input state for a single key or button.
/// </summary>
public struct InputState
{
    public bool IsDown;
    public bool WasDown;

    public readonly bool IsPressed => IsDown && !WasDown;
    public readonly bool IsReleased => !IsDown && WasDown;
}

/// <summary>
/// Input action binding.
/// </summary>
public class InputAction
{
    public string Name { get; set; } = string.Empty;
    public List<Key> KeyboardBindings { get; } = new();
    public bool IsDown { get; internal set; }
    public bool WasDown { get; internal set; }

    public bool IsPressed => IsDown && !WasDown;
    public bool IsReleased => !IsDown && WasDown;

    public InputAction() { }

    public InputAction(string name, params Key[] keys)
    {
        Name = name;
        KeyboardBindings.AddRange(keys);
    }
}

/// <summary>
/// Manages input from keyboard and other devices.
/// </summary>
public class InputManager
{
    private readonly Dictionary<Key, InputState> _keyStates = new();
    private readonly Dictionary<string, InputAction> _actions = new();
    private readonly HashSet<Key> _currentFrameKeys = new();
    private readonly HashSet<Key> _previousFrameKeys = new();

    /// <summary>
    /// All registered input actions.
    /// </summary>
    public IReadOnlyDictionary<string, InputAction> Actions => _actions;

    /// <summary>
    /// Registers a new input action.
    /// </summary>
    public InputAction RegisterAction(string name, params Key[] keys)
    {
        var action = new InputAction(name, keys);
        _actions[name] = action;
        return action;
    }

    /// <summary>
    /// Gets an input action by name.
    /// </summary>
    public InputAction? GetAction(string name)
    {
        _actions.TryGetValue(name, out var action);
        return action;
    }

    /// <summary>
    /// Checks if a key is currently held down.
    /// </summary>
    public bool IsKeyDown(Key key)
    {
        return _currentFrameKeys.Contains(key);
    }

    /// <summary>
    /// Checks if a key was just pressed this frame.
    /// </summary>
    public bool IsKeyPressed(Key key)
    {
        return _currentFrameKeys.Contains(key) && !_previousFrameKeys.Contains(key);
    }

    /// <summary>
    /// Checks if a key was just released this frame.
    /// </summary>
    public bool IsKeyReleased(Key key)
    {
        return !_currentFrameKeys.Contains(key) && _previousFrameKeys.Contains(key);
    }

    /// <summary>
    /// Checks if an action is currently held down.
    /// </summary>
    public bool IsActionDown(string actionName)
    {
        if (_actions.TryGetValue(actionName, out var action))
        {
            return action.IsDown;
        }
        return false;
    }

    /// <summary>
    /// Checks if an action was just pressed this frame.
    /// </summary>
    public bool IsActionPressed(string actionName)
    {
        if (_actions.TryGetValue(actionName, out var action))
        {
            return action.IsPressed;
        }
        return false;
    }

    /// <summary>
    /// Checks if an action was just released this frame.
    /// </summary>
    public bool IsActionReleased(string actionName)
    {
        if (_actions.TryGetValue(actionName, out var action))
        {
            return action.IsReleased;
        }
        return false;
    }

    /// <summary>
    /// Gets the horizontal axis value (-1 to 1).
    /// </summary>
    public float GetHorizontalAxis()
    {
        float value = 0;
        if (IsActionDown("Left") || IsKeyDown(Key.Left) || IsKeyDown(Key.A))
            value -= 1;
        if (IsActionDown("Right") || IsKeyDown(Key.Right) || IsKeyDown(Key.D))
            value += 1;
        return value;
    }

    /// <summary>
    /// Gets the vertical axis value (-1 to 1).
    /// </summary>
    public float GetVerticalAxis()
    {
        float value = 0;
        if (IsActionDown("Up") || IsKeyDown(Key.Up) || IsKeyDown(Key.W))
            value -= 1;
        if (IsActionDown("Down") || IsKeyDown(Key.Down) || IsKeyDown(Key.S))
            value += 1;
        return value;
    }

    /// <summary>
    /// Called when a key is pressed.
    /// </summary>
    public void OnKeyDown(Key key)
    {
        _currentFrameKeys.Add(key);
    }

    /// <summary>
    /// Called when a key is released.
    /// </summary>
    public void OnKeyUp(Key key)
    {
        _currentFrameKeys.Remove(key);
    }

    /// <summary>
    /// Updates the input state. Call at the end of each frame.
    /// </summary>
    public void Update()
    {
        // Update action states
        foreach (var action in _actions.Values)
        {
            action.WasDown = action.IsDown;
            action.IsDown = false;

            foreach (var key in action.KeyboardBindings)
            {
                if (_currentFrameKeys.Contains(key))
                {
                    action.IsDown = true;
                    break;
                }
            }
        }

        // Copy current keys to previous
        _previousFrameKeys.Clear();
        foreach (var key in _currentFrameKeys)
        {
            _previousFrameKeys.Add(key);
        }
    }

    /// <summary>
    /// Clears all input state.
    /// </summary>
    public void Clear()
    {
        _currentFrameKeys.Clear();
        _previousFrameKeys.Clear();
        foreach (var action in _actions.Values)
        {
            action.IsDown = false;
            action.WasDown = false;
        }
    }

    /// <summary>
    /// Sets up default Mario game controls.
    /// </summary>
    public void SetupMarioControls()
    {
        RegisterAction("Left", Key.Left, Key.A);
        RegisterAction("Right", Key.Right, Key.D);
        RegisterAction("Up", Key.Up, Key.W);
        RegisterAction("Down", Key.Down, Key.S);
        RegisterAction("Jump", Key.Space, Key.Z, Key.Up, Key.W);
        RegisterAction("Run", Key.LeftShift, Key.X);
        RegisterAction("Fire", Key.LeftShift, Key.X);
        RegisterAction("Pause", Key.Escape, Key.P);
        RegisterAction("Start", Key.Enter);
    }
}
