namespace JsonTranslator.Models;

/// <summary>
/// Defines the current high-level stage of a synchronization cycle.
/// </summary>
public enum SynchronizationStage
{
    /// <summary>
    /// No synchronization is running.
    /// </summary>
    Idle,

    /// <summary>
    /// Waiting for an available translation server.
    /// </summary>
    WaitingForServer,

    /// <summary>
    /// Refreshing known sources.
    /// </summary>
    RefreshingSources,

    /// <summary>
    /// Loading existing translations.
    /// </summary>
    LoadingTranslations,

    /// <summary>
    /// Computing the workload.
    /// </summary>
    ComputingWorkload,

    /// <summary>
    /// Translating missing or changed phrases.
    /// </summary>
    Translating,

    /// <summary>
    /// Storing results.
    /// </summary>
    StoringResults,

    /// <summary>
    /// The synchronization completed successfully.
    /// </summary>
    Completed,

    /// <summary>
    /// The synchronization failed.
    /// </summary>
    Failed,
}
