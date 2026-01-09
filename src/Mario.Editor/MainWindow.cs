using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using GameEngine.Core;
using Mario.Game;
using Mario.Game.Levels;
using Mario.Editor.Commands;
using SkiaSharp;
using AvaloniaColor = Avalonia.Media.Color;
using GameColor = GameEngine.Core.Color;
using ICommand = Mario.Editor.Commands.ICommand;

namespace Mario.Editor;

/// <summary>
/// Main level editor window.
/// </summary>
public class MainWindow : Window
{
    private readonly EditorCanvas _editorCanvas;
    private readonly TilePalette _tilePalette;
    private readonly EntityPalette _entityPalette;
    private readonly PropertiesPanel _propertiesPanel;
    private readonly CommandManager _commandManager;
    
    private LevelData _currentLevel;
    private readonly LevelManager _levelManager;
    private string? _currentFilePath;
    private bool _hasUnsavedChanges;

    // Editor state
    private EditorTool _currentTool = EditorTool.Select;
    private int _selectedTileIndex = -1;
    private string? _selectedEntityType;
    private int _currentLayer;
    
    // Clipboard
    private List<EntityData> _clipboard = new();

    // Status bar
    private TextBlock? _statusText;

    public MainWindow()
    {
        Title = "Super Mario Bros. Level Editor";
        Width = 1400;
        Height = 900;
        MinWidth = 1024;
        MinHeight = 768;

        string levelsPath = Path.Combine(AppContext.BaseDirectory, "Levels");
        _levelManager = new LevelManager(levelsPath);
        _currentLevel = CreateNewLevel();
        _commandManager = new CommandManager();
        _commandManager.OnHistoryChanged += OnHistoryChanged;

        // Create UI
        var mainGrid = new Grid
        {
            RowDefinitions = new RowDefinitions("Auto,*,Auto"),
            ColumnDefinitions = new ColumnDefinitions("200,*,250")
        };

        // Menu bar
        var menuBar = CreateMenuBar();
        Grid.SetRow(menuBar, 0);
        Grid.SetColumnSpan(menuBar, 3);
        mainGrid.Children.Add(menuBar);

        // Toolbar
        var toolbar = CreateToolbar();
        Grid.SetRow(toolbar, 1);
        Grid.SetColumn(toolbar, 0);
        mainGrid.Children.Add(toolbar);

        // Left panel - palettes
        var leftPanel = CreateLeftPanel();
        Grid.SetRow(leftPanel, 1);
        Grid.SetColumn(leftPanel, 0);
        mainGrid.Children.Add(leftPanel);

        // Center - Editor canvas
        _editorCanvas = new EditorCanvas();
        _editorCanvas.SetLevel(_currentLevel);
        _editorCanvas.OnTileClicked += OnTileClicked;
        _editorCanvas.OnEntityClicked += OnEntityClicked;
        
        var canvasScroll = new ScrollViewer
        {
            Content = _editorCanvas,
            HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto
        };
        Grid.SetRow(canvasScroll, 1);
        Grid.SetColumn(canvasScroll, 1);
        mainGrid.Children.Add(canvasScroll);

        // Right panel - properties
        _propertiesPanel = new PropertiesPanel();
        _propertiesPanel.OnPropertyChanged += OnPropertyChanged;
        Grid.SetRow(_propertiesPanel, 1);
        Grid.SetColumn(_propertiesPanel, 2);
        mainGrid.Children.Add(_propertiesPanel);

        // Status bar
        var statusBar = CreateStatusBar();
        Grid.SetRow(statusBar, 2);
        Grid.SetColumnSpan(statusBar, 3);
        mainGrid.Children.Add(statusBar);

        Content = mainGrid;

        // Keyboard shortcuts
        KeyDown += OnKeyDown;

        // Initialize palettes
        _tilePalette = new TilePalette();
        _entityPalette = new EntityPalette();
    }

