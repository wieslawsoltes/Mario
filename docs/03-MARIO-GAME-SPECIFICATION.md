# Super Mario Bros - Game Specification

## Original Game Analysis

### Game Constants (NES Original)

#### Screen & Tiles
- Screen Width: 256 pixels
- Screen Height: 240 pixels (224 visible)
- Tile Size: 16×16 pixels
- Screen Width in Tiles: 16
- Screen Height in Tiles: 15 (14 visible)

#### Timing
- Frame Rate: 60.0988 FPS (NTSC)
- Frame Duration: 16.64 ms
- Sub-pixel precision: 256 sub-pixels per pixel

#### Physics (in sub-pixels per frame)
- Gravity: 7 (28 pixels/sec²)
- Max Fall Speed: 4.0 pixels/frame (240 pixels/sec)
- Mario Walk Speed: 1.5 pixels/frame (93 pixels/sec)
- Mario Run Speed: 2.5 pixels/frame (156 pixels/sec)
- Mario Max Run Speed: 3.0 pixels/frame (187 pixels/sec)
- Jump Initial Velocity: -4.0 pixels/frame
- Jump Held Gravity: 0.2 pixels/frame²
- Jump Released Gravity: 0.7 pixels/frame²

### Mario States

#### Size States
1. **Small Mario**: 16×16 pixels, 1 hit = death
2. **Super Mario**: 16×32 pixels, 1 hit = Small Mario
3. **Fire Mario**: 16×32 pixels, can shoot fireballs

#### Action States
1. **Idle**: Standing still
2. **Walking**: Moving left/right
3. **Running**: Moving with run button held
4. **Jumping**: In air, ascending
5. **Falling**: In air, descending
6. **Ducking**: Super/Fire Mario only, 16×16 hitbox
7. **Climbing**: On vine/beanstalk
8. **Swimming**: Underwater levels
9. **Sliding**: On flagpole
10. **Dead**: Death animation

#### Power-up States
1. **Normal**: No power-up
2. **Invincible**: Star power (flashing, kills enemies)
3. **Growing**: Mushroom transformation
4. **Shrinking**: Damage transformation

### Enemies

#### Goombas (クリボー)
- Size: 16×16 pixels
- Behavior: Walk in one direction, turn at edges
- Defeat: Jump on top, fireball, shell hit, star
- Points: 100

#### Koopa Troopa (ノコノコ)
- Size: 16×24 pixels (standing), 16×16 (shell)
- Colors: Green (walks off edges), Red (turns at edges)
- Behavior: Walk, retreat to shell when jumped on
- Shell behavior: Slide when kicked, bounce off walls
- Points: 100 (stomp), 400 (kick)

#### Piranha Plant (パックンフラワー)
- Size: 16×24 pixels
- Behavior: Emerge from pipes periodically
- Won't emerge if Mario is adjacent to pipe
- Defeat: Fireball, star
- Points: 200

#### Hammer Bros (ハンマーブロス)
- Size: 16×24 pixels
- Behavior: Jump between platforms, throw hammers
- Hammers arc in parabola
- Points: 1000

#### Lakitu (ジュゲム)
- Size: 16×24 pixels
- Behavior: Fly at top of screen, throw Spinies
- Points: 200

#### Spiny (トゲゾー)
- Size: 16×16 pixels
- Behavior: Walk like Goomba, cannot be stomped
- Defeat: Fireball, shell hit, star
- Points: 200

#### Buzzy Beetle (メット)
- Size: 16×16 pixels
- Behavior: Like Koopa, but fireproof
- Points: 100

#### Bullet Bill (キラー)
- Size: 16×16 pixels
- Behavior: Fly horizontally from cannons
- Spawns when Mario is at certain distance
- Points: 200

#### Cheep-Cheep (プクプク)
- Size: 16×16 pixels
- Behavior: Swim in patterns (underwater), jump from water (overworld)
- Points: 200

#### Blooper (ゲッソー)
- Size: 16×24 pixels
- Behavior: Swim diagonally toward Mario
- Points: 200

#### Bowser (クッパ)
- Size: 32×32 pixels
- Behavior: Move back and forth, breathe fire, throw hammers (later worlds)
- Defeat: 5 fireballs, or touch axe
- Points: 5000

### Items & Power-ups

#### Mushroom (スーパーキノコ)
- Size: 16×16 pixels
- Effect: Small → Super Mario
- Behavior: Moves right when spawned, bounces off walls
- Points: 1000

#### Fire Flower (ファイアフラワー)
- Size: 16×16 pixels
- Effect: Super/Fire → Fire Mario (Small → Super Mario)
- Behavior: Stationary
- Points: 1000

#### Star (スター)
- Size: 16×16 pixels
- Effect: 10 seconds invincibility
- Behavior: Bounces erratically
- Points: 1000

#### 1-Up Mushroom (1UPキノコ)
- Size: 16×16 pixels
- Effect: Extra life
- Behavior: Like regular mushroom
- Points: 0 (adds life)

#### Coin (コイン)
- Size: 16×16 pixels
- Effect: 100 = extra life
- Points: 200

### Blocks

#### Brick Block (?ブロック)
- Small Mario: Cannot break
- Super/Fire Mario: Breaks, may contain item
- Contains: Coin, mushroom, star, 1-up, vine, multi-coin

#### Question Block
- Hit from below to release item
- Becomes empty block after hit
- Contains: Coin, mushroom, fire flower, star, 1-up

