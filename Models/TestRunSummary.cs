namespace JsonTranslator.Models;

/// <summary>
/// Represents the final result of a test run.
/// </summary>
public sealed class TestRunSummary
{
    /// <summary>
    /// Gets or sets the final run status.
    /// </summary>
    public TestRunStatus Status { get; set; } = TestRunStatus.Idle;

    /// <summary>
    /// Gets or sets the total number of discovered tests.
    /// </summary>
    public int Total { get; set; }

    /// <summary>
    /// Gets or sets the number of successful tests.
    /// </summary>
    public int Passed { get; set; }

    /// <summary>
    /// Gets or sets the number of failed tests.
    /// </summary>
    public int Failed { get; set; }

    /// <summary>
    /// Gets or sets the number of skipped tests.
    /// </summary>
    public int Skipped { get; set; }

    /// <summary>
    /// Gets or sets the total execution duration.
    /// </summary>
    public TimeSpan Duration { get; set; }

    /// <summary>
    /// Gets or sets the project path that was tested.
    /// </summary>
    public string ProjectPath { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the last reported output lines.
    /// </summary>
    public IReadOnlyList<string> RecentOutput { get; set; } = [];

    /// <summary>
    /// Gets or sets the final status message.
    /// </summary>
    public string Message { get; set; } = string.Empty;
}
