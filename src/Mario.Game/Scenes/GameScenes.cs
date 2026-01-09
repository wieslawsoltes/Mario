using Avalonia.Input;
using GameEngine.Core;
using GameEngine.Core.ECS;
using GameEngine.Input;
using GameEngine.Rendering;
using Mario.Game.Entities;
using Mario.Game.Levels;

namespace Mario.Game.Scenes;

/// <summary>
/// Title screen scene.
/// </summary>
public class TitleScene : Component
{
    private int _selectedOption;
    private readonly string[] _menuOptions = { "1 PLAYER GAME", "2 PLAYER GAME" };
    private float _blinkTimer;
    private bool _showCursor = true;
    private InputManager? _inputManager;

    /// <summary>
    /// Event raised when game should start.
    /// </summary>
    public event Action<int>? OnStartGame;

    /// <summary>
    /// Sets the input manager reference.
    /// </summary>
    public void SetInputManager(InputManager inputManager)
    {
        _inputManager = inputManager;
    }

    public override void Update(GameTime gameTime)
    {
        if (_inputManager == null) return;

        // Blink cursor
        _blinkTimer += gameTime.DeltaTime;
        if (_blinkTimer >= 0.5f)
        {
            _blinkTimer = 0;
            _showCursor = !_showCursor;
        }

        // Menu navigation
        if (_inputManager.IsKeyPressed(Key.Up) || _inputManager.IsKeyPressed(Key.W))
        {
            _selectedOption = Math.Max(0, _selectedOption - 1);
        }
        if (_inputManager.IsKeyPressed(Key.Down) || _inputManager.IsKeyPressed(Key.S))
        {
            _selectedOption = Math.Min(_menuOptions.Length - 1, _selectedOption + 1);
        }

        // Select option
        if (_inputManager.IsKeyPressed(Key.Enter) || _inputManager.IsKeyPressed(Key.Space))
        {
            OnStartGame?.Invoke(_selectedOption + 1);
        }
    }

    /// <summary>
    /// Renders the title screen.
    /// </summary>
    public void Render(Renderer2D renderer)
    {
        // Background
        renderer.Clear(new Color(92, 148, 252)); // SMB blue

        // Title logo area
        float centerX = GameConstants.ScreenWidth / 2f;
        
        // Title text (would be sprite in full implementation)
        renderer.DrawText("SUPER MARIO BROS.", new Vector2D(centerX - 80, 50), Color.White);

        // Menu options
        float menuY = 140;
        for (int i = 0; i < _menuOptions.Length; i++)
        {
            string option = _menuOptions[i];
            float x = centerX - 60;
            
            if (i == _selectedOption && _showCursor)
            {
                renderer.DrawText("*", new Vector2D(x - 16, menuY), Color.White);
            }
            
            renderer.DrawText(option, new Vector2D(x, menuY), Color.White);
            menuY += 24;
        }

        // Copyright
        renderer.DrawText("©1985 NINTENDO", new Vector2D(centerX - 56, 200), Color.White);
    }
}

/// <summary>
/// Main gameplay scene.
/// </summary>
public class GameplayScene : Component
{
    private readonly LevelManager _levelManager;
    private Camera? _camera;
    private TileMap? _tileMap;
    private InputManager? _inputManager;
    
    private MarioController? _mario;
    private string _currentLevelId = "1-1";
    
    // Game state
    private int _score;
    private int _coins;
    private int _lives = 3;
    private float _timeRemaining;
    private bool _isPaused;
    private bool _isGameOver;
    private bool _isLevelComplete;
    private float _levelCompleteTimer;

    /// <summary>
    /// Current score.
    /// </summary>
    public int Score => _score;

    /// <summary>
    /// Current coins.
    /// </summary>
    public int Coins => _coins;

    /// <summary>
    /// Current lives.
    /// </summary>
    public int Lives => _lives;

    /// <summary>
    /// Time remaining.
    /// </summary>
    public float TimeRemaining => _timeRemaining;

