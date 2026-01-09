using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using GameEngine.Core;
using GameEngine.Core.ECS;
using GameEngine.Input;
using GameEngine.Physics;
using GameEngine.Rendering;
using Mario.Game;
using Mario.Game.Levels;
using Mario.Game.Scenes;
using SkiaSharp;
using AvaloniaKey = Avalonia.Input.Key;

namespace Mario.Desktop;

/// <summary>
/// Main game window using Avalonia and SkiaSharp.
/// </summary>
public class GameWindow : Window
{
    private readonly SkiaCanvas _canvas;
    private readonly GameLoop _gameLoop;
    private readonly SceneManager _sceneManager;
    private readonly PhysicsWorld _physicsWorld;
    private readonly InputManager _inputManager;
    private readonly LevelManager _levelManager;
    
    private Renderer2D? _renderer;
    private TitleScene? _titleScene;
    private GameplayScene? _gameplayScene;
    private GameOverScene? _gameOverScene;
    
    private GameState _currentState = GameState.Title;

    public GameWindow()
    {
        Title = "Super Mario Bros.";
        Width = GameConstants.ScreenWidth * 3;
        Height = GameConstants.ScreenHeight * 3;
        CanResize = true;
        
        // Initialize systems
        _sceneManager = new SceneManager();
        _physicsWorld = new PhysicsWorld();
        _inputManager = new InputManager();
        
        // Register common input actions
        _inputManager.RegisterAction("Left", AvaloniaKey.Left, AvaloniaKey.A);
        _inputManager.RegisterAction("Right", AvaloniaKey.Right, AvaloniaKey.D);
        _inputManager.RegisterAction("Jump", AvaloniaKey.Space, AvaloniaKey.Z);
        _inputManager.RegisterAction("Run", AvaloniaKey.LeftShift, AvaloniaKey.X);
        _inputManager.RegisterAction("Duck", AvaloniaKey.Down, AvaloniaKey.S);
        _inputManager.RegisterAction("Pause", AvaloniaKey.Escape, AvaloniaKey.P);
        
        // Get levels path
        string basePath = AppContext.BaseDirectory;
        string levelsPath = Path.Combine(basePath, "Levels");
        _levelManager = new LevelManager(levelsPath);
        
        // Create SkiaSharp canvas
        _canvas = new SkiaCanvas();
        _canvas.RenderTriggered += OnCanvasRender;
        Content = _canvas;
        
        // Create game loop
        _gameLoop = new GameLoop(TargetFrameRate: 60);
        _gameLoop.OnUpdate += OnGameUpdate;
        _gameLoop.OnFixedUpdate += OnGameFixedUpdate;
        _gameLoop.OnRender += OnGameRender;
        
        // Set up input
        KeyDown += OnKeyDown;
        KeyUp += OnKeyUp;
        
        // Initialize scenes
        InitializeScenes();
    }

    private void InitializeScenes()
    {
        // Create and load the main scene
        var mainScene = new Scene();
        _sceneManager.RegisterScene("Main", mainScene);
        _sceneManager.LoadScene("Main");
        
        var scene = _sceneManager.CurrentScene;
        if (scene == null) return;
        
        // Title scene
        var titleSceneEntity = scene.CreateEntity("TitleScene");
        _titleScene = titleSceneEntity.AddComponent<TitleScene>();
        _titleScene.SetInputManager(_inputManager);
        _titleScene.OnStartGame += playerCount =>
        {
            StartGame(playerCount);
        };
    }

    protected override void OnOpened(EventArgs e)
    {
        base.OnOpened(e);
        _gameLoop.Start();
    }

