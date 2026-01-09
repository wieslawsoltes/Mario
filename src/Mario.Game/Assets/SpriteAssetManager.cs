using SkiaSharp;
using GameEngine.Core;
using GameEngine.Rendering;

namespace Mario.Game.Assets;

/// <summary>
/// Manages loading and accessing all game sprite assets.
/// </summary>
public class SpriteAssetManager : IDisposable
{
    private readonly Dictionary<string, TextureAtlas> _atlases = new();
    private readonly Dictionary<string, SKBitmap> _textures = new();
    private readonly Dictionary<string, AnimationClip> _animations = new();
    private bool _disposed;
    private string _basePath = "Assets/Sprites";

    /// <summary>
    /// Base path for asset loading.
    /// </summary>
    public string BasePath
    {
        get => _basePath;
        set => _basePath = value;
    }

    /// <summary>
    /// Gets all loaded atlases.
    /// </summary>
    public IReadOnlyDictionary<string, TextureAtlas> Atlases => _atlases;

    /// <summary>
    /// Gets all loaded textures.
    /// </summary>
    public IReadOnlyDictionary<string, SKBitmap> Textures => _textures;

    /// <summary>
    /// Gets all defined animations.
    /// </summary>
    public IReadOnlyDictionary<string, AnimationClip> Animations => _animations;

    /// <summary>
    /// Loads a texture from file.
    /// </summary>
    public SKBitmap? LoadTexture(string id, string filename)
    {
        string path = Path.Combine(_basePath, filename);
        if (!File.Exists(path)) return null;

        try
        {
            using var stream = File.OpenRead(path);
            var bitmap = SKBitmap.Decode(stream);
            if (bitmap != null)
            {
                _textures[id] = bitmap;
            }
            return bitmap;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Failed to load texture '{id}' from '{path}': {ex.Message}");
            return null;
        }
    }

    /// <summary>
    /// Loads a texture atlas from file with automatic sprite generation.
    /// </summary>
    public TextureAtlas? LoadAtlas(string id, string filename, int tileWidth, int tileHeight)
    {
        var texture = LoadTexture(id, filename);
        if (texture == null) return null;

        var atlas = new TextureAtlas { Texture = texture };
        atlas.CreateFromGrid(tileWidth, tileHeight, $"{id}_");
        _atlases[id] = atlas;
        return atlas;
    }

    /// <summary>
    /// Creates an atlas from an existing texture with manual sprite definitions.
    /// </summary>
    public TextureAtlas CreateAtlas(string id, SKBitmap texture)
    {
        _textures[id] = texture;
        var atlas = new TextureAtlas { Texture = texture };
        _atlases[id] = atlas;
        return atlas;
    }

    /// <summary>
    /// Gets a loaded texture atlas.
    /// </summary>
    public TextureAtlas? GetAtlas(string id)
    {
        _atlases.TryGetValue(id, out var atlas);
        return atlas;
    }

    /// <summary>
    /// Gets a loaded texture.
    /// </summary>
    public SKBitmap? GetTexture(string id)
    {
        _textures.TryGetValue(id, out var texture);
        return texture;
    }

    /// <summary>
    /// Gets a sprite from any loaded atlas.
    /// </summary>
    public Sprite? GetSprite(string atlasId, string spriteName)
    {
        var atlas = GetAtlas(atlasId);
        return atlas?.GetSprite(spriteName);
    }

    /// <summary>
    /// Defines an animation from atlas sprites.
    /// </summary>
    public AnimationClip? DefineAnimation(string id, string atlasId, string[] spriteNames, float frameDuration, bool loop = true)
    {
        var atlas = GetAtlas(atlasId);
        if (atlas == null) return null;

        var clip = new AnimationClip
        {
            Name = id,
            IsLooping = loop,
            Speed = 1.0f
        };

        foreach (var name in spriteNames)
        {
            var sprite = atlas.GetSprite(name);
            if (sprite != null)
            {
                clip.AddFrame(new AnimationFrame(sprite, frameDuration));
            }
        }

        if (clip.FrameCount == 0) return null;

        _animations[id] = clip;
        return clip;
    }

