using Microsoft.Xna.Framework;
using RobotBattle.Core;

namespace RobotBattle.SelfTest;

/// <summary>
/// Second half of the core tests: bullets in flight, damage and round flow.
/// (The snapshot / networking test lives in CoreLogicTests.Network.cs.)
/// </summary>
public static partial class CoreLogicTests
{
    // -------------------------------------------------------------------
    private static void ShootingTests()
    {
        Check.Section("Phase 4 - shooting");

        GameWorld world = NewPlayingWorld();
        world.Update(Step, InputState.Of(false, false, false, true, true), InputState.None);
        Check.Equal(world.Bullets.ActiveCount, 1, "pressing shoot creates one bullet");

        // The cooldown must block a second bullet in the same instant.
        world.Update(Step, InputState.Of(false, false, false, true, true), InputState.None);
        Check.Equal(world.Bullets.ActiveCount, 1, "the shoot cooldown prevents bullet spam");

        // After waiting longer than the cooldown a new shot is allowed.
        Run(world, GameConfig.ShootCooldown + Step,
            InputState.Of(false, false, false, true, true), InputState.None);
        Check.True(world.Bullets.ActiveCount >= 2, "a new bullet can be fired after the cooldown");

        Bullet? first = null;
        foreach (Bullet b in world.Bullets.Bullets)
            if (b.Active && b.OwnerId == 0) { first = b; break; }
        Check.True(first != null && first.Velocity.X > 0f, "bullets fly away from the shooter");

        // A robot cannot shoot while the countdown is running.
        GameWorld countdown = new();
        countdown.StartNewRound();
        countdown.Update(Step, InputState.Of(false, false, false, false, true), InputState.None);
        Check.Equal(countdown.Bullets.ActiveCount, 0, "no shooting during the 3-2-1 countdown");
        Check.Near(countdown.CountdownRemaining, GameConfig.CountdownSeconds, 0.05f,
            "the countdown starts at 3 seconds");

        for (int i = 0; i < 200; i++) countdown.Update(Step, InputState.None, InputState.None);
        Check.True(countdown.Phase == MatchPhase.Playing, "the countdown switches the game to Playing");
    }

    // -------------------------------------------------------------------
    private static void BulletFlightTests()
    {
        Check.Section("Phase 4 - bullet movement and cleanup");

        GameWorld world = NewPlayingWorld();
        world.Update(Step, InputState.Of(false, false, false, false, true), InputState.None);

        Bullet? bullet = FirstActiveBullet(world);
        Check.True(bullet != null, "a bullet exists right after shooting");
        if (bullet == null) return;

        float x0 = bullet.Position.X;
        world.Update(0.1f, InputState.None, InputState.None);
        Check.Near(bullet.Position.X - x0, GameConfig.BulletSpeed * 0.1f, 2f,
            "bullet speed is correct and FPS independent");

        Run(world, 4f, InputState.None, InputState.None);
        Check.Equal(world.Bullets.ActiveCount, 0, "bullets that leave the arena are recycled");
    }

    // -------------------------------------------------------------------
    private static void DamageTests()
    {
        Check.Section("Phase 5 - health and damage");

        GameWorld world = NewPlayingWorld();
        Check.Equal(world.Players[0].Health, GameConfig.MaxHealth, "player 1 starts with 100 HP");
        Check.Equal(world.Players[1].Health, GameConfig.MaxHealth, "player 2 starts with 100 HP");

        // Put the two robots face to face (test setup - the game itself never does this).
        FaceOff(world);

        FireUntilHealth(world, shooter: 0, targetHealth: 90);
        Check.Equal(world.Players[1].Health, 90, "one bullet removes exactly 10 HP");
        Check.Equal(world.Players[0].Health, 100, "the shooter is not damaged by its own bullet");

        FireUntilHealth(world, shooter: 0, targetHealth: 50);
        Check.Equal(world.Players[1].Health, 50, "five hits in total leave 50 HP");

        FireUntilHealth(world, shooter: 0, targetHealth: 0);
        Check.Equal(world.Players[1].Health, 0, "HP never goes below zero");
        Check.True(!world.Players[1].IsAlive, "the robot is destroyed at 0 HP");
        Check.True(world.Phase == MatchPhase.Finished, "the round stops when a robot is destroyed");
        Check.Equal(world.WinnerId, 0, "the surviving player is the winner");
        Check.Equal(world.Scores[0], 1, "the winner gets a point in the score");
        Check.Equal(world.Bullets.ActiveCount, 0, "bullets are removed when the round ends");
    }

    // -------------------------------------------------------------------
    private static void RoundFlowTests()
    {
        Check.Section("Phase 5 - rematch, pause and match end");

        GameWorld world = NewPlayingWorld();
        FaceOff(world);
        FireUntilHealth(world, 0, 0);
        Check.Equal(world.Scores[0], 1, "the first round is scored");

        world.StartNewRound(useCountdown: false);
        Check.Equal(world.Players[0].Health, 100, "a new round restores 100 HP");
        Check.Equal(world.Players[1].Health, 100, "the enemy is restored too");
        Check.Equal(world.Scores[0], 1, "the score is kept between rounds");
        Check.True(world.Phase == MatchPhase.Playing,
            "the new round starts immediately without a countdown");

        // Pause and resume.
        Check.True(world.TogglePause(), "P pauses the game");
        Vector2 before = world.Players[0].Position;
        Run(world, 0.5f, InputState.Of(false, false, false, true, false), InputState.None);
        Check.True(world.Players[0].Position == before, "nothing moves while paused");
        Check.True(!world.TogglePause(), "P resumes the game");
        Run(world, 0.2f, InputState.Of(false, false, false, true, false), InputState.None);
        Check.True(world.Players[0].Position.X > before.X, "movement works again after the pause");

        // Win enough rounds and the whole match is over.
        while (world.Scores[0] < GameConfig.ScoreToWinMatch)
        {
            FaceOff(world);
            FireUntilHealth(world, 0, 0);
            world.StartNewRound(useCountdown: false);
        }

        Check.True(world.IsMatchOver, "the match ends at the score limit");
        Check.Equal(world.MatchWinnerId, 0, "the match winner is recorded");

        world.RestartMatch();
        Check.Equal(world.Scores[0], 0, "a rematch resets the score");
        Check.Equal(world.Scores[1], 0, "a rematch resets the enemy score");
        Check.True(!world.IsMatchOver, "a rematch clears the match winner");
    }
}
