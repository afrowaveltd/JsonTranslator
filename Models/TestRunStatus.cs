namespace JsonTranslator.Models;

/// <summary>
/// Defines the lifecycle state of a test run.
/// </summary>
public enum TestRunStatus
{
    /// <summary>
    /// No test run has been started yet.
    /// </summary>
    Idle,

    /// <summary>
    /// A test run is currently in progress.
    /// </summary>
    Running,

    /// <summary>
    /// The test run finished successfully.
    /// </summary>
    Succeeded,

    /// <summary>
    /// The test run finished with at least one failure.
    /// </summary>
    Failed,
}
