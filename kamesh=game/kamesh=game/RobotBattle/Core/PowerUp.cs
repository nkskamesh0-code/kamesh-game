using Microsoft.Xna.Framework;

namespace RobotBattle.Core;

/// <summary>Every pickup that can appear in the arena.</summary>
public enum PowerUpType
{
    /// <summary>Restores 35 HP instantly.</summary>
    Health,
    /// <summary>Absorbs 40 damage for 12 seconds.</summary>
    Shield,
    /// <summary>Shoot cooldown x0.4 for 8 seconds.</summary>
    RapidFire,
    /// <summary>Move speed x1.5 for 8 seconds.</summary>
    Speed,
    /// <summary>Bullets deal double damage for 8 seconds.</summary>
    DoubleDamage,
    /// <summary>Pass through bullets unharmed for 5 seconds (ghost).</summary>
    Ghost,
    /// <summary>Pulls nearby crates toward you for 8 seconds.</summary>
    Magnet
}

/// <summary>One pickup sitting in the arena waiting to be collected.</summary>
public class PowerUp
{
    public int Id;
    public PowerUpType Type;
    public Vector2 Position;
    public float Age;
    public float LifeTime = 14f;
    public bool Active = true;

    public float Bob => MathF.Sin(Age * 4f) * 4f;
    public bool Expiring => LifeTime - Age < 3f;

    public Rectangle Bounds => new(
        (int)(Position.X - 14f), (int)(Position.Y - 14f), 28, 28);

    public static string DisplayName(PowerUpType t) => t switch
    {
        PowerUpType.Health => "REPAIR +35",
        PowerUpType.Shield => "SHIELD",
        PowerUpType.RapidFire => "RAPID FIRE",
        PowerUpType.Speed => "OVERDRIVE",
        PowerUpType.DoubleDamage => "DOUBLE DMG",
        PowerUpType.Ghost => "GHOST",
        PowerUpType.Magnet => "MAGNET",
        _ => t.ToString().ToUpperInvariant()
    };

    public static Color ColorOf(PowerUpType t) => t switch
    {
        PowerUpType.Health => new Color(80, 230, 120),
        PowerUpType.Shield => new Color(90, 180, 255),
        PowerUpType.RapidFire => new Color(255, 200, 60),
        PowerUpType.Speed => new Color(180, 120, 255),
        PowerUpType.DoubleDamage => new Color(255, 90, 90),
        PowerUpType.Ghost => new Color(200, 220, 255),
        PowerUpType.Magnet => new Color(255, 120, 220),
        _ => Color.White
    };

    public static string IconOf(PowerUpType t) => t switch
    {
        PowerUpType.Health => "+",
        PowerUpType.Shield => "S",
        PowerUpType.RapidFire => "R",
        PowerUpType.Speed => ">>",
        PowerUpType.DoubleDamage => "x2",
        PowerUpType.Ghost => "G",
        PowerUpType.Magnet => "M",
        _ => "?"
    };
}

/// <summary>Network-friendly copy of a power-up (so LAN clients see the same pickups).</summary>
public class PowerUpSnapshot
{
    public int Id { get; set; }
    public int Type { get; set; }
    public float X { get; set; }
    public float Y { get; set; }
    public float Age { get; set; }
}
