using Microsoft.Xna.Framework;
using RobotBattle.Core;

namespace RobotBattle.SelfTest;

/// <summary>
/// Shared helper methods used by all the test files.
/// </summary>
public static partial class CoreLogicTests
{
    /// <summary>A world that is already in the Playing phase (no countdown).</summary>
    private static GameWorld NewPlayingWorld()
    {
        GameWorld world = new();
        world.StartNewRound(useCountdown: false);
        return world;
    }

    /// <summary>Run the world for <paramref name="seconds"/> in 60 FPS steps.</summary>
    private static void Run(GameWorld world, float seconds, InputState p1, InputState p2)
    {
        int steps = (int)MathF.Round(seconds / Step);
        for (int i = 0; i < steps; i++) world.Update(Step, p1, p2);
    }

    /// <summary>Put both robots close together in the middle, aiming at each other.</summary>
    private static void FaceOff(GameWorld world)
    {
        world.Players[0].Position = new Vector2(400f, 360f);
        world.Players[1].Position = new Vector2(520f, 360f);
        world.Players[0].AimDirection = Vector2.UnitX;
        world.Players[1].AimDirection = -Vector2.UnitX;
    }

    /// <summary>First bullet that is currently flying (null when there is none).</summary>
    private static Bullet? FirstActiveBullet(GameWorld world)
    {
        foreach (Bullet b in world.Bullets.Bullets)
            if (b.Active) return b;
        return null;
    }

    /// <summary>
    /// The given shooter keeps pressing fire until the enemy's HP reaches
    /// <paramref name="targetHealth"/> (or the round ends, or a safety limit is hit).
    /// </summary>
    private static void FireUntilHealth(GameWorld world, int shooter, int targetHealth)
    {
        int victim = shooter == 0 ? 1 : 0;
        targetHealth = Math.Max(0, targetHealth);

        InputState fire = InputState.Of(false, false, false, false, true);
        InputState idle = InputState.None;

        for (int i = 0; i < 3000; i++)
        {
            if (world.Phase != MatchPhase.Playing) return;
            if (world.Players[victim].Health <= targetHealth) return;

            world.Update(Step, shooter == 0 ? fire : idle, shooter == 1 ? fire : idle);
        }
    }
}
