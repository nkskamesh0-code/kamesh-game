using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace RobotBattle.Network;

/// <summary>
/// MessageCodec turns a <see cref="NetworkMessage"/> into bytes and back.
///
/// TCP is a *stream* of bytes: it does not know where one message ends and the next
/// begins. So we write a 4 byte length in front of every message ("framing"):
///
///     [ length: 4 bytes ][ json text: length bytes ]
///
/// The reader first reads 4 bytes, learns how long the message is, then reads
/// exactly that many bytes. That way two messages that arrive glued together are
/// still split correctly.
/// </summary>
public static class MessageCodec
{
    /// <summary>Refuse frames bigger than this - protection against nonsense data.</summary>
    public const int MaxFrameBytes = 512 * 1024;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        // Write enums as names ("Snapshot") instead of numbers - much easier to debug.
        Converters = { new JsonStringEnumConverter() },
        // Do not send null fields: the packets stay small.
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    /// <summary>Serialise a message to bytes (without the length prefix).</summary>
    public static byte[] ToBytes(NetworkMessage message)
        => JsonSerializer.SerializeToUtf8Bytes(message, JsonOptions);

    /// <summary>Read a message back from bytes. Returns null when the data is broken.</summary>
    public static NetworkMessage? FromBytes(byte[] buffer, int length)
    {
        try
        {
            return JsonSerializer.Deserialize<NetworkMessage>(
                new ReadOnlySpan<byte>(buffer, 0, length), JsonOptions);
        }
        catch (JsonException)
        {
            // A corrupted packet must never crash the game - we simply ignore it.
            return null;
        }
    }

    /// <summary>Write one framed message to a stream.</summary>
    public static void WriteFrame(Stream stream, NetworkMessage message)
    {
        byte[] payload = ToBytes(message);
        Span<byte> header = stackalloc byte[4];
        BitConverter.TryWriteBytes(header, payload.Length);
        stream.Write(header);
        stream.Write(payload, 0, payload.Length);
        stream.Flush();
    }

    /// <summary>
    /// Blocking read of one framed message.
    /// Returns null when the connection was closed or the bytes were not a message.
    /// NOTE: this blocks the calling thread, so always call it from a background task.
    /// </summary>
    public static NetworkMessage? ReadFrame(Stream stream)
    {
        byte[] header = new byte[4];
        if (!ReadExactly(stream, header, 4)) return null;

        int length = BitConverter.ToInt32(header, 0);
        if (length <= 0 || length > MaxFrameBytes) return null;

        byte[] payload = new byte[length];
        if (!ReadExactly(stream, payload, length)) return null;

        return FromBytes(payload, length);
    }

    /// <summary>Keep reading until the buffer is full or the stream ends.</summary>
    private static bool ReadExactly(Stream stream, byte[] buffer, int count)
    {
        int read = 0;
        while (read < count)
        {
            int got = stream.Read(buffer, read, count - read);
            if (got <= 0) return false; // connection closed
            read += got;
        }

        return true;
    }

    /// <summary>
    /// Turn a socket error into a sentence a beginner (or a player) can understand.
    /// </summary>
    public static string DescribeSocketError(SocketException exception) => exception.SocketErrorCode switch
    {
        SocketError.ConnectionRefused => "Connection refused - no host is listening on that IP/port.",
        SocketError.HostNotFound or SocketError.NoData => "That IP address could not be found.",
        SocketError.AddressNotAvailable => "That address is not available on this network.",
        SocketError.NetworkUnreachable => "Network unreachable - are you on the same Wi-Fi?",
        SocketError.TimedOut => "Connection timed out - check the IP and your firewall.",
        SocketError.ConnectionReset => "The other computer closed the connection.",
        SocketError.AddressAlreadyInUse => "That port is already in use by another program.",
        _ => $"Network error: {exception.SocketErrorCode} ({exception.Message})"
    };

    /// <summary>Turn an IPEndPoint into readable text for the UI.</summary>
    public static string Describe(IPEndPoint? endPoint)
        => endPoint == null ? "unknown" : $"{endPoint.Address}:{endPoint.Port}";
}