    private Menu CreateMenuBar()
    {
        return new Menu
        {
            Items =
            {
                new MenuItem
                {
                    Header = "_File",
                    Items =
                    {
                        new MenuItem { Header = "_New", Command = new RelayCommand(NewLevel) },
                        new MenuItem { Header = "_Open...", Command = new RelayCommand(OpenLevel) },
                        new MenuItem { Header = "_Save", Command = new RelayCommand(SaveLevel) },
                        new MenuItem { Header = "Save _As...", Command = new RelayCommand(SaveLevelAs) },
                        new Separator(),
                        new MenuItem { Header = "E_xit", Command = new RelayCommand(Close) }
                    }
                },
                new MenuItem
                {
                    Header = "_Edit",
                    Items =
                    {
                        new MenuItem { Header = "_Undo", Command = new RelayCommand(Undo) },
                        new MenuItem { Header = "_Redo", Command = new RelayCommand(Redo) },
                        new Separator(),
                        new MenuItem { Header = "Cu_t", Command = new RelayCommand(Cut) },
                        new MenuItem { Header = "_Copy", Command = new RelayCommand(Copy) },
                        new MenuItem { Header = "_Paste", Command = new RelayCommand(Paste) },
                        new MenuItem { Header = "_Delete", Command = new RelayCommand(Delete) },
                        new Separator(),
                        new MenuItem { Header = "Select _All", Command = new RelayCommand(SelectAll) }
                    }
                },
                new MenuItem
                {
                    Header = "_View",
                    Items =
                    {
                        new MenuItem { Header = "Show _Grid", Command = new RelayCommand(ToggleGrid) },
                        new MenuItem { Header = "Show _Collision", Command = new RelayCommand(ToggleCollision) },
                        new Separator(),
                        new MenuItem { Header = "Zoom _In", Command = new RelayCommand(ZoomIn) },
                        new MenuItem { Header = "Zoom _Out", Command = new RelayCommand(ZoomOut) },
                        new MenuItem { Header = "Zoom _Reset", Command = new RelayCommand(ZoomReset) }
                    }
                },
                new MenuItem
                {
                    Header = "_Level",
                    Items =
                    {
                        new MenuItem { Header = "_Properties...", Command = new RelayCommand(ShowLevelProperties) },
                        new MenuItem { Header = "_Resize...", Command = new RelayCommand(ResizeLevel) },
                        new Separator(),
                        new MenuItem { Header = "_Test Level", Command = new RelayCommand(TestLevel) }
                    }
                },
                new MenuItem
                {
                    Header = "_Help",
                    Items =
                    {
                        new MenuItem { Header = "_About", Command = new RelayCommand(ShowAbout) }
                    }
                }
            }
        };
    }

    private StackPanel CreateToolbar()
    {
        var toolbar = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Margin = new Thickness(4),
            Spacing = 4
        };

        // Tool buttons
        var selectButton = CreateToolButton("Select", EditorTool.Select);
        var pencilButton = CreateToolButton("Draw", EditorTool.Pencil);
        var eraserButton = CreateToolButton("Erase", EditorTool.Eraser);
        var fillButton = CreateToolButton("Fill", EditorTool.Fill);
        var entityButton = CreateToolButton("Entity", EditorTool.Entity);

        toolbar.Children.Add(selectButton);
        toolbar.Children.Add(pencilButton);
        toolbar.Children.Add(eraserButton);
        toolbar.Children.Add(fillButton);
        toolbar.Children.Add(entityButton);

