using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace RobotBattle.Network;

/// <summary>
/// NetInfo answers the boring but important network questions:
///   * "What is my IP address?" (so the host can tell it to the other player)
///   * "Is this text a valid IP address / port?" (so we can show a friendly error)
/// </summary>
public static class NetInfo
{
    /// <summary>
    /// Every IPv4 address of this PC that another computer on the same Wi-Fi could use.
    /// 127.0.0.1 is skipped because that one only works on this same PC.
    /// </summary>
    public static List<string> GetLocalIPv4Addresses()
    {
        var result = new List<string>();

        try
        {
            foreach (NetworkInterface network in NetworkInterface.GetAllNetworkInterfaces())
            {
                // Ignore adapters that are down or not real networks.
                if (network.OperationalStatus != OperationalStatus.Up) continue;
                if (network.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;

                foreach (UnicastIPAddressInformation info in network.GetIPProperties().UnicastAddresses)
                {
                    if (info.Address.AddressFamily != AddressFamily.InterNetwork) continue;
                    string text = info.Address.ToString();
                    if (text.StartsWith("127.")) continue;
                    result.Add(text);
                }
            }
        }
        catch (NetworkInformationException)
        {
            // Reading network info can fail on unusual systems - just report nothing.
        }

        return result;
    }

    /// <summary>The best guess for "my address on the LAN" (the first non-loopback IPv4).</summary>
    public static string GetPreferredLocalAddress()
    {
        List<string> addresses = GetLocalIPv4Addresses();
        return addresses.Count > 0 ? addresses[0] : "127.0.0.1";
    }

    /// <summary>
    /// Check text typed by the player: is it a usable IPv4 address?
    /// Accepts also the PC NAME (e.g. "ramesh-pc") because DNS can resolve it.
    /// </summary>
    /// <param name="text">What the player typed.</param>
    /// <param name="error">Why it was rejected (null when it is fine).</param>
    public static bool IsValidAddress(string? text, out string? error)
    {
        error = null;

        if (string.IsNullOrWhiteSpace(text))
        {
            error = "Please type the host IP address first.";
            return false;
        }

        string trimmed = text.Trim();

        // It is a valid IPv4 literal -> done.
        if (IPAddress.TryParse(trimmed, out IPAddress? parsed))
        {
            if (parsed.AddressFamily != AddressFamily.InterNetwork)
            {
                error = "Only IPv4 addresses work here (like 192.168.1.5).";
                return false;
            }

            return true;
        }

        // Not an IP: allow simple host names so "my-pc-name" also works.
        bool looksLikeHostName = trimmed.Length is >= 1 and <= 64
                                 && trimmed.All(c => char.IsLetterOrDigit(c) || c is '-' or '.');

        if (!looksLikeHostName)
        {
            error = "That is not a valid IP address (example: 192.168.1.5).";
            return false;
        }

        return true;
    }

    /// <summary>Check a port number typed by the player (1 - 65535).</summary>
    public static bool IsValidPort(string? text, out int port, out string? error)
    {
        port = 0;
        error = null;

        if (string.IsNullOrWhiteSpace(text))
        {
            error = "Please type a port number (the default is 7777).";
            return false;
        }

        if (!int.TryParse(text.Trim(), out port))
        {
            error = "The port must be a number, for example 7777.";
            return false;
        }

        if (port < 1024 || port > 65535)
        {
            error = "Use a port between 1024 and 65535 (7777 is a good choice).";
            return false;
        }

        return true;
    }

    /// <summary>Find a free TCP port starting at <paramref name="startPort"/>.
    /// Used by the tests so they never bump into a port that is already busy.</summary>
    public static int FindFreePort(int startPort = 7790)
    {
        for (int port = startPort; port < startPort + 200; port++)
        {
            try
            {
                TcpListener probe = TcpListener.Create(port);
                probe.Start();
                probe.Stop();
                return port;
            }
            catch (SocketException)
            {
                // Port is busy - try the next one.
            }
        }

        return startPort;
    }
}
