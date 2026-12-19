using Microsoft.Xna.Framework;
using RobotBattle.Core;
using RobotBattle.Graphics;
using RobotBattle.UI;
namespace RobotBattle;
public partial class Game1
{
    private void DrawMenu()
    {
        var cx = GameConfig.WindowWidth / 2f;
        UiText.DrawCenteredShadowed(_spriteBatch, _assets.TitleFont, "ROBOT BATTLE",
            new Vector2(cx, 120), new Color(140, 210, 255), 1.1f);
        UiText.DrawCenteredShadowed(_spriteBatch, _assets.UiFont, "NEON ARENA - PRO EDITION",
            new Vector2(cx, 168), new Color(255, 210, 120));
        switch (_screen)
        {
            case AppScreen.MainMenu: DrawMainMenu(); break;
            case AppScreen.ModeSelect: DrawList("SELECT MODE", new[] { "LOCAL 2P - same keyboard", "VS AI - 4 difficulties", "LAN MULTIPLAYER - host / join", "BACK" }); break;
            case AppScreen.DifficultySelect: DrawList("SELECT DIFFICULTY", new[] { "EASY - chill bot", "NORMAL - fair fight", "HARD - hunts you", "INSANE - no mercy" }); break;
            case AppScreen.Scoreboard: DrawScores(); break;
            case AppScreen.Help: DrawHelp(); break;
            case AppScreen.LanMenu: DrawList("LAN MULTIPLAYER", new[] { "HOST ROOM - share your IP", "JOIN ROOM - enter host IP", "BACK" }); break;
            case AppScreen.HostLobby: DrawHostLobby(); break;
            case AppScreen.JoinSetup: DrawJoinSetup(); break;
            case AppScreen.ClientLobby: DrawClientLobby(); break;
        }
    }
    private void DrawMainMenu()
    {
        DrawList(null, MainItems());
        UiText.DrawCentered(_spriteBatch, _assets.SmallFont, "Arrows+Enter or Mouse - Esc quits",
            new Vector2(GameConfig.WindowWidth / 2f, GameConfig.WindowHeight - 40), new Color(150, 158, 172));
    }
    private void DrawList(string? title, string[] items)
    {
        if (!string.IsNullOrEmpty(title))
            UiText.DrawCenteredShadowed(_spriteBatch, _assets.UiFont, title, new Vector2(GameConfig.WindowWidth / 2f, 230), Color.White);
        for (int i = 0; i < items.Length; i++)
        {
            var parts = items[i].Split(" - ", 2);
            DrawButton(BtnRect(i, items.Length), parts[0], parts.Length > 1 ? parts[1] : "", i == _menuIndex);
        }
    }
    private void DrawHelp()
    {
        string[] lines = new[]
        {
            "P1 (blue): WASD + SPACE shoot + SHIFT dash",
            "P2 (red): ARROWS + ENTER/SPACE + SHIFT dash",
            "T taunt - P pause - R rematch - ESC back",
            "Crates: HEAL green, SHIELD blue, RAPID yellow, SPEED purple, x2 red",
            "GHOST white (untouchable), MAGNET pink (crates fly to you)",
            "45s round => SUDDEN DEATH (both drain HP)",
            "LAN: host shares IP, guest types it + port 7777",
            "Allow RobotBattle in Windows Firewall."
        };
        int y = 260;
        foreach (var l in lines) { UiText.DrawCentered(_spriteBatch, _assets.UiFont, l, new Vector2(GameConfig.WindowWidth / 2f, y), Color.White); y += 36; }
        UiText.DrawCentered(_spriteBatch, _assets.UiFont, "ENTER - back", new Vector2(GameConfig.WindowWidth / 2f, y + 20), new Color(150, 200, 255));
    }
}
