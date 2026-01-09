using GameEngine.Core;
using GameEngine.Core.ECS;
using GameEngine.Physics;
using GameEngine.Rendering;
using Mario.Game.Entities;

namespace Mario.Game.Levels;

/// <summary>
/// Factory for creating level entities with proper components.
/// </summary>
public class EntityFactory
{
    private readonly Scene _scene;
    private TileSet? _tileSet;
    private TextureAtlas? _spriteAtlas;

    public EntityFactory(Scene scene)
    {
        _scene = scene;
    }

    /// <summary>
    /// Sets the tile set for block rendering.
    /// </summary>
    public void SetTileSet(TileSet tileSet)
    {
        _tileSet = tileSet;
    }

    /// <summary>
    /// Sets the sprite atlas for entity rendering.
    /// </summary>
    public void SetSpriteAtlas(TextureAtlas atlas)
    {
        _spriteAtlas = atlas;
    }

    /// <summary>
    /// Creates Mario player entity.
    /// </summary>
    public Entity CreateMario(Vector2D position)
    {
        var entity = _scene.CreateEntity("Mario");
        entity.Transform.Position = position;

        // Components
        entity.AddComponent<RigidBody>();
        var collider = entity.AddComponent<BoxCollider>();
        collider.Size = new Vector2D(14, 16);
        collider.Layer = CollisionLayer.Player;

        entity.AddComponent<SpriteRenderer>();
        entity.AddComponent<Animator>();
        entity.AddComponent<MarioController>();

        return entity;
    }

    /// <summary>
    /// Creates a Goomba enemy.
    /// </summary>
    public Entity CreateGoomba(Vector2D position)
    {
        var entity = _scene.CreateEntity("Goomba");
        entity.Transform.Position = position;

        entity.AddComponent<RigidBody>();
        var collider = entity.AddComponent<BoxCollider>();
        collider.Size = new Vector2D(16, 16);
        collider.Layer = CollisionLayer.Enemy;

        entity.AddComponent<SpriteRenderer>();
        entity.AddComponent<Animator>();
        entity.AddComponent<Goomba>();

        return entity;
    }

    /// <summary>
    /// Creates a Koopa Troopa enemy.
    /// </summary>
    public Entity CreateKoopaTroopa(Vector2D position, bool isRed = false)
    {
        var entity = _scene.CreateEntity("KoopaTroopa");
        entity.Transform.Position = position;

        entity.AddComponent<RigidBody>();
        var collider = entity.AddComponent<BoxCollider>();
        collider.Size = new Vector2D(16, 24);
        collider.Layer = CollisionLayer.Enemy;

        entity.AddComponent<SpriteRenderer>();
        entity.AddComponent<Animator>();
        
        var koopa = entity.AddComponent<KoopaTroopa>();
        koopa.IsRed = isRed;

        return entity;
    }

    /// <summary>
    /// Creates a Piranha Plant enemy.
    /// </summary>
    public Entity CreatePiranhaPlant(Vector2D position)
    {
        var entity = _scene.CreateEntity("PiranhaPlant");
        entity.Transform.Position = position;

        entity.AddComponent<SpriteRenderer>();
        entity.AddComponent<Animator>();
        entity.AddComponent<PiranhaPlant>();

        return entity;
    }

    /// <summary>
    /// Creates a Bullet Bill enemy.
    /// </summary>
    public Entity CreateBulletBill(Vector2D position, FacingDirection direction)
    {
        var entity = _scene.CreateEntity("BulletBill");
        entity.Transform.Position = position;

        entity.AddComponent<RigidBody>();
        var collider = entity.AddComponent<BoxCollider>();
        collider.Size = new Vector2D(16, 14);
        collider.Layer = CollisionLayer.Enemy;

        entity.AddComponent<SpriteRenderer>();
        
        var bullet = entity.AddComponent<BulletBill>();
        // Set direction through initial velocity

        return entity;
    }

    /// <summary>
    /// Creates a Cheep Cheep enemy.
    /// </summary>
    public Entity CreateCheepCheep(Vector2D position, bool isJumping = false)
    {
        var entity = _scene.CreateEntity("CheepCheep");
        entity.Transform.Position = position;

        entity.AddComponent<RigidBody>();
        var collider = entity.AddComponent<BoxCollider>();
        collider.Size = new Vector2D(16, 16);
        collider.Layer = CollisionLayer.Enemy;

        entity.AddComponent<SpriteRenderer>();
        entity.AddComponent<Animator>();
        
        var cheep = entity.AddComponent<CheepCheep>();
        cheep.IsJumpingVariant = isJumping;

        return entity;
    }

