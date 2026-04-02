using JsonTranslator.Models;

namespace JsonTranslator.Services;

/// <summary>
/// Stores the latest synchronization snapshot in memory.
/// </summary>
public sealed class SynchronizationMonitor : ISynchronizationMonitor
{
    private readonly object _syncRoot = new();
    private SynchronizationProgressSnapshot _current = new();

    /// <inheritdoc />
    public SynchronizationProgressSnapshot Current
    {
        get
        {
            lock (_syncRoot)
            {
                return Clone(_current);
            }
        }
    }

    /// <inheritdoc />
    public void Update(SynchronizationProgressSnapshot snapshot)
    {
        lock (_syncRoot)
        {
            _current = Clone(snapshot);
        }
    }

    private static SynchronizationProgressSnapshot Clone(SynchronizationProgressSnapshot snapshot)
        => new()
        {
            Stage = snapshot.Stage,
            Message = snapshot.Message,
            TotalToAdd = snapshot.TotalToAdd,
            TotalToRemove = snapshot.TotalToRemove,
            ProcessedToAdd = snapshot.ProcessedToAdd,
            TotalStores = snapshot.TotalStores,
            ProcessedStores = snapshot.ProcessedStores,
            StartedAt = snapshot.StartedAt,
            FinishedAt = snapshot.FinishedAt,
        };
}