    /// <summary>
    /// Gets a defined animation.
    /// </summary>
    public AnimationClip? GetAnimation(string id)
    {
        _animations.TryGetValue(id, out var animation);
        return animation;
    }

    /// <summary>
    /// Loads all Mario game assets.
    /// </summary>
    public void LoadAllMarioAssets()
    {
        // Load main sprite sheets
        LoadMarioSprites();
        LoadEnemySprites();
        LoadItemSprites();
        LoadTileSprites();
        LoadEffectSprites();
    }

    private void LoadMarioSprites()
    {
        var atlas = LoadAtlas("mario", "mario.png", 16, 16);
        if (atlas == null) return;

        // Define Mario sprites with proper naming
        // Small Mario
        atlas.AddSprite("mario_small_idle", 0, 0, 16, 16);
        atlas.AddSprite("mario_small_walk1", 16, 0, 16, 16);
        atlas.AddSprite("mario_small_walk2", 32, 0, 16, 16);
        atlas.AddSprite("mario_small_walk3", 48, 0, 16, 16);
        atlas.AddSprite("mario_small_jump", 64, 0, 16, 16);
        atlas.AddSprite("mario_small_skid", 80, 0, 16, 16);
        atlas.AddSprite("mario_small_swim1", 96, 0, 16, 16);
        atlas.AddSprite("mario_small_swim2", 112, 0, 16, 16);
        atlas.AddSprite("mario_small_climb1", 128, 0, 16, 16);
        atlas.AddSprite("mario_small_climb2", 144, 0, 16, 16);
        atlas.AddSprite("mario_small_death", 160, 0, 16, 16);

        // Big Mario (32 height)
        atlas.AddSprite("mario_big_idle", 0, 16, 16, 32);
        atlas.AddSprite("mario_big_walk1", 16, 16, 16, 32);
        atlas.AddSprite("mario_big_walk2", 32, 16, 16, 32);
        atlas.AddSprite("mario_big_walk3", 48, 16, 16, 32);
        atlas.AddSprite("mario_big_jump", 64, 16, 16, 32);
        atlas.AddSprite("mario_big_skid", 80, 16, 16, 32);
        atlas.AddSprite("mario_big_crouch", 96, 16, 16, 32);
        atlas.AddSprite("mario_big_swim1", 112, 16, 16, 32);
        atlas.AddSprite("mario_big_swim2", 128, 16, 16, 32);
        atlas.AddSprite("mario_big_climb1", 144, 16, 16, 32);
        atlas.AddSprite("mario_big_climb2", 160, 16, 16, 32);

        // Fire Mario
        atlas.AddSprite("mario_fire_idle", 0, 48, 16, 32);
        atlas.AddSprite("mario_fire_walk1", 16, 48, 16, 32);
        atlas.AddSprite("mario_fire_walk2", 32, 48, 16, 32);
        atlas.AddSprite("mario_fire_walk3", 48, 48, 16, 32);
        atlas.AddSprite("mario_fire_jump", 64, 48, 16, 32);
        atlas.AddSprite("mario_fire_throw", 80, 48, 16, 32);

        // Define animations
        DefineAnimation("mario_small_walk", "mario", 
            new[] { "mario_small_walk1", "mario_small_walk2", "mario_small_walk3" }, 
            0.1f);
        DefineAnimation("mario_small_swim", "mario", 
            new[] { "mario_small_swim1", "mario_small_swim2" }, 
            0.15f);
        DefineAnimation("mario_small_climb", "mario", 
            new[] { "mario_small_climb1", "mario_small_climb2" }, 
            0.15f);

        DefineAnimation("mario_big_walk", "mario", 
            new[] { "mario_big_walk1", "mario_big_walk2", "mario_big_walk3" }, 
            0.1f);
        DefineAnimation("mario_big_swim", "mario", 
            new[] { "mario_big_swim1", "mario_big_swim2" }, 
            0.15f);
        DefineAnimation("mario_big_climb", "mario", 
            new[] { "mario_big_climb1", "mario_big_climb2" }, 
            0.15f);

        DefineAnimation("mario_fire_walk", "mario", 
            new[] { "mario_fire_walk1", "mario_fire_walk2", "mario_fire_walk3" }, 
            0.1f);
    }

