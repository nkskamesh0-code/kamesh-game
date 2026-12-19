namespace RobotBattle.Core;

/// <summary>One row of the local scoreboard (best pilots on this PC).</summary>
public class ScoreEntry
{
    public string Name { get; set; } = "PILOT";
    public int Wins { get; set; }
    public int Matches { get; set; }
    public int Losses { get; set; }
    public int RoundsWon { get; set; }
    public int Kills { get; set; }
    public int BestStreak { get; set; }
    public string Mode { get; set; } = "";
    public string Difficulty { get; set; } = "";
    public DateTime When { get; set; } = DateTime.Now;
}

/// <summary>One finished match in the history log (last 20).</summary>
public class MatchRecord
{
    public DateTime When { get; set; } = DateTime.Now;
    public string Winner { get; set; } = "";
    public string Loser { get; set; } = "";
    public int WinnerScore { get; set; }
    public int LoserScore { get; set; }
    public string Mode { get; set; } = "";
    public string Difficulty { get; set; } = "";
    public int Rounds { get; set; }
}

/// <summary>Live per-player stats for the current match (K/D, streak, accuracy).</summary>
public class MatchStats
{
    public int[] Kills = new int[2];
    public int[] Deaths = new int[2];
    public int[] ShotsFired = new int[2];
    public int[] ShotsHit = new int[2];
    public int[] Pickups = new int[2];
    public int[] BestStreak = new int[2];
    public int[] CurrentStreak = new int[2];
    public float Accuracy(int id)
        => ShotsFired[id] == 0 ? 0f : (float)ShotsHit[id] / ShotsFired[id];
    public void Reset()
    {
        Array.Clear(Kills, 0, 2); Array.Clear(Deaths, 0, 2);
        Array.Clear(ShotsFired, 0, 2); Array.Clear(ShotsHit, 0, 2);
        Array.Clear(Pickups, 0, 2); Array.Clear(BestStreak, 0, 2);
        Array.Clear(CurrentStreak, 0, 2);
    }
}


/// <summary>
/// Tiny local scoreboard stored as JSON under %AppData%/RobotBattle/scores.json.
/// No packages needed; failures are swallowed so game never breaks.
/// </summary>
public static class ScoreStore
{
    private static string FilePath()
    {
        string dir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "RobotBattle");
        Directory.CreateDirectory(dir);
        return Path.Combine(dir, "scores.json");
    }

    public static List<ScoreEntry> Load()
    {
        try
        {
            string path = FilePath();
            if (!File.Exists(path)) return new List<ScoreEntry>();
            string json = File.ReadAllText(path);
            var list = System.Text.Json.JsonSerializer.Deserialize<List<ScoreEntry>>(json);
            return list ?? new List<ScoreEntry>();
        }
        catch { return new List<ScoreEntry>(); }
    }

    public static void Record(string winnerName, string mode)
    {
        RecordFull(winnerName, "", mode, "", 0, 0, 0, 0, 0);
    }

    /// <summary>Full match record with stats. Old Record() forwards here.</summary>
    public static void RecordFull(string winnerName, string loserName, string mode,
        string difficulty, int winnerScore, int loserScore, int kills, int bestStreak, int rounds)
    {
        try
        {
            var list = Load();
            string key = winnerName.Trim().ToUpperInvariant();
            if (string.IsNullOrWhiteSpace(key)) key = "PILOT";
            ScoreEntry? row = list.FirstOrDefault(e =>
                e.Name.ToUpperInvariant() == key && e.Mode == mode);
            if (row == null)
            {
                row = new ScoreEntry { Name = key, Mode = mode, When = DateTime.Now };
                list.Add(row);
            }
            row.Wins++;
            row.Matches++;
            row.Difficulty = difficulty ?? "";
            row.Kills += kills;
            row.RoundsWon += winnerScore;
            row.BestStreak = Math.Max(row.BestStreak, bestStreak);
            row.When = DateTime.Now;
            // Loser row so losses are tracked too.
            string lkey = (loserName ?? "").Trim().ToUpperInvariant();
            if (!string.IsNullOrWhiteSpace(lkey) && lkey != key)
            {
                ScoreEntry? lrow = list.FirstOrDefault(e =>
                    e.Name.ToUpperInvariant() == lkey && e.Mode == mode);
                if (lrow == null)
                {
                    lrow = new ScoreEntry { Name = lkey, Mode = mode, When = DateTime.Now };
                    list.Add(lrow);
                }
                lrow.Matches++;
                lrow.Losses++;
                lrow.RoundsWon += loserScore;
                lrow.When = DateTime.Now;
            }
            list.Sort((a, b) =>
            {
                int c = b.Wins.CompareTo(a.Wins);
                if (c != 0) return c;
                c = b.BestStreak.CompareTo(a.BestStreak);
                return c != 0 ? c : b.When.CompareTo(a.When);
            });
            if (list.Count > 20) list.RemoveRange(20, list.Count - 20);
            string json = System.Text.Json.JsonSerializer.Serialize(list,
                new System.Text.Json.JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(FilePath(), json);

            // Append to match history (last 20).
            try
            {
                var hist = LoadHistory();
                hist.Insert(0, new MatchRecord
                {
                    When = DateTime.Now, Winner = key, Loser = lkey,
                    WinnerScore = winnerScore, LoserScore = loserScore,
                    Mode = mode, Difficulty = difficulty ?? "", Rounds = rounds
                });
                if (hist.Count > 20) hist.RemoveRange(20, hist.Count - 20);
                File.WriteAllText(HistoryPath(), System.Text.Json.JsonSerializer.Serialize(hist,
                    new System.Text.Json.JsonSerializerOptions { WriteIndented = true }));
            }
            catch { }
        }
        catch { /* scoreboard must never crash the game */ }
    }

    private static string HistoryPath()
    {
        string dir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "RobotBattle");
        Directory.CreateDirectory(dir);
        return Path.Combine(dir, "history.json");
    }

    public static List<MatchRecord> LoadHistory()
    {
        try
        {
            string path = HistoryPath();
            if (!File.Exists(path)) return new List<MatchRecord>();
            var list = System.Text.Json.JsonSerializer.Deserialize<List<MatchRecord>>(
                File.ReadAllText(path));
            return list ?? new List<MatchRecord>();
        }
        catch { return new List<MatchRecord>(); }
    }

    public static void ClearAll()
    {
        try
        {
            if (File.Exists(FilePath())) File.Delete(FilePath());
            if (File.Exists(HistoryPath())) File.Delete(HistoryPath());
        }
        catch { }
    }
}
