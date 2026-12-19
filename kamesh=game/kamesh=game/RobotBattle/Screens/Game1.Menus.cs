using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using RobotBattle.Core;
using RobotBattle.Graphics;
using RobotBattle.UI;
namespace RobotBattle;
public partial class Game1
{
    private string[] MainItems() => new[] { "PLAY", "SCOREBOARD", "HELP", "QUIT" };
    private void UpdateMainMenu(KeyboardState kb, MouseState mouse)
    {
        var items = MainItems();
        if (Pressed(kb, Keys.Up)) _menuIndex = (_menuIndex + items.Length - 1) % items.Length;
        if (Pressed(kb, Keys.Down)) _menuIndex = (_menuIndex + 1) % items.Length;
        for (int i = 0; i < items.Length; i++)
            if (Clicked(mouse, BtnRect(i, items.Length))) { _menuIndex = i; ActivateMain(); return; }
        if (Pressed(kb, Keys.Enter)) ActivateMain();
    }
    private void ActivateMain()
    {
        _menuIndex = Math.Clamp(_menuIndex, 0, 3);
        if (_menuIndex == 0) { _menuIndex = 0; _screen = AppScreen.ModeSelect; }
        else if (_menuIndex == 1) _screen = AppScreen.Scoreboard;
        else if (_menuIndex == 2) _screen = AppScreen.Help;
        else Exit();
    }
    private void UpdateModeSelect(KeyboardState kb, MouseState mouse)
    {
        string[] items = new[] { "LOCAL 2P", "VS AI", "LAN MULTIPLAYER", "BACK" };
        if (Pressed(kb, Keys.Up)) _menuIndex = (_menuIndex + 4 - 1) % 4;
        if (Pressed(kb, Keys.Down)) _menuIndex = (_menuIndex + 1) % 4;
        for (int i = 0; i < 4; i++)
            if (Clicked(mouse, BtnRect(i, 4))) { _menuIndex = i; ActivateMode(); return; }
        if (Pressed(kb, Keys.Enter)) ActivateMode();
    }
    private void ActivateMode()
    {
        if (_menuIndex == 0) StartBattle(GameMode.LocalVersus);
        else if (_menuIndex == 1) { _menuIndex = 1; _screen = AppScreen.DifficultySelect; }
        else if (_menuIndex == 2) { _menuIndex = 0; _screen = AppScreen.LanMenu; }
        else { _menuIndex = 0; _screen = AppScreen.MainMenu; }
    }
    private void UpdateDifficulty(KeyboardState kb, MouseState mouse)
    {
        if (Pressed(kb, Keys.Up)) _menuIndex = (_menuIndex + 4 - 1) % 4;
        if (Pressed(kb, Keys.Down)) _menuIndex = (_menuIndex + 1) % 4;
        for (int i = 0; i < 4; i++)
            if (Clicked(mouse, BtnRect(i, 4))) { _difficulty = (Difficulty)i; StartBattle(GameMode.VsAI); return; }
        if (Pressed(kb, Keys.Enter)) { _difficulty = (Difficulty)Math.Clamp(_menuIndex, 0, 3); StartBattle(GameMode.VsAI); }
    }
    private void UpdateLanMenu(KeyboardState kb, MouseState mouse)
    {
        if (Pressed(kb, Keys.Up)) _menuIndex = (_menuIndex + 3 - 1) % 3;
        if (Pressed(kb, Keys.Down)) _menuIndex = (_menuIndex + 1) % 3;
        for (int i = 0; i < 3; i++)
            if (Clicked(mouse, BtnRect(i, 3))) { _menuIndex = i; ActivateLan(); return; }
        if (Pressed(kb, Keys.Enter)) ActivateLan();
    }
    private void ActivateLan()
    {
        if (_menuIndex == 0) { _screen = AppScreen.HostLobby; BeginHost(); }
        else if (_menuIndex == 1) { _screen = AppScreen.JoinSetup; }
        else { _menuIndex = 0; _screen = AppScreen.ModeSelect; }
    }
    private Rectangle BtnRect(int i, int n)
    {
        int w = 420, h = 52, cx = GameConfig.WindowWidth / 2 - w / 2;
        int total = n * (h + 12);
        int y0 = GameConfig.WindowHeight / 2 - total / 2 + 60;
        return new Rectangle(cx, y0 + i * (h + 12), w, h);
    }
    private void DrawButton(Rectangle r, string label, string sub, bool sel)
    {
        var fill = sel ? new Color(40, 70, 120) : new Color(22, 28, 40);
        var border = sel ? new Color(140, 210, 255) : new Color(80, 90, 110);
        TextureFactory.DrawPanel(_spriteBatch, _assets.Pixel, r, fill, border, 2);
        UiText.DrawCentered(_spriteBatch, _assets.UiFont, label, new Vector2(r.Center.X, r.Center.Y - (string.IsNullOrEmpty(sub) ? 0 : 10)), sel ? Color.White : new Color(200, 208, 224));
        if (!string.IsNullOrEmpty(sub))
            UiText.DrawCentered(_spriteBatch, _assets.SmallFont, sub, new Vector2(r.Center.X, r.Center.Y + 16), new Color(150, 170, 200));
    }
}