    private void LoadEnemySprites()
    {
        var atlas = LoadAtlas("enemies", "enemies.png", 16, 16);
        if (atlas == null) return;

        // Goomba
        atlas.AddSprite("goomba_walk1", 0, 0, 16, 16);
        atlas.AddSprite("goomba_walk2", 16, 0, 16, 16);
        atlas.AddSprite("goomba_squish", 32, 0, 16, 16);

        // Koopa Troopa
        atlas.AddSprite("koopa_green_walk1", 0, 16, 16, 24);
        atlas.AddSprite("koopa_green_walk2", 16, 16, 16, 24);
        atlas.AddSprite("koopa_green_shell", 32, 16, 16, 16);
        atlas.AddSprite("koopa_red_walk1", 48, 16, 16, 24);
        atlas.AddSprite("koopa_red_walk2", 64, 16, 16, 24);
        atlas.AddSprite("koopa_red_shell", 80, 16, 16, 16);

        // Piranha Plant
        atlas.AddSprite("piranha1", 0, 40, 16, 24);
        atlas.AddSprite("piranha2", 16, 40, 16, 24);

        // Bullet Bill
        atlas.AddSprite("bulletbill", 0, 64, 16, 14);

        // Cheep Cheep
        atlas.AddSprite("cheepcheep_red1", 32, 64, 16, 16);
        atlas.AddSprite("cheepcheep_red2", 48, 64, 16, 16);
        atlas.AddSprite("cheepcheep_gray1", 64, 64, 16, 16);
        atlas.AddSprite("cheepcheep_gray2", 80, 64, 16, 16);

        // Blooper
        atlas.AddSprite("blooper1", 0, 80, 16, 24);
        atlas.AddSprite("blooper2", 16, 80, 16, 24);

        // Spiny
        atlas.AddSprite("spiny_walk1", 32, 80, 16, 16);
        atlas.AddSprite("spiny_walk2", 48, 80, 16, 16);
        atlas.AddSprite("spiny_egg", 64, 80, 8, 8);

        // Buzzy Beetle
        atlas.AddSprite("buzzy_walk1", 0, 104, 16, 16);
        atlas.AddSprite("buzzy_walk2", 16, 104, 16, 16);
        atlas.AddSprite("buzzy_shell", 32, 104, 16, 16);

        // Hammer Bro
        atlas.AddSprite("hammerbro_idle", 0, 120, 16, 24);
        atlas.AddSprite("hammerbro_throw", 16, 120, 16, 24);
        atlas.AddSprite("hammerbro_jump", 32, 120, 16, 24);
        atlas.AddSprite("hammer1", 48, 120, 12, 12);
        atlas.AddSprite("hammer2", 60, 120, 12, 12);

        // Lakitu
        atlas.AddSprite("lakitu1", 0, 144, 16, 24);
        atlas.AddSprite("lakitu2", 16, 144, 16, 24);
        atlas.AddSprite("lakitu_throw", 32, 144, 16, 24);

        // Bowser
        atlas.AddSprite("bowser_walk1", 0, 168, 32, 32);
        atlas.AddSprite("bowser_walk2", 32, 168, 32, 32);
        atlas.AddSprite("bowser_breathe1", 64, 168, 32, 32);
        atlas.AddSprite("bowser_breathe2", 96, 168, 32, 32);
        atlas.AddSprite("bowser_fire", 128, 168, 24, 8);

        // Define enemy animations
        DefineAnimation("goomba_walk", "enemies", 
            new[] { "goomba_walk1", "goomba_walk2" }, 0.15f);
        
        DefineAnimation("koopa_green_walk", "enemies", 
            new[] { "koopa_green_walk1", "koopa_green_walk2" }, 0.15f);
        DefineAnimation("koopa_red_walk", "enemies", 
            new[] { "koopa_red_walk1", "koopa_red_walk2" }, 0.15f);
        
        DefineAnimation("piranha", "enemies", 
            new[] { "piranha1", "piranha2" }, 0.2f);
        
        DefineAnimation("cheepcheep_red", "enemies", 
            new[] { "cheepcheep_red1", "cheepcheep_red2" }, 0.2f);
        DefineAnimation("cheepcheep_gray", "enemies", 
            new[] { "cheepcheep_gray1", "cheepcheep_gray2" }, 0.2f);
        
        DefineAnimation("blooper", "enemies", 
            new[] { "blooper1", "blooper2" }, 0.2f);
        
        DefineAnimation("spiny_walk", "enemies", 
            new[] { "spiny_walk1", "spiny_walk2" }, 0.15f);
        
        DefineAnimation("buzzy_walk", "enemies", 
            new[] { "buzzy_walk1", "buzzy_walk2" }, 0.15f);
        
        DefineAnimation("hammer_spin", "enemies", 
            new[] { "hammer1", "hammer2" }, 0.05f);
        
        DefineAnimation("lakitu_idle", "enemies", 
            new[] { "lakitu1", "lakitu2" }, 0.3f);
        
        DefineAnimation("bowser_walk", "enemies", 
            new[] { "bowser_walk1", "bowser_walk2" }, 0.2f);
        DefineAnimation("bowser_breathe", "enemies", 
            new[] { "bowser_breathe1", "bowser_breathe2" }, 0.15f);
    }

