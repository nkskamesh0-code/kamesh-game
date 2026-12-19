using Microsoft.Xna.Framework;
using RobotBattle.Core;
namespace RobotBattle.Core;
/// <summary>Juice: particles + floating texts + screen shake, driven by GameEvents.</summary>
public class EffectsSystem
{
    private struct P { public Vector2 Pos; public Vector2 Vel; public float Life; public float Max; public Color Col; public float Size; }
    private struct FloatText { public Vector2 Pos; public string Text; public float Life; public Color Col; }
    private readonly List<P> _parts = new(256);
    private readonly List<FloatText> _texts = new(16);
    private readonly Random _rnd = new();
    public float Shake { get; private set; }
    public void Clear() { _parts.Clear(); _texts.Clear(); Shake = 0f; }
    public void Watch(IEnumerable<GameEvent> events)
    {
        foreach (var e in events)
        {
            switch (e.Type)
            {
                case GameEventType.Shoot: Burst(e.Position, 6, new Color(255, 220, 120), 160f, 0.3f, 3f); break;
                case GameEventType.BulletImpact: Burst(e.Position, 14, new Color(255, 140, 60), 260f, 0.5f, 4f); Shake = MathF.Max(Shake, 4f); break;
                case GameEventType.PlayerDestroyed: Burst(e.Position, 60, new Color(255, 90, 60), 380f, 1f, 6f); Burst(e.Position, 30, new Color(255, 230, 150), 220f, 0.8f, 4f); Shake = 12f; AddText(e.Position, "DESTROYED", new Color(255, 120, 100)); break;
                case GameEventType.RoundFinished: AddText(e.Position, e.PlayerId >= 0 ? $"P{e.PlayerId + 1} SCORES" : "DRAW", Color.White); break;
                case GameEventType.PowerUpSpawned: Burst(e.Position, 16, Color.White, 120f, 0.6f, 3f); break;
                case GameEventType.PowerUpCollected: AddText(e.Position, PowerUp.DisplayName((PowerUpType)e.Amount), PowerUp.ColorOf((PowerUpType)e.Amount)); Burst(e.Position, 20, PowerUp.ColorOf((PowerUpType)e.Amount), 200f, 0.6f, 4f); break;
                case GameEventType.SuddenDeath: Burst(e.Position, 40, new Color(255, 60, 60), 300f, 0.9f, 5f); AddText(e.Position, "SUDDEN DEATH", new Color(255, 90, 90)); Shake = 8f; break;
                case GameEventType.Dashed: Burst(e.Position, 10, new Color(120, 255, 200), 220f, 0.4f, 3f); break;
                case GameEventType.Taunt: AddText(e.Position, "!", Color.White); break;
            }
        }
    }
    public void Update(float dt)
    {
        Shake = MathF.Max(0f, Shake - dt * 30f);
        for (int i = _parts.Count - 1; i >= 0; i--)
        { var p = _parts[i]; p.Life -= dt; p.Pos += p.Vel * dt; p.Vel *= 1f - 2.5f * dt; if (p.Life <= 0) _parts.RemoveAt(i); else _parts[i] = p; }
        for (int i = _texts.Count - 1; i >= 0; i--)
        { var t = _texts[i]; t.Life -= dt; t.Pos.Y -= 40f * dt; if (t.Life <= 0) _texts.RemoveAt(i); else _texts[i] = t; }
    }
    private void Burst(Vector2 at, int n, Color c, float speed, float life, float size)
    {
        for (int i = 0; i < n; i++)
        {
            if (_parts.Count >= 256) return;
            float a = (float)_rnd.NextDouble() * MathF.Tau;
            float s = speed * (0.3f + (float)_rnd.NextDouble() * 0.7f);
            _parts.Add(new P { Pos = at, Vel = new Vector2(MathF.Cos(a), MathF.Sin(a)) * s, Life = life * (0.6f + (float)_rnd.NextDouble() * 0.4f), Max = life, Col = c, Size = size });
        }
    }
    private void AddText(Vector2 at, string text, Color c)
    { if (_texts.Count < 16) _texts.Add(new FloatText { Pos = at + new Vector2(0, -30), Text = text, Life = 1.2f, Col = c }); }
    public Vector2 ShakeOffset()
    {
        if (Shake <= 0.1f) return Vector2.Zero;
        float s = Shake;
        return new Vector2((float)(_rnd.NextDouble() * 2 - 1) * s, (float)(_rnd.NextDouble() * 2 - 1) * s);
    }
    public IEnumerable<(Vector2 pos, float life, float max, Color col, float size)> Particles()
    { foreach (var p in _parts) yield return (p.Pos, p.Life, p.Max, p.Col, p.Size); }
    public IEnumerable<(Vector2 pos, string text, float life, Color col)> Texts()
    { foreach (var t in _texts) yield return (t.Pos, t.Text, t.Life, t.Col); }
}
