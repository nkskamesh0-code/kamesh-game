using Microsoft.Xna.Framework;

namespace RobotBattle.Core;

/// <summary>
/// GameConfig holds every "magic number" of the game in ONE place.
/// If you want a faster robot or more damage, change it here - nothing else.
/// (The whole game world is 1280x720 pixels, so all numbers below are pixels
/// or seconds.)
/// </summary>
public static class GameConfig
{
    // ---- Window / arena -------------------------------------------------
    /// <summary>Width of the game window in pixels.</summary>
    public const int WindowWidth = 1280;

    /// <summary>Height of the game window in pixels.</summary>
    public const int WindowHeight = 720;

    /// <summary>Thickness of the arena walls that surround the play field.</summary>
    public const int WallThickness = 28;

    /// <summary>The playable area (inside the walls). Both robots must stay in here.</summary>
    public static readonly Rectangle ArenaBounds = new(
        WallThickness,
        WallThickness,
        WindowWidth - (WallThickness * 2),
        WindowHeight - (WallThickness * 2));

    // ---- Players --------------------------------------------------------
    /// <summary>Robot hit-box / body size (a square).</summary>
    public const int PlayerSize = 40;

    /// <summary>Movement speed in pixels per second. Because we multiply by
    /// elapsed seconds, the speed is the same on 30 FPS and 144 FPS machines.</summary>
    public const float PlayerSpeed = 260f;

    /// <summary>Health every robot starts a round with.</summary>
    public const int MaxHealth = 100;

    /// <summary>Seconds a robot cannot shoot again after firing.</summary>
    public const float ShootCooldown = 0.25f;

    /// <summary>Where Player 1 (host, blue) starts: left side, middle height.</summary>
    public static readonly Vector2 Player1Spawn =
        new(ArenaBounds.Left + 150f, ArenaBounds.Center.Y);

    /// <summary>Where Player 2 (client, red) starts: right side, middle height.</summary>
    public static readonly Vector2 Player2Spawn =
        new(ArenaBounds.Right - 150f, ArenaBounds.Center.Y);

    // ---- Bullets --------------------------------------------------------
    /// <summary>Bullet travel speed in pixels per second.</summary>
    public const float BulletSpeed = 640f;

    /// <summary>Bullet radius used for the circle-vs-rectangle collision test.</summary>
    public const float BulletRadius = 6f;

    /// <summary>Health removed from a robot for each bullet that hits it.</summary>
    public const int BulletDamage = 10;

    /// <summary>Maximum number of bullets alive at the same moment (pool size).</summary>
    public const int MaxBullets = 256;

    // ---- Match flow -----------------------------------------------------
    /// <summary>Seconds of "3 - 2 - 1" countdown before a round becomes playable.</summary>
    public const float CountdownSeconds = 3f;

    /// <summary>Wins needed to take the whole match (score limit).</summary>
    public const int ScoreToWinMatch = 5;

    // ---- Networking -----------------------------------------------------
    /// <summary>Default TCP port used by the host.</summary>
    public const int DefaultPort = 7777;

    /// <summary>How many times per second the host simulates the world (fixed step).</summary>
    public const int SimulationTicksPerSecond = 60;

    /// <summary>How many times per second the host sends a world snapshot to the client.</summary>
    public const int SnapshotsPerSecond = 30;

    /// <summary>Seconds without any network message before we call the connection lost.</summary>
    public const float NetworkTimeoutSeconds = 5f;
}
