using Microsoft.Xna.Framework;

namespace RobotBattle.Core;

/// <summary>
/// The networking half of <see cref="GameWorld"/>.
///
/// Split into its own file so the "pure game logic" stays readable:
///   * HOST   uses <see cref="BuildSnapshot"/>  - copies the world into a small object to send.
///   * CLIENT uses <see cref="ApplySnapshot"/>  - copies a received object into this world.
///   * CLIENT uses <see cref="UpdateClient"/>   - keeps everything smooth between snapshots.
/// </summary>
public partial class GameWorld
{
    /// <summary>Last position of every bullet we knew about. Used to notice that a bullet
    /// disappeared (which means it hit something) so we can play an impact effect.</summary>
    private readonly Dictionary<int, Vector2> _knownBullets = new(64);

    /// <summary>Copies of the arrays we send, reused so the host does not create garbage
    /// 30 times per second.</summary>
    private readonly PlayerSnapshot[] _playerScratch = { new PlayerSnapshot(), new PlayerSnapshot() };
    private readonly List<BulletSnapshot> _bulletScratch = new(GameConfig.MaxBullets);
    private readonly List<PowerUpSnapshot> _powerScratch = new(8);

    /// <summary>
    /// HOST: take a picture of the world that can be serialised to JSON and sent.
    /// </summary>
    public WorldSnapshot BuildSnapshot()
    {
        for (int i = 0; i < Players.Length; i++)
        {
            Player p = Players[i];
            PlayerSnapshot s = _playerScratch[i];
            s.Id = p.Id;
            s.X = p.Position.X;
            s.Y = p.Position.Y;
            s.AimX = p.AimDirection.X;
            s.AimY = p.AimDirection.Y;
            s.Hp = p.Health;
            s.Moving = p.IsMoving;
            s.Alive = p.IsAlive;
            s.Shield = p.ShieldCapacity;
            int buffs = 0;
            if (p.ShieldRemaining > 0f) buffs |= 1;
            if (p.RapidFireRemaining > 0f) buffs |= 2;
            if (p.SpeedBoostRemaining > 0f) buffs |= 4;
            if (p.DoubleDamageRemaining > 0f) buffs |= 8;
            if (p.GhostRemaining > 0f) buffs |= 16;
            if (p.MagnetRemaining > 0f) buffs |= 32;
            s.Buffs = buffs;
            if (p.DashTimeRemaining > 0f) s.Moving = true;
        }

        _bulletScratch.Clear();
        for (int i = 0; i < Bullets.Bullets.Count; i++)
        {
            Bullet b = Bullets.Bullets[i];
            if (!b.Active) continue;
            _bulletScratch.Add(new BulletSnapshot
            {
                Id = b.Id,
                Owner = b.OwnerId,
                X = b.Position.X,
                Y = b.Position.Y,
                Vx = b.Velocity.X,
                Vy = b.Velocity.Y
            });
        }

        _powerScratch.Clear();
        foreach (PowerUp p in _powerUps)
        {
            if (!p.Active) continue;
            _powerScratch.Add(new PowerUpSnapshot
            {
                Id = p.Id, Type = (int)p.Type, X = p.Position.X, Y = p.Position.Y, Age = p.Age
            });
        }

        return new WorldSnapshot
        {
            Tick = Tick,
            Phase = (int)Phase,
            Countdown = CountdownRemaining,
            Winner = WinnerId,
            MatchWinner = MatchWinnerId,
            Scores = new[] { Scores[0], Scores[1] },
            RoundElapsed = RoundElapsed,
            Players = new[] { _playerScratch[0], _playerScratch[1] },
            Bullets = _bulletScratch.ToArray(),
            PowerUps = _powerScratch.ToArray()
        };
    }

