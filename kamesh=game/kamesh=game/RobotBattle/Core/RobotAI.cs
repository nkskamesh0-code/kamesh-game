using Microsoft.Xna.Framework;

namespace RobotBattle.Core;

/// <summary>AI brain for VsAI mode (drives player index 1). Pure logic.</summary>
public class RobotAI
{
    private readonly Random _random = new();
    private float _strafeDir = 1f;
    private float _strafeTimer = 1.5f;
    private Vector2 _lastFoePos;
    private bool _hasLast;

    public void Reset()
    {
        _strafeTimer = 1.5f;
        _hasLast = false;
    }

    public InputState Decide(GameWorld world, Difficulty difficulty, float deltaSeconds)
    {
        Player me = world.Players[1];
        Player foe = world.Players[0];
        if (!me.IsAlive || world.Phase != MatchPhase.Playing)
            return InputState.None;

        _strafeTimer -= deltaSeconds;
        if (_strafeTimer <= 0f)
        {
            _strafeTimer = 1f + (float)_random.NextDouble() * 1.5f;
            _strafeDir = _random.NextDouble() < 0.5 ? -1f : 1f;
        }

        float aggression = DifficultyPresets.AiAggression(difficulty);
        Vector2 toFoe = foe.Position - me.Position;
        float dist = toFoe.Length();

        Vector2 target = foe.Position;
        bool forPickup = false;
        if (me.Health < 45)
        {
            PowerUp? heal = Nearest(world, me.Position, PowerUpType.Health);
            if (heal != null) { target = heal.Position; forPickup = true; }
        }
        if (!forPickup && _random.NextDouble() < 0.35 * aggression)
        {
            PowerUp? any = NearestAny(world, me.Position);
            if (any != null && Vector2.Distance(me.Position, any.Position) < 420f)
            { target = any.Position; forPickup = true; }
        }

        Vector2 toTarget = target - me.Position;
        float td = toTarget.Length();
        if (td > 4f) toTarget.Normalize(); else toTarget = Vector2.Zero;

        Vector2 move;
        if (forPickup) move = toTarget;
        else if (dist > 380f) move = Norm(toFoe);
        else if (dist < 170f)
        {
            Vector2 back = Norm(-toFoe);
            Vector2 perp = new(-toTarget.Y, toTarget.X);
            if (perp == Vector2.Zero) perp = Vector2.UnitY;
            perp.Normalize();
            move = back + perp * _strafeDir * 0.8f;
        }
        else
        {
            Vector2 perp = new(-toTarget.Y, toTarget.X);
            if (perp == Vector2.Zero) perp = Vector2.UnitY;
            perp.Normalize();
            move = perp * _strafeDir + toTarget * ((dist - 270f) / 270f) * 0.5f;
        }
        if (move != Vector2.Zero) move.Normalize();

        Vector2 aim = AimWithLead(world, me, foe, aggression, difficulty);
        me.AimDirection = aim;

        Vector2 foeDir = dist > 1f ? Norm(toFoe) : aim;
        bool aimed = Vector2.Dot(aim, foeDir) > 0.965f;
        float fireChance = difficulty switch
        {
            Difficulty.Easy => 0.35f,
            Difficulty.Normal => 0.6f,
            Difficulty.Hard => 0.85f,
            Difficulty.Insane => 1f,
            _ => 0.6f
        };
        bool wantShoot = aimed && dist < 640f
            && me.ShootCooldownRemaining <= 0f
            && _random.NextDouble() < fireChance;

        // Dash: aggressive bots dash to dodge at close range or chase pickups.
        bool wantDash = me.DashCooldownRemaining <= 0f && move != Vector2.Zero && (
            (dist < 200f && _random.NextDouble() < 0.3 * aggression) ||
            (forPickup && _random.NextDouble() < 0.25 * aggression));

        return new InputState
        {
            Up = move.Y < -0.35f,
            Down = move.Y > 0.35f,
            Left = move.X < -0.35f,
            Right = move.X > 0.35f,
            Shoot = wantShoot,
            Dash = wantDash
        };
    }

    private Vector2 AimWithLead(GameWorld world, Player me, Player foe,
        float aggression, Difficulty difficulty)
    {
        Vector2 toFoe = foe.Position - me.Position;
        float dist = toFoe.Length();
        if (dist < 1f) return me.AimDirection;
        float flight = dist / GameConfig.BulletSpeed;
        Vector2 foeVel = Vector2.Zero;
        if (_hasLast) foeVel = (foe.Position - _lastFoePos) * 60f;
        _lastFoePos = foe.Position;
        _hasLast = true;
        if (foeVel.Length() > 400f) { foeVel.Normalize(); foeVel *= 260f; }
        Vector2 aimPoint = foe.Position + foeVel * flight * (0.4f + 0.4f * aggression);
        Vector2 aim = aimPoint - me.Position;
        if (aim.Length() < 1f) aim = toFoe;
        aim.Normalize();
        float errDeg = DifficultyPresets.AiAimErrorDegrees(difficulty);
        float err = MathHelper.ToRadians(errDeg) * ((float)_random.NextDouble() * 2f - 1f);
        float cos = MathF.Cos(err), sin = MathF.Sin(err);
        return new Vector2(aim.X * cos - aim.Y * sin, aim.X * sin + aim.Y * cos);
    }

    private static Vector2 Norm(Vector2 v)
        => v == Vector2.Zero ? Vector2.Zero : Vector2.Normalize(v);

    private static PowerUp? Nearest(GameWorld world, Vector2 from, PowerUpType type)
    {
        PowerUp? best = null;
        float bestD = float.MaxValue;
        foreach (PowerUp p in world.PowerUps)
        {
            if (!p.Active || p.Type != type) continue;
            float d = Vector2.Distance(from, p.Position);
            if (d < bestD) { bestD = d; best = p; }
        }
        return best;
    }

    private static PowerUp? NearestAny(GameWorld world, Vector2 from)
    {
        PowerUp? best = null;
        float bestD = float.MaxValue;
        foreach (PowerUp p in world.PowerUps)
        {
            if (!p.Active) continue;
            float d = Vector2.Distance(from, p.Position);
            if (d < bestD) { bestD = d; best = p; }
        }
        return best;
    }
}