    private void LoadItemSprites()
    {
        var atlas = LoadAtlas("items", "items.png", 16, 16);
        if (atlas == null) return;

        // Coins
        atlas.AddSprite("coin1", 0, 0, 16, 16);
        atlas.AddSprite("coin2", 16, 0, 16, 16);
        atlas.AddSprite("coin3", 32, 0, 16, 16);
        atlas.AddSprite("coin4", 48, 0, 16, 16);

        // Mushrooms
        atlas.AddSprite("mushroom_super", 0, 16, 16, 16);
        atlas.AddSprite("mushroom_1up", 16, 16, 16, 16);
        atlas.AddSprite("mushroom_poison", 32, 16, 16, 16);

        // Fire Flower
        atlas.AddSprite("fireflower1", 0, 32, 16, 16);
        atlas.AddSprite("fireflower2", 16, 32, 16, 16);
        atlas.AddSprite("fireflower3", 32, 32, 16, 16);
        atlas.AddSprite("fireflower4", 48, 32, 16, 16);

        // Star
        atlas.AddSprite("star1", 0, 48, 16, 16);
        atlas.AddSprite("star2", 16, 48, 16, 16);
        atlas.AddSprite("star3", 32, 48, 16, 16);
        atlas.AddSprite("star4", 48, 48, 16, 16);

        // Fireball
        atlas.AddSprite("fireball1", 0, 64, 8, 8);
        atlas.AddSprite("fireball2", 8, 64, 8, 8);
        atlas.AddSprite("fireball3", 16, 64, 8, 8);
        atlas.AddSprite("fireball4", 24, 64, 8, 8);

        // Vine
        atlas.AddSprite("vine_top", 0, 80, 16, 16);
        atlas.AddSprite("vine_segment", 16, 80, 16, 16);

        // Spring
        atlas.AddSprite("spring_idle", 0, 96, 16, 16);
        atlas.AddSprite("spring_compressed", 16, 96, 16, 8);
        atlas.AddSprite("spring_release", 32, 96, 16, 24);

        // Flagpole
        atlas.AddSprite("flag", 0, 120, 16, 16);
        atlas.AddSprite("flagpole_top", 16, 120, 8, 8);
        atlas.AddSprite("flagpole_segment", 24, 120, 8, 16);

        // Axe
        atlas.AddSprite("axe1", 0, 136, 16, 16);
        atlas.AddSprite("axe2", 16, 136, 16, 16);
        atlas.AddSprite("axe3", 32, 136, 16, 16);

        // Define item animations
        DefineAnimation("coin", "items", 
            new[] { "coin1", "coin2", "coin3", "coin4" }, 0.1f);
        
        DefineAnimation("fireflower", "items", 
            new[] { "fireflower1", "fireflower2", "fireflower3", "fireflower4" }, 0.1f);
        
        DefineAnimation("star", "items", 
            new[] { "star1", "star2", "star3", "star4" }, 0.05f);
        
        DefineAnimation("fireball", "items", 
            new[] { "fireball1", "fireball2", "fireball3", "fireball4" }, 0.05f);
        
        DefineAnimation("axe", "items", 
            new[] { "axe1", "axe2", "axe3" }, 0.1f);
    }

