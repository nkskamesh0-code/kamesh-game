using Microsoft.Xna.Framework;

namespace RobotBattle.Core;

/// <summary>
/// GameWorld owns everything that happens on the battlefield:
/// the arena, the two robots, all bullets, the score, the match phase and the winner.
///
/// It contains NO drawing and NO keyboard code, which gives us two big wins:
///   1. The same world runs the local 2-player game and the network host.
///   2. A unit test (see RobotBattle.SelfTest) can simulate a whole match without a window.
/// </summary>
public partial class GameWorld
{
    /// <summary>Value of <see cref="WinnerId"/> while nobody has won yet.</summary>
    public const int NoWinner = -1;

    /// <summary>Value of <see cref="WinnerId"/> when both robots died in the same tick.</summary>
    public const int Draw = -2;

    // ---- Stuff the world owns -------------------------------------------
    /// <summary>The playable rectangle (inside the walls).</summary>
    public Rectangle Arena { get; }

    /// <summary>The two robots. Index 0 = host/blue, index 1 = client/red.</summary>
    public Player[] Players { get; }

    /// <summary>All bullets in the air.</summary>
    public BulletPool Bullets { get; } = new();

    /// <summary>Rounds won by each player during this match.</summary>
    public int[] Scores { get; } = new int[2];

    /// <summary>Notes about what happened this frame (used by sound + effects).</summary>
    public List<GameEvent> Events { get; } = new(32);

    /// <summary>Live stats for this match (kills, shots, streaks, pickups).</summary>
    public MatchStats Stats { get; } = new();

    /// <summary>Rounds played this match (for history + sudden death).</summary>
    public int RoundsPlayed { get; private set; }

    /// <summary>Sudden death: robots drain HP when a round drags too long.</summary>
    public bool SuddenDeath { get; private set; }

    /// <summary>Seconds before sudden death kicks in (college demo friendly).</summary>
    public float SuddenDeathAfterSeconds = 45f;

    // ---- Match state -----------------------------------------------------
    /// <summary>Countdown / Playing / Paused / Finished.</summary>
    public MatchPhase Phase { get; private set; } = MatchPhase.Countdown;

    /// <summary>Seconds left of the 3-2-1 countdown.</summary>
    public float CountdownRemaining { get; private set; } = GameConfig.CountdownSeconds;

    /// <summary>Seconds the current round has been running.</summary>
    public float RoundElapsed { get; private set; }

    /// <summary>Winner of the current round: 0, 1, <see cref="NoWinner"/> or <see cref="Draw"/>.</summary>
    public int WinnerId { get; private set; } = NoWinner;

    /// <summary>Winner of the whole match (0/1), or <see cref="NoWinner"/> while undecided.</summary>
    public int MatchWinnerId { get; private set; } = NoWinner;

    /// <summary>True once somebody reached <see cref="GameConfig.ScoreToWinMatch"/> round wins.</summary>
    public bool IsMatchOver => MatchWinnerId != NoWinner;

    /// <summary>How many simulation steps have run (the host sends this in snapshots).</summary>
    public int Tick { get; private set; }

    /// <summary>Id given to the next bullet we spawn (never repeats).</summary>
    private int _nextBulletId = 1;

    /// <summary>Create a world with the default arena and default player names.</summary>
    public GameWorld()
        : this(GameConfig.ArenaBounds, "PLAYER 1", "PLAYER 2")
    {
    }

    /// <summary>Create a world with a custom arena size and player names (used by the network game).</summary>
    public GameWorld(Rectangle arena, string player1Name, string player2Name)
    {
        Arena = arena;
        Players = new[]
        {
            new Player(0, player1Name, GameConfig.Player1Spawn),
            new Player(1, player2Name, GameConfig.Player2Spawn)
        };
    }

    /// <summary>Get a player by id (0 or 1). Throws if you pass something else -
    /// that is a programming mistake we want to see immediately.</summary>
    public Player GetPlayer(int id) => Players[id];

    /// <summary>Whose turn is the round not over yet? -1 when both are alive.</summary>
    public int LoserId => Players[0].IsAlive ? (Players[1].IsAlive ? -1 : 1) : 0;

    // =====================================================================
    //  Round / match flow
    // =====================================================================

