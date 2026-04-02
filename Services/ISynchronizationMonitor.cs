using JsonTranslator.Models;

namespace JsonTranslator.Services;

/// <summary>
/// Exposes the latest synchronization progress for worker and TUI consumers.
/// </summary>
public interface ISynchronizationMonitor
{
    /// <summary>
    /// Gets the latest synchronization snapshot.
    /// </summary>
    SynchronizationProgressSnapshot Current { get; }

    /// <summary>
    /// Replaces the current synchronization snapshot.
    /// </summary>
    /// <param name="snapshot">The new snapshot.</param>
    void Update(SynchronizationProgressSnapshot snapshot);
}
