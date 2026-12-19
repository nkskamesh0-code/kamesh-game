using System.Net.Sockets;
namespace RobotBattle.Network;
/// <summary>Real TCP host/client for LAN 1v1. Background threads + queues.</summary>
public sealed class LanSession : IDisposable
{
    private TcpListener? _listener;
    private TcpClient? _socket;
    private Stream? _stream;
    private CancellationTokenSource? _cts;
    private readonly object _sendLock = new();
    private readonly System.Collections.Concurrent.ConcurrentQueue<NetworkMessage> _incoming = new();
    private readonly System.Collections.Concurrent.ConcurrentQueue<NetEvent> _events = new();
    public bool IsHost { get; private set; }
    public bool IsConnected => _socket?.Connected == true && _stream != null;
    public string Status { get; private set; } = "Idle";
    public string RemoteName { get; private set; } = "";
    public int LocalPlayerId => IsHost ? 0 : 1;
    public void StartHost(int port, string hostName)
    {
        Stop(); IsHost = true; _cts = new CancellationTokenSource();
        _listener = TcpListener.Create(port); _listener.Start();
        Status = $"Hosting on {NetInfo.GetPreferredLocalAddress()}:{port}";
        _events.Enqueue(new NetEvent(NetEventType.Connected, -1, Status));
        Task.Run(() => AcceptLoop(hostName, _cts.Token));
    }
    public void StartClient(string address, int port, string myName)
    {
        Stop(); IsHost = false; _cts = new CancellationTokenSource();
        Status = $"Connecting to {address}:{port} ...";
        var cts = _cts;
        Task.Run(() =>
        {
            try
            {
                var client = new TcpClient();
                if (!client.ConnectAsync(address, port).Wait(TimeSpan.FromSeconds(5)))
                    throw new SocketException((int)SocketError.TimedOut);
                Attach(client); Status = $"Connected to {address}:{port}";
                _events.Enqueue(new NetEvent(NetEventType.Connected, -1, Status));
                var hello = NetworkMessage.Of(MessageType.Hello); hello.Text = myName; Send(hello);
                BeginReadLoop(cts.Token);
            }
            catch (SocketException sx)
            { Status = MessageCodec.DescribeSocketError(sx); _events.Enqueue(new NetEvent(NetEventType.Error, -1, Status)); }
            catch (Exception ex)
            { Status = $"Could not connect: {ex.Message}"; _events.Enqueue(new NetEvent(NetEventType.Error, -1, Status)); }
        });
    }
    private void AcceptLoop(string hostName, CancellationToken token)
    {
        try
        {
            while (!token.IsCancellationRequested)
            {
                TcpClient client = _listener!.AcceptTcpClient();
                if (_socket?.Connected == true)
                {
                    try { var r = NetworkMessage.Of(MessageType.Reject); r.Text = "Room is full (1v1)."; MessageCodec.WriteFrame(client.GetStream(), r); } catch { }
                    client.Close(); continue;
                }
                Attach(client);
                Status = "Client connected.";
                _events.Enqueue(new NetEvent(NetEventType.Connected, 1, Status));
                try { var w = NetworkMessage.Of(MessageType.Welcome); w.PlayerId = 1; w.Text = hostName; Send(w); } catch { }
                BeginReadLoop(token);
            }
        }
        catch (Exception ex)
        {
            if (_cts?.IsCancellationRequested != true)
            { Status = $"Accept failed: {ex.Message}"; _events.Enqueue(new NetEvent(NetEventType.Error, -1, Status)); }
        }
    }
    private void Attach(TcpClient client) { _socket = client; _socket.NoDelay = true; _stream = client.GetStream(); }
    private void BeginReadLoop(CancellationToken token)
    {
        Task.Run(() =>
        {
            try
            {
                while (!token.IsCancellationRequested && _stream != null)
                {
                    NetworkMessage? msg = MessageCodec.ReadFrame(_stream);
                    if (msg == null) break;
                    if (msg.Type is MessageType.Hello or MessageType.Welcome) RemoteName = msg.Text ?? "";
                    _incoming.Enqueue(msg);
                }
            }
            catch { }
            Status = "Connection closed.";
            _events.Enqueue(new NetEvent(NetEventType.Disconnected, -1, Status));
        }, token);
    }
    public void Send(NetworkMessage message)
    {
        Stream? s = _stream;
        if (s == null || !IsConnected) return;
        lock (_sendLock) { try { MessageCodec.WriteFrame(s, message); } catch { } }
    }
    public bool TryTake(out NetworkMessage message) => _incoming.TryDequeue(out message!);
    public bool TryTakeEvent(out NetEvent evt) => _events.TryDequeue(out evt);
    public void Stop()
    {
        try { _cts?.Cancel(); } catch { }
        try { _stream?.Close(); } catch { }
        try { _socket?.Close(); } catch { }
        try { _listener?.Stop(); } catch { }
        _stream = null; _socket = null; _listener = null; _cts = null;
    }
    public void Dispose() => Stop();
}