    private void LoadTileSprites()
    {
        var atlas = LoadAtlas("tiles", "tiles.png", 16, 16);
        if (atlas == null) return;

        // Ground tiles (overworld)
        atlas.AddSprite("ground", 0, 0, 16, 16);
        atlas.AddSprite("brick", 16, 0, 16, 16);
        atlas.AddSprite("question", 32, 0, 16, 16);
        atlas.AddSprite("question_empty", 48, 0, 16, 16);
        atlas.AddSprite("hidden", 64, 0, 16, 16);

        // Block variations
        atlas.AddSprite("brick_underground", 0, 16, 16, 16);
        atlas.AddSprite("brick_castle", 16, 16, 16, 16);
        atlas.AddSprite("block_solid", 32, 16, 16, 16);

        // Pipes
        atlas.AddSprite("pipe_top_left", 0, 32, 16, 16);
        atlas.AddSprite("pipe_top_right", 16, 32, 16, 16);
        atlas.AddSprite("pipe_body_left", 0, 48, 16, 16);
        atlas.AddSprite("pipe_body_right", 16, 48, 16, 16);
        atlas.AddSprite("pipe_horizontal_top", 32, 32, 16, 16);
        atlas.AddSprite("pipe_horizontal_bottom", 32, 48, 16, 16);
        atlas.AddSprite("pipe_horizontal_end_top", 48, 32, 16, 16);
        atlas.AddSprite("pipe_horizontal_end_bottom", 48, 48, 16, 16);

        // Platforms
        atlas.AddSprite("platform_mushroom_top_left", 0, 64, 16, 16);
        atlas.AddSprite("platform_mushroom_top_mid", 16, 64, 16, 16);
        atlas.AddSprite("platform_mushroom_top_right", 32, 64, 16, 16);
        atlas.AddSprite("platform_mushroom_stem", 16, 80, 16, 16);

        // Castle tiles
        atlas.AddSprite("castle_block", 0, 96, 16, 16);
        atlas.AddSprite("castle_floor", 16, 96, 16, 16);
        atlas.AddSprite("castle_window", 32, 96, 16, 16);
        atlas.AddSprite("bridge", 48, 96, 16, 16);
        atlas.AddSprite("chain", 64, 96, 16, 16);
        atlas.AddSprite("lava1", 0, 112, 16, 16);
        atlas.AddSprite("lava2", 16, 112, 16, 16);

        // Background elements
        atlas.AddSprite("cloud_left", 0, 128, 16, 16);
        atlas.AddSprite("cloud_mid", 16, 128, 16, 16);
        atlas.AddSprite("cloud_right", 32, 128, 16, 16);
        atlas.AddSprite("bush_left", 0, 144, 16, 16);
        atlas.AddSprite("bush_mid", 16, 144, 16, 16);
        atlas.AddSprite("bush_right", 32, 144, 16, 16);
        atlas.AddSprite("hill_top", 0, 160, 16, 16);
        atlas.AddSprite("hill_left", 16, 160, 16, 16);
        atlas.AddSprite("hill_right", 32, 160, 16, 16);
        atlas.AddSprite("hill_fill", 48, 160, 16, 16);

        // Underwater tiles
        atlas.AddSprite("coral1", 0, 176, 16, 16);
        atlas.AddSprite("coral2", 16, 176, 16, 16);
        atlas.AddSprite("seaweed1", 32, 176, 16, 32);
        atlas.AddSprite("seaweed2", 48, 176, 16, 32);

        // Define lava animation
        DefineAnimation("lava", "tiles", new[] { "lava1", "lava2" }, 0.3f);
        
        // Question block animation (blinking)
        DefineAnimation("question_block", "tiles", new[] { "question" }, 0.15f);
    }

