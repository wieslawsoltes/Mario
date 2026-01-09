namespace Mario.Editor.Commands;

/// <summary>
/// Interface for undoable/redoable commands.
/// </summary>
public interface ICommand
{
    /// <summary>
    /// Description of the command for UI display.
    /// </summary>
    string Description { get; }
    
    /// <summary>
    /// Executes the command.
    /// </summary>
    void Execute();
    
    /// <summary>
    /// Undoes the command.
    /// </summary>
    void Undo();
}

/// <summary>
/// Manages undo/redo command stack for the editor.
/// </summary>
public class CommandManager
{
    private readonly Stack<ICommand> _undoStack = new();
    private readonly Stack<ICommand> _redoStack = new();
    private readonly int _maxHistory;
    private bool _isExecuting;

    /// <summary>
    /// Event raised when the command history changes.
    /// </summary>
    public event Action? OnHistoryChanged;

    /// <summary>
    /// Maximum number of commands to keep in history.
    /// </summary>
    public int MaxHistory => _maxHistory;

    /// <summary>
    /// Whether there are commands that can be undone.
    /// </summary>
    public bool CanUndo => _undoStack.Count > 0;

    /// <summary>
    /// Whether there are commands that can be redone.
    /// </summary>
    public bool CanRedo => _redoStack.Count > 0;

    /// <summary>
    /// Description of the next undo command.
    /// </summary>
    public string? UndoDescription => _undoStack.Count > 0 ? _undoStack.Peek().Description : null;

    /// <summary>
    /// Description of the next redo command.
    /// </summary>
    public string? RedoDescription => _redoStack.Count > 0 ? _redoStack.Peek().Description : null;

    /// <summary>
    /// Number of commands in the undo stack.
    /// </summary>
    public int UndoCount => _undoStack.Count;

    /// <summary>
    /// Number of commands in the redo stack.
    /// </summary>
    public int RedoCount => _redoStack.Count;

    public CommandManager(int maxHistory = 100)
    {
        _maxHistory = maxHistory;
    }

    /// <summary>
    /// Executes a command and adds it to the undo stack.
    /// </summary>
    public void Execute(ICommand command)
    {
        if (_isExecuting) return;
        
        _isExecuting = true;
        try
        {
            command.Execute();
            
            _undoStack.Push(command);
            _redoStack.Clear(); // Clear redo stack on new command
            
            // Limit history size
            if (_undoStack.Count > _maxHistory)
            {
                var tempStack = new Stack<ICommand>();
                for (int i = 0; i < _maxHistory; i++)
                {
                    tempStack.Push(_undoStack.Pop());
                }
                _undoStack.Clear();
                while (tempStack.Count > 0)
                {
                    _undoStack.Push(tempStack.Pop());
                }
            }
            
            OnHistoryChanged?.Invoke();
        }
        finally
        {
            _isExecuting = false;
        }
    }

    /// <summary>
    /// Undoes the last command.
    /// </summary>
    public void Undo()
    {
        if (!CanUndo || _isExecuting) return;
        
        _isExecuting = true;
        try
        {
            var command = _undoStack.Pop();
            command.Undo();
            _redoStack.Push(command);
            OnHistoryChanged?.Invoke();
        }
        finally
        {
            _isExecuting = false;
        }
    }

    /// <summary>
    /// Redoes the last undone command.
    /// </summary>
    public void Redo()
    {
        if (!CanRedo || _isExecuting) return;
        
        _isExecuting = true;
        try
        {
            var command = _redoStack.Pop();
            command.Execute();
            _undoStack.Push(command);
            OnHistoryChanged?.Invoke();
        }
        finally
        {
            _isExecuting = false;
        }
    }

    /// <summary>
    /// Clears all command history.
    /// </summary>
    public void Clear()
    {
        _undoStack.Clear();
        _redoStack.Clear();
        OnHistoryChanged?.Invoke();
    }

    /// <summary>
    /// Gets all commands in the undo stack (most recent first).
    /// </summary>
    public IEnumerable<ICommand> GetUndoHistory()
    {
        return _undoStack.ToArray();
    }

    /// <summary>
    /// Gets all commands in the redo stack (most recent first).
    /// </summary>
    public IEnumerable<ICommand> GetRedoHistory()
    {
        return _redoStack.ToArray();
    }
}

/// <summary>
/// Groups multiple commands into a single undoable unit.
/// </summary>
public class CompositeCommand : ICommand
{
    private readonly List<ICommand> _commands = new();
    
    public string Description { get; }

    public CompositeCommand(string description)
    {
        Description = description;
    }

    public void Add(ICommand command)
    {
        _commands.Add(command);
    }

    public void Execute()
    {
        foreach (var command in _commands)
        {
            command.Execute();
        }
    }

    public void Undo()
    {
        // Undo in reverse order
        for (int i = _commands.Count - 1; i >= 0; i--)
        {
            _commands[i].Undo();
        }
    }
}