#### Hidden Block
- Invisible until hit
- Usually contains 1-up or vine

#### Empty Block
- Solid, no interaction

#### Note Block (used in some versions)
- Bounces Mario higher when jumped on

### Terrain

#### Ground Tiles
- Grass/dirt (overworld)
- Stone (underground/castle)
- Snow (later games)
- Cloud (sky levels)

#### Pipes
- Green pipes: May be enterable (warp zones, bonus areas)
- Piranha plants emerge from them
- Sizes: Various heights

#### Platforms
- Static platforms
- Moving platforms (horizontal, vertical, falling)
- Balance platforms (seesaw)
- Cloud platforms (pass-through from below)

#### Water
- Slows movement
- Different physics
- Contains Cheep-Cheeps and Bloopers

#### Lava/Fire
- Instant death
- Found in castle levels

### Level Structure

#### World Types
1. **Overworld** (1-1, 1-3, etc.): Outdoor, daytime
2. **Underground** (1-2): Cave, underground bonus
3. **Athletic** (Sky levels): Platforms in sky
4. **Castle** (1-4, 2-4, etc.): Bowser's fortress
5. **Underwater** (2-2, 7-2): Swimming levels

#### Level Elements
- Start position
- Checkpoint (hidden, midway through level)
- Flagpole (end of levels 1-3)
- Castle (end of level 4)
- Warp zones
- Bonus areas (coin heavens, underground)

### Scoring System

| Action | Points |
|--------|--------|
| Coin | 200 |
| Brick block coin | 200 |
| Mushroom | 1000 |
| Fire Flower | 1000 |
| Star | 1000 |
| 1-Up | Extra life |
| Goomba | 100 |
| Koopa stomp | 100 |
| Koopa kick (chain) | 100, 200, 400, 500, 800, 1000, 2000, 4000, 5000, 8000, 1UP |
| Flagpole | 100-5000 (based on height) |
| Time bonus | Time × 50 |

### World Map (All 32 Levels)

#### World 1 - Grass Land
- **1-1**: Introduction level, basic enemies
- **1-2**: Underground level, warp zone to 2, 3, 4
- **1-3**: Athletic level with platforms
- **1-4**: Castle, first Bowser

#### World 2 - Desert Land (Underground theme in SMB1)
- **2-1**: More enemies, longer level
- **2-2**: Underwater level
- **2-3**: Bridge level with Cheep-cheeps
- **2-4**: Castle

#### World 3 - Water Land
- **3-1**: Night level (cosmetic)
- **3-2**: More difficult platforming
- **3-3**: Trees and platforms
- **3-4**: Castle

#### World 4 - Giant Land (same theme in SMB1)
- **4-1**: Lakitu introduced
- **4-2**: Underground, warp zone to 6, 7, 8
- **4-3**: Mushroom platforms
- **4-4**: Castle, more complex

#### World 5 - Sky Land
- **5-1**: Bullet Bills introduced
- **5-2**: Night variation
- **5-3**: Very short
- **5-4**: Castle

#### World 6 - Ice Land (same theme in SMB1)
- **6-1**: Slippery (not in original SMB1)
- **6-2**: More Bullet Bills
- **6-3**: Difficult jumps
- **6-4**: Long castle

#### World 7 - Pipe Land
- **7-1**: Hammer Bros on bridges
- **7-2**: Underwater, Bloopers
- **7-3**: More Hammer Bros
- **7-4**: Castle

#### World 8 - Dark Land
- **8-1**: Very long, difficult
- **8-2**: Bullet Bill spam
- **8-3**: Hammer Bros everywhere
- **8-4**: Final castle, multiple paths, final Bowser

### Game Flow

```
Title Screen
    │
    ▼
World Map (optional in enhanced version)
    │
    ▼
Level Start
    │
    ├── Play Level
    │   ├── Death → Lives check
    │   │   ├── Lives > 0 → Restart level
    │   │   └── Lives = 0 → Game Over
    │   │
    │   └── Complete → Next Level
    │       ├── Level X-1 to X-3 → Flagpole
    │       └── Level X-4 → Castle clear
    │
    ▼
World Complete
    │
    ▼
Next World (or Game Complete at 8-4)
```

### Audio

#### Music Tracks
1. Overworld theme
2. Underground theme
3. Underwater theme
4. Castle theme
5. Star power theme
6. Level complete fanfare
7. Castle complete fanfare
8. Game over
9. Hurry up! (fast versions of above)

#### Sound Effects
1. Jump (small)
2. Jump (super)
3. Coin
4. Power-up appear
5. Power-up collect
6. Stomp enemy
7. Kick shell
8. Brick break
9. Bump (hit block)
10. Fireball shoot
11. Fireball hit
12. Bowser fire
13. Bowser fall
14. Pipe travel
15. Flag raise
16. Time warning
17. Death
18. 1-Up
19. Pause

### Technical Requirements for 100% Compatibility

1. **Frame-perfect physics**: Use fixed timestep (16.67ms)
2. **Sub-pixel movement**: Track position with higher precision
3. **Original collision boxes**: Match NES hitboxes exactly
4. **Enemy behavior**: Replicate AI patterns precisely
5. **RNG**: Match original random number generation
6. **Scroll behavior**: Match camera scrolling rules
7. **Spawn triggers**: Enemies spawn at correct scroll positions
8. **Glitches** (optional): Famous speedrun glitches for authenticity
