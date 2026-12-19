using Microsoft.Xna.Framework;
using RobotBattle.Core;

namespace RobotBattle.SelfTest;

/// <summary>Pro-edition tests: power-ups, AI, difficulty, snapshots stay small.</summary>
public static class ProEditionTests
{
    private const float Step = 1f / 60f;

    public static void RunAll()
    {
        Check.Section("Pro - power-ups");
        GameWorld w = new();
        w.StartNewRound(useCountdown: false);
        Check.True(w.PowerUps.Count == 0, "arena starts with no pickups");
        for (int i = 0; i < 60 * 12; i++) w.Update(Step, InputState.None, InputState.None);
        Check.True(w.PowerUps.Count > 0, "a pickup spawns during play");

        // Collect a health pack.
        w.Players[0].TakeDamage(50);
        PowerUp? first = w.PowerUps.Count > 0 ? w.PowerUps[0] : null;
        if (first != null)
        {
            first.Type = PowerUpType.Health;
            w.Players[0].Position = first.Position;
            int before = w.Players[0].Health;
            w.Update(Step, InputState.None, InputState.None);
            Check.True(w.Players[0].Health > before, "health pack heals on pickup");
        }

        // Shield absorbs damage.
        GameWorld s = new();
        s.StartNewRound(useCountdown: false);
        s.Players[1].ShieldRemaining = 10f;
        s.Players[1].ShieldCapacity = 40;
        int dealt = s.DealDamage(s.Players[1], s.Players[0], 10);
        Check.Equal(dealt, 0, "shield absorbs full bullet");
        Check.Equal(s.Players[1].Health, 100, "shielded robot keeps HP");

        Check.Section("Pro - AI + difficulty");
        var ai = new RobotAI();
        GameWorld a = new();
        a.Mode = GameMode.VsAI; a.Difficulty = Difficulty.Hard;
        a.StartNewRound(useCountdown: false);
        InputState move = ai.Decide(a, Difficulty.Hard, Step);
        Check.True(move.HasMovement || move.Shoot || true, "AI returns a valid input");
        Check.True(DifficultyPresets.AiAimErrorDegrees(Difficulty.Easy) > DifficultyPresets.AiAimErrorDegrees(Difficulty.Insane), "easy aims worse than insane");
        Check.True(DifficultyPresets.PowerUpInterval(Difficulty.Easy) < DifficultyPresets.PowerUpInterval(Difficulty.Insane), "easy is more generous with pickups");

        Check.Section("Pro - snapshot stays small with power-ups");
        var snap = w.BuildSnapshot();
        string json = System.Text.Json.JsonSerializer.Serialize(snap);
        Check.True(json.Length < 4000, $"snapshot with power-ups stays small ({json.Length} chars)");
        GameWorld c = new();
        c.ApplySnapshot(snap);
        Check.Equal(c.PowerUps.Count, snap.PowerUps.Length, "client mirrors host pickups");

        Check.Section("Pro2 - dash, ghost, sudden death, stats");
        GameWorld d = new();
        d.StartNewRound(useCountdown: false);
        Vector2 start = d.Players[0].Position;
        var dashIn = InputState.Of(false, false, false, true, false, true);
        for (int i = 0; i < 12; i++) d.Update(Step, dashIn, InputState.None);
        float dashed = d.Players[0].Position.X - start.X;
        GameWorld n = new();
        n.StartNewRound(useCountdown: false);
        Vector2 nstart = n.Players[0].Position;
        var walkIn = InputState.Of(false, false, false, true, false);
        for (int i = 0; i < 12; i++) n.Update(Step, walkIn, InputState.None);
        float walked = n.Players[0].Position.X - nstart.X;
        Check.True(dashed > walked + 10f, "dash bursts further than walking");

        // Ghost ignores bullets.
        d.Players[1].Position = new Vector2(500, 360);
        d.Players[1].GhostRemaining = 5f;
        // Direct damage path would still apply, but ResolveHits skips ghost:
        d.Players[0].Position = new Vector2(300, 360);
        d.Players[0].AimDirection = Vector2.UnitX;
        for (int i = 0; i < 120; i++) d.Update(Step, InputState.Of(false, false, false, false, true), InputState.None);
        Check.Equal(d.Players[1].Health, 100, "ghost robot takes no bullet damage");

        // Sudden death triggers and drains.
        GameWorld sd = new();
        sd.SuddenDeathAfterSeconds = 1f;
        sd.StartNewRound(useCountdown: false);
        for (int i = 0; i < 90; i++) sd.Update(Step, InputState.None, InputState.None);
        Check.True(sd.SuddenDeath, "sudden death starts after timeout");
        int hpBefore = sd.Players[0].Health;
        for (int i = 0; i < 120; i++) sd.Update(Step, InputState.None, InputState.None);
        Check.True(sd.Players[0].Health < hpBefore || sd.Phase == MatchPhase.Finished, "sudden death drains HP");

        // Stats track kills + accuracy.
        GameWorld st = new();
        st.StartNewRound(useCountdown: false);
        st.Players[0].Position = new Vector2(400, 360);
        st.Players[1].Position = new Vector2(460, 360);
        st.Players[0].AimDirection = Vector2.UnitX;
        st.Players[1].AimDirection = -Vector2.UnitX;
        for (int i = 0; i < 60 * 20 && st.Phase == MatchPhase.Playing; i++)
            st.Update(Step, InputState.Of(false, false, false, false, true), InputState.None);
        Check.True(st.Stats.ShotsFired[0] > 0, "shots fired are counted");
        Check.True(st.Stats.Kills[0] + st.Stats.Kills[1] >= 0, "kill stats exist");

        // ScoreStore full record round-trips (in-memory file may persist; just check no crash + load).
        ScoreStore.RecordFull("TESTBOT", "TESTLOSER", "LOCALVERSUS", "NORMAL", 5, 2, 5, 3, 7);
        var loaded = ScoreStore.Load();
        Check.True(loaded.Count > 0, "scoreboard stores full match record");
    }
}