        return toolbar;
    }

    private Button CreateToolButton(string text, EditorTool tool)
    {
        var button = new Button
        {
            Content = text,
            MinWidth = 60,
            Tag = tool
        };
        button.Click += (s, e) =>
        {
            _currentTool = tool;
            _editorCanvas.CurrentTool = tool;
        };
        return button;
    }

    private TabControl CreateLeftPanel()
    {
        var tabControl = new TabControl
        {
            Margin = new Thickness(4)
        };

        // Tiles tab
        var tilesTab = new TabItem
        {
            Header = "Tiles",
            Content = CreateTilePalettePanel()
        };

        // Entities tab
        var entitiesTab = new TabItem
        {
            Header = "Entities",
            Content = CreateEntityPalettePanel()
        };

        tabControl.Items.Add(tilesTab);
        tabControl.Items.Add(entitiesTab);

        return tabControl;
    }

    private Panel CreateTilePalettePanel()
    {
        var panel = new StackPanel { Margin = new Thickness(4), Spacing = 8 };

        // Layer selector
        var layerLabel = new TextBlock { Text = "Layer:" };
        var layerCombo = new ComboBox
        {
            Items = { "Background", "Main", "Foreground" },
            SelectedIndex = 1
        };
        layerCombo.SelectionChanged += (s, e) =>
        {
            _currentLayer = layerCombo.SelectedIndex;
        };

        panel.Children.Add(layerLabel);
        panel.Children.Add(layerCombo);

        // Tile grid (placeholder - would show actual tile sprites)
        var tileGrid = new WrapPanel { Margin = new Thickness(0, 8, 0, 0) };
        
        // Add sample tile buttons
        string[] tileTypes = { "Ground", "Brick", "Stone", "Question", "Pipe", "Cloud", "Bush", "Hill" };
        foreach (var tile in tileTypes)
        {
            var tileButton = new Button
            {
                Content = tile,
                Width = 48,
                Height = 48,
                Margin = new Thickness(2)
            };
            tileButton.Click += (s, e) =>
            {
                _selectedTileIndex = Array.IndexOf(tileTypes, tile);
                _selectedEntityType = null;
                _currentTool = EditorTool.Pencil;
                _editorCanvas.CurrentTool = EditorTool.Pencil;
            };
            tileGrid.Children.Add(tileButton);
        }

        panel.Children.Add(tileGrid);
        return panel;
    }

    private Panel CreateEntityPalettePanel()
    {
        var panel = new StackPanel { Margin = new Thickness(4), Spacing = 8 };

        // Category selector
        var categoryLabel = new TextBlock { Text = "Category:" };
        var categoryCombo = new ComboBox
        {
            Items = { "Enemies", "Items", "Blocks", "Scenery", "Triggers" },
            SelectedIndex = 0
        };

        panel.Children.Add(categoryLabel);
        panel.Children.Add(categoryCombo);

        // Entity list
        var entityList = new ListBox { MaxHeight = 400 };
        
        // Enemies
        string[] enemies = { "Goomba", "Koopa (Green)", "Koopa (Red)", "Piranha Plant", 
                           "Bullet Bill", "Cheep Cheep", "Blooper", "Spiny", "Buzzy Beetle" };
        foreach (var enemy in enemies)
        {
            entityList.Items.Add(enemy);
        }

        entityList.SelectionChanged += (s, e) =>
        {
            if (entityList.SelectedItem is string entityType)
            {
                _selectedEntityType = entityType.ToLower().Replace(" ", "").Replace("(", "").Replace(")", "");
                _selectedTileIndex = -1;
                _currentTool = EditorTool.Entity;
                _editorCanvas.CurrentTool = EditorTool.Entity;
            }
        };

        panel.Children.Add(entityList);
        return panel;
    }

    private Control CreateStatusBar()
    {
        var statusBar = new Border
        {
            Background = new SolidColorBrush(AvaloniaColor.FromRgb(240, 240, 240)),
            Padding = new Thickness(8, 4),
            BorderThickness = new Thickness(0, 1, 0, 0),
            BorderBrush = new SolidColorBrush(AvaloniaColor.FromRgb(200, 200, 200))
        };

        _statusText = new TextBlock
        {
            Text = "Ready | Level: New Level | Size: 200x15"
        };

        statusBar.Child = _statusText;
        return statusBar;
    }

    private void OnHistoryChanged()
    {
        _hasUnsavedChanges = true;
        UpdateTitle();
        UpdateStatusBar();
    }

    private void UpdateStatusBar()
    {
        string undoInfo = _commandManager.CanUndo ? $"Undo: {_commandManager.UndoDescription}" : "Undo: -";
        string redoInfo = _commandManager.CanRedo ? $"Redo: {_commandManager.RedoDescription}" : "Redo: -";
        _statusText!.Text = $"{undoInfo} | {redoInfo} | Level: {_currentLevel.Name} | Size: {_currentLevel.Width}x{_currentLevel.Height}";
    }

    private LevelData CreateNewLevel()
    {
        return new LevelData
        {
            Id = "new-level",
            Name = "New Level",
            World = 1,
            Level = 1,
            Width = 200,
            Height = 15,
            Type = LevelType.Overworld,
            TimeLimit = 400,
            Background = "sky",
            Music = "overworld",
            PlayerSpawn = new PointData { X = 32, Y = 192 },
            TileLayers = new List<TileLayerData>
            {
                new() { Name = "Background", ZOrder = 0 },
                new() { Name = "Main", ZOrder = 1 },
                new() { Name = "Foreground", ZOrder = 2 }
            }
        };
    }

    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        // Handle keyboard shortcuts
        if (e.KeyModifiers.HasFlag(KeyModifiers.Control))
        {
            switch (e.Key)
            {
                case Avalonia.Input.Key.N:
                    NewLevel();
                    break;
                case Avalonia.Input.Key.O:
                    OpenLevel();
                    break;
                case Avalonia.Input.Key.S:
                    if (e.KeyModifiers.HasFlag(KeyModifiers.Shift))
                        SaveLevelAs();
                    else
                        SaveLevel();
                    break;
                case Avalonia.Input.Key.Z:
                    if (e.KeyModifiers.HasFlag(KeyModifiers.Shift))
                        Redo();
                    else
                        Undo();
                    break;
                case Avalonia.Input.Key.Y:
                    Redo();
                    break;
            }
        }
        else
        {
            // Tool shortcuts
            switch (e.Key)
            {
                case Avalonia.Input.Key.V:
                    _currentTool = EditorTool.Select;
                    break;
                case Avalonia.Input.Key.B:
                    _currentTool = EditorTool.Pencil;
                    break;
                case Avalonia.Input.Key.E:
                    _currentTool = EditorTool.Eraser;
                    break;
                case Avalonia.Input.Key.G:
                    _currentTool = EditorTool.Fill;
                    break;
            }
            _editorCanvas.CurrentTool = _currentTool;
        }
    }

    private void OnTileClicked(int x, int y, PointerPressedEventArgs e)
    {
        if (_currentTool == EditorTool.Pencil && _selectedTileIndex >= 0)
        {
            // Place tile with undo support
            var command = new SetTileCommand(
                _editorCanvas.Tiles, x, y, _currentLayer, _selectedTileIndex,
                () => _editorCanvas.InvalidateVisual()
            );
            _commandManager.Execute(command);
        }
        else if (_currentTool == EditorTool.Eraser)
        {
            // Remove tile with undo support
            var command = new SetTileCommand(
                _editorCanvas.Tiles, x, y, _currentLayer, -1,
                () => _editorCanvas.InvalidateVisual()
            );
            _commandManager.Execute(command);
        }
        else if (_currentTool == EditorTool.Fill && _selectedTileIndex >= 0)
        {
            // Fill area with undo support
            var command = new FillTilesCommand(
                _editorCanvas.Tiles, x, y, _currentLayer, _selectedTileIndex,
                _currentLevel.Width, _currentLevel.Height,
                () => _editorCanvas.InvalidateVisual()
            );
            _commandManager.Execute(command);
        }
        else if (_currentTool == EditorTool.Entity && !string.IsNullOrEmpty(_selectedEntityType))
        {
            // Add entity with undo support
            var entity = new EntityData
            {
                Type = _selectedEntityType,
                Position = new PointData { X = x * 16, Y = y * 16 }
            };
            var command = new AddEntityCommand(
                _editorCanvas.Entities, entity,
                () => _editorCanvas.InvalidateVisual()
            );
            _commandManager.Execute(command);
        }
    }

    private void OnEntityClicked(EntityData entity)
    {
        _propertiesPanel.SetTarget(entity);
    }

    private void OnPropertyChanged(string property, object value)
    {
        _hasUnsavedChanges = true;
        _editorCanvas.InvalidateVisual();
    }

    // Menu commands
    private void NewLevel()
    {
        _currentLevel = CreateNewLevel();
        _currentFilePath = null;
        _hasUnsavedChanges = false;
        _editorCanvas.SetLevel(_currentLevel);
        UpdateTitle();
    }

    private async void OpenLevel()
    {
        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Open Level",
            AllowMultiple = false,
            FileTypeFilter = new[] { new FilePickerFileType("JSON Level") { Patterns = new[] { "*.json" } } }
        });

        if (files.Count > 0)
        {
            _currentFilePath = files[0].Path.LocalPath;
            string levelId = Path.GetFileNameWithoutExtension(_currentFilePath);
            var level = _levelManager.LoadLevel(levelId);
            if (level != null)
            {
                _currentLevel = level;
                _hasUnsavedChanges = false;
                _editorCanvas.SetLevel(_currentLevel);
                UpdateTitle();
            }
        }
    }

    private void SaveLevel()
    {
        if (_currentFilePath == null)
        {
            SaveLevelAs();
        }
        else
        {
            _levelManager.SaveLevel(_currentLevel);
            _hasUnsavedChanges = false;
            UpdateTitle();
        }
    }

    private async void SaveLevelAs()
    {
        var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Save Level",
            DefaultExtension = "json",
            FileTypeChoices = new[] { new FilePickerFileType("JSON Level") { Patterns = new[] { "*.json" } } }
        });

        if (file != null)
        {
            _currentFilePath = file.Path.LocalPath;
            _currentLevel.Id = Path.GetFileNameWithoutExtension(_currentFilePath);
            _levelManager.SaveLevel(_currentLevel);
            _hasUnsavedChanges = false;
            UpdateTitle();
        }
    }

    private void UpdateTitle()
    {
        string modified = _hasUnsavedChanges ? "*" : "";
        string fileName = _currentFilePath != null ? Path.GetFileName(_currentFilePath) : "New Level";
        Title = $"Super Mario Bros. Level Editor - {fileName}{modified}";
    }

    private void Undo() 
    { 
        if (_commandManager.CanUndo)
        {
            _commandManager.Undo();
        }
    }
    
    private void Redo() 
    { 
        if (_commandManager.CanRedo)
        {
            _commandManager.Redo();
        }
    }
    
    private void Cut() 
    { 
        var selectedEntities = _editorCanvas.SelectedEntities.ToList();
        if (selectedEntities.Count == 0) return;
        
        var command = new CutCommand(
            _editorCanvas.Entities, selectedEntities,
            entities => _clipboard = entities,
            () => _editorCanvas.InvalidateVisual()
        );
        _commandManager.Execute(command);
        _editorCanvas.ClearSelection();
    }
    
    private void Copy() 
    { 
        var selectedEntities = _editorCanvas.SelectedEntities.ToList();
        if (selectedEntities.Count == 0) return;
        
        // Copy to clipboard without removing
        _clipboard = selectedEntities.Select(e => new EntityData
        {
            Type = e.Type,
            Position = new PointData { X = e.Position.X, Y = e.Position.Y },
            Properties = e.Properties != null ? new Dictionary<string, System.Text.Json.JsonElement>(e.Properties) : new()
        }).ToList();
    }
    
    private void Paste() 
    { 
        if (_clipboard.Count == 0) return;
        
        var command = new PasteCommand(
            _editorCanvas.Entities, _clipboard,
            16, 16, // Offset for pasted entities
            () => _editorCanvas.InvalidateVisual()
        );
        _commandManager.Execute(command);
    }
    
    private void Delete() 
    { 
        var selectedEntities = _editorCanvas.SelectedEntities.ToList();
        if (selectedEntities.Count == 0) return;
        
        var composite = new CompositeCommand($"Delete {selectedEntities.Count} entities");
        foreach (var entity in selectedEntities)
        {
            composite.Add(new RemoveEntityCommand(
                _editorCanvas.Entities, entity,
                () => _editorCanvas.InvalidateVisual()
            ));
        }
        _commandManager.Execute(composite);
        _editorCanvas.ClearSelection();
    }
    
    private void SelectAll() 
    { 
        _editorCanvas.SelectAll();
    }
    private void ToggleGrid() => _editorCanvas.ShowGrid = !_editorCanvas.ShowGrid;
    private void ToggleCollision() => _editorCanvas.ShowCollision = !_editorCanvas.ShowCollision;
    private void ZoomIn() => _editorCanvas.Zoom *= 1.25f;
    private void ZoomOut() => _editorCanvas.Zoom /= 1.25f;
    private void ZoomReset() => _editorCanvas.Zoom = 1f;
    
    private void ShowLevelProperties() 
    { 
        var dialog = new LevelPropertiesDialog(_currentLevel);
        dialog.ShowDialog(this);
    }
    
    private void ResizeLevel() 
    { 
        var dialog = new ResizeLevelDialog(_currentLevel.Width, _currentLevel.Height);
        dialog.OnResize += (newWidth, newHeight) =>
        {
            var command = new ResizeLevelCommand(
                _currentLevel, _editorCanvas.Tiles, newWidth, newHeight,
                () => _editorCanvas.InvalidateVisual()
            );
            _commandManager.Execute(command);
        };
        dialog.ShowDialog(this);
    }
    
    private void TestLevel() 
    { 
        // Save to temp file and launch game with that level
        string tempPath = Path.Combine(Path.GetTempPath(), "test-level.json");
        
        // Export current editor state to level data
        var testLevel = ExportLevelData();
        var json = System.Text.Json.JsonSerializer.Serialize(testLevel, new System.Text.Json.JsonSerializerOptions
        {
            WriteIndented = true
        });
        File.WriteAllText(tempPath, json);
        
        // Launch game window with test level
        var gameWindow = new TestGameWindow(tempPath);
        gameWindow.Show();
    }
    
    private LevelData ExportLevelData()
    {
        // Copy current level and populate with editor tile data
        var level = new LevelData
        {
            Id = _currentLevel.Id,
            Name = _currentLevel.Name,
            World = _currentLevel.World,
            Level = _currentLevel.Level,
            Width = _currentLevel.Width,
            Height = _currentLevel.Height,
            Type = _currentLevel.Type,
            TimeLimit = _currentLevel.TimeLimit,
            Background = _currentLevel.Background,
            Music = _currentLevel.Music,
            PlayerSpawn = _currentLevel.PlayerSpawn,
            TileLayers = new List<TileLayerData>(),
            Entities = _editorCanvas.Entities.ToList()
        };

        // Convert tile array to tile layers as comma-separated strings
        string[] layerNames = { "Background", "Main", "Foreground" };
        for (int layer = 0; layer < 3; layer++)
        {
            var tileValues = new List<int>();
            
            for (int y = 0; y < level.Height; y++)
            {
                for (int x = 0; x < level.Width; x++)
                {
                    int tileIndex = _editorCanvas.Tiles[x, y, layer];
                    tileValues.Add(tileIndex);
                }
            }

            var layerData = new TileLayerData
            {
                Name = layerNames[layer],
                ZOrder = layer,
                Tiles = string.Join(",", tileValues)
            };

            level.TileLayers.Add(layerData);
        }

        return level;
    }
    
    private void ShowAbout() 
    { 
        var dialog = new Window
        {
            Title = "About",
            Width = 300,
            Height = 200,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Content = new StackPanel
            {
                Margin = new Thickness(20),
                Spacing = 10,
                Children =
                {
                    new TextBlock { Text = "Super Mario Bros. Level Editor", FontWeight = FontWeight.Bold, FontSize = 16 },
                    new TextBlock { Text = "Version 1.0" },
                    new TextBlock { Text = "Built with Avalonia UI and SkiaSharp" },
                    new TextBlock { Text = "© 2024 Educational Project", Margin = new Thickness(0, 20, 0, 0) }
                }
            }
        };
        dialog.ShowDialog(this);
    }
}

