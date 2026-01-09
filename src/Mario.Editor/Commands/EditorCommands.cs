using Mario.Game.Levels;
using System.Text.Json;

namespace Mario.Editor.Commands;

/// <summary>
/// Command for placing or removing a tile.
/// </summary>
public class SetTileCommand : ICommand
{
    private readonly int[,,] _tiles;
    private readonly int _x, _y, _layer;
    private readonly int _newTileIndex;
    private readonly int _oldTileIndex;
    private readonly Action _invalidateAction;

    public string Description => _newTileIndex >= 0 ? $"Place tile at ({_x}, {_y})" : $"Erase tile at ({_x}, {_y})";

    public SetTileCommand(int[,,] tiles, int x, int y, int layer, int newTileIndex, Action invalidateAction)
    {
        _tiles = tiles;
        _x = x;
        _y = y;
        _layer = layer;
        _newTileIndex = newTileIndex;
        _oldTileIndex = tiles[x, y, layer];
        _invalidateAction = invalidateAction;
    }

    public void Execute()
    {
        _tiles[_x, _y, _layer] = _newTileIndex;
        _invalidateAction();
    }

    public void Undo()
    {
        _tiles[_x, _y, _layer] = _oldTileIndex;
        _invalidateAction();
    }
}

/// <summary>
/// Command for filling an area with tiles.
/// </summary>
public class FillTilesCommand : ICommand
{
    private readonly int[,,] _tiles;
    private readonly List<(int x, int y, int oldTile)> _affectedTiles = new();
    private readonly int _layer;
    private readonly int _newTileIndex;
    private readonly Action _invalidateAction;

    public string Description => $"Fill {_affectedTiles.Count} tiles";

    public FillTilesCommand(int[,,] tiles, int startX, int startY, int layer, int newTileIndex, 
        int levelWidth, int levelHeight, Action invalidateAction)
    {
        _tiles = tiles;
        _layer = layer;
        _newTileIndex = newTileIndex;
        _invalidateAction = invalidateAction;

        // Flood fill to find all affected tiles
        int targetTile = tiles[startX, startY, layer];
        if (targetTile == newTileIndex) return;

        var visited = new HashSet<(int, int)>();
        var queue = new Queue<(int x, int y)>();
        queue.Enqueue((startX, startY));

        while (queue.Count > 0)
        {
            var (x, y) = queue.Dequeue();
            
            if (x < 0 || x >= levelWidth || y < 0 || y >= levelHeight) continue;
            if (visited.Contains((x, y))) continue;
            if (tiles[x, y, layer] != targetTile) continue;

            visited.Add((x, y));
            _affectedTiles.Add((x, y, targetTile));

            queue.Enqueue((x + 1, y));
            queue.Enqueue((x - 1, y));
            queue.Enqueue((x, y + 1));
            queue.Enqueue((x, y - 1));
        }
    }

    public void Execute()
    {
        foreach (var (x, y, _) in _affectedTiles)
        {
            _tiles[x, y, _layer] = _newTileIndex;
        }
        _invalidateAction();
    }

    public void Undo()
    {
        foreach (var (x, y, oldTile) in _affectedTiles)
        {
            _tiles[x, y, _layer] = oldTile;
        }
        _invalidateAction();
    }
}

/// <summary>
/// Command for adding an entity.
/// </summary>
public class AddEntityCommand : ICommand
{
    private readonly List<EntityData> _entities;
    private readonly EntityData _entity;
    private readonly Action _invalidateAction;

    public string Description => $"Add {_entity.Type}";

    public AddEntityCommand(List<EntityData> entities, EntityData entity, Action invalidateAction)
    {
        _entities = entities;
        _entity = entity;
        _invalidateAction = invalidateAction;
    }

    public void Execute()
    {
        _entities.Add(_entity);
        _invalidateAction();
    }

    public void Undo()
    {
        _entities.Remove(_entity);
        _invalidateAction();
    }
}

/// <summary>
/// Command for removing an entity.
/// </summary>
public class RemoveEntityCommand : ICommand
{
    private readonly List<EntityData> _entities;
    private readonly EntityData _entity;
    private readonly int _index;
    private readonly Action _invalidateAction;

    public string Description => $"Remove {_entity.Type}";

    public RemoveEntityCommand(List<EntityData> entities, EntityData entity, Action invalidateAction)
    {
        _entities = entities;
        _entity = entity;
        _index = entities.IndexOf(entity);
        _invalidateAction = invalidateAction;
    }

    public void Execute()
    {
        _entities.Remove(_entity);
        _invalidateAction();
    }

    public void Undo()
    {
        if (_index >= 0 && _index < _entities.Count)
            _entities.Insert(_index, _entity);
        else
            _entities.Add(_entity);
        _invalidateAction();
    }
}

/// <summary>
/// Command for moving an entity.
/// </summary>
public class MoveEntityCommand : ICommand
{
    private readonly EntityData _entity;
    private readonly PointData _oldPosition;
    private readonly PointData _newPosition;
    private readonly Action _invalidateAction;

    public string Description => $"Move {_entity.Type}";

    public MoveEntityCommand(EntityData entity, PointData newPosition, Action invalidateAction)
    {
        _entity = entity;
        _oldPosition = new PointData { X = entity.Position.X, Y = entity.Position.Y };
        _newPosition = newPosition;
        _invalidateAction = invalidateAction;
    }

