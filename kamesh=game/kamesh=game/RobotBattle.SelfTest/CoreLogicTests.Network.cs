using System.Text.Json;
using Microsoft.Xna.Framework;
using RobotBattle.Core;

namespace RobotBattle.SelfTest;

/// <summary>
/// Checks the host -> client snapshot path: the exact object that will travel over
/// the LAN in phase 7, serialised to JSON and back, then applied to a client world.
/// </summary>
public static partial class CoreLogicTests
{
    private static void SnapshotTests()
    {
        Check.Section("Phase 6/7 - snapshot transfer (host -> client)");

        GameWorld host = NewPlayingWorld();
        FaceOff(host);
        FireUntilHealth(host, shooter: 0, targetHealth: 60);
        host.Players[0].Position = new Vector2(333f, 222f); // teleport to prove X/Y travel

        // Exactly what travels over the network: object -> JSON text -> object.
        WorldSnapshot snapshot = host.BuildSnapshot();
        string json = JsonSerializer.Serialize(snapshot);
        WorldSnapshot? received = JsonSerializer.Deserialize<WorldSnapshot>(json);

        Check.True(received != null, "a snapshot survives JSON serialisation");
        if (received == null) return;

        GameWorld client = NewPlayingWorld();
        client.ApplySnapshot(received);

        Check.Equal(client.Players[1].Health, host.Players[1].Health, "damage is synchronised");
        Check.Near(client.Players[0].NetworkTargetPosition.X, 333f, 0.1f,
            "the host position is synchronised");
        Check.Equal(client.Bullets.ActiveCount, host.Bullets.ActiveCount, "bullets are synchronised");
        Check.Equal(client.Scores[0], host.Scores[0], "the score is synchronised");

        // The client glides towards the target position instead of jumping to it.
        float before = client.Players[0].Position.X;
        client.UpdateClient(Step, InputState.None, localPlayerId: 0);
        Check.True(client.Players[0].Position.X > before,
            "the client robot moves smoothly towards the position the host sent");

        // The client's own robot reacts to the local keyboard immediately (prediction).
        Vector2 predictedStart = client.Players[1].Position;
        client.UpdateClient(0.2f, InputState.Of(false, false, false, true, false), localPlayerId: 1);
        Check.True(client.Players[1].Position.X >= predictedStart.X,
            "the client's own robot moves without waiting for the host");

        Check.True(json.Length < 2000, $"a snapshot stays small ({json.Length} characters)");
    }
}
