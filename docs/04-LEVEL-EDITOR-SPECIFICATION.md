# Level Editor Specification

## Overview
The Level Editor is a standalone Avalonia application that allows users to create, edit, and test Super Mario Bros levels using a visual drag-and-drop interface.

## User Interface Layout

```
┌─────────────────────────────────────────────────────────────────────────────┐
│  File   Edit   View   Level   Tools   Help                    [_][□][X]    │
├─────────────────────────────────────────────────────────────────────────────┤
│ [New][Open][Save] | [Undo][Redo] | [Play][Stop] | [Grid][Snap] | [Zoom ▼]  │
├────────────┬────────────────────────────────────────────────────┬───────────┤
│            │                                                    │           │
│   TILE     │                                                    │  ENTITY   │
│  PALETTE   │              LEVEL VIEWPORT                        │ PROPERTIES│
│            │                                                    │           │
│ ┌────────┐ │    ┌─────────────────────────────────────────┐    │ Name:     │
│ │ Ground │ │    │                                         │    │ [_______] │
│ │ Blocks │ │    │     Visual representation of level      │    │           │
│ │ Pipes  │ │    │     with grid overlay                   │    │ Position: │
│ │ Decor  │ │    │                                         │    │ X: [___]  │
│ │        │ │    │     Drag tiles from palette             │    │ Y: [___]  │
│ └────────┘ │    │     Click to select/edit                │    │           │
│            │    │                                         │    │ Type:     │
│ ┌────────┐ │    └─────────────────────────────────────────┘    │ [Goomba▼] │
│ │Enemies │ │                                                    │           │
│ │ Items  │ │    [◀ Scroll ▶]                                   │ Direction:│
│ │ Special│ │                                                    │ [Left ▼]  │
│ └────────┘ │                                                    │           │
│            │                                                    │ Contains: │
├────────────┴────────────────────────────────────────────────────┴───────────┤
│ LAYERS: [✓] Background  [✓] Main  [✓] Foreground  [✓] Entities  [✓] Triggers│
├─────────────────────────────────────────────────────────────────────────────┤
│ Ready | Level: 1-1 | Size: 200x15 | Zoom: 100% | Grid: ON | Pos: (24, 12)  │
└─────────────────────────────────────────────────────────────────────────────┘
```

## Features

### 1. Tile Palette

#### Categories
- **Ground**: Floor tiles, platforms, different terrain types
- **Blocks**: Bricks, question blocks, hidden blocks, empty blocks
- **Pipes**: Various pipe sizes and orientations
- **Decoration**: Bushes, clouds, hills, trees
- **Structures**: Stairs, bridges, castles
- **Water**: Water tiles, waterfalls
- **Special**: Flagpoles, axes, springs

#### Palette Features
- Categorized tabs for easy navigation
- Search/filter functionality
- Recently used tiles section
- Custom tile sets support
- Preview on hover

### 2. Entity Palette

#### Enemy Types
- Goomba
- Koopa Troopa (Green/Red)
- Piranha Plant
- Hammer Bros
- Lakitu
- Spiny
- Buzzy Beetle
- Bullet Bill Cannon
- Cheep-Cheep
- Blooper
- Bowser

#### Items
- Mushroom (in block)
- Fire Flower (in block)
- Star (in block)
- 1-Up Mushroom (in block)
- Coin (floating/in block)

#### Special
- Mario spawn point
- Checkpoint
- Warp pipe destination
- Moving platform
- Platform path points

### 3. Level Viewport

#### Rendering
- Real-time preview of level
- Grid overlay (toggleable)
- Zoom levels: 25%, 50%, 100%, 200%, 400%
- Pan with middle mouse or spacebar+drag
- Minimap for large levels

#### Selection
- Click to select single entity/tile
- Shift+click for multiple selection
- Drag rectangle for area selection
- Select all (Ctrl+A)

#### Editing
- Drag to move selected items
- Delete key to remove
- Copy/Paste (Ctrl+C/V)
- Duplicate (Ctrl+D)
- Flip horizontal/vertical

### 4. Properties Panel

#### Tile Properties
- Tile type
- Collision enabled
- Layer assignment
- Custom data

#### Entity Properties
- Entity type
- Position (X, Y)
- Facing direction
- AI behavior settings
- Contents (for blocks)
- Warp destination (for pipes)
- Path points (for moving platforms)

#### Level Properties
- Level name
- World and level number
- Time limit
- Background type
- Music track
- Level width/height

### 5. Layers System

#### Layer Types
1. **Background Layer**: Parallax backgrounds, distant scenery
2. **Back Decoration**: Clouds, hills, decorative elements
3. **Main Layer**: Primary tiles, collision geometry
4. **Front Decoration**: Foreground elements
5. **Entity Layer**: All game entities
6. **Trigger Layer**: Invisible triggers, spawn points, warps

#### Layer Controls
- Visibility toggle per layer
- Lock layer (prevent editing)
- Layer opacity slider
- Active layer selection

### 6. Tools

#### Selection Tool (V)
- Select and move objects
- Resize selection
- Multi-select support

#### Brush Tool (B)
- Paint tiles on map
- Adjustable brush size
- Auto-tiling support

#### Eraser Tool (E)
- Remove tiles/entities
- Adjustable size

#### Fill Tool (G)
- Flood fill area with tile
- Replace similar tiles

#### Rectangle Tool (R)
- Draw filled rectangles
- Draw hollow rectangles

#### Line Tool (L)
- Draw straight lines of tiles

