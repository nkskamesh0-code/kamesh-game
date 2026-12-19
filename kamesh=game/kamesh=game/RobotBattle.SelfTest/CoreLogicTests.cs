using Microsoft.Xna.Framework;
using RobotBattle.Core;

namespace RobotBattle.SelfTest;

/// <summary>
/// CoreLogicTests simulates the game without any window and checks the rules.
/// Every test uses the very same GameWorld class the real game uses, so if these
/// checks pass, phases 3, 4 and 5 really do work.
///
/// The class is "partial" so the tests can be spread over two files:
///   CoreLogicTests.cs         -> runner + movement + walls
///   CoreLogicTests.Combat.cs  -> shooting + damage + round flow + snapshots
/// </summary>
public static partial class CoreLogicTests
{
    /// <summary>Seconds simulated per update step in the tests (60 steps = 1 second).</summary>
    private const float Step = 1f / 60f;

    /// <summary>Run every check and print the results.</summary>
    public static void RunAll()
    {
        MovementTests();
        BoundaryTests();
        ShootingTests();
        BulletFlightTests();
        DamageTests();
        RoundFlowTests();
        SnapshotTests();
    }

    // -------------------------------------------------------------------
    private static void MovementTests()
    {
        Check.Section("Phase 3 - movement");

        // Hold "right" for exactly one second and measure how far we went.
        GameWorld world = NewPlayingWorld();
        Vector2 start = world.Players[0].Position;
        Run(world, 1f, InputState.Of(false, false, false, true, false), InputState.None);
        float travelled = world.Players[0].Position.X - start.X;
        Check.Near(travelled, GameConfig.PlayerSpeed, 1f,
            "holding right for 1 second moves exactly PlayerSpeed pixels");

        // The same second split into only 10 big steps must give the same result,
        // which proves movement does not depend on the frame rate.
        GameWorld lowFpsWorld = NewPlayingWorld();
        Vector2 lowStart = lowFpsWorld.Players[0].Position;
        for (int i = 0; i < 10; i++)
            lowFpsWorld.Update(0.1f, InputState.Of(false, false, false, true, false), InputState.None);
        Check.Near(lowFpsWorld.Players[0].Position.X - lowStart.X, travelled, 1f,
            "10 FPS and 60 FPS produce the same distance (FPS independent)");

        // Diagonal movement must not be faster: up + right for 1 second.
        GameWorld diagonal = NewPlayingWorld();
        Vector2 diagonalStart = diagonal.Players[0].Position;
        Run(diagonal, 1f, InputState.Of(true, false, false, true, false), InputState.None);
        Check.Near(Vector2.Distance(diagonalStart, diagonal.Players[0].Position),
            GameConfig.PlayerSpeed, 1f, "diagonal movement is not faster than straight movement");

        // Player 2 uses the same code path with its own InputState.
        GameWorld two = NewPlayingWorld();
        Vector2 p2Start = two.Players[1].Position;
        Run(two, 1f, InputState.None, InputState.Of(false, true, false, false, false));
        Check.Near(two.Players[1].Position.Y - p2Start.Y, GameConfig.PlayerSpeed, 1f,
            "player 2 moves independently of player 1");

        Check.True(world.Players[0].AimDirection == Vector2.UnitX,
            "the cannon points where the robot last moved");
    }

    // -------------------------------------------------------------------
    private static void BoundaryTests()
    {
        Check.Section("Phase 3 - arena walls");

        GameWorld world = NewPlayingWorld();

        Run(world, 5f, InputState.Of(false, false, true, false, false), InputState.None); // hold left
        Check.Near(world.Players[0].Position.X,
            world.Arena.Left + (GameConfig.PlayerSize / 2f), 0.01f, "the left wall stops the robot");

        Run(world, 5f, InputState.Of(false, false, false, true, false), InputState.None); // hold right
        Check.Near(world.Players[0].Position.X,
            world.Arena.Right - (GameConfig.PlayerSize / 2f), 0.01f, "the right wall stops the robot");

        Run(world, 5f, InputState.Of(true, false, false, false, false), InputState.None); // hold up
        Check.Near(world.Players[0].Position.Y,
            world.Arena.Top + (GameConfig.PlayerSize / 2f), 0.01f, "the top wall stops the robot");

        Run(world, 5f, InputState.Of(false, true, false, false, false), InputState.None); // hold down
        Check.Near(world.Players[0].Position.Y,
            world.Arena.Bottom - (GameConfig.PlayerSize / 2f), 0.01f, "the bottom wall stops the robot");

        Run(world, 5f, InputState.Of(true, false, true, true, true), InputState.None); // corner + shooting
        Check.True(world.Arena.Contains(world.Players[0].Bounds),
            "the robot stays completely inside the arena even in a corner");
    }
}
