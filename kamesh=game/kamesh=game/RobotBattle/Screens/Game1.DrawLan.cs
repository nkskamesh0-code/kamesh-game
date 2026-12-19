using Microsoft.Xna.Framework;
using RobotBattle.Core;
using RobotBattle.UI;
namespace RobotBattle;
public partial class Game1
{
    private void DrawHostLobby()
    {
        string ip = Network.NetInfo.GetPreferredLocalAddress();
        UiText.DrawCenteredShadowed(_spriteBatch, _assets.UiFont, "HOST LOBBY", new Vector2(GameConfig.WindowWidth / 2f, 230), Color.White);
        UiText.DrawCentered(_spriteBatch, _assets.UiFont, $"YOUR IP: {ip}   PORT: {GameConfig.DefaultPort}", new Vector2(GameConfig.WindowWidth / 2f, 280), new Color(140, 210, 255));
        UiText.DrawCentered(_spriteBatch, _assets.UiFont, "Share this IP. ENTER starts when guest joins.", new Vector2(GameConfig.WindowWidth / 2f, 320), Color.White);
        UiText.DrawCentered(_spriteBatch, _assets.SmallFont, _lanStatus, new Vector2(GameConfig.WindowWidth / 2f, 400), new Color(190, 196, 210));
        if (!string.IsNullOrEmpty(_lanWarning))
            UiText.DrawCentered(_spriteBatch, _assets.UiFont, _lanWarning, new Vector2(GameConfig.WindowWidth / 2f, 440), new Color(255, 120, 120));
    }
    private void DrawJoinSetup()
    {
        UiText.DrawCenteredShadowed(_spriteBatch, _assets.UiFont, "JOIN ROOM", new Vector2(GameConfig.WindowWidth / 2f, 230), Color.White);
        _spriteBatch.DrawString(_assets.SmallFont, "NAME", new Vector2(400, 312), new Color(170, 180, 196));
        _nameBox.Draw(_spriteBatch, _assets, true);
        _spriteBatch.DrawString(_assets.SmallFont, "HOST IP", new Vector2(400, 372), new Color(170, 180, 196));
        _ipBox.Draw(_spriteBatch, _assets, true);
        _spriteBatch.DrawString(_assets.SmallFont, "PORT", new Vector2(400, 432), new Color(170, 180, 196));
        _portBox.Draw(_spriteBatch, _assets, true);
        DrawButton(new Rectangle(490, 490, 300, 50), "CONNECT", "ENTER works too", true);
        UiText.DrawCentered(_spriteBatch, _assets.SmallFont, _lanStatus, new Vector2(GameConfig.WindowWidth / 2f, 570), new Color(255, 210, 120));
    }
    private void DrawClientLobby()
    {
        UiText.DrawCenteredShadowed(_spriteBatch, _assets.UiFont, "GUEST LOBBY", new Vector2(GameConfig.WindowWidth / 2f, 260), Color.White);
        UiText.DrawCentered(_spriteBatch, _assets.UiFont, _lanStatus, new Vector2(GameConfig.WindowWidth / 2f, 320), new Color(140, 210, 255));
        UiText.DrawCentered(_spriteBatch, _assets.SmallFont, "Press R = READY. Host starts the match.", new Vector2(GameConfig.WindowWidth / 2f, 360), new Color(190, 196, 210));
        if (!string.IsNullOrEmpty(_lanWarning))
            UiText.DrawCentered(_spriteBatch, _assets.UiFont, _lanWarning, new Vector2(GameConfig.WindowWidth / 2f, 400), new Color(255, 120, 120));
    }
}
