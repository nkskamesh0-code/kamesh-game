using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using RobotBattle.Core;
using RobotBattle.Network;
namespace RobotBattle;
public partial class Game1
{
    private static readonly string[] Taunts = new[]
    {
        "EAT BOLTS!", "TOO SLOW!", "RUST BUCKET!", "BOOM!", "CATCH ME!", "OVERCLOCKED!"
    };
    private static readonly string[] BotTaunts = new[]
    {
        "BEEP BOOP. YOU LOSE.", "CALCULATED.", "HUMAN ERROR.", "TARGET LOCKED."
    };
    private readonly Random _tauntRnd = new();

    private string PickTaunt(bool bot) =>
        (bot ? BotTaunts : Taunts)[_tauntRnd.Next((bot ? BotTaunts : Taunts).Length)];

    private void SetTaunt(int playerId, string text)
    {
        var p = _world.Players[playerId];
        p.TauntText = text;
        p.TauntRemaining = 2f;
    }

    private void HandleTaunt(KeyboardState kb, int localId)
    {
        if (!Pressed(kb, Keys.T)) return;
        string text = PickTaunt(false);
        SetTaunt(localId, text);
        if (_lan != null && _mode is GameMode.LanHost or GameMode.LanClient)
        {
            var m = NetworkMessage.Of(MessageType.Taunt); m.PlayerId = localId; m.Text = text;
            _lan.Send(m);
        }
    }

    private void HandleTaunt2(KeyboardState kb, int localId)
    {
        if (!Pressed(kb, Keys.Y)) return;
        SetTaunt(localId, PickTaunt(false));
    }

    private void PushFeed(string text, Color col)
    {
        _feed.Add((text, 3f, col));
        if (_feed.Count > 8) _feed.RemoveAt(0);
    }

    private void ObserveEvents(float dt)
    {
        for (int i = _feed.Count - 1; i >= 0; i--)
        {
            var (t, life, c) = _feed[i];
            life -= dt;
            if (life <= 0) _feed.RemoveAt(i);
            else _feed[i] = (t, life, c);
        }
        if (_centerNoteLife > 0f) _centerNoteLife -= dt;
        _fx.Watch(_world.Events);
        foreach (var e in _world.Events)
        {
            if (e.Type == GameEventType.RoundFinished && e.PlayerId >= 0)
            {
                string name = _world.Players[e.PlayerId].Name;
                int streak = _world.Stats.CurrentStreak[e.PlayerId];
                PushFeed($"{name} destroyed {_world.Players[e.PlayerId == 0 ? 1 : 0].Name}", Color.White);
                if (streak == 2) { _centerNote = "DOUBLE KILL!"; _centerNoteLife = 1.6f; }
                else if (streak == 3) { _centerNote = "TRIPLE KILL!"; _centerNoteLife = 1.6f; }
                else if (streak >= 4) { _centerNote = $"RAMPAGE x{streak}!"; _centerNoteLife = 1.8f; }
            }
            else if (e.Type == GameEventType.SuddenDeath)
            {
                _centerNote = "SUDDEN DEATH!"; _centerNoteLife = 2f;
                PushFeed("SUDDEN DEATH started", new Color(255, 90, 90));
            }
            else if (e.Type == GameEventType.PowerUpCollected)
            {
                PushFeed($"{_world.Players[e.PlayerId].Name} grabbed {PowerUp.DisplayName((PowerUpType)e.Amount)}",
                    PowerUp.ColorOf((PowerUpType)e.Amount));
            }
        }
        _fx.Update(dt);
    }
}
