using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using RobotBattle.Core;
using RobotBattle.Graphics;

namespace RobotBattle.UI;

/// <summary>
/// HudRenderer draws everything that is NOT part of the battlefield:
/// health bars, score, countdown, banners and help text.
///
/// Keeping the HUD in its own file means a new health-bar design or a new
/// "connection lost" message never touches the gameplay code.
/// </summary>
public class HudRenderer
{
    private readonly AssetLibrary _assets;

    public HudRenderer(AssetLibrary assets)
    {
        _assets = assets;
    }

    /// <summary>
    /// Draw the full HUD.
    /// </summary>
    /// <param name="spriteBatch">Started sprite batch.</param>
    /// <param name="world">World to read the HP, score and phase from.</param>
    /// <param name="hint">Optional extra line at the bottom right (ping / connection info).</param>
    /// <param name="warning">Optional red warning line under the top middle ("CONNECTION LOST").</param>
    public void Draw(SpriteBatch spriteBatch, GameWorld world, string? hint = null, string? warning = null, string? modeLine = null)
    {
        DrawPlayerPanel(spriteBatch, world, 0, new Rectangle(24, 34, 300, 92));
        DrawPlayerPanel(spriteBatch, world, 1, new Rectangle(GameConfig.WindowWidth - 324, 34, 300, 92));

        if (!string.IsNullOrEmpty(modeLine))
            UiText.DrawCenteredShadowed(spriteBatch, _assets.SmallFont, modeLine,
                new Vector2(GameConfig.WindowWidth / 2f, 44f), new Color(150, 200, 255));

        DrawPhaseMessage(spriteBatch, world);
        DrawBottomText(spriteBatch, hint);

        if (!string.IsNullOrEmpty(warning))
            UiText.DrawCenteredShadowed(spriteBatch, _assets.UiFont, warning,
                new Vector2(GameConfig.WindowWidth / 2f, 100f), new Color(255, 90, 90));
    }

    /// <summary>Name, health bar and round wins of one player.</summary>
    private void DrawPlayerPanel(SpriteBatch spriteBatch, GameWorld world, int playerId, Rectangle area)
    {
        Player player = world.Players[playerId];
        Color colour = AssetLibrary.PlayerColor(playerId);

        spriteBatch.Draw(_assets.Pixel, area, new Color(12, 14, 20, 190));
        TextureFactory.DrawOutline(spriteBatch, _assets.Pixel, area, new Color(70, 80, 100), 2);

        spriteBatch.DrawString(_assets.UiFont, player.Name.ToUpperInvariant(),
            new Vector2(area.X + 8, area.Y + 4), colour);

        string wins = $"SCORE {world.Scores[playerId]}";
        Vector2 winsSize = _assets.SmallFont.MeasureString(wins);
        spriteBatch.DrawString(_assets.SmallFont, wins,
            new Vector2(area.Right - winsSize.X - 8, area.Y + 10f), new Color(190, 196, 210));

        // Health bar with the HP numbers on top of it.
        var barArea = new Rectangle(area.X + 8, area.Y + 32, area.Width - 16, 16);
        DrawHealthBar(spriteBatch, _assets.Pixel, barArea,
            player.Health / (float)GameConfig.MaxHealth, colour);

        string hpText = $"{player.Health} / {GameConfig.MaxHealth}";
        if (player.ShieldCapacity > 0) hpText += $"  +{player.ShieldCapacity} SH";
        Vector2 hpSize = _assets.SmallFont.MeasureString(hpText);
        spriteBatch.DrawString(_assets.SmallFont, hpText,
            new Vector2(barArea.Center.X - (hpSize.X / 2f), barArea.Y + 2f), Color.White);

        // Active buffs row.
        string buffs = "";
        if (player.ShieldRemaining > 0f) buffs += $"SH {player.ShieldRemaining:0}s  ";
        if (player.RapidFireRemaining > 0f) buffs += $"RAPID {player.RapidFireRemaining:0}s  ";
        if (player.SpeedBoostRemaining > 0f) buffs += $"SPD {player.SpeedBoostRemaining:0}s  ";
        if (player.DoubleDamageRemaining > 0f) buffs += $"x2 {player.DoubleDamageRemaining:0}s  ";
        if (player.GhostRemaining > 0f) buffs += $"GHOST {player.GhostRemaining:0}s  ";
        if (player.MagnetRemaining > 0f) buffs += $"MAG {player.MagnetRemaining:0}s  ";
        if (player.DashCooldownRemaining > 0f) buffs += $"DASH {player.DashCooldownRemaining:0.0}s";
        else buffs += "DASH READY";
        if (!string.IsNullOrEmpty(buffs))
            spriteBatch.DrawString(_assets.SmallFont, buffs.Trim(),
                new Vector2(area.X + 8, area.Y + 52), new Color(255, 230, 150));
        // K/D + streak line.
        string kd = $"K {world.Stats.Kills[playerId]}  D {world.Stats.Deaths[playerId]}  ACC {(int)(world.Stats.Accuracy(playerId) * 100)}%";
        if (world.Stats.CurrentStreak[playerId] >= 2) kd += $"  STREAK x{world.Stats.CurrentStreak[playerId]}";
        spriteBatch.DrawString(_assets.SmallFont, kd,
            new Vector2(area.X + 8, area.Y + 64), new Color(150, 200, 255));
    }

