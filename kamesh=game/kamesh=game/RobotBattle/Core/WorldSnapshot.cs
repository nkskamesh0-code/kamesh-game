namespace RobotBattle.Core;

/// <summary>One robot inside a network snapshot.</summary>
public class PlayerSnapshot
{
    /// <summary>0 = host player, 1 = client player.</summary>
    public int Id { get; set; }

    /// <summary>Centre X in pixels.</summary>
    public float X { get; set; }

    /// <summary>Centre Y in pixels.</summary>
    public float Y { get; set; }

    /// <summary>Aim direction X (unit vector).</summary>
    public float AimX { get; set; }

    /// <summary>Aim direction Y (unit vector).</summary>
    public float AimY { get; set; }

    /// <summary>Health points left (0..100).</summary>
    public int Hp { get; set; }

    /// <summary>True if the robot is walking this tick (for the walk animation).</summary>
    public bool Moving { get; set; }

    /// <summary>True if the robot is still alive.</summary>
    public bool Alive { get; set; }

    /// <summary>Active buff bitmask (1 shield,2 rapid,4 speed,8 double). Optional.</summary>
    public int Buffs { get; set; }

    /// <summary>Shield HP left. Optional.</summary>
    public int Shield { get; set; }
}

/// <summary>One bullet inside a network snapshot.</summary>
public class BulletSnapshot
{
    /// <summary>Unique bullet id (so the client can reuse its own bullet objects).</summary>
    public int Id { get; set; }

    /// <summary>Player who fired it.</summary>
    public int Owner { get; set; }

    /// <summary>Centre X in pixels at the moment the snapshot was taken.</summary>
    public float X { get; set; }

    /// <summary>Centre Y in pixels at the moment the snapshot was taken.</summary>
    public float Y { get; set; }

    /// <summary>Velocity X in pixels/second (the client uses it to keep the bullet
    /// moving smoothly between two snapshots).</summary>
    public float Vx { get; set; }

    /// <summary>Velocity Y in pixels/second.</summary>
    public float Vy { get; set; }
}

/// <summary>
/// WorldSnapshot is a complete picture of the battlefield:
/// "at tick 1234 the robots were here with this much HP and these bullets were flying".
///
/// The host creates it ~30 times per second and sends it to the client.
/// The client copies it into its own GameWorld so it draws exactly what the host sees.
/// Using the same class for JSON serialisation keeps the network code very small.
/// </summary>
public class WorldSnapshot
{
    /// <summary>Simulation tick number (increases by 1 every host update).</summary>
    public int Tick { get; set; }

    /// <summary>Current match phase, cast of <see cref="MatchPhase"/>.</summary>
    public int Phase { get; set; }

    /// <summary>Seconds left of the 3-2-1 countdown.</summary>
    public float Countdown { get; set; }

    /// <summary>Who won the last round (-1 nobody yet, -2 draw).</summary>
    public int Winner { get; set; }

    /// <summary>Who won the whole match (-1 = still playing).</summary>
    public int MatchWinner { get; set; }

    /// <summary>Rounds won by player 0 and player 1.</summary>
    public int[] Scores { get; set; } = new int[2];

    /// <summary>The two robots.</summary>
    public PlayerSnapshot[] Players { get; set; } = Array.Empty<PlayerSnapshot>();

    /// <summary>Bullets currently in the air.</summary>
    public BulletSnapshot[] Bullets { get; set; } = Array.Empty<BulletSnapshot>();

    /// <summary>Seconds the current round has been running.</summary>
    public float RoundElapsed { get; set; }

    /// <summary>Power-ups in the arena (optional; old clients ignore).</summary>
    public PowerUpSnapshot[] PowerUps { get; set; } = Array.Empty<PowerUpSnapshot>();
}
