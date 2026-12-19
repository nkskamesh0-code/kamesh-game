using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using RobotBattle.Core;

namespace RobotBattle.Graphics;

/// <summary>
/// BattleRenderer draws the WORLD (arena, robots, bullets, later: effects).
///
/// IMPORTANT: it only READS the world - it never changes positions or HP.
/// That is the "graphics and gameplay separated" rule from phase 9.
/// Phase 2-5: rectangles. Phase 9 replaces the rectangles with sprites inside
/// THIS file only - no other class has to change.
/// </summary>
public class BattleRenderer
{
    private readonly AssetLibrary _assets;
    private Texture2D Pixel => _assets.Pixel;

    public BattleRenderer(AssetLibrary assets)
    {
        _assets = assets;
    }

    /// <summary>Draw the play field, the bullets and the two robots.</summary>
    /// <param name="spriteBatch">A sprite batch that has already been started.</param>
    /// <param name="world">The world to draw.</param>
    /// <param name="localPlayerId">Which robot belongs to this PC (-1 = both local).</param>
    public void Draw(SpriteBatch spriteBatch, GameWorld world, int localPlayerId)
    {
        DrawArena(spriteBatch, world.Arena);
        DrawPowerUps(spriteBatch, world);
        DrawBullets(spriteBatch, world);
        DrawPlayers(spriteBatch, world, localPlayerId);
    }

    /// <summary>Floor grid + the four walls around it.</summary>
    private void DrawArena(SpriteBatch spriteBatch, Rectangle arena)
    {
        spriteBatch.Draw(Pixel, new Rectangle(0, 0, GameConfig.WindowWidth, GameConfig.WindowHeight),
            AssetLibrary.Background);
        spriteBatch.Draw(Pixel, arena, AssetLibrary.ArenaFloor);

        // A faint grid so movement is easy to see.
        const int tile = 64;
        var gridColor = new Color(44, 50, 62);
        for (int x = arena.Left; x <= arena.Right; x += tile)
            spriteBatch.Draw(Pixel, new Rectangle(x, arena.Top, 1, arena.Height), gridColor);
        for (int y = arena.Top; y <= arena.Bottom; y += tile)
            spriteBatch.Draw(Pixel, new Rectangle(arena.Left, y, arena.Width, 1), gridColor);

        // Walls.
        spriteBatch.Draw(Pixel, new Rectangle(0, 0, GameConfig.WindowWidth, arena.Top), AssetLibrary.ArenaWall);
        spriteBatch.Draw(Pixel, new Rectangle(0, arena.Bottom, GameConfig.WindowWidth,
            GameConfig.WindowHeight - arena.Bottom), AssetLibrary.ArenaWall);
        spriteBatch.Draw(Pixel, new Rectangle(0, arena.Top, arena.Left, arena.Height), AssetLibrary.ArenaWall);
        spriteBatch.Draw(Pixel, new Rectangle(arena.Right, arena.Top,
            GameConfig.WindowWidth - arena.Right, arena.Height), AssetLibrary.ArenaWall);
    }

    /// <summary>Draw robots as neon mechs: chassis + core + cannon + buff rings.</summary>
    private void DrawPlayers(SpriteBatch spriteBatch, GameWorld world, int localPlayerId)
    {
        foreach (Player player in world.Players)
        {
            if (!player.IsAlive)
            {
                DrawWreck(spriteBatch, player);
                continue;
            }

            Color colour = AssetLibrary.PlayerColor(player.Id);
            if (player.HitFlashRemaining > 0f) colour = Color.Lerp(colour, Color.White, 0.7f);
            if (player.GhostRemaining > 0f) colour = Color.Lerp(colour, Color.White, 0.35f);

            Rectangle body = player.Bounds;
            if (player.ShootAnimationRemaining > 0f) body.Inflate(-3, -3);

            // Dash trail.
            if (player.DashTimeRemaining > 0f)
            {
                var trail = body;
                trail.X -= (int)(player.DashDirection.X * 26f);
                trail.Y -= (int)(player.DashDirection.Y * 26f);
                spriteBatch.Draw(Pixel, trail, Color.Lerp(colour, Color.Transparent, 0.7f));
            }

            // Glow behind buffed robots.
            if (player.HasAnyBuff)
            {
                var glow = body; glow.Inflate(8, 8);
                spriteBatch.Draw(Pixel, glow, Color.Lerp(colour, Color.Transparent, 0.82f));
            }
            // Shield bubble.
            if (player.ShieldRemaining > 0f)
            {
                var ring = body; ring.Inflate(6, 6);
                TextureFactory.DrawOutline(spriteBatch, Pixel, ring, new Color(120, 210, 255, 220), 3);
            }

            // Chassis with dark outline + inner panel.
            spriteBatch.Draw(Pixel, body, colour);
            TextureFactory.DrawOutline(spriteBatch, Pixel, body, Color.Black, 2);
            var inner = body; inner.Inflate(-8, -8);
            spriteBatch.Draw(Pixel, inner, Color.Lerp(colour, Color.Black, 0.35f));
            // Core that pulses.
            float pulse = 6f + MathF.Sin((float)DateTime.Now.TimeOfDay.TotalSeconds * 6f + player.Id) * 1.5f;
            var core = new Rectangle((int)(player.Position.X - pulse), (int)(player.Position.Y - pulse),
                (int)(pulse * 2), (int)(pulse * 2));
            spriteBatch.Draw(Pixel, core, Color.White);

            // Cannon in aim direction.
            Vector2 muzzle = player.MuzzlePosition;
            Vector2 cannonStart = player.Position + (player.AimDirection * 8f);
            DrawLine(spriteBatch, Pixel, cannonStart, muzzle, Color.Black, 7);
            DrawLine(spriteBatch, Pixel, cannonStart, muzzle, Color.Lerp(colour, Color.White, 0.4f), 3);

            if (player.Id == localPlayerId)
                TextureFactory.DrawOutline(spriteBatch, Pixel, player.Bounds, Color.White, 2);

            // Buff pips above head.
            int pip = 0;
            if (player.ShieldRemaining > 0f) DrawPip(spriteBatch, player, pip++, new Color(120, 210, 255));
            if (player.RapidFireRemaining > 0f) DrawPip(spriteBatch, player, pip++, new Color(255, 200, 60));
            if (player.SpeedBoostRemaining > 0f) DrawPip(spriteBatch, player, pip++, new Color(180, 120, 255));
            if (player.DoubleDamageRemaining > 0f) DrawPip(spriteBatch, player, pip++, new Color(255, 90, 90));
            if (player.GhostRemaining > 0f) DrawPip(spriteBatch, player, pip++, new Color(220, 235, 255));
            if (player.MagnetRemaining > 0f) DrawPip(spriteBatch, player, pip++, new Color(255, 120, 220));
            if (player.DashCooldownRemaining <= 0f)
            {
                var dot = new Rectangle((int)player.Position.X + 16, (int)player.Position.Y - 34, 5, 5);
                spriteBatch.Draw(Pixel, dot, new Color(120, 255, 200));
            }
        }
    }