    /// <summary>Begin a fresh round: robots back to their spawns, bullets removed,
    /// 3-2-1 countdown started, score kept.</summary>
    public void StartNewRound(bool useCountdown = true)
    {
        Players[0].Reset(GameConfig.Player1Spawn);
        Players[1].Reset(GameConfig.Player2Spawn);
        Bullets.Clear();
        Events.Clear();
        ResetPowerUps();

        WinnerId = NoWinner;
        RoundElapsed = 0f;
        CountdownRemaining = useCountdown ? GameConfig.CountdownSeconds : 0f;
        Phase = useCountdown ? MatchPhase.Countdown : MatchPhase.Playing;
    }

    /// <summary>Begin a fresh MATCH: score back to 0-0 and a new round.</summary>
    public void RestartMatch()
    {
        Scores[0] = 0;
        Scores[1] = 0;
        MatchWinnerId = NoWinner;
        RoundsPlayed = 0;
        SuddenDeath = false;
        Stats.Reset();
        StartNewRound();
    }

    /// <summary>Freeze the game (pause menu).</summary>
    public void Pause()
    {
        if (Phase == MatchPhase.Playing) Phase = MatchPhase.Paused;
    }

    /// <summary>Continue after a pause (the countdown is NOT repeated).</summary>
    public void Resume()
    {
        if (Phase == MatchPhase.Paused) Phase = MatchPhase.Playing;
    }

    /// <summary>Toggle pause on/off. Returns the new "is paused" value.</summary>
    public bool TogglePause()
    {
        if (Phase == MatchPhase.Paused) { Resume(); return false; }
        if (Phase == MatchPhase.Playing) { Pause(); return true; }
        return Phase == MatchPhase.Paused;
    }
    // =====================================================================
    //  Simulation (used by the local game AND by the host)
    // =====================================================================

    /// <summary>
    /// Advance the world by <paramref name="deltaSeconds"/>.
    /// </summary>
    /// <param name="input1">Buttons of player 1 (keyboard locally, network on the host).</param>
    /// <param name="input2">Buttons of player 2 (keyboard locally, network on the host).</param>
    public void Update(float deltaSeconds, in InputState input1, in InputState input2)
    {
        Events.Clear();
        Tick++;

        switch (Phase)
        {
            case MatchPhase.Countdown:
                // Robots are frozen, but their animation timers still tick.
                UpdatePlayerTimersOnly(deltaSeconds);
                CountdownRemaining -= deltaSeconds;
                if (CountdownRemaining <= 0f)
                {
                    CountdownRemaining = 0f;
                    Phase = MatchPhase.Playing;
                }
                break;

            case MatchPhase.Playing:
                RoundElapsed += deltaSeconds;

                // Sudden death: long round => both robots drain 4 HP/sec.
                if (!SuddenDeath && RoundElapsed >= SuddenDeathAfterSeconds)
                {
                    SuddenDeath = true;
                    Events.Add(new GameEvent(GameEventType.SuddenDeath, Arena.Center.ToVector2(), -1));
                }
                if (SuddenDeath)
                {
                    foreach (Player pl in Players)
                        if (pl.IsAlive && pl.GhostRemaining <= 0f)
                            pl.SuddenDeathDrain += 4f * deltaSeconds;
                    // Apply whole HP once a full point accumulated.
                    foreach (Player pl in Players)
                    {
                        int whole = (int)pl.SuddenDeathDrain;
                        if (whole > 0) { pl.SuddenDeathDrain -= whole; pl.TakeDamage(whole); }
                    }
                    CheckRoundEnd();
                    if (Phase != MatchPhase.Playing) break;
                }

                // Magnet: crates drift toward magnet holder.
                UpdateMagnet(deltaSeconds);

                // 1) Let both robots move (and clamp them inside the arena).
                Players[0].Update(deltaSeconds, input1, Arena);
                Players[1].Update(deltaSeconds, input2, Arena);

                // 1b) Power-up spawns + pickups (additive, safe when list empty).
                UpdatePowerUps(deltaSeconds);

                // 2) Shooting - each robot has its own cooldown.
                if (input1.Shoot && TryShoot(0)) Stats.ShotsFired[0]++;
                if (input2.Shoot && TryShoot(1)) Stats.ShotsFired[1]++;

                // 3) Fly the bullets.
                Bullets.Update(deltaSeconds);

                // 4) Did anything hit a robot?
                ResolveHits();

                // 5) Did somebody run out of HP?
                CheckRoundEnd();
                break;

            case MatchPhase.Paused:
            case MatchPhase.Finished:
                // Nothing moves; hit-flash timers may still fade out.
                UpdatePlayerTimersOnly(deltaSeconds);
                break;
        }
    }

