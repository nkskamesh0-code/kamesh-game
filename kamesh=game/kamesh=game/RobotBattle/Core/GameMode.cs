namespace RobotBattle.Core;

/// <summary>How the battle is played. Kept separate from MatchPhase (which is round state).</summary>
public enum GameMode
{
    /// <summary>Two humans on one keyboard (WASD vs Arrows). Original behaviour, always works.</summary>
    LocalVersus,
    /// <summary>One human (P1) vs computer AI (P2).</summary>
    VsAI,
    /// <summary>This PC simulates the world and streams it (authoritative host).</summary>
    LanHost,
    /// <summary>This PC sends inputs and draws what the host sends (client).</summary>
    LanClient
}

/// <summary>Difficulty level. Affects AI skill and (slightly) power-up generosity.</summary>
public enum Difficulty
{
    Easy,
    Normal,
    Hard,
    Insane
}

/// <summary>Tuning numbers per difficulty so Game1/AI never hard-code magic values.</summary>
public static class DifficultyPresets
{
    public static string DisplayName(Difficulty d) => d switch
    {
        Difficulty.Easy => "EASY - chill bot",
        Difficulty.Normal => "NORMAL - fair fight",
        Difficulty.Hard => "HARD - hunts you",
        Difficulty.Insane => "INSANE - no mercy",
        _ => d.ToString().ToUpperInvariant()
    };

    /// <summary>How often power-ups appear (seconds). Harder = slightly fewer freebies for player.</summary>
    public static float PowerUpInterval(Difficulty d) => d switch
    {
        Difficulty.Easy => 7f,
        Difficulty.Normal => 9f,
        Difficulty.Hard => 11f,
        Difficulty.Insane => 13f,
        _ => 9f
    };

    /// <summary>AI aim error in degrees.</summary>
    public static float AiAimErrorDegrees(Difficulty d) => d switch
    {
        Difficulty.Easy => 22f,
        Difficulty.Normal => 12f,
        Difficulty.Hard => 6f,
        Difficulty.Insane => 2.5f,
        _ => 12f
    };

    /// <summary>AI reaction / strafe speed multiplier.</summary>
    public static float AiAggression(Difficulty d) => d switch
    {
        Difficulty.Easy => 0.55f,
        Difficulty.Normal => 0.8f,
        Difficulty.Hard => 1.0f,
        Difficulty.Insane => 1.15f,
        _ => 0.8f
    };
}
