using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using RobotBattle.Core;
using RobotBattle.Input;
using RobotBattle.Network;
using RobotBattle.UI;
namespace RobotBattle;
public partial class Game1
{
    private void BeginHost()
    {
        _lan?.Stop();
        _lan = new LanSession();
        _lanStatus = "Starting host ...";
        _lanWarning = "";
        _lan.StartHost(GameConfig.DefaultPort, _myName);
    }
    private void UpdateHostLobby(KeyboardState kb, MouseState mouse, float dt)
    {
        DrainLanEvents();
        if (Pressed(kb, Keys.Enter) && _lan?.IsConnected == true)
        {
            var s = NetworkMessage.Of(MessageType.StartMatch); _lan.Send(s);
            StartBattle(GameMode.LanHost);
        }
    }
    private void UpdateJoinSetup(KeyboardState kb, MouseState mouse)
    {
        _nameBox.Update(kb, mouse, _prevMouse);
        _ipBox.Update(kb, mouse, _prevMouse);
        _portBox.Update(kb, mouse, _prevMouse);
        if (!string.IsNullOrWhiteSpace(_nameBox.Text)) _myName = _nameBox.Text.Trim().ToUpper();
        if (Pressed(kb, Keys.Enter)) TryJoin();
        if (Clicked(mouse, new Rectangle(490, 490, 300, 50))) TryJoin();
    }
    private void TryJoin()
    {
        string ip = _ipBox.Text.Trim();
        if (!NetInfo.IsValidAddress(ip, out string? err)) { _lanStatus = err ?? "Bad IP."; return; }
        if (!NetInfo.IsValidPort(_portBox.Text, out int port, out string? perr)) { _lanStatus = perr ?? "Bad port."; return; }
        _lan?.Stop(); _lan = new LanSession();
        _lanStatus = $"Connecting to {ip}:{port} ...";
        _lan.StartClient(ip, port, _myName);
        _screen = AppScreen.ClientLobby;
    }
    private void UpdateClientLobby(KeyboardState kb, MouseState mouse, float dt)
    {
        DrainLanEvents();
        if (_lan == null) return;
        while (_lan.TryTake(out NetworkMessage msg))
        {
            if (msg.Type == MessageType.Welcome) _lanStatus = $"Welcome! You are P2. Host: {msg.Text}";
            else if (msg.Type == MessageType.Reject) { _lanStatus = msg.Text ?? "Rejected."; _lanWarning = _lanStatus; }
            else if (msg.Type == MessageType.StartMatch) StartBattle(GameMode.LanClient);
            else if (msg.Type == MessageType.LobbyState) _lanStatus = msg.Text ?? "In lobby ...";
        }
        if (Pressed(kb, Keys.R))
        {
            var r = NetworkMessage.Of(MessageType.ReadyToggle); r.Flag = true; _lan.Send(r);
            _lanStatus = "Ready sent. Waiting for host ...";
        }
    }
    private void DrainLanEvents()
    {
        if (_lan == null) return;
        while (_lan.TryTakeEvent(out NetEvent e))
        {
            if (e.Type == NetEventType.Error) { _lanWarning = e.Message; _lanStatus = e.Message; }
            else { _lanStatus = e.Message; if (e.Type == NetEventType.Disconnected) _lanWarning = e.Message; }
        }
        _lanStatus = _lan.Status;
    }
}
