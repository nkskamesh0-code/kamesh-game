using Microsoft.Xna.Framework;

namespace RobotBattle.Core;

/// <summary>
/// BulletPool stores and updates every bullet.
///
/// Think of it as a box of reusable bullets:
///   * Spawn()  -> takes a free bullet from the box (or makes a new one the first time).
///   * Update() -> moves all flying bullets.
///   * Clear()  -> puts them all back in the box (e.g. when a round restarts).
/// </summary>
public class BulletPool
{
    private readonly List<Bullet> _bullets = new(GameConfig.MaxBullets);

    /// <summary>All bullets the pool owns (both flying and free ones).
    /// Check <see cref="Bullet.Active"/> before drawing or colliding.</summary>
    public IReadOnlyList<Bullet> Bullets => _bullets;

    /// <summary>How many bullets are currently flying (used by the HUD).</summary>
    public int ActiveCount
    {
        get
        {
            int count = 0;
            for (int i = 0; i < _bullets.Count; i++)
                if (_bullets[i].Active) count++;
            return count;
        }
    }

    /// <summary>
    /// Fire a bullet owned by <paramref name="ownerId"/>.
    /// </summary>
    /// <param name="id">Unique id (the host's counter in network games).</param>
    /// <param name="ownerId">Player who pulled the trigger.</param>
    /// <param name="spawn">Start position (normally the robot's muzzle).</param>
    /// <param name="direction">Unit vector to travel along.</param>
    /// <returns>The bullet that was reused, or null if the pool is completely full.</returns>
    public Bullet? Spawn(int id, int ownerId, Vector2 spawn, Vector2 direction)
    {
        // 1) Look for a free bullet to recycle.
        for (int i = 0; i < _bullets.Count; i++)
        {
            if (_bullets[i].Active) continue;
            _bullets[i].Fire(id, ownerId, spawn, direction);
            return _bullets[i];
        }

        // 2) All are flying: add one more, unless we already reached the cap.
        if (_bullets.Count >= GameConfig.MaxBullets) return null;

        var bullet = new Bullet();
        bullet.Fire(id, ownerId, spawn, direction);
        _bullets.Add(bullet);
        return bullet;
    }

    /// <summary>Find a flying bullet by its network id (client side).</summary>
    public Bullet? FindById(int id)
    {
        for (int i = 0; i < _bullets.Count; i++)
            if (_bullets[i].Active && _bullets[i].Id == id) return _bullets[i];
        return null;
    }

    /// <summary>Move every flying bullet one step and drop the ones leaving the arena.</summary>
    public void Update(float deltaSeconds)
    {
        for (int i = 0; i < _bullets.Count; i++)
            if (_bullets[i].Active) _bullets[i].Update(deltaSeconds);
    }

    /// <summary>Mark every bullet inactive (round reset / disconnection).</summary>
    public void Clear()
    {
        for (int i = 0; i < _bullets.Count; i++) _bullets[i].Deactivate();
    }
}
