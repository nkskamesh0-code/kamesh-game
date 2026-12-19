using RobotBattle.Core;
namespace RobotBattle.Network;
/// <summary>Pack InputState into 6 bits (bit 32 = dash, back-compat).</summary>
public static class InputCodec
{
    public static int Encode(in InputState i)
    {
        int b = 0;
        if (i.Up) b |= 1; if (i.Down) b |= 2; if (i.Left) b |= 4; if (i.Right) b |= 8; if (i.Shoot) b |= 16; if (i.Dash) b |= 32;
        return b;
    }
    public static InputState Decode(int b) => new()
    { Up = (b & 1) != 0, Down = (b & 2) != 0, Left = (b & 4) != 0, Right = (b & 8) != 0, Shoot = (b & 16) != 0, Dash = (b & 32) != 0 };
}
