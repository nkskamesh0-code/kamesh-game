using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using RobotBattle.Core;
using RobotBattle.Input;
using RobotBattle.Network;
using RobotBattle.UI;
namespace RobotBattle;
public partial class Game1
{
    private void UpdateBattle(KeyboardState kb, float dt)
    {
        if (Pressed(kb, Keys.P) && _mode is GameMode.LocalVersus or GameMode.VsAI) _world.TogglePause();
        if (Pressed(kb, Keys.R)) { _world.RestartMatch(); _fx.Clear(); _scoreSaved = false; }
        if (_world.IsMatchOver && !_scoreSaved)
        {
            _scoreSaved = true;
            string modeName = _mode.ToString().ToUpper();
            string diff = _mode == GameMode.VsAI ? _difficulty.ToString().ToUpper() : "";
            int w = _world.MatchWinnerId;
            int l = w == 0 ? 1 : 0;
            string winner = _world.Players[w].Name;
            string loser = _world.Players[l].Name;
            ScoreStore.RecordFull(winner, loser, modeName, diff,
                _world.Scores[w], _world.Scores[l],
                _world.Stats.Kills[w], _world.Stats.BestStreak[w],
                _world.RoundsPlayed);
            _screen = AppScreen.MatchOver;
            return;
        }
        if (_world.Phase == MatchPhase.Finished && _world.IsMatchOver == false)
        {
            _roundEndTimer += dt;
            if (_roundEndTimer > 2.2f) { _roundEndTimer = 0; _world.StartNewRound(); _fx.Clear(); }
        }
        else _roundEndTimer = 0;

        switch (_mode)
        {
            case GameMode.LocalVersus:
                {
                    var p1 = KeyboardReader.ReadPlayer1(kb);
                    var p2 = KeyboardReader.ReadPlayer2(kb);
                    HandleTaunt(kb, 0);
                    HandleTaunt2(kb, 1);
                    _world.Update(dt, p1, p2);
                    ObserveEvents(dt);
                    break;
                }
            case GameMode.VsAI:
                {
                    var p1 = KeyboardReader.ReadPlayer1(kb);
                    HandleTaunt(kb, 0);
                    // Bot taunts when it takes the lead.
                    if (_world.Scores[1] > _world.Scores[0] && _world.Players[1].TauntRemaining <= 0f)
                        SetTaunt(1, PickTaunt(true));
                    var aiIn = _ai.Decide(_world, _difficulty, dt);
                    _aiLastAim = _world.Players[1].AimDirection;
                    _world.Update(dt, p1, aiIn);
                    // Re-assert AI aim (Player.Update steers aim from move keys).
                    _world.Players[1].AimDirection = _aiLastAim;
                    ObserveEvents(dt);
                    break;
                }
            case GameMode.LanHost: UpdateHostBattle(kb, dt); break;
            case GameMode.LanClient: UpdateClientBattle(kb, dt); break;
        }
        _fx.Update(dt);
    }
    private float _roundEndTimer;
    private Microsoft.Xna.Framework.Vector2 _aiLastAim = Microsoft.Xna.Framework.Vector2.UnitX * -1f;
    private void UpdateHostBattle(KeyboardState kb, float dt)
    {
        if (_lan == null) { LeaveBattle(); return; }
        DrainLanEvents();
        while (_lan.TryTake(out NetworkMessage msg))
        {
            if (msg.Type == MessageType.Input) _remoteInput = InputCodec.Decode(msg.Buttons);
            else if (msg.Type == MessageType.Ping) { var pong = NetworkMessage.Of(MessageType.Pong); pong.Timestamp = msg.Timestamp; _lan.Send(pong); }
            else if (msg.Type == MessageType.Bye) { _lanWarning = "Guest left."; }
            else if (msg.Type == MessageType.Taunt) { SetTaunt(1, msg.Text ?? "HEY!"); }
            else if (msg.Type == MessageType.RestartRequest) { _world.RestartMatch(); var r = NetworkMessage.Of(MessageType.Restart); _lan.Send(r); }
        }
        var host = KeyboardReader.ReadPlayer1(kb);
        HandleTaunt(kb, 0);
        _world.Update(dt, host, _remoteInput);
        ObserveEvents(dt);
        _fx.Update(dt);
        _snapTimer -= dt;
        if (_snapTimer <= 0f)
        {
            _snapTimer = 1f / GameConfig.SnapshotsPerSecond;
            var snap = NetworkMessage.Of(MessageType.Snapshot); snap.World = _world.BuildSnapshot(); _lan.Send(snap);
        }
    }
    private void UpdateClientBattle(KeyboardState kb, float dt)
    {
        if (_lan == null) { LeaveBattle(); return; }
        DrainLanEvents();
        var me = KeyboardReader.ReadArrowsWithSpace(kb);
        HandleTaunt(kb, 1);
        _inputSeq++;
        var input = NetworkMessage.Of(MessageType.Input); input.Buttons = InputCodec.Encode(me); input.Sequence = _inputSeq; _lan.Send(input);
        _pingTimer -= dt;
        if (_pingTimer <= 0f) { _pingTimer = 1f; _pingSent = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(); var p = NetworkMessage.Of(MessageType.Ping); p.Timestamp = _pingSent; _lan.Send(p); }
        bool gotSnap = false;
        while (_lan.TryTake(out NetworkMessage msg))
        {
            if (msg.Type == MessageType.Snapshot && msg.World != null) { _world.ApplySnapshot(msg.World); gotSnap = true; }
            else if (msg.Type == MessageType.Pause) { if (msg.Flag) _world.Pause(); else _world.Resume(); }
            else if (msg.Type == MessageType.Restart) { _world.RestartMatch(); _fx.Clear(); }
            else if (msg.Type == MessageType.Taunt) { SetTaunt(0, msg.Text ?? "HEY!"); }
            else if (msg.Type == MessageType.Bye) { _lanWarning = "Host left."; }
        }
        if (gotSnap) ObserveEvents(dt);
        _world.UpdateClient(dt, me, 1);
        _fx.Update(dt);
    }
    private void UpdateMatchOver(KeyboardState kb, MouseState mouse)
    {
        if (Pressed(kb, Keys.Enter) || Clicked(mouse, new Microsoft.Xna.Framework.Rectangle(540, 560, 200, 50)))
        {
            if (_mode is GameMode.LanHost or GameMode.LanClient) LeaveBattle();
            else { _world.RestartMatch(); _fx.Clear(); _scoreSaved = false; _screen = AppScreen.Battle; }
        }
    }
}
