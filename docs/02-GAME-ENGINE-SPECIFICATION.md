# Game Engine Specification

## Overview
The game engine is designed to be completely reusable and not specific to Super Mario Bros. It provides all the foundational systems needed for 2D side-scrolling games.

## Core Systems

### 1. Entity Component System (ECS)

#### Entity
```csharp
public class Entity
{
    public Guid Id { get; }
    public string Tag { get; set; }
    public bool IsActive { get; set; }
    public Transform Transform { get; }
    public Entity? Parent { get; set; }
    public List<Entity> Children { get; }
    
    // Component management
    public T AddComponent<T>() where T : Component, new();
    public T? GetComponent<T>() where T : Component;
    public bool HasComponent<T>() where T : Component;
    public void RemoveComponent<T>() where T : Component;
}
```

#### Component Base
```csharp
public abstract class Component
{
    public Entity Entity { get; internal set; }
    public bool IsEnabled { get; set; }
    
    public virtual void OnAttach() { }
    public virtual void OnDetach() { }
    public virtual void Update(GameTime gameTime) { }
}
```

#### Transform
```csharp
public class Transform
{
    public Vector2 Position { get; set; }
    public Vector2 Scale { get; set; }
    public float Rotation { get; set; }
    public Vector2 WorldPosition { get; }
}
```

### 2. Rendering System

#### Render Pipeline
1. Clear screen
2. Begin batch
3. Render background layers (parallax)
4. Render tile layers (with culling)
5. Render entities (sorted by Z-order)
6. Render particles
7. Render UI overlay
8. End batch
9. Present

#### Sprite Rendering
```csharp
public class SpriteRenderer : Component
{
    public Texture2D Texture { get; set; }
    public Rectangle SourceRect { get; set; }
    public Color Tint { get; set; }
    public SpriteEffects Effects { get; set; }
    public int ZOrder { get; set; }
    public Vector2 Origin { get; set; }
}
```

#### Texture Atlas
```csharp
public class TextureAtlas
{
    public SKBitmap Bitmap { get; }
    public Dictionary<string, Rectangle> Regions { get; }
    
    public Rectangle GetRegion(string name);
    public TextureAtlas LoadFromJson(string path);
}
```

#### Tile Map Renderer
```csharp
public class TileMapRenderer
{
    public TileSet TileSet { get; set; }
    public int[,] TileData { get; set; }
    public int TileWidth { get; }
    public int TileHeight { get; }
    
    public void Render(SKCanvas canvas, Camera camera);
    public void SetTile(int x, int y, int tileId);
    public int GetTile(int x, int y);
}
```

### 3. Physics System

#### Physics World
```csharp
public class PhysicsWorld
{
    public Vector2 Gravity { get; set; }
    public List<RigidBody> Bodies { get; }
    public List<Collider> Colliders { get; }
    
    public void Step(float deltaTime);
    public List<RaycastHit> Raycast(Vector2 origin, Vector2 direction, float distance);
    public List<Collider> OverlapBox(Rectangle bounds);
}
```

#### Rigid Body
```csharp
public class RigidBody : Component
{
    public Vector2 Velocity { get; set; }
    public Vector2 Acceleration { get; set; }
    public float Mass { get; set; }
    public float Friction { get; set; }
    public float Bounciness { get; set; }
    public bool IsKinematic { get; set; }
    public bool UseGravity { get; set; }
    
    public void AddForce(Vector2 force);
    public void AddImpulse(Vector2 impulse);
}
```

#### Colliders
```csharp
public abstract class Collider : Component
{
    public bool IsTrigger { get; set; }
    public CollisionLayer Layer { get; set; }
    public CollisionLayer Mask { get; set; }
    public Vector2 Offset { get; set; }
    
    public abstract Rectangle Bounds { get; }
    public abstract bool Intersects(Collider other);
    
    public event Action<Collision> OnCollisionEnter;
    public event Action<Collision> OnCollisionStay;
    public event Action<Collision> OnCollisionExit;
    public event Action<Collider> OnTriggerEnter;
    public event Action<Collider> OnTriggerExit;
}

public class BoxCollider : Collider
{
    public Vector2 Size { get; set; }
}

public class CircleCollider : Collider
{
    public float Radius { get; set; }
}
```

#### Collision Response
```csharp
public struct Collision
{
    public Collider Other { get; }
    public Vector2 ContactPoint { get; }
    public Vector2 Normal { get; }
    public float Penetration { get; }
}
```

### 4. Animation System

#### Animator
```csharp
public class Animator : Component
{
    public AnimationClip CurrentClip { get; }
    public float Speed { get; set; }
    public bool IsPlaying { get; }
    
    public void Play(string clipName);
    public void Stop();
    public void Pause();
    public void AddClip(AnimationClip clip);
}
```

#### Animation Clip
```csharp
public class AnimationClip
{
    public string Name { get; set; }
    public List<AnimationFrame> Frames { get; set; }
    public bool IsLooping { get; set; }
    public float FrameRate { get; set; }
    
    public event Action OnComplete;
}

public class AnimationFrame
{
    public Rectangle SourceRect { get; set; }
    public float Duration { get; set; }
    public Vector2 Offset { get; set; }
}
```

### 5. Input System