/// <summary>
/// Editor tool modes.
/// </summary>
public enum EditorTool
{
    Select,
    Pencil,
    Eraser,
    Fill,
    Entity
}

/// <summary>
/// Canvas for rendering and editing levels.
/// </summary>
public class EditorCanvas : Control
{
    private LevelData? _level;
    private readonly int[,,] _tiles; // [x, y, layer]
    private readonly List<EntityData> _entities = new();
    private readonly HashSet<EntityData> _selectedEntities = new();
    
    public float Zoom { get; set; } = 2f;
    public bool ShowGrid { get; set; } = true;
    public bool ShowCollision { get; set; } = false;
    public EditorTool CurrentTool { get; set; } = EditorTool.Select;
    
    /// <summary>
    /// Direct access to tile array for commands.
    /// </summary>
    public int[,,] Tiles => _tiles;
    
    /// <summary>
    /// Direct access to entities list for commands.
    /// </summary>
    public List<EntityData> Entities => _entities;
    
    /// <summary>
    /// Currently selected entities.
    /// </summary>
    public IEnumerable<EntityData> SelectedEntities => _selectedEntities;

    public event Action<int, int, PointerPressedEventArgs>? OnTileClicked;
    public event Action<EntityData>? OnEntityClicked;

    public EditorCanvas()
    {
        _tiles = new int[512, 32, 3]; // Max level size
        
        // Initialize all tiles to -1 (empty)
        for (int x = 0; x < 512; x++)
            for (int y = 0; y < 32; y++)
                for (int l = 0; l < 3; l++)
                    _tiles[x, y, l] = -1;
    }