    /// <summary>
    /// Draw a health bar. The colour goes from green to yellow to red as the health
    /// drops, which players understand instantly without reading the numbers.
    /// </summary>
    public static void DrawHealthBar(SpriteBatch spriteBatch, Texture2D pixel, Rectangle area,
        float fraction, Color ownerColour)
    {
        fraction = MathHelper.Clamp(fraction, 0f, 1f);

        spriteBatch.Draw(pixel, area, new Color(10, 12, 16));

        Color fill = fraction > 0.5f
            ? Color.Lerp(new Color(240, 200, 60), new Color(70, 220, 90), (fraction - 0.5f) * 2f)
            : Color.Lerp(new Color(220, 60, 50), new Color(240, 200, 60), fraction * 2f);
        fill = Color.Lerp(fill, ownerColour, 0.25f);

        var inner = new Rectangle(area.X + 2, area.Y + 2,
            (int)((area.Width - 4) * fraction), area.Height - 4);
        if (inner.Width > 0) spriteBatch.Draw(pixel, inner, fill);

        TextureFactory.DrawOutline(spriteBatch, pixel, area, new Color(120, 128, 145), 2);
    }

    /// <summary>The big message in the middle: countdown, PAUSED or the winner.</summary>
    private void DrawPhaseMessage(SpriteBatch spriteBatch, GameWorld world)
    {
        switch (world.Phase)
        {
            case MatchPhase.Countdown:
                // 3 - 2 - 1, with a small "zoom" pulse every second.
                int number = (int)MathF.Ceiling(world.CountdownRemaining);
                float pulse = 1.3f + (0.4f * (world.CountdownRemaining - MathF.Floor(world.CountdownRemaining)));
                UiText.DrawCenteredShadowed(spriteBatch, _assets.TitleFont, number.ToString(),
                    new Vector2(GameConfig.WindowWidth / 2f, GameConfig.WindowHeight / 2f), Color.White, pulse);
                break;

            case MatchPhase.Paused:
                DrawBanner(spriteBatch, "PAUSED", "Press P to continue");
                break;

            case MatchPhase.Finished:
                DrawBanner(spriteBatch, WinnerText(world), "Press R for a rematch");
                break;
        }
    }

    /// <summary>Text for the end of a round or of the whole match.</summary>
    public static string WinnerText(GameWorld world)
    {
        if (world.MatchWinnerId != GameWorld.NoWinner)
            return $"MATCH WON BY P{world.MatchWinnerId + 1}";
        if (world.WinnerId == GameWorld.Draw) return "DRAW - NOBODY SURVIVED";
        if (world.WinnerId >= 0) return $"P{world.WinnerId + 1} DESTROYED THE ENEMY";
        return "ROUND OVER";
    }

    /// <summary>Dark strip with a title and a subtitle in the middle of the screen.</summary>
    private void DrawBanner(SpriteBatch spriteBatch, string title, string subtitle)
    {
        var banner = new Rectangle(0, (GameConfig.WindowHeight / 2) - 74, GameConfig.WindowWidth, 148);
        spriteBatch.Draw(_assets.Pixel, banner, new Color(0, 0, 0, 185));
        TextureFactory.DrawOutline(spriteBatch, _assets.Pixel, banner, new Color(90, 100, 120), 2);

        UiText.DrawCenteredShadowed(spriteBatch, _assets.TitleFont, title,
            new Vector2(GameConfig.WindowWidth / 2f, GameConfig.WindowHeight / 2f - 20f), Color.White);
        UiText.DrawCenteredShadowed(spriteBatch, _assets.UiFont, subtitle,
            new Vector2(GameConfig.WindowWidth / 2f, GameConfig.WindowHeight / 2f + 36f),
            new Color(190, 196, 210));
    }

    /// <summary>Bottom line with the controls, and an extra hint on the right if we have one.</summary>
    private void DrawBottomText(SpriteBatch spriteBatch, string? hint)
    {
        string help = "P1: WASD + SPACE      P2: ARROWS + ENTER      P: PAUSE";
        spriteBatch.DrawString(_assets.SmallFont, help,
            new Vector2(24, GameConfig.WindowHeight - 20), new Color(150, 158, 172));

        if (string.IsNullOrEmpty(hint)) return;

        Vector2 size = _assets.SmallFont.MeasureString(hint);
        spriteBatch.DrawString(_assets.SmallFont, hint,
            new Vector2(GameConfig.WindowWidth - size.X - 24, GameConfig.WindowHeight - 20),
            new Color(150, 158, 172));
    }
}
