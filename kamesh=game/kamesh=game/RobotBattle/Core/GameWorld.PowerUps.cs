using Microsoft.Xna.Framework;

namespace RobotBattle.Core;

/// <summary>
/// Power-up half of GameWorld. Host/local sim owns spawning + pickup;
/// LAN clients just mirror snapshots. Old saves/snapshots stay valid
/// because power-up fields are optional/additive.
/// </summary>
public partial class GameWorld
{
    private readonly List<PowerUp> _powerUps = new(8);
    private readonly Random _powerRandom = new();
    private int _nextPowerUpId = 1;
    private float _powerUpTimer;

    /// <summary>Pickups currently sitting in the arena.</summary>
    public IReadOnlyList<PowerUp> PowerUps => _powerUps;

    /// <summary>How the current match is played (menu sets this before StartNewRound).</summary>
    public GameMode Mode { get; set; } = GameMode.LocalVersus;

    /// <summary>AI / pacing difficulty.</summary>
    public Difficulty Difficulty { get; set; } = Difficulty.Normal;

    /// <summary>True while a VsAI match is running (convenience for UI).</summary>
    public bool IsVsAI => Mode == GameMode.VsAI;

    private float PowerUpIntervalSeconds => Mode == GameMode.VsAI
        ? DifficultyPresets.PowerUpInterval(Difficulty)
        : 9f;

    private void ResetPowerUps()
    {
        _powerUps.Clear();
        _powerUpTimer = 3.5f; // first pickup arrives quickly so players notice the feature
    }

    private void UpdateMagnet(float deltaSeconds)
    {
        foreach (Player player in Players)
        {
            if (!player.IsAlive || player.MagnetRemaining <= 0f) continue;
            foreach (PowerUp p in _powerUps)
            {
                if (!p.Active) continue;
                Vector2 to = player.Position - p.Position;
                float d = to.Length();
                if (d < 1f || d > 360f) continue;
                to.Normalize();
                p.Position += to * 320f * deltaSeconds;
            }
        }
    }

    private void UpdatePowerUps(float deltaSeconds)
    {
        for (int i = _powerUps.Count - 1; i >= 0; i--)
        {
            PowerUp p = _powerUps[i];
            p.Age += deltaSeconds;
            if (p.Age >= p.LifeTime || !p.Active)
                _powerUps.RemoveAt(i);
        }

        if (Phase != MatchPhase.Playing) return;

        _powerUpTimer -= deltaSeconds;
        if (_powerUpTimer <= 0f)
        {
            _powerUpTimer = PowerUpIntervalSeconds + (float)_powerRandom.NextDouble() * 3f;
            SpawnPowerUp();
        }

        // Pickup check: robot overlapping a crate collects it.
        foreach (Player player in Players)
        {
            if (!player.IsAlive) continue;
            for (int i = _powerUps.Count - 1; i >= 0; i--)
            {
                PowerUp p = _powerUps[i];
                if (!p.Active) continue;
                if (!player.CollisionBox.Intersects(p.Bounds)) continue;
                p.Active = false;
                _powerUps.RemoveAt(i);
                ApplyPowerUp(player, p.Type);
            }
        }
    }

    private void SpawnPowerUp()
    {
        if (_powerUps.Count >= 3) return; // keep arena readable, max 3 at once
        Array values = Enum.GetValues<PowerUpType>();
        var type = (PowerUpType)values.GetValue(_powerRandom.Next(values.Length))!;

        // Random point with margin from walls and away from both robots.
        for (int attempt = 0; attempt < 12; attempt++)
        {
            float x = Arena.Left + 60 + (float)_powerRandom.NextDouble() * (Arena.Width - 120);
            float y = Arena.Top + 60 + (float)_powerRandom.NextDouble() * (Arena.Height - 120);
            var pos = new Vector2(x, y);
            bool tooClose = false;
            foreach (Player pl in Players)
                if (Vector2.Distance(pl.Position, pos) < 110f) { tooClose = true; break; }
            if (tooClose) continue;
            _powerUps.Add(new PowerUp { Id = _nextPowerUpId++, Type = type, Position = pos });
            Events.Add(new GameEvent(GameEventType.PowerUpSpawned, pos, -1, (int)type));
            return;
        }
    }

    private void ApplyPowerUp(Player player, PowerUpType type)
    {
        switch (type)
        {
            case PowerUpType.Health:
                player.Heal(35);
                break;
            case PowerUpType.Shield:
                player.ShieldRemaining = 12f;
                player.ShieldCapacity = 40;
                break;
            case PowerUpType.RapidFire:
                player.RapidFireRemaining = 8f;
                break;
            case PowerUpType.Speed:
                player.SpeedBoostRemaining = 8f;
                break;
            case PowerUpType.DoubleDamage:
                player.DoubleDamageRemaining = 8f;
                break;
            case PowerUpType.Ghost:
                player.GhostRemaining = 5f;
                break;
            case PowerUpType.Magnet:
                player.MagnetRemaining = 8f;
                break;
        }
        Stats.Pickups[player.Id]++;
        Events.Add(new GameEvent(GameEventType.PowerUpCollected, player.Position, player.Id, (int)type));
    }

    /// <summary>Damage after shield + double-damage modifiers. Returns HP actually removed.</summary>
    public int DealDamage(Player victim, Player? attacker, int baseDamage)
    {
        int damage = baseDamage;
        if (attacker != null && attacker.DoubleDamageRemaining > 0f)
            damage *= 2;
        if (victim.ShieldRemaining > 0f && victim.ShieldCapacity > 0)
        {
            int absorbed = Math.Min(victim.ShieldCapacity, damage);
            victim.ShieldCapacity -= absorbed;
            damage -= absorbed;
            if (victim.ShieldCapacity <= 0) victim.ShieldRemaining = 0f;
        }
        if (damage > 0) victim.TakeDamage(damage);
        return damage;
    }
}