    private void DrawPip(SpriteBatch sb, Player p, int index, Color c)
    {
        var r = new Rectangle((int)p.Position.X - 14 + index * 9, (int)p.Position.Y - 34, 7, 7);
        sb.Draw(Pixel, r, c);
        TextureFactory.DrawOutline(sb, Pixel, r, Color.Black, 1);
    }

    /// <summary>A destroyed robot is drawn as a dark wreck.</summary>
    private void DrawWreck(SpriteBatch spriteBatch, Player player)
    {
        Rectangle b = player.Bounds;
        spriteBatch.Draw(Pixel, b, new Color(50, 34, 34));
        TextureFactory.DrawOutline(spriteBatch, Pixel, b, new Color(120, 60, 60), 2);
    }

    /// <summary>Every flying bullet with a short trail behind it.</summary>
    private void DrawBullets(SpriteBatch spriteBatch, GameWorld world)
    {
        foreach (Bullet bullet in world.Bullets.Bullets)
        {
            if (!bullet.Active) continue;

            Color colour = AssetLibrary.PlayerColor(bullet.OwnerId);
            if (world.Players[bullet.OwnerId].DoubleDamageRemaining > 0f)
                colour = new Color(255, 60, 60);
            Vector2 tail = bullet.Position - (bullet.Direction * 20f);

            DrawLine(spriteBatch, Pixel, tail, bullet.Position, Color.Lerp(colour, Color.Transparent, 0.55f), 2);

            float radius = GameConfig.BulletRadius + 1f;
            var box = new Rectangle(
                (int)(bullet.Position.X - radius),
                (int)(bullet.Position.Y - radius),
                (int)(radius * 2f), (int)(radius * 2f));
            spriteBatch.Draw(Pixel, box, Color.White);
            var innerB = box; innerB.Inflate(-2, -2);
            spriteBatch.Draw(Pixel, innerB, colour);
        }
    }

    private void DrawPowerUps(SpriteBatch spriteBatch, GameWorld world)
    {
        foreach (PowerUp p in world.PowerUps)
        {
            if (!p.Active) continue;
            Color c = PowerUp.ColorOf(p.Type);
            Vector2 at = p.Position + new Vector2(0, p.Bob);
            // Blink when expiring.
            if (p.Expiring && (DateTime.Now.Millisecond / 200) % 2 == 0)
                c = Color.Lerp(c, Color.Transparent, 0.6f);
            var glow = new Rectangle((int)at.X - 20, (int)at.Y - 20, 40, 40);
            spriteBatch.Draw(Pixel, glow, Color.Lerp(c, Color.Transparent, 0.8f));
            var box = new Rectangle((int)at.X - 14, (int)at.Y - 14, 28, 28);
            spriteBatch.Draw(Pixel, box, new Color(10, 12, 18, 230));
            TextureFactory.DrawOutline(spriteBatch, Pixel, box, c, 2);
            DrawDiamond(spriteBatch, at, 8f, c);
        }
    }

    private void DrawDiamond(SpriteBatch sb, Vector2 c, float r, Color col)
    {
        DrawLine(sb, Pixel, c + new Vector2(0, -r), c + new Vector2(r, 0), col, 3);
        DrawLine(sb, Pixel, c + new Vector2(r, 0), c + new Vector2(0, r), col, 3);
        DrawLine(sb, Pixel, c + new Vector2(0, r), c + new Vector2(-r, 0), col, 3);
        DrawLine(sb, Pixel, c + new Vector2(-r, 0), c + new Vector2(0, -r), col, 3);
    }

    /// <summary>Draw a straight line by stretching the 1x1 pixel texture and rotating it.</summary>
    public static void DrawLine(SpriteBatch spriteBatch, Texture2D pixel, Vector2 start, Vector2 end,
        Color colour, float thickness)
    {
        Vector2 delta = end - start;
        float length = delta.Length();
        if (length < 0.01f) return;

        float angle = MathF.Atan2(delta.Y, delta.X);
        spriteBatch.Draw(pixel, start, null, colour, angle,
            new Vector2(0f, 0.5f), new Vector2(length, thickness), SpriteEffects.None, 0f);
    }
}