    private void LoadEffectSprites()
    {
        var atlas = LoadAtlas("effects", "effects.png", 16, 16);
        if (atlas == null) return;

        // Brick debris
        atlas.AddSprite("brick_piece", 0, 0, 8, 8);

        // Explosion
        atlas.AddSprite("explosion1", 0, 16, 16, 16);
        atlas.AddSprite("explosion2", 16, 16, 16, 16);
        atlas.AddSprite("explosion3", 32, 16, 16, 16);

        // Score popups
        atlas.AddSprite("score_100", 0, 32, 16, 8);
        atlas.AddSprite("score_200", 16, 32, 16, 8);
        atlas.AddSprite("score_400", 32, 32, 16, 8);
        atlas.AddSprite("score_800", 48, 32, 16, 8);
        atlas.AddSprite("score_1000", 64, 32, 16, 8);
        atlas.AddSprite("score_2000", 80, 32, 16, 8);
        atlas.AddSprite("score_5000", 96, 32, 16, 8);
        atlas.AddSprite("score_1up", 112, 32, 16, 8);

        DefineAnimation("explosion", "effects", 
            new[] { "explosion1", "explosion2", "explosion3" }, 0.1f, false);
    }

    /// <summary>
    /// Generates a placeholder sprite for missing assets.
    /// </summary>
    public Sprite CreatePlaceholder(int width, int height, SKColor? color = null)
    {
        var fillColor = color ?? SKColors.Magenta;
        var bitmap = new SKBitmap(width, height);
        
        using (var canvas = new SKCanvas(bitmap))
        {
            canvas.Clear(fillColor);
            
            // Draw a checkerboard pattern for visibility
            using var paint = new SKPaint
            {
                Color = SKColors.Black,
                IsAntialias = false
            };
            
            int cellSize = Math.Max(2, Math.Min(width, height) / 4);
            for (int y = 0; y < height; y += cellSize * 2)
            {
                for (int x = 0; x < width; x += cellSize * 2)
                {
                    canvas.DrawRect(x, y, cellSize, cellSize, paint);
                    canvas.DrawRect(x + cellSize, y + cellSize, cellSize, cellSize, paint);
                }
            }
        }

        _textures["placeholder_" + width + "x" + height] = bitmap;
        return Sprite.FromTexture(bitmap, "placeholder");
    }

    /// <summary>
    /// Generates colored placeholder sprites for all game entities.
    /// Useful for testing when actual sprite assets aren't available.
    /// </summary>
    public void GeneratePlaceholderAssets()
    {
        // Mario placeholders
        GeneratePlaceholderMario();
        GeneratePlaceholderEnemies();
        GeneratePlaceholderItems();
        GeneratePlaceholderTiles();
    }

    private void GeneratePlaceholderMario()
    {
        var atlas = CreateAtlas("mario", CreateColoredBitmap(256, 128, SKColors.Transparent));
        
        // Small Mario (red)
        AddColoredSprite(atlas, "mario_small_idle", 0, 0, 16, 16, SKColors.Red);
        AddColoredSprite(atlas, "mario_small_walk1", 16, 0, 16, 16, SKColors.Red);
        AddColoredSprite(atlas, "mario_small_walk2", 32, 0, 16, 16, SKColors.OrangeRed);
        AddColoredSprite(atlas, "mario_small_walk3", 48, 0, 16, 16, SKColors.Red);
        AddColoredSprite(atlas, "mario_small_jump", 64, 0, 16, 16, SKColors.Crimson);
        
        // Big Mario
        AddColoredSprite(atlas, "mario_big_idle", 0, 16, 16, 32, SKColors.Red);
        AddColoredSprite(atlas, "mario_big_walk1", 16, 16, 16, 32, SKColors.Red);
        AddColoredSprite(atlas, "mario_big_walk2", 32, 16, 16, 32, SKColors.OrangeRed);
        AddColoredSprite(atlas, "mario_big_walk3", 48, 16, 16, 32, SKColors.Red);
        AddColoredSprite(atlas, "mario_big_jump", 64, 16, 16, 32, SKColors.Crimson);
        
        // Fire Mario (white/red)
        AddColoredSprite(atlas, "mario_fire_idle", 0, 48, 16, 32, SKColors.White);
        AddColoredSprite(atlas, "mario_fire_walk1", 16, 48, 16, 32, SKColors.White);
        
        // Define animations
        DefineAnimation("mario_small_walk", "mario", 
            new[] { "mario_small_walk1", "mario_small_walk2", "mario_small_walk3" }, 0.1f);
        DefineAnimation("mario_big_walk", "mario", 
            new[] { "mario_big_walk1", "mario_big_walk2", "mario_big_walk3" }, 0.1f);
    }

