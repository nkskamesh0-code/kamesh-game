using System.Text.Json;
using System.Text.Json.Serialization;
using RobotBattle.Core;

namespace RobotBattle.Network;

/// <summary>Every kind of packet that can travel between the host and the client.</summary>
public enum MessageType
{
    /// <summary>client -> host: "hello, my name is ..." (sent right after connecting).</summary>
    Hello,

    /// <summary>host -> client: "welcome, you are player 1, my name is ...".</summary>
    Welcome,

    /// <summary>host -> client: "sorry, you cannot join: ...".</summary>
    Reject,

    /// <summary>host -> client: who is in the lobby and who is ready.</summary>
    LobbyState,

    /// <summary>client -> host: "I pressed the ready button".</summary>
    ReadyToggle,

    /// <summary>host -> client: "the battle begins".</summary>
    StartMatch,

    /// <summary>client -> host: the buttons I am holding right now.</summary>
    Input,

    /// <summary>host -> client: the whole battlefield (positions, HP, bullets).</summary>
    Snapshot,

    /// <summary>host -> client: the game was paused or resumed.</summary>
    Pause,

    /// <summary>client -> host: "can we play another round please?".</summary>
    RestartRequest,

    /// <summary>host -> client: "we are restarting now".</summary>
    Restart,

    /// <summary>client -> host: "are you there?" (also measures the ping).</summary>
    Ping,

    /// <summary>host -> client: "yes, I am here".</summary>
    Pong,

    /// <summary>either side: "I am leaving the game".</summary>
    Bye,

    /// <summary>either side: quick taunt text (Text = phrase).</summary>
    Taunt
}

/// <summary>One row of the lobby list: who is here and are they ready.</summary>
public class LobbyPlayerInfo
{
    public int Id { get; set; }
    public string Name { get; set; } = "PLAYER";
    public bool Ready { get; set; }
    public bool IsHost { get; set; }
}

/// <summary>
/// NetworkMessage is the single object that travels over the LAN.
///
/// It is a "one size fits all" envelope: the <see cref="Type"/> says what it is and
/// the other properties carry the data that type needs. Missing values are left null
/// so the packets stay small.
/// </summary>
public class NetworkMessage
{
    public MessageType Type { get; set; }

    /// <summary>Which player this message is about (-1 = not about anybody).</summary>
    public int PlayerId { get; set; } = -1;

    /// <summary>Free text: player names, error messages, ...</summary>
    public string? Text { get; set; }

    /// <summary>A yes/no value (used for ready flags and pause state).</summary>
    public bool Flag { get; set; }

    /// <summary>Growing number on input packets so the host can ignore old ones
    /// (that is our simple lag handling).</summary>
    public int Sequence { get; set; }

    /// <summary>Client clock in milliseconds - used to measure the round trip time.</summary>
    public long Timestamp { get; set; }

    /// <summary>The buttons the client is holding, packed as bits.</summary>
    public int Buttons { get; set; }

    /// <summary>Lobby list (only for <see cref="MessageType.LobbyState"/>).</summary>
    public LobbyPlayerInfo[]? Lobby { get; set; }

    /// <summary>The battlefield (only for <see cref="MessageType.Snapshot"/>).</summary>
    public WorldSnapshot? World { get; set; }

    /// <summary>Small helper: create an empty message of a given type.</summary>
    public static NetworkMessage Of(MessageType type) => new() { Type = type };
}
