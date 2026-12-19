using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using RobotBattle.Core;
using RobotBattle.Graphics;
using RobotBattle.Input;
using RobotBattle.Network;
using RobotBattle.UI;
namespace RobotBattle;
public partial class Game1
{
    protected override void Update(GameTime gt)
    {
        float dt = (float)gt.ElapsedGameTime.TotalSeconds;
        var kb = Keyboard.GetState(); var mouse = Mouse.GetState();
        if (Pressed(kb, Keys.Escape))
        {
            if (_screen == AppScreen.Battle) LeaveBattle();
            else if (_screen == AppScreen.MainMenu) Exit();
            else { _lan?.Stop(); _screen = AppScreen.MainMenu; }
        }
        switch (_screen)
        {
            case AppScreen.MainMenu: UpdateMainMenu(kb, mouse); break;
            case AppScreen.ModeSelect: UpdateModeSelect(kb, mouse); break;
            case AppScreen.DifficultySelect: UpdateDifficulty(kb, mouse); break;
            case AppScreen.Scoreboard: if (HandleScoreboard(kb, mouse)) return; break;
            case AppScreen.Help:
                if (Pressed(kb, Keys.Enter)) _screen = AppScreen.MainMenu;
                break;
            case AppScreen.LanMenu: UpdateLanMenu(kb, mouse); break;
            case AppScreen.HostLobby: UpdateHostLobby(kb, mouse, dt); break;
            case AppScreen.JoinSetup: UpdateJoinSetup(kb, mouse); break;
            case AppScreen.ClientLobby: UpdateClientLobby(kb, mouse, dt); break;
            case AppScreen.Battle: UpdateBattle(kb, dt); break;
            case AppScreen.MatchOver: UpdateMatchOver(kb, mouse); break;
        }
        _prevKb = kb; _prevMouse = mouse;
        base.Update(gt);
    }
    private void StartBattle(GameMode mode)
    {
        _mode = mode; _world.Mode = mode; _world.Difficulty = _difficulty;
        string rn = _lan?.RemoteName ?? "";
        if (string.IsNullOrWhiteSpace(rn)) rn = mode == GameMode.LanHost ? "GUEST" : "HOST";
        _world.Players[0].Name = mode == GameMode.LanClient ? rn : _myName;
        _world.Players[1].Name = mode == GameMode.VsAI ? "BOT-" + _difficulty.ToString().ToUpper() : (mode == GameMode.LanHost ? rn : (mode == GameMode.LocalVersus ? "PLAYER 2" : _myName));
        if (mode == GameMode.LocalVersus) _world.Players[0].Name = "PLAYER 1";
        _localPlayerId = mode switch { GameMode.LocalVersus => -1, GameMode.VsAI => 0, GameMode.LanHost => 0, GameMode.LanClient => 1, _ => -1 };
        _ai.Reset(); _fx.Clear(); _scoreSaved = false; _snapTimer = 0; _pingTimer = 0;
        _feed.Clear(); _centerNote = ""; _centerNoteLife = 0;
        _world.RestartMatch();
        _screen = AppScreen.Battle;
    }
    private void LeaveBattle()
    {
        try { if (_lan != null) _lan.Send(NetworkMessage.Of(MessageType.Bye)); } catch { }
        _lan?.Stop(); _lan = null; _lanStatus = ""; _lanWarning = "";
        _screen = AppScreen.MainMenu;
    }
    protected override void Draw(GameTime gt)
    {
        GraphicsDevice.Clear(AssetLibrary.Background);
        _spriteBatch.Begin(samplerState: Microsoft.Xna.Framework.Graphics.SamplerState.LinearClamp);
        if (_screen is AppScreen.Battle or AppScreen.MatchOver) DrawBattle();
        else DrawMenu();
        if (_screen == AppScreen.MatchOver) DrawMatchOver();
        _spriteBatch.End();
        base.Draw(gt);
    }
}