    public void SetLevel(LevelData level)
    {
        _level = level;
        Width = level.Width * 16 * Zoom;
        Height = level.Height * 16 * Zoom;
        
        _entities.Clear();
        _entities.AddRange(level.Entities);
        _selectedEntities.Clear();
        
        // Clear all tiles first
        for (int x = 0; x < 512; x++)
            for (int y = 0; y < 32; y++)
                for (int l = 0; l < 3; l++)
                    _tiles[x, y, l] = -1;
        
        // Load tiles from level data (comma-separated format)
        foreach (var layer in level.TileLayers)
        {
            int layerIndex = layer.ZOrder;
            if (!string.IsNullOrEmpty(layer.Tiles))
            {
                var tileArray = layer.ParseTiles(level.Width, level.Height);
                for (int x = 0; x < level.Width && x < 512; x++)
                {
                    for (int y = 0; y < level.Height && y < 32; y++)
                    {
                        _tiles[x, y, layerIndex] = tileArray[x, y];
                    }
                }
            }
        }
        
        InvalidateVisual();
    }

    public void SetTile(int x, int y, int layer, int tileIndex)
    {
        if (x >= 0 && x < 512 && y >= 0 && y < 32 && layer >= 0 && layer < 3)
        {
            _tiles[x, y, layer] = tileIndex;
            InvalidateVisual();
        }
    }
    
