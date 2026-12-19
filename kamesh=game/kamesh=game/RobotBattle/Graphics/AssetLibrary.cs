using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace RobotBattle.Graphics;

/// <summary>
/// AssetLibrary is the "resource cupboard": it loads every font and texture ONCE
/// when the game starts and hands them to whoever needs them.
///
/// Loading something 60 times per second would be terrible for performance, so all
/// screens ask this class for the objects they want to draw with.
/// </summary>
public class AssetLibrary
{
    /// <summary>Big heading font ("ROBOT BATTLE", "WINNER").</summary>
    public SpriteFont TitleFont { get; private set; } = null!;

    /// <summary>Normal menu / button font.</summary>
    public SpriteFont UiFont { get; private set; } = null!;

    /// <summary>Small HUD / help text font.</summary>
    public SpriteFont SmallFont { get; private set; } = null!;

    /// <summary>1x1 white texture used for bars, panels and outlines.</summary>
    public Texture2D Pixel { get; private set; } = null!;

    /// <summary>Colour of Player 1 (host) - blue.</summary>
    public static readonly Color Player1Color = new(80, 160, 255);

    /// <summary>Colour of Player 2 (client) - red.</summary>
    public static readonly Color Player2Color = new(255, 90, 80);

    /// <summary>Arena floor colour.</summary>
    public static readonly Color ArenaFloor = new(28, 32, 40);

    /// <summary>Arena wall colour.</summary>
    public static readonly Color ArenaWall = new(70, 78, 92);

    /// <summary>Background colour behind everything.</summary>
    public static readonly Color Background = new(12, 14, 20);

    /// <summary>Pick the player's colour by id (0 or 1).</summary>
    public static Color PlayerColor(int playerId) => playerId == 0 ? Player1Color : Player2Color;

    /// <summary>Load every asset. Called once from <see cref="Game1.LoadContent"/>.</summary>
    public void Load(ContentManager content, GraphicsDevice device)
    {
        TitleFont = content.Load<SpriteFont>("Fonts/Title");
        UiFont = content.Load<SpriteFont>("Fonts/Ui");
        SmallFont = content.Load<SpriteFont>("Fonts/Small");
        Pixel = TextureFactory.CreatePixel(device);
    }
}