    /// <summary>
    /// Creates a Blooper enemy.
    /// </summary>
    public Entity CreateBlooper(Vector2D position)
    {
        var entity = _scene.CreateEntity("Blooper");
        entity.Transform.Position = position;

        entity.AddComponent<RigidBody>();
        var collider = entity.AddComponent<BoxCollider>();
        collider.Size = new Vector2D(16, 24);
        collider.Layer = CollisionLayer.Enemy;

        entity.AddComponent<SpriteRenderer>();
        entity.AddComponent<Animator>();
        entity.AddComponent<Blooper>();

        return entity;
    }

    /// <summary>
    /// Creates a Spiny enemy.
    /// </summary>
    public Entity CreateSpiny(Vector2D position)
    {
        var entity = _scene.CreateEntity("Spiny");
        entity.Transform.Position = position;

        entity.AddComponent<RigidBody>();
        var collider = entity.AddComponent<BoxCollider>();
        collider.Size = new Vector2D(16, 16);
        collider.Layer = CollisionLayer.Enemy;

        entity.AddComponent<SpriteRenderer>();
        entity.AddComponent<Animator>();
        entity.AddComponent<Spiny>();

        return entity;
    }

    /// <summary>
    /// Creates a Buzzy Beetle enemy.
    /// </summary>
    public Entity CreateBuzzyBeetle(Vector2D position)
    {
        var entity = _scene.CreateEntity("BuzzyBeetle");
        entity.Transform.Position = position;

        entity.AddComponent<RigidBody>();
        var collider = entity.AddComponent<BoxCollider>();
        collider.Size = new Vector2D(16, 16);
        collider.Layer = CollisionLayer.Enemy;

        entity.AddComponent<SpriteRenderer>();
        entity.AddComponent<Animator>();
        entity.AddComponent<BuzzyBeetle>();

        return entity;
    }

    /// <summary>
    /// Creates a Question Block.
    /// </summary>
    public Entity CreateQuestionBlock(Vector2D position, BlockContents contents = BlockContents.Coin)
    {
        var entity = _scene.CreateEntity("QuestionBlock");
        entity.Transform.Position = position;

        var collider = entity.AddComponent<BoxCollider>();
        collider.Size = new Vector2D(16, 16);
        collider.Layer = CollisionLayer.Ground;

        entity.AddComponent<SpriteRenderer>();
        entity.AddComponent<Animator>();
        
        var block = entity.AddComponent<InteractiveBlock>();
        block.BlockType = BlockType.Question;
        block.Contents = contents;

        return entity;
    }

    /// <summary>
    /// Creates a Brick Block.
    /// </summary>
    public Entity CreateBrickBlock(Vector2D position, BlockContents contents = BlockContents.None)
    {
        var entity = _scene.CreateEntity("BrickBlock");
        entity.Transform.Position = position;

        var collider = entity.AddComponent<BoxCollider>();
        collider.Size = new Vector2D(16, 16);
        collider.Layer = CollisionLayer.Ground;

        entity.AddComponent<SpriteRenderer>();
        entity.AddComponent<Animator>();
        
        var block = entity.AddComponent<InteractiveBlock>();
        block.BlockType = BlockType.Brick;
        block.Contents = contents;

        return entity;
    }

    /// <summary>
    /// Creates a Hidden Block.
    /// </summary>
    public Entity CreateHiddenBlock(Vector2D position, BlockContents contents = BlockContents.OneUp)
    {
        var entity = _scene.CreateEntity("HiddenBlock");
        entity.Transform.Position = position;

        var collider = entity.AddComponent<BoxCollider>();
        collider.Size = new Vector2D(16, 16);
        collider.Layer = CollisionLayer.Ground;
        collider.IsTrigger = true; // Invisible until hit
        
        var block = entity.AddComponent<InteractiveBlock>();
        block.BlockType = BlockType.Hidden;
        block.Contents = contents;

        return entity;
    }

    /// <summary>
    /// Creates a Coin.
    /// </summary>
    public Entity CreateCoin(Vector2D position, bool isBlockCoin = false)
    {
        var entity = _scene.CreateEntity("Coin");
        entity.Transform.Position = position;

        if (!isBlockCoin)
        {
            var collider = entity.AddComponent<BoxCollider>();
            collider.Size = new Vector2D(14, 16);
            collider.Layer = CollisionLayer.Item;
            collider.IsTrigger = true;
        }

        entity.AddComponent<SpriteRenderer>();
        entity.AddComponent<Animator>();
        
        var coin = entity.AddComponent<Coin>();
        coin.IsBlockCoin = isBlockCoin;

        return entity;
    }