    public void Execute()
    {
        _entity.Position = _newPosition;
        _invalidateAction();
    }

    public void Undo()
    {
        _entity.Position = _oldPosition;
        _invalidateAction();
    }
}

/// <summary>
/// Command for changing entity properties.
/// </summary>
public class ChangePropertyCommand : ICommand
{
    private readonly object _target;
    private readonly string _propertyName;
    private readonly object? _oldValue;
    private readonly object? _newValue;
    private readonly Action _invalidateAction;

    public string Description => $"Change {_propertyName}";

    public ChangePropertyCommand(object target, string propertyName, object? newValue, Action invalidateAction)
    {
        _target = target;
        _propertyName = propertyName;
        _invalidateAction = invalidateAction;
        
        var prop = target.GetType().GetProperty(propertyName);
        _oldValue = prop?.GetValue(target);
        _newValue = newValue;
    }

    public void Execute()
    {
        var prop = _target.GetType().GetProperty(_propertyName);
        prop?.SetValue(_target, _newValue);
        _invalidateAction();
    }

    public void Undo()
    {
        var prop = _target.GetType().GetProperty(_propertyName);
        prop?.SetValue(_target, _oldValue);
        _invalidateAction();
    }
}

/// <summary>
/// Command for resizing the level.
/// </summary>
public class ResizeLevelCommand : ICommand
{
    private readonly LevelData _level;
    private readonly int _oldWidth, _oldHeight;
    private readonly int _newWidth, _newHeight;
    private readonly int[,,] _oldTiles;
    private readonly int[,,] _currentTiles;
    private readonly Action _invalidateAction;

    public string Description => $"Resize level to {_newWidth}x{_newHeight}";

    public ResizeLevelCommand(LevelData level, int[,,] tiles, int newWidth, int newHeight, Action invalidateAction)
    {
        _level = level;
        _currentTiles = tiles;
        _oldWidth = level.Width;
        _oldHeight = level.Height;
        _newWidth = newWidth;
        _newHeight = newHeight;
        _invalidateAction = invalidateAction;

        // Save old tiles
        _oldTiles = new int[_oldWidth, _oldHeight, 3];
        for (int x = 0; x < _oldWidth; x++)
            for (int y = 0; y < _oldHeight; y++)
                for (int l = 0; l < 3; l++)
                    _oldTiles[x, y, l] = tiles[x, y, l];
    }

    public void Execute()
    {
        _level.Width = _newWidth;
        _level.Height = _newHeight;
        _invalidateAction();
    }

    public void Undo()
    {
        _level.Width = _oldWidth;
        _level.Height = _oldHeight;
        
        // Restore old tiles
        for (int x = 0; x < _oldWidth; x++)
            for (int y = 0; y < _oldHeight; y++)
                for (int l = 0; l < 3; l++)
                    _currentTiles[x, y, l] = _oldTiles[x, y, l];
        
        _invalidateAction();
    }
}

/// <summary>
/// Command for clipboard cut operation.
/// </summary>
public class CutCommand : ICommand
{
    private readonly List<EntityData> _entities;
    private readonly List<EntityData> _cutEntities;
    private readonly List<int> _indices;
    private readonly Action<List<EntityData>> _setClipboard;
    private readonly Action _invalidateAction;

    public string Description => $"Cut {_cutEntities.Count} entities";

    public CutCommand(List<EntityData> entities, List<EntityData> selectedEntities, 
        Action<List<EntityData>> setClipboard, Action invalidateAction)
    {
        _entities = entities;
        _cutEntities = selectedEntities.ToList();
        _indices = selectedEntities.Select(e => entities.IndexOf(e)).ToList();
        _setClipboard = setClipboard;
        _invalidateAction = invalidateAction;
    }

    public void Execute()
    {
        _setClipboard(_cutEntities);
        foreach (var entity in _cutEntities)
        {
            _entities.Remove(entity);
        }
        _invalidateAction();
    }

    public void Undo()
    {
        for (int i = 0; i < _cutEntities.Count; i++)
        {
            var index = _indices[i];
            if (index >= 0 && index <= _entities.Count)
                _entities.Insert(index, _cutEntities[i]);
            else
                _entities.Add(_cutEntities[i]);
        }
        _invalidateAction();
    }
}

/// <summary>
/// Command for clipboard paste operation.
/// </summary>
public class PasteCommand : ICommand
{
    private readonly List<EntityData> _entities;
    private readonly List<EntityData> _pastedEntities;
    private readonly Action _invalidateAction;

    public string Description => $"Paste {_pastedEntities.Count} entities";

    public PasteCommand(List<EntityData> entities, List<EntityData> clipboard, 
        float offsetX, float offsetY, Action invalidateAction)
    {
        _entities = entities;
        _invalidateAction = invalidateAction;
        
        // Create copies with offset
        _pastedEntities = clipboard.Select(e => new EntityData
        {
            Type = e.Type,
            Position = new PointData { X = e.Position.X + offsetX, Y = e.Position.Y + offsetY },
            Properties = e.Properties != null ? new Dictionary<string, JsonElement>(e.Properties) : new()
        }).ToList();
    }

    public void Execute()
    {
        _entities.AddRange(_pastedEntities);
        _invalidateAction();
    }

    public void Undo()
    {
        foreach (var entity in _pastedEntities)
        {
            _entities.Remove(entity);
        }
        _invalidateAction();
    }
}
