using Microsoft.Xna.Framework;

namespace RobotBattle.Core;

/// <summary>
/// Player is one battle robot.
/// It only knows logic (where it is, how much HP, how to move) - it knows
/// NOTHING about drawing. That separation is what phase 9 asks for: we can
/// swap the rectangle for a sprite without touching this file.
/// </summary>
public class Player
{
    /// <summary>0 = Player 1 (host, blue), 1 = Player 2 (client, red).</summary>
    public int Id { get; }

    /// <summary>Centre of the robot in pixels. Position is always the centre so
    /// rotating the robot sprite around its middle looks correct.</summary>
    public Vector2 Position;

    /// <summary>Unit vector the robot's cannon points at (starts facing the enemy).</summary>
    public Vector2 AimDirection = Vector2.UnitX;

    /// <summary>Current health (0..GameConfig.MaxHealth).</summary>
    public int Health { get; private set; }

    /// <summary>True while this robot can still fight.</summary>
    public bool IsAlive => Health > 0;

    /// <summary>Seconds left before this robot may shoot again (shoot cooldown).</summary>
    public float ShootCooldownRemaining;

    /// <summary>Seconds left of the white "I just got hit" flash (visual only).</summary>
    public float HitFlashRemaining;

    /// <summary>Seconds left of the recoil/weapon animation after shooting (visual only).</summary>
    public float ShootAnimationRemaining;

    /// <summary>True when the robot moved during the last simulation step (used to
    /// play the walking animation and, in the network game, to send fewer updates).</summary>
    public bool IsMoving { get; private set; }

    /// <summary>Display name, e.g. "Host" or "Ramesh-PC".</summary>
    public string Name { get; set; }

    // ---- Power-up state (timers count down in Update) ----------------------
    /// <summary>Seconds of shield left (absorbs damage via ShieldCapacity).</summary>
    public float ShieldRemaining;
    /// <summary>Damage the current shield can still absorb.</summary>
    public int ShieldCapacity;
    /// <summary>Seconds of rapid fire left (cooldown x0.4).</summary>
    public float RapidFireRemaining;
    /// <summary>Seconds of speed boost left (speed x1.5).</summary>
    public float SpeedBoostRemaining;
    /// <summary>Seconds of double damage left.</summary>
    public float DoubleDamageRemaining;

    /// <summary>Dash cooldown (seconds before next dash).</summary>
    public float DashCooldownRemaining;

    /// <summary>Dash burst time left (invulnerable-feel speed burst).</summary>
    public float DashTimeRemaining;

    /// <summary>Dash direction (unit vector).</summary>
    public Vector2 DashDirection;

    /// <summary>Seconds of ghost (untouchable) left.</summary>
    public float GhostRemaining;

    /// <summary>Seconds of magnet (crates fly to you) left.</summary>
    public float MagnetRemaining;

    /// <summary>Taunt text shown above head (cosmetic, 2s).</summary>
    public string TauntText = "";

    /// <summary>Taunt timer.</summary>
    public float TauntRemaining;

    /// <summary>Fractional sudden-death accumulator.</summary>
    public float SuddenDeathDrain;

    /// <summary>Effective move speed after boosts.</summary>
    public float EffectiveSpeed => SpeedBoostRemaining > 0f
        ? GameConfig.PlayerSpeed * 1.5f : GameConfig.PlayerSpeed;

    /// <summary>Effective shoot cooldown after rapid-fire.</summary>
    public float EffectiveCooldown => RapidFireRemaining > 0f
        ? GameConfig.ShootCooldown * 0.4f : GameConfig.ShootCooldown;

    /// <summary>Any timed buff active (used for glow effects / HUD icons).</summary>
    public bool HasAnyBuff => ShieldRemaining > 0f || RapidFireRemaining > 0f
        || SpeedBoostRemaining > 0f || DoubleDamageRemaining > 0f
        || GhostRemaining > 0f || MagnetRemaining > 0f;

    // ---- Networking helper fields (client side only) ---------------------
    /// <summary>Last position the host told us about. The client smoothly moves the
    /// robot from Position towards this point, which hides the network jitter.</summary>
    public Vector2 NetworkTargetPosition;

    /// <summary>False until the first snapshot arrives.</summary>
    public bool HasNetworkTarget;

    /// <summary>Remember the authoritative position coming from the host.</summary>
    public void SetNetworkTarget(Vector2 target)
    {
        NetworkTargetPosition = target;
        HasNetworkTarget = true;
    }

    /// <summary>Constructor used to build a robot directly at a given spot.</summary>
    public Player(int id, string name, Vector2 spawn)
    {
        Id = id;
        Name = name;
        Reset(spawn);
    }

    /// <summary>How this robot is drawn: a square centred on Position.</summary>
    public Rectangle Bounds => new(
        (int)(Position.X - (GameConfig.PlayerSize / 2f)),
        (int)(Position.Y - (GameConfig.PlayerSize / 2f)),
        GameConfig.PlayerSize,
        GameConfig.PlayerSize);

    /// <summary>Square used for collision checks (slightly smaller than the sprite,
    /// which feels fairer to the players).</summary>
    public Rectangle CollisionBox
    {
        get
        {
            const int inset = 4;
            Rectangle b = Bounds;
            b.Inflate(-inset, -inset);
            return b;
        }
    }

    /// <summary>Muzzle position = centre + aim direction * offset (where bullets appear).</summary>
    public Vector2 MuzzlePosition => Position + (AimDirection * (GameConfig.PlayerSize * 0.6f));

