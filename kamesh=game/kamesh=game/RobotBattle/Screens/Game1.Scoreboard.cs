using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using RobotBattle.Core;
using RobotBattle.UI;
namespace RobotBattle;
public partial class Game1
{
    private int _scoreTab; // 0 leaders, 1 history

    private bool HandleScoreboard(KeyboardState kb, MouseState mouse)
    {
        if (Pressed(kb, Keys.Left) || Pressed(kb, Keys.Right)) _scoreTab = 1 - _scoreTab;
        if (Pressed(kb, Keys.Tab)) _scoreTab = 1 - _scoreTab;
        if (Clicked(mouse, new Rectangle(390, 236, 220, 40))) _scoreTab = 0;
        if (Clicked(mouse, new Rectangle(630, 236, 220, 40))) _scoreTab = 1;
        if (Clicked(mouse, new Rectangle(540, 620, 200, 48))) { _screen = AppScreen.MainMenu; return true; }
        if (Clicked(mouse, new Rectangle(770, 620, 200, 48)))
        {
            ScoreStore.ClearAll();
            return true;
        }
        if (Pressed(kb, Keys.Enter)) { _screen = AppScreen.MainMenu; return true; }
        if (Pressed(kb, Keys.C)) { ScoreStore.ClearAll(); return true; }
        return false;
    }

    private void DrawScores()
    {
        float cx = GameConfig.WindowWidth / 2f;
        UiText.DrawCenteredShadowed(_spriteBatch, _assets.UiFont, "SCORE BOARD", new Vector2(cx, 208), Color.Gold);
        var tabL = new Rectangle(390, 236, 220, 40);
        var tabH = new Rectangle(630, 236, 220, 40);
        DrawButton(tabL, "LEADERS", _scoreTab == 0 ? "<" : "", _scoreTab == 0);
        DrawButton(tabH, "HISTORY", _scoreTab == 1 ? "<" : "", _scoreTab == 1);
        if (_scoreTab == 0) DrawLeaders();
        else DrawHistory();
        DrawButton(new Rectangle(540, 620, 200, 48), "BACK", "ENTER", true);
        DrawButton(new Rectangle(770, 620, 200, 48), "CLEAR", "C wipes", false);
    }

    private void DrawLeaders()
    {
        float cx = GameConfig.WindowWidth / 2f;
        var list = ScoreStore.Load();
        if (list.Count == 0)
        {
            UiText.DrawCentered(_spriteBatch, _assets.UiFont, "No matches yet. Go win one!",
                new Vector2(cx, 360), new Color(190, 196, 210));
            return;
        }
        UiText.DrawCentered(_spriteBatch, _assets.SmallFont, "NAME        W-L      ROUNDS   KILLS   STREAK   MODE",
            new Vector2(cx, 292), new Color(150, 170, 200));
        int y = 318;
        foreach (var e in list.Take(10).Select((v, i) => (v, i)))
        {
            string wl = $"{e.v.Wins}-{e.v.Losses}";
            string row = $"{e.i + 1}. {e.v.Name,-10} {wl,-8} {e.v.RoundsWon,-7} {e.v.Kills,-6} x{e.v.BestStreak,-5} [{e.v.Mode}]";
            UiText.DrawCentered(_spriteBatch, _assets.UiFont, row,
                new Vector2(cx, y), e.i == 0 ? Color.Gold : (e.i == 1 ? new Color(200, 210, 226) : Color.White));
            y += 29;
        }
    }

    private void DrawHistory()
    {
        float cx = GameConfig.WindowWidth / 2f;
        var hist = ScoreStore.LoadHistory();
        if (hist.Count == 0)
        {
            UiText.DrawCentered(_spriteBatch, _assets.UiFont, "No history yet.",
                new Vector2(cx, 360), new Color(190, 196, 210));
            return;
        }
        int y = 300;
        foreach (var m in hist.Take(10))
        {
            string row = $"{m.When:MM-dd HH:mm}  {m.Winner} {m.WinnerScore}-{m.LoserScore} {m.Loser}  [{m.Mode}]";
            UiText.DrawCentered(_spriteBatch, _assets.SmallFont, row,
                new Vector2(cx, y), new Color(210, 218, 232));
            y += 28;
        }
    }
}
