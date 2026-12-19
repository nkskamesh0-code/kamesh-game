using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace RobotBattle.Graphics;

/// <summary>
/// TextureFactory builds every picture the game needs *in code*.
///
/// Why not image files? Two reasons:
///   1. You can run the project straight away - there is nothing to download or import.
///   2. It shows exactly how a sprite is made of pixels, which is handy while learning.
///
/// Phase 9 swaps these helper textures in for hand-made sprites later if you want.
/// </summary>
public static class TextureFactory
{
    /// <summary>A tiny 1x1 white texture. Stretch it with SpriteBatch to draw any
    /// rectangle in any colour - that is how bars, panels and (in phase 2) the robots
    /// are drawn without any image file.</summary>
    public static Texture2D CreatePixel(GraphicsDevice device)
    {
        var texture = new Texture2D(device, 1, 1);
        texture.SetData(new[] { Color.White });
        return texture;
    }

    /// <summary>Draw a rounded-ish "panel" background: dark with a lighter border.</summary>
    public static void DrawPanel(SpriteBatch spriteBatch, Texture2D pixel, Rectangle area,
        Color fill, Color border, int borderThickness = 2)
    {
        spriteBatch.Draw(pixel, area, fill);

        // Top and bottom lines.
        spriteBatch.Draw(pixel, new Rectangle(area.X, area.Y, area.Width, borderThickness), border);
        spriteBatch.Draw(pixel, new Rectangle(area.X, area.Bottom - borderThickness, area.Width, borderThickness), border);

        // Left and right lines.
        spriteBatch.Draw(pixel, new Rectangle(area.X, area.Y, borderThickness, area.Height), border);
        spriteBatch.Draw(pixel, new Rectangle(area.Right - borderThickness, area.Y, borderThickness, area.Height), border);
    }

    /// <summary>Outline a rectangle (used for highlighting the selected menu button).</summary>
    public static void DrawOutline(SpriteBatch spriteBatch, Texture2D pixel, Rectangle area,
        Color color, int thickness = 2)
    {
        spriteBatch.Draw(pixel, new Rectangle(area.X, area.Y, area.Width, thickness), color);
        spriteBatch.Draw(pixel, new Rectangle(area.X, area.Bottom - thickness, area.Width, thickness), color);
        spriteBatch.Draw(pixel, new Rectangle(area.X, area.Y, thickness, area.Height), color);
        spriteBatch.Draw(pixel, new Rectangle(area.Right - thickness, area.Y, thickness, area.Height), color);
    }
}