    public void ClearSelection()
    {
        _selectedEntities.Clear();
        InvalidateVisual();
    }
    
    public void SelectAll()
    {
        _selectedEntities.Clear();
        foreach (var entity in _entities)
        {
            _selectedEntities.Add(entity);
        }
        InvalidateVisual();
    }
    
    public void SelectEntity(EntityData entity, bool addToSelection = false)
    {
        if (!addToSelection)
        {
            _selectedEntities.Clear();
        }
        _selectedEntities.Add(entity);
        InvalidateVisual();
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        
        var pos = e.GetPosition(this);
        int tileX = (int)(pos.X / (16 * Zoom));
        int tileY = (int)(pos.Y / (16 * Zoom));
        
        OnTileClicked?.Invoke(tileX, tileY, e);
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        
        // Dragging support
        if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            var pos = e.GetPosition(this);
            int tileX = (int)(pos.X / (16 * Zoom));
            int tileY = (int)(pos.Y / (16 * Zoom));
            
            OnTileClicked?.Invoke(tileX, tileY, null!);
        }
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);

        if (_level == null) return;

        // Background
        var skyColor = _level.Type switch
        {
            LevelType.Underground => AvaloniaColor.FromRgb(0, 0, 0),
            LevelType.Underwater => AvaloniaColor.FromRgb(60, 140, 255),
            LevelType.Castle => AvaloniaColor.FromRgb(0, 0, 0),
            _ => AvaloniaColor.FromRgb(92, 148, 252)
        };
        context.FillRectangle(new SolidColorBrush(skyColor), new Rect(0, 0, Bounds.Width, Bounds.Height));

        // Draw tiles
        for (int layer = 0; layer < 3; layer++)
        {
            for (int x = 0; x < _level.Width; x++)
            {
                for (int y = 0; y < _level.Height; y++)
                {
                    int tile = _tiles[x, y, layer];
                    if (tile >= 0)
                    {
                        var rect = new Rect(x * 16 * Zoom, y * 16 * Zoom, 16 * Zoom, 16 * Zoom);
                        
                        // Placeholder colors for different tile types
                        var tileColor = tile switch
                        {
                            0 => AvaloniaColor.FromRgb(139, 90, 43),  // Ground (brown)
                            1 => AvaloniaColor.FromRgb(180, 80, 60),  // Brick
                            2 => AvaloniaColor.FromRgb(100, 100, 100), // Stone
                            3 => AvaloniaColor.FromRgb(255, 200, 0),   // Question block
                            4 => AvaloniaColor.FromRgb(0, 128, 0),     // Pipe
                            5 => AvaloniaColor.FromRgb(255, 255, 255), // Cloud
                            6 => AvaloniaColor.FromRgb(34, 139, 34),   // Bush
                            7 => AvaloniaColor.FromRgb(139, 200, 139), // Hill
                            _ => AvaloniaColor.FromRgb(128, 128, 128)
                        };
                        
                        context.FillRectangle(new SolidColorBrush(tileColor), rect);
                    }
                }
            }
        }

        // Draw entities
        foreach (var entity in _entities)
        {
            var pos = entity.Position.ToVector();
            var rect = new Rect(pos.X * Zoom, pos.Y * Zoom, 16 * Zoom, 16 * Zoom);
            
            var entityColor = entity.Type.ToLower() switch
            {
                "goomba" => AvaloniaColor.FromRgb(128, 64, 0),
                "koopa" or "koopa_green" => AvaloniaColor.FromRgb(0, 128, 0),
                "koopa_red" => AvaloniaColor.FromRgb(200, 0, 0),
                "coin" => AvaloniaColor.FromRgb(255, 215, 0),
                "questionblock" => AvaloniaColor.FromRgb(255, 200, 0),
                _ => AvaloniaColor.FromRgb(200, 0, 200)
            };
            
            context.FillRectangle(new SolidColorBrush(entityColor), rect);
        }

        // Draw grid
        if (ShowGrid)
        {
            var gridPen = new Pen(new SolidColorBrush(AvaloniaColor.FromArgb(80, 255, 255, 255)), 1);
            
            for (int x = 0; x <= _level.Width; x++)
            {
                context.DrawLine(gridPen, new Point(x * 16 * Zoom, 0), new Point(x * 16 * Zoom, _level.Height * 16 * Zoom));
            }
            for (int y = 0; y <= _level.Height; y++)
            {
                context.DrawLine(gridPen, new Point(0, y * 16 * Zoom), new Point(_level.Width * 16 * Zoom, y * 16 * Zoom));
            }
        }

        // Draw spawn point
        var spawnRect = new Rect(
            _level.PlayerSpawn.X * Zoom - 8 * Zoom,
            _level.PlayerSpawn.Y * Zoom - 16 * Zoom,
            16 * Zoom,
            16 * Zoom
        );
        context.FillRectangle(new SolidColorBrush(AvaloniaColor.FromRgb(255, 0, 0)), spawnRect);
    }
}

