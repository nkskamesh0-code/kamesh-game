namespace RobotBattle.Core;

/// <summary>Which stage the battle is in right now.</summary>
public enum MatchPhase
{
    /// <summary>Showing "3 - 2 - 1" - robots are frozen.</summary>
    Countdown,

    /// <summary>Fighting!</summary>
    Playing,

    /// <summary>Paused by a player (nothing moves).</summary>
    Paused,

    /// <summary>Round/match is over - the winner screen is shown.</summary>
    Finished
}
