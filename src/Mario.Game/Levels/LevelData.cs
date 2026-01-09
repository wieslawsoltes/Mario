using System.Text.Json;
using System.Text.Json.Serialization;
using GameEngine.Core;
using GameEngine.Core.ECS;
using GameEngine.Rendering;

namespace Mario.Game.Levels;

/// <summary>
/// Level data model for serialization/deserialization.
/// </summary>
public class LevelData
{
    /// <summary>
    /// Level identifier (e.g., "1-1").
    /// </summary>
    public string Id { get; set; } = "";

    /// <summary>
    /// Level name.
    /// </summary>
    public string Name { get; set; } = "";

    /// <summary>
    /// World number (1-8).
    /// </summary>
    public int World { get; set; }

    /// <summary>
    /// Level number within world (1-4).
    /// </summary>
    public int Level { get; set; }

    /// <summary>
    /// Level width in tiles.
    /// </summary>
    public int Width { get; set; }

    /// <summary>
    /// Level height in tiles.
    /// </summary>
    public int Height { get; set; }

    /// <summary>
    /// Level type.
    /// </summary>
    public LevelType Type { get; set; }

    /// <summary>
    /// Time limit in seconds.
    /// </summary>
    public int TimeLimit { get; set; } = 400;

    /// <summary>
    /// Background color or sky type.
    /// </summary>
    public string Background { get; set; } = "sky";

    /// <summary>
    /// Music track name.
    /// </summary>
    public string Music { get; set; } = "overworld";

    /// <summary>
    /// Player spawn position.
    /// </summary>
    public PointData PlayerSpawn { get; set; } = new();

    /// <summary>
    /// Tile layers (background, main, foreground).
    /// </summary>
    public List<TileLayerData> TileLayers { get; set; } = new();

    /// <summary>
    /// Entity placements.
    /// </summary>
    public List<EntityData> Entities { get; set; } = new();

    /// <summary>
    /// Warp connections.
    /// </summary>
    public List<WarpData> Warps { get; set; } = new();
}

/// <summary>
/// Tile layer data.
/// </summary>
public class TileLayerData
{
    /// <summary>
    /// Layer name.
    /// </summary>
    public string Name { get; set; } = "";

    /// <summary>
    /// Z-order for rendering.
    /// </summary>
    public int ZOrder { get; set; }

    /// <summary>
    /// Tile data as comma-separated indices (-1 = empty).
    /// </summary>
    public string Tiles { get; set; } = "";

    /// <summary>
    /// Parse tiles into 2D array.
    /// </summary>
    public int[,] ParseTiles(int width, int height)
    {
        var result = new int[width, height];
        var values = Tiles.Split(',');
        
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                int index = y * width + x;
                if (index < values.Length && int.TryParse(values[index].Trim(), out int tile))
                {
                    result[x, y] = tile;
                }
                else
                {
                    result[x, y] = -1;
                }
            }
        }
        
        return result;
    }
}

/// <summary>
/// Entity placement data.
/// </summary>
public class EntityData
{
    /// <summary>
    /// Entity type identifier.
    /// </summary>
    public string Type { get; set; } = "";

    /// <summary>
    /// Position in pixels.
    /// </summary>
    public PointData Position { get; set; } = new();

    /// <summary>
    /// Additional properties.
    /// </summary>
    public Dictionary<string, JsonElement> Properties { get; set; } = new();
}

/// <summary>
/// Point data for JSON serialization.
/// </summary>
public class PointData
{
    public float X { get; set; }
    public float Y { get; set; }

    public Vector2D ToVector() => new(X, Y);
    
    public static PointData FromVector(Vector2D v) => new() { X = v.X, Y = v.Y };
}

/// <summary>
/// Warp connection data.
/// </summary>
public class WarpData
{
    /// <summary>
    /// Source pipe/door position.
    /// </summary>
    public PointData Source { get; set; } = new();

    /// <summary>
    /// Target level ID (empty = same level).
    /// </summary>
    public string TargetLevel { get; set; } = "";

    /// <summary>
    /// Target position.
    /// </summary>
    public PointData Target { get; set; } = new();

    /// <summary>
    /// Entry direction (down, up, left, right).
    /// </summary>
    public string EntryDirection { get; set; } = "down";
}

