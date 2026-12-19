using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using RobotBattle.Core;
using RobotBattle.Graphics;
using RobotBattle.Input;
using RobotBattle.Network;
using RobotBattle.UI;

namespace RobotBattle;

/// <summary>Game1 shell: window + fields + main loop dispatch (parts in Game1.*.cs).</summary>
public partial class Game1 : Game
{
    private readonly GraphicsDeviceManager _graphics;
    private SpriteBatch _spriteBatch = null!;
    private readonly AssetLibrary _assets = new();
    private BattleRenderer _battleRenderer = null!;
    private HudRenderer _hud = null!;
    private GameWorld _world = null!;
    private readonly RobotAI _ai = new();
    private readonly EffectsSystem _fx = new();
    private LanSession? _lan;

    private AppScreen _screen = AppScreen.MainMenu;
    private GameMode _mode = GameMode.LocalVersus;
    private Difficulty _difficulty = Difficulty.Normal;
    private int _localPlayerId = -1;
    private int _menuIndex;
    private string _myName = "PILOT";
    private string _lanStatus = "";
    private string _lanWarning = "";
    private float _snapTimer;
    private float _pingTimer;
    private long _pingSent;
    private int _inputSeq;
    private InputState _remoteInput;
    private bool _scoreSaved;
    private TextBox _nameBox = null!;
    private TextBox _ipBox = null!;
    private TextBox _portBox = null!;
    private KeyboardState _prevKb;
    private MouseState _prevMouse;

    public Game1()
    {
        _graphics = new GraphicsDeviceManager(this)
        {
            PreferredBackBufferWidth = GameConfig.WindowWidth,
            PreferredBackBufferHeight = GameConfig.WindowHeight,
            SynchronizeWithVerticalRetrace = true
        };
        Content.RootDirectory = "Content";
        IsMouseVisible = true;
        Window.Title = "RobotBattle - Neon Arena";
        IsFixedTimeStep = true;
        TargetElapsedTime = TimeSpan.FromSeconds(1.0 / 60.0);
    }

    protected override void Initialize()
    {
        Window.AllowUserResizing = false;
        _world = new GameWorld();
        _world.StartNewRound();
        _nameBox = new TextBox(new Rectangle(490, 300, 300, 44), "PILOT") { Placeholder = "YOUR NAME" };
        _ipBox = new TextBox(new Rectangle(490, 360, 300, 44), "192.168.1.5") { Placeholder = "HOST IP" };
        _portBox = new TextBox(new Rectangle(490, 420, 300, 44), "7777") { Placeholder = "PORT", MaxLength = 5 };
        base.Initialize();
    }

    protected override void LoadContent()
    {
        _spriteBatch = new SpriteBatch(GraphicsDevice);
        _assets.Load(Content, GraphicsDevice);
        _battleRenderer = new BattleRenderer(_assets);
        _hud = new HudRenderer(_assets);
    }

    private bool Pressed(KeyboardState kb, Keys key)
        => kb.IsKeyDown(key) && _prevKb.IsKeyUp(key);
    private bool Clicked(MouseState m, Rectangle r)
        => m.LeftButton == ButtonState.Pressed && _prevMouse.LeftButton == ButtonState.Released && r.Contains(m.Position);
}