    protected override void OnClosed(EventArgs e)
    {
        _gameLoop.Stop();
        _renderer?.Dispose();
        base.OnClosed(e);
    }

    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        _inputManager.OnKeyDown(e.Key);
    }

    private void OnKeyUp(object? sender, KeyEventArgs e)
    {
        _inputManager.OnKeyUp(e.Key);
    }

    private void OnGameUpdate(GameTime gameTime)
    {
        // Update current scene
        _sceneManager.Update(gameTime);
        
        // Update input state
        _inputManager.Update();
    }

    private void OnGameFixedUpdate(GameTime gameTime)
    {
        // Fixed update for physics
        _sceneManager.FixedUpdate(gameTime);
        
        // Physics step
        _physicsWorld.Step(gameTime.FixedDeltaTime);
    }

    private void OnGameRender()
    {
        // Trigger canvas redraw
        Dispatcher.UIThread.Post(() => _canvas.InvalidateVisual());
    }

    private void OnCanvasRender(SKCanvas canvas, SKSize size)
    {
        // Create or reuse renderer
        _renderer ??= new Renderer2D();
        
        // Clear with black FIRST (before any transform for letterbox)
        canvas.Clear(SKColors.Black);
        
        // Calculate scaling to maintain aspect ratio
        float scaleX = size.Width / GameConstants.ScreenWidth;
        float scaleY = size.Height / GameConstants.ScreenHeight;
        float scale = Math.Min(scaleX, scaleY);
        
        float offsetX = (size.Width - GameConstants.ScreenWidth * scale) / 2;
        float offsetY = (size.Height - GameConstants.ScreenHeight * scale) / 2;
        
        // Apply scaling transform
        canvas.Save();
        canvas.Translate(offsetX, offsetY);
        canvas.Scale(scale);
        
        // Begin rendering
        _renderer.Begin(canvas);
        
        // Render current state
        switch (_currentState)
        {
            case GameState.Title:
                _titleScene?.Render(_renderer);
                break;
                
            case GameState.Playing:
                _gameplayScene?.Render(_renderer);
                break;
                
            case GameState.GameOver:
                _gameOverScene?.Render(_renderer);
                break;
        }
        
        _renderer.End();
        canvas.Restore();
    }

    private void StartGame(int playerCount)
    {
        _currentState = GameState.Playing;
        
        var scene = _sceneManager.CurrentScene;
        if (scene == null) return;
        
        // Create gameplay scene
        var gameSceneEntity = scene.CreateEntity("GameplayScene");
        string levelsPath = Path.Combine(AppContext.BaseDirectory, "Levels");
        _gameplayScene = new GameplayScene(levelsPath);
        gameSceneEntity.AddComponent(_gameplayScene);
        _gameplayScene.SetInputManager(_inputManager);
        
        _gameplayScene.OnGameOver += () =>
        {
            ShowGameOver();
        };
        _gameplayScene.OnReturnToTitle += () =>
        {
            ReturnToTitle();
        };
        
        _gameplayScene.StartGame(playerCount);
    }

    private void ShowGameOver()
    {
        _currentState = GameState.GameOver;
        
        var scene = _sceneManager.CurrentScene;
        if (scene == null) return;
        
        var gameOverEntity = scene.CreateEntity("GameOverScene");
        _gameOverScene = new GameOverScene();
        gameOverEntity.AddComponent(_gameOverScene);
        _gameOverScene.SetInputManager(_inputManager);
        _gameOverScene.OnReturnToTitle += () =>
        {
            ReturnToTitle();
        };
    }

    private void ReturnToTitle()
    {
        _currentState = GameState.Title;
        
        // Clean up gameplay and game over scenes
        _gameplayScene = null;
        _gameOverScene = null;
        
        // Return to title scene
        if (_titleScene != null)
        {
            _titleScene.Entity.IsActive = true;
        }
    }
}

/// <summary>
/// Game state enumeration.
/// </summary>
public enum GameState
{
    Title,
    LevelIntro,
    Playing,
    GameOver,
    Victory
}

/// <summary>
/// Simple game loop using a timer.
/// </summary>
public class GameLoop
{
    private readonly int _targetFrameRate;
    private readonly float _targetFrameTime;
    private readonly Stopwatch _stopwatch;
    private DispatcherTimer? _timer;
    
    private double _lastTime;
    private double _accumulator;
    private readonly float _fixedDeltaTime = 1f / 60f;
    
    public event Action<GameTime>? OnUpdate;
    public event Action<GameTime>? OnFixedUpdate;
    public event Action? OnRender;
    
    public GameLoop(int TargetFrameRate = 60)
    {
        _targetFrameRate = TargetFrameRate;
        _targetFrameTime = 1f / TargetFrameRate;
        _stopwatch = new Stopwatch();
    }
    
    public void Start()
    {
        _stopwatch.Start();
        _lastTime = 0;
        
        _timer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(1000.0 / _targetFrameRate)
        };
        _timer.Tick += OnTick;
        _timer.Start();
    }
    
    public void Stop()
    {
        _timer?.Stop();
        _stopwatch.Stop();
    }
    
    private void OnTick(object? sender, EventArgs e)
    {
        double currentTime = _stopwatch.Elapsed.TotalSeconds;
        double deltaTime = currentTime - _lastTime;
        _lastTime = currentTime;
        
        // Cap delta time to prevent spiral of death
        if (deltaTime > 0.25)
            deltaTime = 0.25;
        
        var gameTime = new GameTime
        {
            TotalTime = (float)currentTime,
            DeltaTime = (float)deltaTime,
            FixedDeltaTime = _fixedDeltaTime
        };
        
        // Update
        OnUpdate?.Invoke(gameTime);
        
        // Fixed update with accumulator
        _accumulator += deltaTime;
        while (_accumulator >= _fixedDeltaTime)
        {
            OnFixedUpdate?.Invoke(gameTime);
            _accumulator -= _fixedDeltaTime;
        }
        
        // Render
        OnRender?.Invoke();
    }
}

/// <summary>
/// SkiaSharp rendering canvas for Avalonia.
/// </summary>
public class SkiaCanvas : Control
{
    public event Action<SKCanvas, SKSize>? RenderTriggered;
    
    public override void Render(DrawingContext context)
    {
        base.Render(context);
        
        var bounds = Bounds;
        if (bounds.Width <= 0 || bounds.Height <= 0) return;
        
        // Create a bitmap for software rendering
        using var bitmap = new SKBitmap((int)bounds.Width, (int)bounds.Height);
        using var canvas = new SKCanvas(bitmap);
        
        // Trigger the render event
        RenderTriggered?.Invoke(canvas, new SKSize((float)bounds.Width, (float)bounds.Height));
        
        // Convert to Avalonia bitmap and draw
        using var stream = new MemoryStream();
        bitmap.Encode(stream, SKEncodedImageFormat.Png, 100);
        stream.Seek(0, SeekOrigin.Begin);
        
        var avaloniaBitmap = new Avalonia.Media.Imaging.Bitmap(stream);
        context.DrawImage(avaloniaBitmap, new Rect(0, 0, bounds.Width, bounds.Height));
    }
}