    /// <summary>
    /// Whether game is paused.
    /// </summary>
    public bool IsPaused => _isPaused;

    /// <summary>
    /// Event raised when game is over.
    /// </summary>
    public event Action? OnGameOver;

    /// <summary>
    /// Event raised when returning to title.
    /// </summary>
    public event Action? OnReturnToTitle;

    public GameplayScene(string levelsPath)
    {
        _levelManager = new LevelManager(levelsPath);
    }

    /// <summary>
    /// Sets the input manager reference.
    /// </summary>
    public void SetInputManager(InputManager inputManager)
    {
        _inputManager = inputManager;
    }

    public override void OnAttach()
    {
        // Initialize camera
        _camera = new Camera
        {
            ViewportSize = new Vector2D(GameConstants.ScreenWidth, GameConstants.ScreenHeight)
        };
    }

    /// <summary>
    /// Starts the game with the specified number of players.
    /// </summary>
    public void StartGame(int players)
    {
        _score = 0;
        _coins = 0;
        _lives = 3;
        _isGameOver = false;
        
        LoadLevel("1-1");
    }

    /// <summary>
    /// Loads a level by ID.
    /// </summary>
    public void LoadLevel(string levelId)
    {
        _currentLevelId = levelId;
        _isLevelComplete = false;
        
        var levelData = _levelManager.LoadLevel(levelId);
        if (levelData == null)
        {
            // Level not found - set a default time and show message
            _timeRemaining = 400;
            System.Diagnostics.Debug.WriteLine($"Level '{levelId}' not found!");
            return;
        }

        // Reset time
        _timeRemaining = levelData.TimeLimit > 0 ? levelData.TimeLimit : 400;

        // Build tilemap from level data
        BuildTileMap(levelData);

        // Set camera bounds based on level size BEFORE creating entities
        _camera!.WorldBounds = new RectangleF(0, 0, levelData.Width * 16, levelData.Height * 16);
        
        // Build scene from level data
        if (Entity.Scene != null)
        {
            var factory = new EntityFactory(Entity.Scene);
            var marioEntity = factory.CreateMario(levelData.PlayerSpawn.ToVector());
            _mario = marioEntity.GetComponent<MarioController>();
            
            if (_mario != null)
            {
                _mario.SetInput(_inputManager!);
                _camera!.Target = _mario.Entity;
                
                // Immediately position camera on Mario (don't wait for smooth follow)
                _camera.JumpTo(levelData.PlayerSpawn.ToVector());
            }
            
            // Spawn entities from level data
            SpawnEntities(levelData, factory);
        }
    }

    private void BuildTileMap(LevelData levelData)
    {
        _tileMap = new TileMap(levelData.Width, levelData.Height);
        
        // Create placeholder tileset (colored tiles)
        _tileMap.TileSet = CreatePlaceholderTileSet();
        
        // Parse each tile layer
        foreach (var layerData in levelData.TileLayers)
        {
            var layer = _tileMap.CreateLayer(layerData.Name);
            layer.ZOrder = layerData.ZOrder;
            
            var tiles = layerData.ParseTiles(levelData.Width, levelData.Height);
            for (int y = 0; y < levelData.Height; y++)
            {
                for (int x = 0; x < levelData.Width; x++)
                {
                    layer.SetTile(x, y, tiles[x, y]);
                }
            }
        }
    }

