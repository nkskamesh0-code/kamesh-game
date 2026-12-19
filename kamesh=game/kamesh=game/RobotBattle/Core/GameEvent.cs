using Microsoft.Xna.Framework;

namespace RobotBattle.Core;

/// <summary>What happened in the world this frame.</summary>
public enum GameEventType
{
    /// <summary>A robot fired a bullet.</summary>
    Shoot,

    /// <summary>A bullet hit a robot (or a wall/edge).</summary>
    BulletImpact,

    /// <summary>A robot ran out of HP.</summary>
    PlayerDestroyed,

    /// <summary>The round ended and somebody won.</summary>
    RoundFinished,

    /// <summary>A power-up appeared in the arena (Amount = PowerUpType).</summary>
    PowerUpSpawned,

    /// <summary>Someone grabbed a power-up (Amount = PowerUpType).</summary>
    PowerUpCollected,

    /// <summary>Sudden death started (round dragged too long).</summary>
    SuddenDeath,

    /// <summary>Someone dashed (Amount = player id).</summary>
    Dashed,

    /// <summary>Taunt shown (Amount = taunt index).</summary>
    Taunt
}

/// <summary>
/// A small "something happened here" note.
///
/// GameWorld does NOT play sounds or draw particles. It only writes these events
/// into a list. The presentation layer (sound + effects) reads the list once per
/// frame and reacts. That is what "keep graphics and gameplay logic separated"
/// means in practice - and it also works over the network, because the client can
/// create the same effects from the data it receives.
/// </summary>
public readonly struct GameEvent
{
    public readonly GameEventType Type;

    /// <summary>World position of the event (muzzle, impact point, ...).</summary>
    public readonly Vector2 Position;

    /// <summary>The player the event is about (-1 when it is nobody).</summary>
    public readonly int PlayerId;

    /// <summary>Extra number: damage dealt, HP left, ...</summary>
    public readonly int Amount;

    public GameEvent(GameEventType type, Vector2 position, int playerId = -1, int amount = 0)
    {
        Type = type;
        Position = position;
        PlayerId = playerId;
        Amount = amount;
    }
}
