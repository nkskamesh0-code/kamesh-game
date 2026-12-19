using Microsoft.Xna.Framework.Input;
using RobotBattle.Core;

namespace RobotBattle.Input;

/// <summary>
/// KeyboardReader turns MonoGame's raw keyboard into our friendly <see cref="InputState"/>.
///
/// Controls (also shown in the lobby screen):
///   Player 1 : W = up, S = down, A = left, D = right, SPACE = shoot
///   Player 2 : Arrow Up/Down/Left/Right, ENTER = shoot
/// </summary>
public static class KeyboardReader
{
    /// <summary>Read Player 1's WASD + Space + Shift dash.</summary>
    public static InputState ReadPlayer1(KeyboardState keyboard)
    {
        var s = InputState.Of(
            up: keyboard.IsKeyDown(Keys.W),
            down: keyboard.IsKeyDown(Keys.S),
            left: keyboard.IsKeyDown(Keys.A),
            right: keyboard.IsKeyDown(Keys.D),
            shoot: keyboard.IsKeyDown(Keys.Space));
        s.Dash = keyboard.IsKeyDown(Keys.LeftShift) || keyboard.IsKeyDown(Keys.RightShift);
        return s;
    }

    /// <summary>Read Player 2's arrow keys + Enter + Shift dash.</summary>
    public static InputState ReadPlayer2(KeyboardState keyboard)
    {
        var s = InputState.Of(
            up: keyboard.IsKeyDown(Keys.Up),
            down: keyboard.IsKeyDown(Keys.Down),
            left: keyboard.IsKeyDown(Keys.Left),
            right: keyboard.IsKeyDown(Keys.Right),
            shoot: keyboard.IsKeyDown(Keys.Enter));
        s.Dash = keyboard.IsKeyDown(Keys.LeftShift) || keyboard.IsKeyDown(Keys.RightShift);
        return s;
    }

    /// <summary>Arrow keys + Space + Shift (menus + LAN guest).</summary>
    public static InputState ReadArrowsWithSpace(KeyboardState keyboard)
    {
        var s = InputState.Of(
            up: keyboard.IsKeyDown(Keys.Up),
            down: keyboard.IsKeyDown(Keys.Down),
            left: keyboard.IsKeyDown(Keys.Left),
            right: keyboard.IsKeyDown(Keys.Right),
            shoot: keyboard.IsKeyDown(Keys.Space));
        s.Dash = keyboard.IsKeyDown(Keys.LeftShift) || keyboard.IsKeyDown(Keys.RightShift);
        return s;
    }
}