    private TileSet CreatePlaceholderTileSet()
    {
        // Create a small tileset with colored tiles
        var tileSet = new TileSet
        {
            TileWidth = 16,
            TileHeight = 16
        };
        
        // Create a 16x16 texture with different colored tiles
        int columns = 16;
        int rows = 16;
        var bitmap = new SkiaSharp.SKBitmap(columns * 16, rows * 16);
        using var canvas = new SkiaSharp.SKCanvas(bitmap);
        
        var colors = new SkiaSharp.SKColor[]
        {
            new(0, 0, 0, 0),        // 0: Empty/transparent
            new(148, 80, 40),       // 1: Ground (brown)
            new(200, 116, 56),      // 2: Brick
            new(252, 188, 60),      // 3: Question block (yellow)
            new(100, 100, 100),     // 4: Rock/Stone
            new(60, 188, 60),       // 5: Grass top
            new(148, 80, 40),       // 6: Grass body
            new(0, 0, 0),           // 7: Pipe left top
            new(60, 188, 60),       // 8: Pipe (green)
            new(252, 252, 252),     // 9: Cloud (white)
            new(0, 148, 252),       // 10: Water
            new(100, 56, 0),        // 11: Tree trunk
            new(60, 220, 60),       // 12: Tree leaves
            new(252, 156, 156),     // 13: Castle brick
            new(80, 80, 80),        // 14: Used block
            new(252, 252, 148),     // 15: Coin sparkle
        };
        
        using var paint = new SkiaSharp.SKPaint();
        for (int tileId = 0; tileId < columns * rows && tileId < colors.Length; tileId++)
        {
            int col = tileId % columns;
            int row = tileId / columns;
            
            paint.Color = colors[tileId];
            canvas.DrawRect(col * 16, row * 16, 16, 16, paint);
            
            // Add a subtle border for visibility
            if (colors[tileId].Alpha > 0)
            {
                paint.Color = new SkiaSharp.SKColor(
                    (byte)Math.Max(0, colors[tileId].Red - 30),
                    (byte)Math.Max(0, colors[tileId].Green - 30),
                    (byte)Math.Max(0, colors[tileId].Blue - 30));
                paint.Style = SkiaSharp.SKPaintStyle.Stroke;
                paint.StrokeWidth = 1;
                canvas.DrawRect(col * 16 + 0.5f, row * 16 + 0.5f, 15, 15, paint);
                paint.Style = SkiaSharp.SKPaintStyle.Fill;
            }
        }
        
        tileSet.Texture = bitmap;
        return tileSet;
    }

    private void SpawnEntities(LevelData levelData, EntityFactory factory)
    {
        foreach (var entityData in levelData.Entities)
        {
            var pos = new Vector2D(entityData.Position.X, entityData.Position.Y);
            
            switch (entityData.Type.ToLowerInvariant())
            {
                case "goomba":
                    factory.CreateGoomba(pos);
                    break;
                case "koopa":
                case "koopatroopa":
                    factory.CreateKoopaTroopa(pos);
                    break;
                case "coin":
                    factory.CreateCoin(pos);
                    break;
                case "questionblock":
                case "mysteryblock":
                    factory.CreateQuestionBlock(pos);
                    break;
                case "brick":
                case "brickblock":
                    factory.CreateBrickBlock(pos);
                    break;
                case "piranhaPlant":
                case "piranhaplant":
                    factory.CreatePiranhaPlant(pos);
                    break;
                // Add more entity types as needed
            }
        }
    }

    public override void Update(GameTime gameTime)
    {
        if (_isGameOver || _inputManager == null) return;

        // Pause toggle
        if (_inputManager.IsKeyPressed(Key.Escape) || _inputManager.IsKeyPressed(Key.P))
        {
            _isPaused = !_isPaused;
        }

        if (_isPaused) return;

        // Level complete sequence
        if (_isLevelComplete)
        {
            _levelCompleteTimer += gameTime.DeltaTime;
            if (_levelCompleteTimer >= 5f)
            {
                AdvanceToNextLevel();
            }
            return;
        }

        // Update timer
        _timeRemaining -= gameTime.DeltaTime;
        if (_timeRemaining <= 0)
        {
            _timeRemaining = 0;
            MarioDeath();
        }

        // Update camera
        _camera?.Update(gameTime.DeltaTime);
    }

    /// <summary>
    /// Adds score.
    /// </summary>
    public void AddScore(int points)
    {
        _score += points;
    }