    /// <summary>Put the robot back to a fresh state at the given position.</summary>
    public void Reset(Vector2 spawn)
    {
        Position = spawn;
        Health = GameConfig.MaxHealth;
        ShootCooldownRemaining = 0f;
        HitFlashRemaining = 0f;
        ShootAnimationRemaining = 0f;
        IsMoving = false;
        AimDirection = Id == 0 ? Vector2.UnitX : -Vector2.UnitX;
        ShieldRemaining = 0f;
        ShieldCapacity = 0;
        RapidFireRemaining = 0f;
        SpeedBoostRemaining = 0f;
        DoubleDamageRemaining = 0f;
        DashCooldownRemaining = 0f;
        DashTimeRemaining = 0f;
        GhostRemaining = 0f;
        MagnetRemaining = 0f;
        TauntText = "";
        TauntRemaining = 0f;
        SuddenDeathDrain = 0f;
    }

    /// <summary>
    /// Move the robot for this frame.
    /// </summary>
    /// <param name="deltaSeconds">Seconds since the previous frame (from GameTime).</param>
    /// <param name="input">Which buttons the player holds (keyboard OR network).</param>
    /// <param name="arena">The playable rectangle - the robot is clamped inside it.</param>
    public void Update(float deltaSeconds, in InputState input, Rectangle arena)
    {
        // 1) Turn the held buttons into a direction vector, e.g. (0,-1) = up.
        Vector2 direction = Vector2.Zero;
        if (input.Left) direction.X -= 1f;
        if (input.Right) direction.X += 1f;
        if (input.Up) direction.Y -= 1f;
        if (input.Down) direction.Y += 1f;

        IsMoving = direction != Vector2.Zero;

        // Dash: Shift + direction = 0.18s burst at 3x speed, 1.2s cooldown.
        if (input.Dash && DashCooldownRemaining <= 0f && DashTimeRemaining <= 0f && IsMoving)
        {
            DashTimeRemaining = 0.18f;
            DashCooldownRemaining = 1.2f;
            DashDirection = direction;
        }

        if (IsMoving)
        {
            // Normalising keeps diagonal movement from being ~1.41x faster.
            direction.Normalize();
            AimDirection = direction;

            // 2) FPS independent movement: speed (pixels per SECOND) * seconds.
            float speed = EffectiveSpeed;
            if (DashTimeRemaining > 0f)
            {
                speed *= 3f;
                direction = DashDirection;
                if (direction != Vector2.Zero) direction.Normalize();
                AimDirection = direction;
            }
            Position += direction * speed * deltaSeconds;
        }

        if (DashTimeRemaining > 0f) DashTimeRemaining -= deltaSeconds;
        if (DashCooldownRemaining > 0f) DashCooldownRemaining -= deltaSeconds;
        if (DashTimeRemaining < 0f) DashTimeRemaining = 0f;
        if (DashCooldownRemaining < 0f) DashCooldownRemaining = 0f;

        // 3) Keep the robot inside the arena walls.
        ClampToArena(arena);

        // 4) Count down the timers used by animations and the shoot cooldown.
        if (ShootCooldownRemaining > 0f) ShootCooldownRemaining -= deltaSeconds;
        if (HitFlashRemaining > 0f) HitFlashRemaining -= deltaSeconds;
        if (ShootAnimationRemaining > 0f) ShootAnimationRemaining -= deltaSeconds;
        if (ShieldRemaining > 0f)
        {
            ShieldRemaining -= deltaSeconds;
            if (ShieldRemaining <= 0f) { ShieldRemaining = 0f; ShieldCapacity = 0; }
        }
        if (RapidFireRemaining > 0f) RapidFireRemaining -= deltaSeconds;
        if (SpeedBoostRemaining > 0f) SpeedBoostRemaining -= deltaSeconds;
        if (DoubleDamageRemaining > 0f) DoubleDamageRemaining -= deltaSeconds;
        if (GhostRemaining > 0f) GhostRemaining -= deltaSeconds;
        if (MagnetRemaining > 0f) MagnetRemaining -= deltaSeconds;
        if (TauntRemaining > 0f) { TauntRemaining -= deltaSeconds; if (TauntRemaining <= 0f) TauntText = ""; }
        if (RapidFireRemaining < 0f) RapidFireRemaining = 0f;
        if (SpeedBoostRemaining < 0f) SpeedBoostRemaining = 0f;
        if (DoubleDamageRemaining < 0f) DoubleDamageRemaining = 0f;
        if (ShootCooldownRemaining < 0f) ShootCooldownRemaining = 0f;
        if (HitFlashRemaining < 0f) HitFlashRemaining = 0f;
        if (ShootAnimationRemaining < 0f) ShootAnimationRemaining = 0f;
    }

    /// <summary>Stops the robot leaving the arena (the walls are solid).</summary>
    public void ClampToArena(Rectangle arena)
    {
        const float half = GameConfig.PlayerSize / 2f;
        Position.X = MathHelper.Clamp(Position.X, arena.Left + half, arena.Right - half);
        Position.Y = MathHelper.Clamp(Position.Y, arena.Top + half, arena.Bottom - half);
    }

    /// <summary>Reduce HP by the given amount. Never goes below zero.</summary>
    public void TakeDamage(int amount)
    {
        Health -= amount;
        if (Health < 0) Health = 0;
        HitFlashRemaining = 0.18f; // start the "just got hit" flash animation
    }

    /// <summary>Used by the network code to copy an authoritative HP value in.</summary>
    public void SetHealth(int health)
    {
        int clamped = MathHelper.Clamp(health, 0, GameConfig.MaxHealth);
        if (clamped < Health) HitFlashRemaining = 0.18f; // we just got hit
        Health = clamped;
    }

    /// <summary>Restore HP (power-up). Never revives or overheals.</summary>
    public void Heal(int amount)
    {
        if (!IsAlive) return;
        Health = Math.Min(GameConfig.MaxHealth, Health + amount);
    }
}
