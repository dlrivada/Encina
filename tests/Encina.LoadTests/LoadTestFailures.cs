namespace Encina.LoadTests;

/// <summary>
/// Process-wide record of failed load-test sub-scenarios (#5551, S5 of #1760). The per-class
/// <c>RunTestAsync</c> helpers catch every exception so one failed sub-test does not stop the others;
/// each records it here, and the entry point turns a non-zero count into a non-zero exit code.
/// Only the exception type is kept, never its message (AGENTS.md section 3).
/// </summary>
internal static class LoadTestFailures
{
    private static readonly object Gate = new();
    private static readonly List<(string Scenario, string ExceptionType)> Failures = [];

    /// <summary>The number of recorded failures.</summary>
    public static int Count
    {
        get
        {
            lock (Gate)
            {
                return Failures.Count;
            }
        }
    }

    /// <summary>0 when no failure was recorded, 1 otherwise.</summary>
    public static int ExitCode => Count == 0 ? 0 : 1;

    /// <summary>The recorded failures as <c>scenario (exception type)</c> lines.</summary>
    public static IReadOnlyList<string> Describe()
    {
        lock (Gate)
        {
            return Failures.Select(failure => $"{failure.Scenario} ({failure.ExceptionType})").ToArray();
        }
    }

    /// <summary>Records a failed sub-scenario.</summary>
    /// <param name="scenario">The sub-test name.</param>
    /// <param name="exception">The exception that failed it.</param>
    public static void Record(string scenario, Exception exception)
    {
        ArgumentNullException.ThrowIfNull(scenario);
        ArgumentNullException.ThrowIfNull(exception);

        lock (Gate)
        {
            Failures.Add((scenario, exception.GetType().FullName ?? exception.GetType().Name));
        }
    }

    /// <summary>Clears the record; for tests only.</summary>
    public static void Reset()
    {
        lock (Gate)
        {
            Failures.Clear();
        }
    }
}