    /// <summary>
    /// Adds a coin.
    /// </summary>
    public void AddCoin()
    {
        _coins++;
        AddScore(200);
        
        if (_coins >= 100)
        {
            _coins = 0;
            AddLife();
        }
    }

    /// <summary>
    /// Adds a life.
    /// </summary>
    public void AddLife()
    {
        _lives++;
        // TODO: Play 1-up sound
    }

    /// <summary>
    /// Handles Mario's death.
    /// </summary>
    public void MarioDeath()
    {
        _lives--;
        
        if (_lives <= 0)
        {
            GameOver();
        }
        else
        {
            // Restart level after delay
            // TODO: Show death animation, then reload
            LoadLevel(_currentLevelId);
        }
    }

    /// <summary>
    /// Triggers level complete.
    /// </summary>
    public void LevelComplete()
    {
        _isLevelComplete = true;
        _levelCompleteTimer = 0;
        
        // Add time bonus
        int timeBonus = (int)_timeRemaining * 50;
        AddScore(timeBonus);
    }

    private void AdvanceToNextLevel()
    {
        string? nextLevel = _levelManager.GetNextLevelId(_currentLevelId);
        
        if (nextLevel == null)
        {
            // Game complete!
            GameComplete();
        }
        else
        {
            LoadLevel(nextLevel);
        }
    }

    private void GameOver()
    {
        _isGameOver = true;
        OnGameOver?.Invoke();
    }

    private void GameComplete()
    {
        // TODO: Show ending sequence
        OnReturnToTitle?.Invoke();
    }

    /// <summary>
    /// Renders the gameplay scene.
    /// </summary>
    public void Render(Renderer2D renderer)
    {
        if (_camera == null) return;
        
        // Draw background (sky blue)
        renderer.Clear(new Color(92, 148, 252));

        // Apply camera transform
        renderer.PushTransform(_camera.TransformMatrix);
        
        // DEBUG: Draw a test rectangle at world origin to verify rendering
        renderer.DrawRectangle(
            new RectangleF(0, 0, 100, 100),
            new Color(255, 0, 255),  // Magenta
            fill: true
        );
        // DEBUG: Draw rectangle at camera center
        renderer.DrawRectangle(
            new RectangleF(_camera.Position.X - 16, _camera.Position.Y - 16, 32, 32),
            new Color(255, 255, 0),  // Yellow
            fill: true
        );
        
        // Draw simple ground if no tilemap tiles
        var hasGroundTiles = _tileMap?.Layers.Any(l => 
            l.Name == "Main" && HasAnyTiles(l)) ?? false;
        
        if (!hasGroundTiles)
        {
            // Draw placeholder ground
            RenderPlaceholderGround(renderer);
        }

        // Render tilemap layers
        if (_tileMap != null)
        {
            _tileMap.Draw(renderer, _camera.VisibleArea);
        }

        // Render entities (would iterate through scene entities)
        RenderEntities(renderer);

        renderer.PopTransform();

        // Render HUD (screen space)
        RenderHUD(renderer);

        // Render pause overlay
        if (_isPaused)
        {
            RenderPauseOverlay(renderer);
        }
    }
    
    private bool HasAnyTiles(TileLayer layer)
    {
        for (int y = 0; y < layer.Height; y++)
        {
            for (int x = 0; x < layer.Width; x++)
            {
                if (layer.GetTile(x, y) >= 0) return true;
            }
        }
        return false;
    }
    