/// <summary>
/// Level manager handles loading and managing level data.
/// </summary>
public class LevelManager
{
    private readonly Dictionary<string, LevelData> _levelCache = new();
    private readonly string _levelsPath;
    private LevelData? _currentLevel;
    private Scene? _currentScene;

    private readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    /// <summary>
    /// Current level data.
    /// </summary>
    public LevelData? CurrentLevel => _currentLevel;

    public LevelManager(string levelsPath)
    {
        _levelsPath = levelsPath;
    }

    /// <summary>
    /// Loads level data from file.
    /// </summary>
    public async Task<LevelData?> LoadLevelAsync(string levelId)
    {
        if (_levelCache.TryGetValue(levelId, out var cached))
        {
            return cached;
        }

        string path = Path.Combine(_levelsPath, $"{levelId}.json");
        if (!File.Exists(path))
        {
            return null;
        }

        try
        {
            string json = await File.ReadAllTextAsync(path);
            var level = JsonSerializer.Deserialize<LevelData>(json, _jsonOptions);
            
            if (level != null)
            {
                _levelCache[levelId] = level;
            }
            
            return level;
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// Loads level data synchronously.
    /// </summary>
    public LevelData? LoadLevel(string levelId)
    {
        if (_levelCache.TryGetValue(levelId, out var cached))
        {
            return cached;
        }

        string path = Path.Combine(_levelsPath, $"{levelId}.json");
        if (!File.Exists(path))
        {
            return null;
        }

        try
        {
            string json = File.ReadAllText(path);
            var level = JsonSerializer.Deserialize<LevelData>(json, _jsonOptions);
            
            if (level != null)
            {
                _levelCache[levelId] = level;
            }
            
            return level;
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// Saves level data to file.
    /// </summary>
    public async Task SaveLevelAsync(LevelData level)
    {
        string path = Path.Combine(_levelsPath, $"{level.Id}.json");
        string json = JsonSerializer.Serialize(level, _jsonOptions);
        
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await File.WriteAllTextAsync(path, json);
        
        _levelCache[level.Id] = level;
    }

    /// <summary>
    /// Saves level data synchronously.
    /// </summary>
    public void SaveLevel(LevelData level)
    {
        string path = Path.Combine(_levelsPath, $"{level.Id}.json");
        string json = JsonSerializer.Serialize(level, _jsonOptions);
        
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, json);
        
        _levelCache[level.Id] = level;
    }

    /// <summary>
    /// Creates a scene from level data.
    /// </summary>
    public Scene BuildLevelScene(LevelData level, SceneManager sceneManager)
    {
        _currentLevel = level;
        
        var scene = new Scene { Name = $"Level_{level.Id}" };
        _currentScene = scene;
        
        // Build tilemap
        BuildTileMap(scene, level);
        
        // Spawn entities
        SpawnEntities(scene, level);
        
        return scene;
    }

    private void BuildTileMap(Scene scene, LevelData level)
    {
        var tileMapEntity = scene.CreateEntity("TileMap");
        
        // Create tilemap for the level
        var tileMap = new TileMap(level.Width, level.Height);
        
        // Create layers from level data
        foreach (var layerData in level.TileLayers)
        {
            var layer = tileMap.CreateLayer(layerData.Name);
            layer.ZOrder = layerData.ZOrder;
            
            var tiles = layerData.ParseTiles(level.Width, level.Height);
            
            // Set tiles
            for (int x = 0; x < level.Width; x++)
            {
                for (int y = 0; y < level.Height; y++)
                {
                    int tileIndex = tiles[x, y];
                    if (tileIndex >= 0)
                    {
                        layer.SetTile(x, y, tileIndex);
                    }
                }
            }
        }
        
        // Store tilemap reference on entity
        tileMapEntity.Tag = "TileMap";
    }

    private void SpawnEntities(Scene scene, LevelData level)
    {
        foreach (var entityData in level.Entities)
        {
            SpawnEntity(scene, entityData);
        }
    }

    private Entity? SpawnEntity(Scene scene, EntityData data)
    {
        Entity entity = scene.CreateEntity(data.Type);
        entity.Transform.Position = data.Position.ToVector();
        
        // Add appropriate components based on type
        switch (data.Type.ToLower())
        {
            case "goomba":
                entity.AddComponent<Entities.Goomba>();
                break;
                
            case "koopa":
            case "koopa_green":
                var greenKoopa = entity.AddComponent<Entities.KoopaTroopa>();
                greenKoopa.IsRed = false;
                break;
                
            case "koopa_red":
                var redKoopa = entity.AddComponent<Entities.KoopaTroopa>();
                redKoopa.IsRed = true;
                break;
                
            case "piranha":
                entity.AddComponent<Entities.PiranhaPlant>();
                break;
                
            case "bulletbill":
                entity.AddComponent<Entities.BulletBill>();
                break;
                
            case "cheep":
                entity.AddComponent<Entities.CheepCheep>();
                break;
                
            case "blooper":
                entity.AddComponent<Entities.Blooper>();
                break;
                
            case "spiny":
                entity.AddComponent<Entities.Spiny>();
                break;
                
            case "buzzybeetle":
                entity.AddComponent<Entities.BuzzyBeetle>();
                break;
                
            case "coin":
                entity.AddComponent<Entities.Coin>();
                break;
                
            case "question":
            case "questionblock":
                var questionBlock = entity.AddComponent<Entities.InteractiveBlock>();
                questionBlock.BlockType = BlockType.Question;
                SetBlockContents(questionBlock, data);
                break;
                
            case "brick":
            case "brickblock":
                var brickBlock = entity.AddComponent<Entities.InteractiveBlock>();
                brickBlock.BlockType = BlockType.Brick;
                SetBlockContents(brickBlock, data);
                break;
                
            case "hidden":
            case "hiddenblock":
                var hiddenBlock = entity.AddComponent<Entities.InteractiveBlock>();
                hiddenBlock.BlockType = BlockType.Hidden;
                SetBlockContents(hiddenBlock, data);
                break;
                
            case "pipe":
                var pipe = entity.AddComponent<Entities.WarpPipe>();
                if (data.Properties.TryGetValue("targetLevel", out var targetLevel))
                {
                    pipe.TargetLevel = targetLevel.GetString();
                }
                break;
                
            case "flagpole":
                entity.AddComponent<Entities.Flagpole>();
                break;
                
            default:
                // Unknown entity type
                entity.Destroy();
                return null;
        }
        
        return entity;
    }

    private void SetBlockContents(Entities.InteractiveBlock block, EntityData data)
    {
        if (data.Properties.TryGetValue("contents", out var contents))
        {
            string contentsStr = contents.GetString() ?? "coin";
            block.Contents = contentsStr.ToLower() switch
            {
                "coin" => BlockContents.Coin,
                "mushroom" => BlockContents.Mushroom,
                "fireflower" => BlockContents.FireFlower,
                "star" => BlockContents.Star,
                "1up" or "oneup" => BlockContents.OneUp,
                "multicoin" => BlockContents.MultiCoin,
                _ => BlockContents.Coin
            };
        }
        
        if (data.Properties.TryGetValue("coinCount", out var coinCount))
        {
            block.CoinCount = coinCount.GetInt32();
        }
    }

    /// <summary>
    /// Gets all available level IDs.
    /// </summary>
    public string[] GetAvailableLevels()
    {
        if (!Directory.Exists(_levelsPath))
        {
            return Array.Empty<string>();
        }

        return Directory.GetFiles(_levelsPath, "*.json")
            .Select(f => Path.GetFileNameWithoutExtension(f))
            .OrderBy(x => x)
            .ToArray();
    }

    /// <summary>
    /// Gets the next level ID.
    /// </summary>
    public string? GetNextLevelId(string currentLevelId)
    {
        // Parse world-level format (e.g., "1-1" -> "1-2")
        var parts = currentLevelId.Split('-');
        if (parts.Length != 2 || !int.TryParse(parts[0], out int world) || !int.TryParse(parts[1], out int level))
        {
            return null;
        }

        level++;
        if (level > 4)
        {
            level = 1;
            world++;
        }

        if (world > 8)
        {
            return null; // Game complete
        }

        return $"{world}-{level}";
    }
}

/// <summary>
/// Types of levels.
/// </summary>
public enum LevelType
{
    Overworld,
    Underground,
    Underwater,
    Castle,
    Sky
}
