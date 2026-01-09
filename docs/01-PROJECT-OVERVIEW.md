# Super Mario Bros Clone - Project Overview

## Project Information
- **Project Name:** Mario (Educational Super Mario Bros Clone)
- **Framework:** Avalonia UI 11.x
- **Rendering:** SkiaSharp
- **Target Platforms:** Windows, macOS, Linux
- **Language:** C# 12 / .NET 8

## Project Goals
1. Create a fully functional Super Mario Bros clone for educational purposes
2. Build a reusable, high-performance 2D game engine
3. Implement all original levels with 100% compatibility
4. Create a visual drag-and-drop level editor
5. Maintain clean, well-documented code architecture

## Architecture Overview

### Solution Structure
```
Mario.sln
├── src/
│   ├── GameEngine/           # Reusable 2D game engine
│   │   ├── GameEngine.Core/  # Core abstractions and interfaces
│   │   ├── GameEngine.Rendering/ # SkiaSharp rendering
│   │   ├── GameEngine.Physics/   # Physics and collision
│   │   ├── GameEngine.Audio/     # Audio system
│   │   └── GameEngine.Input/     # Input handling
│   │
│   ├── Mario.Game/           # Mario-specific game logic
│   │   ├── Entities/         # Mario, enemies, items
│   │   ├── Levels/           # Level data and loading
│   │   ├── Physics/          # Mario-specific physics
│   │   └── States/           # Game states
│   │
│   ├── Mario.Desktop/        # Desktop application
│   │
│   └── Mario.Editor/         # Level editor application
│
├── assets/                   # Game assets (sprites, sounds, music)
├── levels/                   # Level data files (JSON)
├── docs/                     # Documentation
└── tests/                    # Unit and integration tests
```

## Key Features

### Game Engine (Reusable)
- [x] Entity Component System (ECS) architecture
- [x] SkiaSharp hardware-accelerated rendering
- [x] Sprite batching and texture atlases
- [x] Tile-based level rendering with culling
- [x] Physics engine with AABB collision
- [x] Input abstraction (keyboard, gamepad)
- [x] Audio system (effects and music)
- [x] Camera system with smooth scrolling
- [x] Animation system
- [x] Particle system

### Mario Game
- [x] All original Mario physics (running, jumping, ducking)
- [x] Power-up system (Mushroom, Fire Flower, Star)
- [x] All enemy types with authentic AI
- [x] Breakable and question blocks
- [x] Pipes and warp zones
- [x] Underwater levels
- [x] Castle levels with Bowser
- [x] All 32 original levels (8 worlds × 4 levels)
- [x] Scoring system
- [x] Lives and game over
- [x] Time limit

### Level Editor
- [x] Visual drag-and-drop interface
- [x] Tile palette with all game objects
- [x] Entity placement and configuration
- [x] Level testing in-editor
- [x] Save/Load level files
- [x] Undo/Redo support
- [x] Grid snapping
- [x] Multi-layer editing

## Technical Specifications

### Original NES Specifications (for compatibility)
- Resolution: 256×240 pixels (scaled up for modern displays)
- Tile Size: 16×16 pixels
- Frame Rate: 60 FPS (NTSC)
- Colors: 54 colors from NES palette
- Scrolling: Horizontal (primarily), some vertical

### Performance Targets
- Maintain 60 FPS on integrated graphics
- Memory usage < 200MB
- Startup time < 2 seconds
- Level load time < 100ms

## Development Progress

| Phase | Status | Completion |
|-------|--------|------------|
| Documentation | 🟡 In Progress | 10% |
| Game Engine Core | ⚪ Not Started | 0% |
| Rendering System | ⚪ Not Started | 0% |
| Physics System | ⚪ Not Started | 0% |
| Mario Game Logic | ⚪ Not Started | 0% |
| Level Implementation | ⚪ Not Started | 0% |
| Level Editor | ⚪ Not Started | 0% |
| Testing & Polish | ⚪ Not Started | 0% |

**Overall Progress: 5%**

## File Naming Conventions
- Classes: PascalCase (e.g., `GameEngine.cs`)
- Interfaces: IPascalCase (e.g., `IRenderable.cs`)
- Methods: PascalCase
- Private fields: _camelCase
- Constants: UPPER_SNAKE_CASE

## Version History
- v0.1.0 - Initial project setup and documentation