    private void RenderPlaceholderGround(Renderer2D renderer)
    {
        if (_camera == null || _camera.WorldBounds == null) return;
        
        var bounds = _camera.WorldBounds.Value;
        int groundY = (int)bounds.Height - 32; // Two tiles from bottom
        
        // Ground color (brown)
        var groundColor = new Color(148, 80, 40);
        var grassColor = new Color(60, 188, 60);
        
        // Draw grass line
        renderer.DrawRectangle(
            new RectangleF(0, groundY, bounds.Width, 16),
            grassColor,
            fill: true
        );
        
        // Draw ground
        renderer.DrawRectangle(
            new RectangleF(0, groundY + 16, bounds.Width, bounds.Height - groundY - 16),
            groundColor,
            fill: true
        );
        
        // Draw some gaps for pits (based on World 1-1 layout)
        // Pit 1: around x = 1120
        renderer.DrawRectangle(new RectangleF(1120, groundY, 32, 64), new Color(92, 148, 252), fill: true);
        // Pit 2: around x = 1424
        renderer.DrawRectangle(new RectangleF(1424, groundY, 48, 64), new Color(92, 148, 252), fill: true);
    }

    private void RenderEntities(Renderer2D renderer)
    {
        var scene = Entity.Scene;
        if (scene == null) return;
        
        // Render Mario as a colored rectangle for now
        if (_mario != null && _mario.Entity != null)
        {
            var pos = _mario.Entity.Transform.Position;
            var color = _mario.PowerState switch
            {
                MarioPowerState.Small => new Color(255, 0, 0),      // Red
                MarioPowerState.Super => new Color(255, 100, 100),  // Light red
                MarioPowerState.Fire => new Color(255, 255, 255),   // White
                _ => new Color(255, 0, 0)
            };
            
            float height = _mario.PowerState == MarioPowerState.Small ? 16 : 32;
            renderer.DrawRectangle(
                new RectangleF(pos.X - 8, pos.Y - height, 16, height),
                color,
                fill: true
            );
            
            // Draw eyes to indicate facing direction
            float eyeX = _mario.Facing == FacingDirection.Right ? 4 : -4;
            renderer.DrawCircle(new Vector2D(pos.X + eyeX, pos.Y - height + 6), 2, Color.White);
        }
        
        // Render all entities with sprite renderers
        foreach (var entity in scene.Entities)
        {
            if (!entity.IsActive) continue;
            
            var spriteRenderer = entity.GetComponent<GameEngine.Rendering.SpriteRenderer>();
            if (spriteRenderer != null && spriteRenderer.Sprite != null)
            {
                renderer.DrawSpriteRenderer(spriteRenderer);
            }
            else
            {
                // Render placeholder for entities without sprites
                RenderEntityPlaceholder(renderer, entity);
            }
        }
    }
    
    private void RenderEntityPlaceholder(Renderer2D renderer, Entity entity)
    {
        var pos = entity.Transform.Position;
        
        // Get color based on entity components
        Color color = new Color(128, 128, 128); // Default gray
        float width = 16;
        float height = 16;
        
        if (entity.GetComponent<Goomba>() != null)
        {
            color = new Color(139, 69, 19); // Brown
        }
        else if (entity.GetComponent<KoopaTroopa>() != null)
        {
            color = new Color(0, 200, 0); // Green
            height = 24;
        }
        else if (entity.GetComponent<Coin>() != null)
        {
            color = new Color(255, 215, 0); // Gold
            width = 8;
        }
        if (entity.GetComponent<InteractiveBlock>() is { } block)
        {
            if (block.BlockType == BlockType.Question)
            {
                color = new Color(255, 200, 0); // Yellow
                // Draw question mark
                renderer.DrawRectangle(new RectangleF(pos.X - 8, pos.Y - 16, 16, 16), color, fill: true);
                renderer.DrawText("?", new Vector2D(pos.X - 3, pos.Y - 14), Color.Black, fontSize: 12);
                return;
            }
            else if (block.BlockType == BlockType.Brick)
            {
                color = new Color(180, 100, 50); // Brick brown
            }
        }
        else if (entity.GetComponent<MarioController>() != null)
        {
            // Already rendered separately
            return;
        }
        
        renderer.DrawRectangle(
            new RectangleF(pos.X - width / 2, pos.Y - height, width, height),
            color,
            fill: true
        );
    }