    private void GeneratePlaceholderEnemies()
    {
        var atlas = CreateAtlas("enemies", CreateColoredBitmap(256, 256, SKColors.Transparent));
        
        // Goomba (brown)
        AddColoredSprite(atlas, "goomba_walk1", 0, 0, 16, 16, SKColors.SaddleBrown);
        AddColoredSprite(atlas, "goomba_walk2", 16, 0, 16, 16, SKColors.Brown);
        AddColoredSprite(atlas, "goomba_squish", 32, 0, 16, 8, SKColors.SaddleBrown);
        
        // Koopa (green/red)
        AddColoredSprite(atlas, "koopa_green_walk1", 0, 16, 16, 24, SKColors.Green);
        AddColoredSprite(atlas, "koopa_green_walk2", 16, 16, 16, 24, SKColors.LightGreen);
        AddColoredSprite(atlas, "koopa_green_shell", 32, 16, 16, 16, SKColors.Green);
        AddColoredSprite(atlas, "koopa_red_walk1", 48, 16, 16, 24, SKColors.Red);
        AddColoredSprite(atlas, "koopa_red_walk2", 64, 16, 16, 24, SKColors.OrangeRed);
        AddColoredSprite(atlas, "koopa_red_shell", 80, 16, 16, 16, SKColors.Red);
        
        // Piranha (green)
        AddColoredSprite(atlas, "piranha1", 0, 40, 16, 24, SKColors.DarkGreen);
        AddColoredSprite(atlas, "piranha2", 16, 40, 16, 24, SKColors.Green);
        
        // Bowser (green)
        AddColoredSprite(atlas, "bowser_walk1", 0, 168, 32, 32, SKColors.DarkGreen);
        AddColoredSprite(atlas, "bowser_walk2", 32, 168, 32, 32, SKColors.Green);
        
        // Define enemy animations
        DefineAnimation("goomba_walk", "enemies", new[] { "goomba_walk1", "goomba_walk2" }, 0.15f);
        DefineAnimation("koopa_green_walk", "enemies", new[] { "koopa_green_walk1", "koopa_green_walk2" }, 0.15f);
        DefineAnimation("koopa_red_walk", "enemies", new[] { "koopa_red_walk1", "koopa_red_walk2" }, 0.15f);
        DefineAnimation("piranha", "enemies", new[] { "piranha1", "piranha2" }, 0.2f);
        DefineAnimation("bowser_walk", "enemies", new[] { "bowser_walk1", "bowser_walk2" }, 0.2f);
    }

