using Microsoft.Xna.Framework;

namespace RobotBattle.Core;

/// <summary>
/// Bullet is one flying projectile. It is a *reusable* class: instead of creating a
/// new Bullet object and throwing it away for every shot (which makes the garbage
/// collector stutter), the <see cref="BulletPool"/> keeps a few and recycles them.
/// </summary>
public class Bullet
{
    /// <summary>Unique number of this shot. The network uses it so the client can
    /// tell "the same bullet as last frame" from "a brand new bullet".</summary>
    public int Id;

    /// <summary>Which player fired it (bullets never hurt their owner).</summary>
    public int OwnerId;

    /// <summary>Centre of the bullet in pixels.</summary>
    public Vector2 Position;

    /// <summary>Pixels per second the bullet travels.</summary>
    public Vector2 Velocity;

    /// <summary>Where the shot started - used to draw the tracer/smoke trail.</summary>
    public Vector2 SpawnPosition;

    /// <summary>Seconds since it was fired (for fading/aiming trail animations).</summary>
    public float Age;

    /// <summary>True while the bullet is flying. False means "free for reuse".</summary>
    public bool Active;

    /// <summary>Direction the bullet travels (always a unit vector).</summary>
    public Vector2 Direction =>
        Velocity == Vector2.Zero ? Vector2.UnitX : Vector2.Normalize(Velocity);

    /// <summary>Circle-ish bounding box used for the hit test.</summary>
    public Rectangle Bounds => new(
        (int)(Position.X - GameConfig.BulletRadius),
        (int)(Position.Y - GameConfig.BulletRadius),
        (int)(GameConfig.BulletRadius * 2f),
        (int)(GameConfig.BulletRadius * 2f));

    /// <summary>
    /// Put this pooled bullet into flight.
    /// </summary>
    public void Fire(int id, int ownerId, Vector2 spawn, Vector2 direction)
    {
        Id = id;
        OwnerId = ownerId;
        Position = spawn;
        SpawnPosition = spawn;
        if (direction != Vector2.Zero) direction.Normalize();
        Velocity = direction * GameConfig.BulletSpeed;
        Age = 0f;
        Active = true;
    }

    /// <summary>Move the bullet for one frame (FPS independent, like the robots).</summary>
    public void Update(float deltaSeconds)
    {
        if (!Active) return;
        Position += Velocity * deltaSeconds;
        Age += deltaSeconds;

        // Bullets that leave the arena are removed (no wrapping around).
        if (!GameConfig.ArenaBounds.Contains(Position.ToPoint()))
            Deactivate();
    }

    /// <summary>Stop using this bullet so the pool can hand it to the next shot.</summary>
    public void Deactivate()
    {
        Active = false;
        Velocity = Vector2.Zero;
    }
}