    private void RenderHUD(Renderer2D renderer)
    {
        float y = 8;
        Color textColor = Color.White;

        // MARIO
        renderer.DrawText("MARIO", new Vector2D(24, y), textColor);
        renderer.DrawText(_score.ToString("D6"), new Vector2D(24, y + 12), textColor);

        // Coins
        renderer.DrawText($"x{_coins:D2}", new Vector2D(96, y + 12), textColor);

        // World
        renderer.DrawText("WORLD", new Vector2D(144, y), textColor);
        renderer.DrawText(_currentLevelId, new Vector2D(152, y + 12), textColor);

        // Time
        renderer.DrawText("TIME", new Vector2D(200, y), textColor);
        renderer.DrawText(((int)_timeRemaining).ToString("D3"), new Vector2D(208, y + 12), textColor);
    }

    private void RenderPauseOverlay(Renderer2D renderer)
    {
        // Dim background
        renderer.DrawRectangle(new RectangleF(0, 0, GameConstants.ScreenWidth, GameConstants.ScreenHeight), 
            new Color(0, 0, 0, 128), fill: true);

        // PAUSE text
        renderer.DrawText("PAUSE", new Vector2D(GameConstants.ScreenWidth / 2 - 24, GameConstants.ScreenHeight / 2), Color.White);
    }
}

/// <summary>
/// Game over scene.
/// </summary>
public class GameOverScene : Component
{
    private float _timer;
    private const float Duration = 3f;
    private InputManager? _inputManager;

    /// <summary>
    /// Event raised when returning to title.
    /// </summary>
    public event Action? OnReturnToTitle;

    /// <summary>
    /// Sets the input manager reference.
    /// </summary>
    public void SetInputManager(InputManager inputManager)
    {
        _inputManager = inputManager;
    }

    public override void Update(GameTime gameTime)
    {
        _timer += gameTime.DeltaTime;
        
        if (_inputManager != null && 
            (_timer >= Duration || _inputManager.IsKeyPressed(Key.Space) || _inputManager.IsKeyPressed(Key.Enter)))
        {
            OnReturnToTitle?.Invoke();
        }
    }

    /// <summary>
    /// Renders the game over screen.
    /// </summary>
    public void Render(Renderer2D renderer)
    {
        renderer.Clear(Color.Black);
        
        float centerX = GameConstants.ScreenWidth / 2f;
        float centerY = GameConstants.ScreenHeight / 2f;
        
        renderer.DrawText("GAME OVER", new Vector2D(centerX - 40, centerY), Color.White);
    }
}

/// <summary>
/// Level intro scene showing world number.
/// </summary>
public class LevelIntroScene : Component
{
    private string _levelId = "";
    private int _lives;
    private float _timer;
    private const float Duration = 2.5f;

    /// <summary>
    /// Event raised when intro is complete.
    /// </summary>
    public event Action? OnIntroComplete;

    /// <summary>
    /// Sets up the level intro.
    /// </summary>
    public void Setup(string levelId, int lives)
    {
        _levelId = levelId;
        _lives = lives;
        _timer = 0;
    }

    public override void Update(GameTime gameTime)
    {
        _timer += gameTime.DeltaTime;
        
        if (_timer >= Duration)
        {
            OnIntroComplete?.Invoke();
        }
    }

    /// <summary>
    /// Renders the level intro.
    /// </summary>
    public void Render(Renderer2D renderer)
    {
        renderer.Clear(Color.Black);
        
        float centerX = GameConstants.ScreenWidth / 2f;
        float centerY = GameConstants.ScreenHeight / 2f;
        
        // World number
        renderer.DrawText($"WORLD {_levelId}", new Vector2D(centerX - 36, centerY - 24), Color.White);
        
        // Lives
        // Would render Mario icon here
        renderer.DrawText($"x {_lives}", new Vector2D(centerX - 16, centerY + 8), Color.White);
    }
}