    private void GeneratePlaceholderItems()
    {
        var atlas = CreateAtlas("items", CreateColoredBitmap(256, 256, SKColors.Transparent));
        
        // Coins (yellow)
        AddColoredSprite(atlas, "coin1", 0, 0, 16, 16, SKColors.Gold);
        AddColoredSprite(atlas, "coin2", 16, 0, 10, 16, SKColors.Yellow);
        AddColoredSprite(atlas, "coin3", 32, 0, 4, 16, SKColors.Gold);
        AddColoredSprite(atlas, "coin4", 48, 0, 10, 16, SKColors.Yellow);
        
        // Mushrooms
        AddColoredSprite(atlas, "mushroom_super", 0, 16, 16, 16, SKColors.Red);
        AddColoredSprite(atlas, "mushroom_1up", 16, 16, 16, 16, SKColors.LimeGreen);
        
        // Fire Flower (orange)
        AddColoredSprite(atlas, "fireflower1", 0, 32, 16, 16, SKColors.Orange);
        AddColoredSprite(atlas, "fireflower2", 16, 32, 16, 16, SKColors.OrangeRed);
        
        // Star (yellow)
        AddColoredSprite(atlas, "star1", 0, 48, 16, 16, SKColors.Yellow);
        AddColoredSprite(atlas, "star2", 16, 48, 16, 16, SKColors.Gold);
        
        DefineAnimation("coin", "items", new[] { "coin1", "coin2", "coin3", "coin4" }, 0.1f);
        DefineAnimation("fireflower", "items", new[] { "fireflower1", "fireflower2" }, 0.1f);
        DefineAnimation("star", "items", new[] { "star1", "star2" }, 0.05f);
    }

    private void GeneratePlaceholderTiles()
    {
        var atlas = CreateAtlas("tiles", CreateColoredBitmap(256, 256, SKColors.Transparent));
        
        // Ground (brown)
        AddColoredSprite(atlas, "ground", 0, 0, 16, 16, SKColors.SaddleBrown);
        
        // Brick (orange-brown)
        AddColoredSprite(atlas, "brick", 16, 0, 16, 16, SKColors.Sienna);
        
        // Question block (yellow)
        AddColoredSprite(atlas, "question", 32, 0, 16, 16, SKColors.Gold);
        AddColoredSprite(atlas, "question_empty", 48, 0, 16, 16, SKColors.DarkGoldenrod);
        
        // Pipes (green)
        AddColoredSprite(atlas, "pipe_top_left", 0, 32, 16, 16, SKColors.Green);
        AddColoredSprite(atlas, "pipe_top_right", 16, 32, 16, 16, SKColors.Green);
        AddColoredSprite(atlas, "pipe_body_left", 0, 48, 16, 16, SKColors.DarkGreen);
        AddColoredSprite(atlas, "pipe_body_right", 16, 48, 16, 16, SKColors.DarkGreen);
        
        // Castle (gray)
        AddColoredSprite(atlas, "castle_block", 0, 96, 16, 16, SKColors.DarkGray);
        AddColoredSprite(atlas, "bridge", 48, 96, 16, 16, SKColors.Gray);
        AddColoredSprite(atlas, "lava1", 0, 112, 16, 16, SKColors.OrangeRed);
        AddColoredSprite(atlas, "lava2", 16, 112, 16, 16, SKColors.Red);
        
        DefineAnimation("lava", "tiles", new[] { "lava1", "lava2" }, 0.3f);
    }

    private SKBitmap CreateColoredBitmap(int width, int height, SKColor color)
    {
        var bitmap = new SKBitmap(width, height);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(color);
        return bitmap;
    }

    private void AddColoredSprite(TextureAtlas atlas, string name, int x, int y, int width, int height, SKColor color)
    {
        if (atlas.Texture == null) return;
        
        using var canvas = new SKCanvas(atlas.Texture);
        using var paint = new SKPaint { Color = color, IsAntialias = false };
        canvas.DrawRect(x, y, width, height, paint);
        
        // Add a darker border
        using var borderPaint = new SKPaint 
        { 
            Color = new SKColor((byte)(color.Red * 0.7f), (byte)(color.Green * 0.7f), (byte)(color.Blue * 0.7f)),
            IsAntialias = false,
            Style = SKPaintStyle.Stroke,
            StrokeWidth = 1
        };
        canvas.DrawRect(x, y, width - 1, height - 1, borderPaint);
        
        atlas.AddSprite(name, x, y, width, height);
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            foreach (var atlas in _atlases.Values)
            {
                atlas.Dispose();
            }
            _atlases.Clear();

            foreach (var texture in _textures.Values)
            {
                texture.Dispose();
            }
            _textures.Clear();

            _animations.Clear();
            _disposed = true;
        }
        GC.SuppressFinalize(this);
    }
}
