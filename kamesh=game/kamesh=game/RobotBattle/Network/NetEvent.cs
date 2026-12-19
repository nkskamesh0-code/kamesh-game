namespace RobotBattle.Network;

/// <summary>Something the network did that the game should know about.</summary>
public enum NetEventType
{
    /// <summary>A client just connected (host side) / we connected (client side).</summary>
    Connected,

    /// <summary>The connection ended (closed, crashed, cable pulled, ...).</summary>
    Disconnected,

    /// <summary>Something went wrong; the message explains it.</summary>
    Error
}

/// <summary>
/// A small note produced by the network threads.
///
/// The network runs on background threads but the game runs on the main thread.
/// Touching the game state from two threads at once would cause strange bugs, so the
/// network only drops these little notes into a queue. The game reads the queue once
/// per frame and reacts. That is the safe pattern for all networking code.
/// </summary>
public readonly struct NetEvent
{
    public readonly NetEventType Type;

    /// <summary>Which client this is about (host side). -1 when it is not about one client.</summary>
    public readonly int ClientId;

    /// <summary>Human readable explanation (shown on screen).</summary>
    public readonly string Message;

    public NetEvent(NetEventType type, int clientId, string message)
    {
        Type = type;
        ClientId = clientId;
        Message = message;
    }

    public override string ToString() => $"{Type}: {Message}";
}
