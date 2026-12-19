namespace RobotBattle.Core;

/// <summary>
/// InputState is a tiny "snapshot" of the buttons one player is holding.
///
/// Why a separate type instead of reading the keyboard directly inside Player?
///  * The LOCAL game fills it from the keyboard.
///  * The NETWORK game fills it from a message coming from the other PC.
/// Player/GameWorld never care where the buttons came from - one code path
/// for both game modes. This is the trick that keeps the game simple.
/// </summary>
public struct InputState
{
    /// <summary>Move up (W / Arrow Up).</summary>
    public bool Up;

    /// <summary>Move down (S / Arrow Down).</summary>
    public bool Down;

    /// <summary>Move left (A / Arrow Left).</summary>
    public bool Left;

    /// <summary>Move right (D / Arrow Right).</summary>
    public bool Right;

    /// <summary>Fire (Space / Enter).</summary>
    public bool Shoot;

    /// <summary>Dash burst (Shift). Short speed burst with cooldown.</summary>
    public bool Dash;

    /// <summary>A neutral input = nobody pressed anything.</summary>
    public static InputState None => default;

    /// <summary>Helper so you can write new InputState { Up = true } or build one quickly.</summary>
    public static InputState Of(bool up, bool down, bool left, bool right, bool shoot, bool dash = false)
        => new() { Up = up, Down = down, Left = left, Right = right, Shoot = shoot, Dash = dash };

    /// <summary>True when the player wants to move at all.</summary>
    public bool HasMovement => Up || Down || Left || Right;
}
