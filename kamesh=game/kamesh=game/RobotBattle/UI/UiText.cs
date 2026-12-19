using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace RobotBattle.UI;

/// <summary>
/// UiText collects the little text-drawing helpers every screen needs, so we do not
/// copy the same MeasureString math into ten files.
/// </summary>
public static class UiText
{
    /// <summary>Draw text centred on a point. (centre) is the middle of the text, not its corner.</summary>
    public static void DrawCentered(SpriteBatch spriteBatch, SpriteFont font, string text, Vector2 centre,
        Color colour, float scale = 1f)
    {
        Vector2 size = font.MeasureString(text) * scale;
        spriteBatch.DrawString(font, text, centre - (size / 2f), colour, 0f, Vector2.Zero, scale,
            SpriteEffects.None, 0f);
    }

    /// <summary>Draw text with a soft dark shadow behind it - much easier to read on photos/patterns.</summary>
    public static void DrawShadowed(SpriteBatch spriteBatch, SpriteFont font, string text, Vector2 position,
        Color colour, float scale = 1f)
    {
        spriteBatch.DrawString(font, text, position + new Vector2(2f, 2f), new Color(0, 0, 0, 160), 0f,
            Vector2.Zero, scale, SpriteEffects.None, 0f);
        spriteBatch.DrawString(font, text, position, colour, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
    }

    /// <summary>Centred text with a shadow.</summary>
    public static void DrawCenteredShadowed(SpriteBatch spriteBatch, SpriteFont font, string text,
        Vector2 centre, Color colour, float scale = 1f)
    {
        Vector2 size = font.MeasureString(text) * scale;
        Vector2 position = centre - (size / 2f);
        DrawShadowed(spriteBatch, font, text, position, colour, scale);
    }

    /// <summary>How wide would this text be?</summary>
    public static Vector2 Measure(SpriteFont font, string text, float scale = 1f)
        => font.MeasureString(text) * scale;
}
