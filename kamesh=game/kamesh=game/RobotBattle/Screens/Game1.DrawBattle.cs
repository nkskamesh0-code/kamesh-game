using Microsoft.Xna.Framework;
using RobotBattle.Core;
using RobotBattle.Graphics;
using RobotBattle.UI;
namespace RobotBattle;
public partial class Game1
{
    private readonly List<(string text, float life, Color col)> _feed = new();
    private string _centerNote = "";
    private float _centerNoteLife;

    private void DrawBattle()
    {
        var shake = _fx.ShakeOffset();
        _spriteBatch.End();
        _spriteBatch.Begin(samplerState: Microsoft.Xna.Framework.Graphics.SamplerState.LinearClamp,
            transformMatrix: Matrix.CreateTranslation(shake.X, shake.Y, 0));
        _battleRenderer.Draw(_spriteBatch, _world, _localPlayerId);
        foreach (var (pos, life, max, col, size) in _fx.Particles())
        {
            float a = MathHelper.Clamp(life / max, 0f, 1f);
            var r = new Rectangle((int)(pos.X - size / 2), (int)(pos.Y - size / 2), (int)size, (int)size);
            _spriteBatch.Draw(_assets.Pixel, r, col * a);
        }
        _spriteBatch.End();
        _spriteBatch.Begin(samplerState: Microsoft.Xna.Framework.Graphics.SamplerState.LinearClamp);
        foreach (var (pos, text, life, col) in _fx.Texts())
            UiText.DrawCenteredShadowed(_spriteBatch, _assets.UiFont, text, pos, col * MathHelper.Clamp(life, 0f, 1f));
        // Taunts above heads.
        for (int i = 0; i < 2; i++)
        {
            var p = _world.Players[i];
            if (p.TauntRemaining > 0f && !string.IsNullOrEmpty(p.TauntText))
                UiText.DrawCenteredShadowed(_spriteBatch, _assets.UiFont, p.TauntText,
                    p.Position + new Vector2(0, -52), Color.White);
        }
        // Kill feed top-right under panels.
        int fy = 122;
        foreach (var (text, life, col) in _feed.TakeLast(4))
        {
            UiText.DrawShadowed(_spriteBatch, _assets.SmallFont, text,
                new Vector2(GameConfig.WindowWidth - _assets.SmallFont.MeasureString(text).X - 24, fy),
                col * MathHelper.Clamp(life / 3f, 0f, 1f));
            fy += 20;
        }
        // Center announcements (streak / sudden death).
        if (_centerNoteLife > 0f)
            UiText.DrawCenteredShadowed(_spriteBatch, _assets.TitleFont, _centerNote,
                new Vector2(GameConfig.WindowWidth / 2f, 180), Color.Gold * MathHelper.Clamp(_centerNoteLife, 0f, 1f), 0.8f);
        if (_world.SuddenDeath && _world.Phase == MatchPhase.Playing)
            UiText.DrawCenteredShadowed(_spriteBatch, _assets.UiFont, "SUDDEN DEATH - DRAIN!",
                new Vector2(GameConfig.WindowWidth / 2f, 70), new Color(255, 90, 90));
        string hint = _mode switch
        {
            GameMode.LocalVersus => "P1 WASD+SPACE+SHIFT  |  P2 ARROWS+ENTER+SHIFT  |  T TAUNT  P PAUSE",
            GameMode.VsAI => $"YOU vs {_difficulty} BOT  |  WASD+SPACE+SHIFT DASH  |  T TAUNT",
            GameMode.LanHost => "HOST (P1 WASD+SPACE+SHIFT)  |  T TAUNT  R REMATCH",
            GameMode.LanClient => "GUEST (P2 ARROWS+SPACE+SHIFT)  |  T TAUNT  R REMATCH",
            _ => ""
        };
        string s0 = _world.Stats.Accuracy(0) > 0 ? $"  ACC {(int)(_world.Stats.Accuracy(0) * 100)}%" : "";
        string s1 = _world.Stats.Accuracy(1) > 0 ? $"  ACC {(int)(_world.Stats.Accuracy(1) * 100)}%" : "";
        string kills = $"K {_world.Stats.Kills[0]}-{_world.Stats.Kills[1]}";
        string modeLine = _mode switch
        {
            GameMode.LocalVersus => $"LOCAL VERSUS - FIRST TO {GameConfig.ScoreToWinMatch}  |  {kills}{s0}",
            GameMode.VsAI => $"VS AI - {DifficultyPresets.DisplayName(_difficulty).ToUpper()} - FIRST TO {GameConfig.ScoreToWinMatch}  |  {kills}",
            GameMode.LanHost => $"LAN HOST - YOU ARE BLUE P1  |  {kills}",
            GameMode.LanClient => $"LAN GUEST - YOU ARE RED P2  |  {kills}",
            _ => kills
        };
        _ = s1;
        string warn = string.IsNullOrEmpty(_lanWarning) ? null! : _lanWarning;
        _hud.Draw(_spriteBatch, _world, hint, warn, modeLine);
    }
    private void DrawMatchOver()
    {
        var banner = new Rectangle(0, GameConfig.WindowHeight / 2 - 110, GameConfig.WindowWidth, 220);
        _spriteBatch.Draw(_assets.Pixel, banner, new Color(0, 0, 0, 190));
        TextureFactory.DrawOutline(_spriteBatch, _assets.Pixel, banner, new Color(140, 210, 255), 2);
        string title = _world.MatchWinnerId >= 0 ? $"{_world.Players[_world.MatchWinnerId].Name} WINS!" : "MATCH OVER";
        UiText.DrawCenteredShadowed(_spriteBatch, _assets.TitleFont, title, new Vector2(GameConfig.WindowWidth / 2f, GameConfig.WindowHeight / 2f - 40), Color.Gold);
        int w = _world.MatchWinnerId >= 0 ? _world.MatchWinnerId : 0;
        int l = w == 0 ? 1 : 0;
        string detail = $"K/D {_world.Stats.Kills[w]}/{_world.Stats.Deaths[w]}  ACC {(int)(_world.Stats.Accuracy(w) * 100)}%  BEST STREAK x{_world.Stats.BestStreak[w]}  PICKUPS {_world.Stats.Pickups[w]}";
        string loser = $"{_world.Players[l].Name}: K/D {_world.Stats.Kills[l]}/{_world.Stats.Deaths[l]}  ACC {(int)(_world.Stats.Accuracy(l) * 100)}%";
        UiText.DrawCenteredShadowed(_spriteBatch, _assets.UiFont, detail, new Vector2(GameConfig.WindowWidth / 2f, GameConfig.WindowHeight / 2f + 22), Color.White);
        UiText.DrawCenteredShadowed(_spriteBatch, _assets.SmallFont, loser, new Vector2(GameConfig.WindowWidth / 2f, GameConfig.WindowHeight / 2f + 50), new Color(190, 196, 210));
        UiText.DrawCenteredShadowed(_spriteBatch, _assets.UiFont, "ENTER - continue", new Vector2(GameConfig.WindowWidth / 2f, GameConfig.WindowHeight / 2f + 78), new Color(200, 210, 226));
    }
}