/// <summary>
/// Properties panel for editing selected objects.
/// </summary>
public class PropertiesPanel : UserControl
{
    private object? _target;
    
    public new event Action<string, object>? OnPropertyChanged;

    public PropertiesPanel()
    {
        var border = new Border
        {
            Background = new SolidColorBrush(AvaloniaColor.FromRgb(250, 250, 250)),
            Padding = new Thickness(8)
        };

        var panel = new StackPanel { Spacing = 8 };
        
        panel.Children.Add(new TextBlock { Text = "Properties", FontWeight = FontWeight.Bold });
        panel.Children.Add(new TextBlock { Text = "Select an object to view properties." });
        
        border.Child = panel;
        Content = border;
    }

    public void SetTarget(object target)
    {
        _target = target;
        // TODO: Rebuild properties UI based on target type
    }
}

/// <summary>
/// Tile palette for selecting tiles.
/// </summary>
public class TilePalette
{
    public int SelectedTile { get; set; } = -1;
    public int SelectedLayer { get; set; } = 1;
}

/// <summary>
/// Entity palette for selecting entity types.
/// </summary>
public class EntityPalette
{
    public string? SelectedEntityType { get; set; }
}

/// <summary>
/// Simple relay command implementation.
/// </summary>
public class RelayCommand : System.Windows.Input.ICommand
{
    private readonly Action _execute;
    
    public RelayCommand(Action execute)
    {
        _execute = execute;
    }

    public bool CanExecute(object? parameter) => true;
    public void Execute(object? parameter) => _execute();
    public event EventHandler? CanExecuteChanged;
}