#### Entity Tool (N)
- Place entities from palette
- Configure entity on placement

#### Path Tool (P)
- Create movement paths for platforms
- Define waypoints

### 7. Auto-Tiling

#### Smart Tile Placement
- Automatic corner/edge detection
- Ground auto-connects
- Pipe auto-connects
- Water surface detection

#### Tile Rules
```csharp
public class AutoTileRule
{
    public int TileId { get; set; }
    public bool[,] NeighborPattern { get; set; } // 3x3 grid
    public int ResultTileId { get; set; }
}
```

### 8. Testing Integration

#### Quick Test
- Press Play to test level immediately
- Game starts at Mario spawn point
- Press Stop to return to editor

#### Test Options
- Start position selection
- Power-up state selection
- Invincibility mode
- Show hitboxes
- Show spawn triggers

### 9. File Management

#### Level Format (JSON)
```json
{
  "name": "World 1-1",
  "world": 1,
  "level": 1,
  "width": 200,
  "height": 15,
  "timeLimit": 400,
  "background": "overworld",
  "music": "overworld",
  "layers": {
    "background": {
      "tiles": [[0, 0, ...], ...]
    },
    "main": {
      "tiles": [[0, 0, ...], ...]
    }
  },
  "entities": [
    {
      "type": "goomba",
      "x": 352,
      "y": 208,
      "properties": {
        "direction": "left"
      }
    }
  ],
  "warps": [
    {
      "entranceX": 464,
      "entranceY": 176,
      "destinationType": "underground",
      "destinationX": 32,
      "destinationY": 160
    }
  ],
  "spawnPoint": {
    "x": 32,
    "y": 208
  }
}
```

#### File Operations
- New level (with template selection)
- Open level
- Save / Save As
- Export to game format
- Import from other formats
- Recent files list

### 10. Undo/Redo System

#### Tracked Operations
- Tile placement/removal
- Entity placement/removal
- Entity property changes
- Selection movements
- Layer changes
- Level property changes

#### Implementation
```csharp
public interface IEditorCommand
{
    void Execute();
    void Undo();
    string Description { get; }
}

public class CommandHistory
{
    private Stack<IEditorCommand> _undoStack;
    private Stack<IEditorCommand> _redoStack;
    
    public void Execute(IEditorCommand command);
    public void Undo();
    public void Redo();
    public bool CanUndo { get; }
    public bool CanRedo { get; }
}
```

### 11. Keyboard Shortcuts

| Action | Shortcut |
|--------|----------|
| New Level | Ctrl+N |
| Open Level | Ctrl+O |
| Save | Ctrl+S |
| Save As | Ctrl+Shift+S |
| Undo | Ctrl+Z |
| Redo | Ctrl+Y / Ctrl+Shift+Z |
| Cut | Ctrl+X |
| Copy | Ctrl+C |
| Paste | Ctrl+V |
| Delete | Delete |
| Select All | Ctrl+A |
| Deselect | Escape |
| Selection Tool | V |
| Brush Tool | B |
| Eraser Tool | E |
| Fill Tool | G |
| Rectangle Tool | R |
| Entity Tool | N |
| Toggle Grid | Ctrl+G |
| Toggle Snap | Ctrl+Shift+G |
| Zoom In | Ctrl++ / Scroll Up |
| Zoom Out | Ctrl+- / Scroll Down |
| Reset Zoom | Ctrl+0 |
| Test Level | F5 |
| Stop Test | Shift+F5 |

### 12. Templates

#### Level Templates
- Empty overworld
- Empty underground
- Empty castle
- Empty underwater
- Empty athletic (sky)

#### Prefabs
- Pipe entrance (with warp setup)
- Staircase (end-of-level)
- Question block row
- Brick platform
- Moving platform with path
- Coin arc

## Technical Implementation

### Editor Architecture
```
Mario.Editor/
├── ViewModels/
│   ├── MainViewModel.cs
│   ├── LevelViewModel.cs
│   ├── TilePaletteViewModel.cs
│   ├── EntityPaletteViewModel.cs
│   ├── PropertiesViewModel.cs
│   └── LayerViewModel.cs
├── Views/
│   ├── MainWindow.axaml
│   ├── LevelView.axaml
│   ├── TilePaletteView.axaml
│   ├── EntityPaletteView.axaml
│   ├── PropertiesPanel.axaml
│   └── LayerPanel.axaml
├── Controls/
│   ├── LevelCanvas.cs (SkiaSharp rendering)
│   ├── TileButton.cs
│   └── EntityButton.cs
├── Commands/
│   ├── PlaceTileCommand.cs
│   ├── PlaceEntityCommand.cs
│   ├── MoveSelectionCommand.cs
│   ├── DeleteCommand.cs
│   └── PropertyChangeCommand.cs
├── Services/
│   ├── LevelService.cs
│   ├── ClipboardService.cs
│   └── TestingService.cs
└── Models/
    ├── EditorLevel.cs
    ├── EditorEntity.cs
    └── Selection.cs
```

### Rendering Pipeline
1. Draw background color/image
2. Draw background layer tiles
3. Draw main layer tiles
4. Draw entities
5. Draw foreground layer
6. Draw selection highlights
7. Draw grid overlay
8. Draw tool preview (brush, rectangle, etc.)

### Performance Considerations
- Virtualized tile rendering (only visible tiles)
- Dirty rectangle updates (only re-render changed areas)
- Cached tile textures
- Efficient selection rendering
- Throttled property updates
