namespace RobotBattle.SelfTest;

/// <summary>
/// Check is our mini test framework: no extra NuGet packages needed, just a few
/// "is this true?" helpers that print a green PASS or a red FAIL line.
/// </summary>
public static class Check
{
    /// <summary>How many checks have failed so far.</summary>
    public static int Failures { get; private set; }

    /// <summary>How many checks have run in total.</summary>
    public static int Total { get; private set; }

    /// <summary>Print a heading so the output is easy to read.</summary>
    public static void Section(string title)
    {
        Console.WriteLine();
        Console.WriteLine($"== {title} ==");
    }

    /// <summary>The test passes when <paramref name="condition"/> is true.</summary>
    public static void True(bool condition, string description)
    {
        Total++;
        if (condition)
        {
            Console.WriteLine($"  [PASS] {description}");
            return;
        }

        Failures++;
        Console.WriteLine($"  [FAIL] {description}");
    }

    /// <summary>Two whole numbers must be equal.</summary>
    public static void Equal(int actual, int expected, string description)
        => True(actual == expected, $"{description}  (expected {expected}, got {actual})");

    /// <summary>Two decimal numbers must be close (floating point math is never exact).</summary>
    public static void Near(float actual, float expected, float tolerance, string description)
        => True(MathF.Abs(actual - expected) <= tolerance,
            $"{description}  (expected {expected:0.##} +/- {tolerance:0.##}, got {actual:0.##})");

    /// <summary>Print the final summary and return the exit code (0 = everything fine).</summary>
    public static int Summarize()
    {
        Console.WriteLine();
        Console.WriteLine(new string('-', 60));
        if (Failures == 0)
        {
            Console.WriteLine($"ALL {Total} CHECKS PASSED");
            return 0;
        }

        Console.WriteLine($"{Failures} of {Total} CHECKS FAILED");
        return 1;
    }
}