/// <summary>
/// Dialog for editing level properties.
/// </summary>
public class LevelPropertiesDialog : Window
{
    public LevelPropertiesDialog(LevelData level)
    {
        Title = "Level Properties";
        Width = 400;
        Height = 500;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

        var panel = new StackPanel { Margin = new Thickness(16), Spacing = 12 };

        // Name
        panel.Children.Add(new TextBlock { Text = "Name:" });
        var nameBox = new TextBox { Text = level.Name };
        nameBox.TextChanged += (s, e) => level.Name = nameBox.Text ?? "";
        panel.Children.Add(nameBox);

        // World
        panel.Children.Add(new TextBlock { Text = "World:" });
        var worldBox = new NumericUpDown { Value = level.World, Minimum = 1, Maximum = 8 };
        worldBox.ValueChanged += (s, e) => level.World = (int)(worldBox.Value ?? 1);
        panel.Children.Add(worldBox);

        // Level
        panel.Children.Add(new TextBlock { Text = "Level:" });
        var levelBox = new NumericUpDown { Value = level.Level, Minimum = 1, Maximum = 4 };
        levelBox.ValueChanged += (s, e) => level.Level = (int)(levelBox.Value ?? 1);
        panel.Children.Add(levelBox);

        // Type
        panel.Children.Add(new TextBlock { Text = "Type:" });
        var typeCombo = new ComboBox { Items = { "Overworld", "Underground", "Underwater", "Castle" } };
        typeCombo.SelectedIndex = (int)level.Type;
        typeCombo.SelectionChanged += (s, e) => level.Type = (LevelType)typeCombo.SelectedIndex;
        panel.Children.Add(typeCombo);

        // Time Limit
        panel.Children.Add(new TextBlock { Text = "Time Limit:" });
        var timeBox = new NumericUpDown { Value = level.TimeLimit, Minimum = 100, Maximum = 999 };
        timeBox.ValueChanged += (s, e) => level.TimeLimit = (int)(timeBox.Value ?? 400);
        panel.Children.Add(timeBox);

        // Music
        panel.Children.Add(new TextBlock { Text = "Music:" });
        var musicCombo = new ComboBox { Items = { "overworld", "underground", "underwater", "castle" } };
        musicCombo.SelectedItem = level.Music;
        musicCombo.SelectionChanged += (s, e) => level.Music = musicCombo.SelectedItem?.ToString() ?? "overworld";
        panel.Children.Add(musicCombo);

        // Close button
        var closeButton = new Button { Content = "Close", HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 16, 0, 0) };
        closeButton.Click += (s, e) => Close();
        panel.Children.Add(closeButton);

        Content = panel;
    }
}

/// <summary>
/// Dialog for resizing the level.
/// </summary>
public class ResizeLevelDialog : Window
{
    public event Action<int, int>? OnResize;

    public ResizeLevelDialog(int currentWidth, int currentHeight)
    {
        Title = "Resize Level";
        Width = 300;
        Height = 200;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

        var panel = new StackPanel { Margin = new Thickness(16), Spacing = 12 };

        panel.Children.Add(new TextBlock { Text = "Width (tiles):" });
        var widthBox = new NumericUpDown { Value = currentWidth, Minimum = 20, Maximum = 500 };
        panel.Children.Add(widthBox);

        panel.Children.Add(new TextBlock { Text = "Height (tiles):" });
        var heightBox = new NumericUpDown { Value = currentHeight, Minimum = 13, Maximum = 30 };
        panel.Children.Add(heightBox);

        var buttonPanel = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Spacing = 8 };
        
        var okButton = new Button { Content = "OK" };
        okButton.Click += (s, e) =>
        {
            OnResize?.Invoke((int)(widthBox.Value ?? currentWidth), (int)(heightBox.Value ?? currentHeight));
            Close();
        };
        
        var cancelButton = new Button { Content = "Cancel" };
        cancelButton.Click += (s, e) => Close();
        
        buttonPanel.Children.Add(okButton);
        buttonPanel.Children.Add(cancelButton);
        panel.Children.Add(buttonPanel);

        Content = panel;
    }
}

/// <summary>
/// Window for testing levels in-editor.
/// </summary>
public class TestGameWindow : Window
{
    private readonly string _levelPath;

    public TestGameWindow(string levelPath)
    {
        _levelPath = levelPath;
        
        Title = "Test Level - Press ESC to stop";
        Width = 768;
        Height = 720;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;

        var panel = new StackPanel
        {
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center
        };

        panel.Children.Add(new TextBlock
        {
            Text = "Game Preview",
            FontSize = 24,
            FontWeight = FontWeight.Bold,
            HorizontalAlignment = HorizontalAlignment.Center
        });

        panel.Children.Add(new TextBlock
        {
            Text = $"Loading level from: {Path.GetFileName(_levelPath)}",
            Margin = new Thickness(0, 16, 0, 0),
            HorizontalAlignment = HorizontalAlignment.Center
        });

        panel.Children.Add(new TextBlock
        {
            Text = "Press ESC to return to editor",
            Margin = new Thickness(0, 8, 0, 0),
            HorizontalAlignment = HorizontalAlignment.Center,
            Foreground = new SolidColorBrush(AvaloniaColor.FromRgb(128, 128, 128))
        });

        // Placeholder for actual game rendering
        var gameArea = new Border
        {
            Width = 512,
            Height = 480,
            Margin = new Thickness(0, 24, 0, 0),
            Background = new SolidColorBrush(AvaloniaColor.FromRgb(92, 148, 252)),
            BorderBrush = new SolidColorBrush(AvaloniaColor.FromRgb(0, 0, 0)),
            BorderThickness = new Thickness(2),
            Child = new TextBlock
            {
                Text = "Game would render here\n(Integrate GameWindow rendering)",
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                TextAlignment = TextAlignment.Center
            }
        };
        panel.Children.Add(gameArea);

        Content = panel;

        KeyDown += (s, e) =>
        {
            if (e.Key == Avalonia.Input.Key.Escape)
            {
                Close();
            }
        };
    }
}
