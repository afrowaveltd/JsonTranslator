namespace JsonTranslator.Models;

/// <summary>
/// Represents a live progress update produced while tests are running.
/// </summary>
public sealed class TestRunProgress
{
    /// <summary>
    /// Gets or sets the current run status.
    /// </summary>
    public TestRunStatus Status { get; set; } = TestRunStatus.Idle;

    /// <summary>
    /// Gets or sets the current stage or latest message.
    /// </summary>
    public string Stage { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the elapsed execution time.
    /// </summary>
    public TimeSpan Elapsed { get; set; }

    /// <summary>
    /// Gets or sets the most recent output lines.
    /// </summary>
    public IReadOnlyList<string> RecentOutput { get; set; } = [];
}