    /// <summary>
    /// CLIENT: copy a snapshot coming from the host into this world.
    /// The robots are not teleported instantly - we only remember the target and let
    /// <see cref="UpdateClient"/> glide them there, so the movement looks smooth.
    /// </summary>
    public void ApplySnapshot(WorldSnapshot snapshot)
    {
        Phase = (MatchPhase)snapshot.Phase;
        CountdownRemaining = snapshot.Countdown;
        RoundElapsed = snapshot.RoundElapsed;

        bool roundJustEnded = WinnerId == NoWinner && snapshot.Winner != NoWinner;
        WinnerId = snapshot.Winner;
        MatchWinnerId = snapshot.MatchWinner;
        if (snapshot.Scores is { Length: >= 2 })
        {
            Scores[0] = snapshot.Scores[0];
            Scores[1] = snapshot.Scores[1];
        }

        // ---- Robots -----------------------------------------------------
        foreach (PlayerSnapshot ps in snapshot.Players)
        {
            if (ps.Id < 0 || ps.Id >= Players.Length) continue;
            Player p = Players[ps.Id];
            bool wasAlive = p.IsAlive;

            p.SetNetworkTarget(new Vector2(ps.X, ps.Y));
            if (ps.AimX != 0f || ps.AimY != 0f)
                p.AimDirection = Vector2.Normalize(new Vector2(ps.AimX, ps.AimY));
            p.SetHealth(ps.Hp);
            p.ShootCooldownRemaining = 0f;
            p.ShieldCapacity = ps.Shield;
            p.ShieldRemaining = (ps.Buffs & 1) != 0 ? MathF.Max(p.ShieldRemaining, 0.5f) : 0f;
            p.RapidFireRemaining = (ps.Buffs & 2) != 0 ? MathF.Max(p.RapidFireRemaining, 0.5f) : 0f;
            p.SpeedBoostRemaining = (ps.Buffs & 4) != 0 ? MathF.Max(p.SpeedBoostRemaining, 0.5f) : 0f;
            p.DoubleDamageRemaining = (ps.Buffs & 8) != 0 ? MathF.Max(p.DoubleDamageRemaining, 0.5f) : 0f;
            p.GhostRemaining = (ps.Buffs & 16) != 0 ? MathF.Max(p.GhostRemaining, 0.5f) : 0f;
            p.MagnetRemaining = (ps.Buffs & 32) != 0 ? MathF.Max(p.MagnetRemaining, 0.5f) : 0f;
            if (ps.Moving) p.ShootAnimationRemaining = MathF.Max(0f, p.ShootAnimationRemaining);

            // Effects driven by the data we received.
            if (wasAlive && !p.IsAlive)
                Events.Add(new GameEvent(GameEventType.PlayerDestroyed, p.Position, p.Id));
        }

        // ---- Power-ups (mirror host crates) --------------------------------
        var seen = new HashSet<int>();
        if (snapshot.PowerUps != null)
        {
            foreach (PowerUpSnapshot ps in snapshot.PowerUps)
            {
                seen.Add(ps.Id);
                PowerUp? existing = null;
                foreach (PowerUp q in _powerUps)
                    if (q.Id == ps.Id) { existing = q; break; }
                if (existing == null)
                {
                    _powerUps.Add(new PowerUp
                    {
                        Id = ps.Id,
                        Type = (PowerUpType)ps.Type,
                        Position = new Vector2(ps.X, ps.Y),
                        Age = ps.Age
                    });
                }
                else
                {
                    existing.Position = new Vector2(ps.X, ps.Y);
                    existing.Age = ps.Age;
                    existing.Active = true;
                }
            }
        }
        for (int i = _powerUps.Count - 1; i >= 0; i--)
            if (!seen.Contains(_powerUps[i].Id))
                _powerUps.RemoveAt(i);

        // ---- Bullets ----------------------------------------------------
        // 1) Remember where every bullet we already had was.
        _knownBullets.Clear();
        for (int i = 0; i < Bullets.Bullets.Count; i++)
        {
            Bullet b = Bullets.Bullets[i];
            if (b.Active) _knownBullets[b.Id] = b.Position;
        }

        // 2) Mark everything inactive; the incoming list will switch back on what still exists.
        Bullets.Clear();

        HashSet<int> incoming = new(snapshot.Bullets.Length);
        foreach (BulletSnapshot bs in snapshot.Bullets)
        {
            incoming.Add(bs.Id);

            Vector2 position = new(bs.X, bs.Y);
            Vector2 velocity = new(bs.Vx, bs.Vy);

            // Keep the bullet we already had (it just glides on), otherwise create it.
            Bullet? bullet = Bullets.Spawn(bs.Id, bs.Owner, position, velocity);
            if (bullet == null) continue;

            bullet.Position = position;
            bullet.Velocity = velocity;
        }

        // 3) Bullets that vanished hit something (or flew out of the arena) -> impact effect.
        foreach (KeyValuePair<int, Vector2> known in _knownBullets)
        {
            if (incoming.Contains(known.Key)) continue;
            Events.Add(new GameEvent(GameEventType.BulletImpact, known.Value, -1));
        }

        if (roundJustEnded)
            Events.Add(new GameEvent(GameEventType.RoundFinished, Arena.Center.ToVector2(), WinnerId));
    }

    /// <summary>
    /// CLIENT: run once per frame between snapshots.
    ///
    /// Lag handling in three simple rules:
    ///  1. The remote robot glides towards the last position the host sent (smooth, no stutter).
    ///  2. YOUR robot reacts to your keyboard immediately (prediction) and is then gently
    ///     pulled towards the host's version - so it feels instant but stays authoritative.
    ///  3. Bullets keep flying with their last known velocity; the next snapshot corrects them.
    /// </summary>
    /// <param name="deltaSeconds">Seconds since the previous frame.</param>
    /// <param name="localInput">Your own keyboard state (prediction input).</param>
    /// <param name="localPlayerId">Which robot is yours on this PC.</param>
    public void UpdateClient(float deltaSeconds, in InputState localInput, int localPlayerId)
    {
        Events.Clear();
        Tick++;

        for (int i = 0; i < Players.Length; i++)
        {
            Player p = Players[i];
            bool isLocal = p.Id == localPlayerId;

            // 1) Move your robot with your own keyboard immediately.
            if (isLocal && Phase == MatchPhase.Playing && p.IsAlive)
                p.Update(deltaSeconds, localInput, Arena);
            else
                p.Update(deltaSeconds, InputState.None, Arena);

            if (!p.HasNetworkTarget) continue;

            float distance = Vector2.Distance(p.Position, p.NetworkTargetPosition);

            // 2) A big difference means "respawn / teleport" -> jump there instantly.
            if (distance > 120f)
            {
                p.Position = p.NetworkTargetPosition;
                continue;
            }

            // 3) Otherwise glide. Our own robot is corrected softly, the enemy smoothly.
            float strength = isLocal ? 3.5f : 14f;
            float amount = MathHelper.Clamp(deltaSeconds * strength, 0f, 1f);
            p.Position = Vector2.Lerp(p.Position, p.NetworkTargetPosition, amount);
            p.ClampToArena(Arena);
        }

        // Bullets keep moving so they do not freeze between two snapshots.
        if (Phase is MatchPhase.Playing or MatchPhase.Countdown)
        {
            for (int i = 0; i < Bullets.Bullets.Count; i++)
            {
                Bullet b = Bullets.Bullets[i];
                if (b.Active) b.Position += b.Velocity * deltaSeconds;
            }
        }
    }
}
