using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
namespace RobotBattle.UI;
/// <summary>Single-line text input (IP, name, port). No extra deps.</summary>
public class TextBox
{
    public string Text = ""; public bool Focused; public int MaxLength = 24;
    public Rectangle Bounds; public string Placeholder = "";
    private KeyboardState _prev;
    public TextBox(Rectangle bounds, string initial = "") { Bounds = bounds; Text = initial; }
    public void Update(KeyboardState kb, MouseState mouse, MouseState prevMouse)
    {
        if (mouse.LeftButton == ButtonState.Pressed && prevMouse.LeftButton == ButtonState.Released)
            Focused = Bounds.Contains(mouse.Position);
        if (!Focused) { _prev = kb; return; }
        foreach (var k in kb.GetPressedKeys())
        {
            if (_prev.IsKeyUp(k))
            {
                if (k == Keys.Back && Text.Length > 0) Text = Text[..^1];
                else if (k == Keys.Space) { if (Text.Length < MaxLength) Text += " "; }
                else if (k.ToString().Length == 1) { if (Text.Length < MaxLength) Text += k.ToString(); }
                else if (k is Keys.OemPeriod or Keys.Decimal) { if (Text.Length < MaxLength) Text += "."; }
                else if (k is >= Keys.D0 and <= Keys.D9) { if (Text.Length < MaxLength) Text += (char)('0' + (k - Keys.D0)); }
                else if (k is >= Keys.NumPad0 and <= Keys.NumPad9) { if (Text.Length < MaxLength) Text += (char)('0' + (k - Keys.NumPad0)); }
            }
        }
        _prev = kb;
    }
    public void Draw(SpriteBatch sb, Graphics.AssetLibrary assets, bool active)
    {
        var fill = Focused ? new Color(30, 36, 48) : new Color(20, 24, 32);
        var border = Focused ? new Color(120, 200, 255) : new Color(80, 90, 110);
        Graphics.TextureFactory.DrawPanel(sb, assets.Pixel, Bounds, fill, border, 2);
        string show = string.IsNullOrEmpty(Text) ? Placeholder : Text;
        Color col = string.IsNullOrEmpty(Text) ? new Color(120, 128, 142) : Color.White;
        sb.DrawString(assets.UiFont, show, new Vector2(Bounds.X + 10, Bounds.Y + 8), col);
        if (Focused && (DateTime.Now.Millisecond / 500) % 2 == 0 && !string.IsNullOrEmpty(Text))
        {
            var w = assets.UiFont.MeasureString(Text).X;
            sb.DrawString(assets.UiFont, "_", new Vector2(Bounds.X + 10 + w, Bounds.Y + 8), Color.White);
        }
        _ = active;
    }
}