    /// <summary>
    /// Creates a Mushroom power-up.
    /// </summary>
    public Entity CreateMushroom(Vector2D position, bool isOneUp = false)
    {
        var entity = _scene.CreateEntity(isOneUp ? "1UpMushroom" : "Mushroom");
        entity.Transform.Position = position;

        entity.AddComponent<RigidBody>();
        var collider = entity.AddComponent<BoxCollider>();
        collider.Size = new Vector2D(16, 16);
        collider.Layer = CollisionLayer.Item;
        collider.IsTrigger = true;

        entity.AddComponent<SpriteRenderer>();
        
        var powerUp = entity.AddComponent<PowerUp>();
        powerUp.Type = isOneUp ? BlockContents.OneUp : BlockContents.Mushroom;

        return entity;
    }

    /// <summary>
    /// Creates a Fire Flower power-up.
    /// </summary>
    public Entity CreateFireFlower(Vector2D position)
    {
        var entity = _scene.CreateEntity("FireFlower");
        entity.Transform.Position = position;

        entity.AddComponent<RigidBody>();
        var collider = entity.AddComponent<BoxCollider>();
        collider.Size = new Vector2D(16, 16);
        collider.Layer = CollisionLayer.Item;
        collider.IsTrigger = true;

        entity.AddComponent<SpriteRenderer>();
        entity.AddComponent<Animator>();
        
        var powerUp = entity.AddComponent<PowerUp>();
        powerUp.Type = BlockContents.FireFlower;

        return entity;
    }

    /// <summary>
    /// Creates a Star power-up.
    /// </summary>
    public Entity CreateStar(Vector2D position)
    {
        var entity = _scene.CreateEntity("Star");
        entity.Transform.Position = position;

        entity.AddComponent<RigidBody>();
        var collider = entity.AddComponent<BoxCollider>();
        collider.Size = new Vector2D(16, 16);
        collider.Layer = CollisionLayer.Item;
        collider.IsTrigger = true;

        entity.AddComponent<SpriteRenderer>();
        entity.AddComponent<Animator>();
        
        var powerUp = entity.AddComponent<PowerUp>();
        powerUp.Type = BlockContents.Star;

        return entity;
    }

    /// <summary>
    /// Creates a Fireball projectile.
    /// </summary>
    public Entity CreateFireball(Vector2D position, FacingDirection direction)
    {
        var entity = _scene.CreateEntity("Fireball");
        entity.Transform.Position = position;

        entity.AddComponent<RigidBody>();
        var collider = entity.AddComponent<BoxCollider>();
        collider.Size = new Vector2D(8, 8);
        collider.Layer = CollisionLayer.PlayerProjectile;

        entity.AddComponent<SpriteRenderer>();
        entity.AddComponent<Animator>();
        
        var fireball = entity.AddComponent<Fireball>();
        fireball.Launch(direction);

        return entity;
    }

    /// <summary>
    /// Creates a Flagpole.
    /// </summary>
    public Entity CreateFlagpole(Vector2D position, float height = 160)
    {
        var entity = _scene.CreateEntity("Flagpole");
        entity.Transform.Position = position;

        var collider = entity.AddComponent<BoxCollider>();
        collider.Size = new Vector2D(8, height);
        collider.Layer = CollisionLayer.Trigger;
        collider.IsTrigger = true;

        entity.AddComponent<SpriteRenderer>();
        
        var flagpole = entity.AddComponent<Flagpole>();
        flagpole.Height = height;

        return entity;
    }

    /// <summary>
    /// Creates a Warp Pipe.
    /// </summary>
    public Entity CreateWarpPipe(Vector2D position, string? targetLevel, Vector2D targetPosition, Vector2D enterDirection)
    {
        var entity = _scene.CreateEntity("WarpPipe");
        entity.Transform.Position = position;

        var collider = entity.AddComponent<BoxCollider>();
        collider.Size = new Vector2D(32, 16);
        collider.Layer = CollisionLayer.Trigger;
        collider.IsTrigger = true;

        entity.AddComponent<SpriteRenderer>();
        
        var pipe = entity.AddComponent<WarpPipe>();
        pipe.TargetLevel = targetLevel;
        pipe.TargetPosition = targetPosition;
        pipe.EnterDirection = enterDirection;

        return entity;
    }
}

/// <summary>
/// Sprite renderer component.
/// </summary>
public class SpriteRenderer : Component
{
    /// <summary>
    /// Sprite to render.
    /// </summary>
    public Sprite? Sprite { get; set; }

    /// <summary>
    /// Flip sprite horizontally.
    /// </summary>
    public bool FlipX { get; set; }

    /// <summary>
    /// Flip sprite vertically.
    /// </summary>
    public bool FlipY { get; set; }

    /// <summary>
    /// Render layer for draw ordering.
    /// </summary>
    public int Layer { get; set; }

    /// <summary>
    /// Color tint.
    /// </summary>
    public Color Color { get; set; } = Color.White;

    /// <summary>
    /// Visibility.
    /// </summary>
    public bool Visible { get; set; } = true;
}