#### Input Manager
```csharp
public static class Input
{
    // Keyboard
    public static bool IsKeyDown(Key key);
    public static bool IsKeyPressed(Key key);  // Just pressed this frame
    public static bool IsKeyReleased(Key key); // Just released this frame
    
    // Gamepad
    public static bool IsButtonDown(GamepadButton button, int playerIndex = 0);
    public static bool IsButtonPressed(GamepadButton button, int playerIndex = 0);
    public static Vector2 GetLeftStick(int playerIndex = 0);
    public static Vector2 GetRightStick(int playerIndex = 0);
    
    // Action mapping
    public static void MapAction(string action, params Key[] keys);
    public static bool IsActionDown(string action);
    public static bool IsActionPressed(string action);
}
```

#### Input Actions (Game-Agnostic)
```csharp
public class InputAction
{
    public string Name { get; set; }
    public List<Key> KeyboardBindings { get; set; }
    public List<GamepadButton> GamepadBindings { get; set; }
}
```

### 6. Audio System

#### Audio Manager
```csharp
public static class Audio
{
    // Sound effects
    public static void PlaySound(string soundId, float volume = 1.0f);
    public static void StopSound(string soundId);
    
    // Music
    public static void PlayMusic(string musicId, bool loop = true);
    public static void StopMusic();
    public static void PauseMusic();
    public static void ResumeMusic();
    
    // Volume control
    public static float MasterVolume { get; set; }
    public static float MusicVolume { get; set; }
    public static float SfxVolume { get; set; }
}
```

### 7. Camera System

#### Camera
```csharp
public class Camera
{
    public Vector2 Position { get; set; }
    public float Zoom { get; set; }
    public Rectangle Viewport { get; }
    public Rectangle WorldBounds { get; set; }
    
    // Transforms
    public Vector2 ScreenToWorld(Vector2 screenPos);
    public Vector2 WorldToScreen(Vector2 worldPos);
    public Matrix3x2 TransformMatrix { get; }
    
    // Following
    public Entity? Target { get; set; }
    public Vector2 FollowOffset { get; set; }
    public float FollowSmoothness { get; set; }
    
    // Bounds
    public void ClampToBounds();
}
```

### 8. Scene Management

#### Scene
```csharp
public abstract class Scene
{
    public string Name { get; }
    public List<Entity> Entities { get; }
    public Camera MainCamera { get; }
    public PhysicsWorld Physics { get; }
    
    public virtual void OnLoad() { }
    public virtual void OnUnload() { }
    public virtual void Update(GameTime gameTime) { }
    public virtual void Render(SKCanvas canvas) { }
    
    public Entity CreateEntity(string? tag = null);
    public void DestroyEntity(Entity entity);
    public Entity? FindEntityByTag(string tag);
    public List<Entity> FindEntitiesByTag(string tag);
}
```

#### Scene Manager
```csharp
public static class SceneManager
{
    public static Scene? CurrentScene { get; }
    
    public static void LoadScene(Scene scene);
    public static void LoadScene(string sceneName);
    public static void RegisterScene(string name, Scene scene);
}
```

### 9. Particle System

#### Particle Emitter
```csharp
public class ParticleEmitter : Component
{
    public ParticleSettings Settings { get; set; }
    public bool IsEmitting { get; set; }
    public int MaxParticles { get; set; }
    
    public void Emit(int count = 1);
    public void Clear();
}

public class ParticleSettings
{
    public Texture2D Texture { get; set; }
    public float Lifetime { get; set; }
    public Range<float> Speed { get; set; }
    public Range<float> Direction { get; set; }
    public Range<Color> ColorOverLife { get; set; }
    public Range<float> ScaleOverLife { get; set; }
    public Vector2 Gravity { get; set; }
}
```

### 10. Resource Management

#### Asset Manager
```csharp
public static class Assets
{
    public static T Load<T>(string path) where T : class;
    public static void Preload<T>(string path) where T : class;
    public static void Unload(string path);
    public static void UnloadAll();
    
    // Specific loaders
    public static SKBitmap LoadTexture(string path);
    public static TextureAtlas LoadAtlas(string path);
    public static TileSet LoadTileSet(string path);
    public static AnimationClip LoadAnimation(string path);
}
```

## Performance Optimizations

### Rendering
1. **Sprite Batching**: Group sprites by texture to minimize draw calls
2. **Texture Atlases**: Combine sprites into atlases to reduce texture switches
3. **Frustum Culling**: Only render entities within camera view
4. **Tile Culling**: Only render visible tiles
5. **Object Pooling**: Reuse entities and particles

### Physics
1. **Spatial Partitioning**: Use grid or quadtree for collision broadphase
2. **Layer Filtering**: Skip collision checks between non-interacting layers
3. **Sleep System**: Deactivate stationary bodies
4. **Fixed Timestep**: Use consistent physics updates

### Memory
1. **Object Pooling**: For frequently created/destroyed objects
2. **Struct Components**: Use structs for small, frequently accessed data
3. **Lazy Loading**: Load assets only when needed
4. **Asset Streaming**: Unload unused assets

## Threading Model
- Main thread: Update logic, input handling
- Render thread: SkiaSharp rendering (if supported)
- Audio thread: Sound playback
- Asset loading: Background thread with callbacks

## Extension Points
- Custom components
- Custom colliders
- Custom particle behaviors
- Custom asset loaders
- Custom render passes