    /// <summary>Only count the animation timers down (used while the game is frozen).</summary>
    private void UpdatePlayerTimersOnly(float deltaSeconds)
    {
        for (int i = 0; i < Players.Length; i++)
            Players[i].Update(deltaSeconds, InputState.None, Arena);
    }

    /// <summary>
    /// Fire one bullet for the given player if their cooldown allows it.
    /// </summary>
    /// <returns>True when a bullet was actually created.</returns>
    public bool TryShoot(int playerId)
    {
        if (Phase != MatchPhase.Playing) return false;

        Player shooter = Players[playerId];
        if (!shooter.IsAlive) return false;
        if (shooter.ShootCooldownRemaining > 0f) return false;

        Vector2 direction = shooter.AimDirection;
        if (direction == Vector2.Zero) direction = Vector2.UnitX;

        Bullet? bullet = Bullets.Spawn(_nextBulletId, playerId, shooter.MuzzlePosition, direction);
        if (bullet == null) return false; // pool is full - ignore this shot

        _nextBulletId++;
        shooter.ShootCooldownRemaining = shooter.EffectiveCooldown;
        shooter.ShootAnimationRemaining = 0.12f;
        Events.Add(new GameEvent(GameEventType.Shoot, bullet.Position, playerId));
        return true;
    }

    /// <summary>Step 4 of the simulation: bullet vs robot collision detection.</summary>
    private void ResolveHits()
    {
        for (int b = 0; b < Bullets.Bullets.Count; b++)
        {
            Bullet bullet = Bullets.Bullets[b];
            if (!bullet.Active) continue;

            for (int p = 0; p < Players.Length; p++)
            {
                Player player = Players[p];

                // A bullet never hurts the robot that fired it.
                if (player.Id == bullet.OwnerId) continue;
                if (!player.IsAlive) continue;
                if (!bullet.Bounds.Intersects(player.CollisionBox)) continue;

                // --- HIT --------------------------------------------------
                Vector2 impactPoint = bullet.Position;
                if (player.GhostRemaining > 0f)
                    continue; // ghost: bullets pass straight through
                Player attacker = Players[bullet.OwnerId];
                int dealt = DealDamage(player, attacker, GameConfig.BulletDamage);
                Stats.ShotsHit[bullet.OwnerId]++;
                bullet.Deactivate();

                Events.Add(new GameEvent(GameEventType.BulletImpact, impactPoint,
                    player.Id, dealt));
                break; // this bullet is gone, continue with the next one
            }
        }
    }

    /// <summary>Step 5: if a robot reached 0 HP, finish the round and add the score.</summary>
    private void CheckRoundEnd()
    {
        bool p0Alive = Players[0].IsAlive;
        bool p1Alive = Players[1].IsAlive;
        if (p0Alive && p1Alive) return;

        // Remember who died so we can report it.
        int destroyedId = p0Alive ? 1 : 0;

        if (!p0Alive && !p1Alive) WinnerId = Draw;   // both destroyed in the same tick
        else WinnerId = p0Alive ? 0 : 1;

        if (WinnerId >= 0)
        {
            Scores[WinnerId]++;
            RoundsPlayed++;
            int loser = WinnerId == 0 ? 1 : 0;
            Stats.Kills[WinnerId]++;
            Stats.Deaths[loser]++;
            Stats.CurrentStreak[WinnerId]++;
            Stats.CurrentStreak[loser] = 0;
            Stats.BestStreak[WinnerId] = Math.Max(Stats.BestStreak[WinnerId], Stats.CurrentStreak[WinnerId]);
            if (Scores[WinnerId] >= GameConfig.ScoreToWinMatch)
                MatchWinnerId = WinnerId; // the whole match is decided
        }
        else
        {
            RoundsPlayed++;
            Stats.CurrentStreak[0] = 0;
            Stats.CurrentStreak[1] = 0;
        }

        Events.Add(new GameEvent(GameEventType.PlayerDestroyed,
            Players[destroyedId].Position, destroyedId));

        // Stop the bullets so nothing keeps flying during the winner screen.
        Bullets.Clear();
        Phase = MatchPhase.Finished;
    }
}

