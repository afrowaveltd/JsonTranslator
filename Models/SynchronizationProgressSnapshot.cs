namespace JsonTranslator.Models;

/// <summary>
/// Represents the current observable state of a synchronization cycle.
/// </summary>
public sealed class SynchronizationProgressSnapshot
{
    /// <summary>
    /// Gets or sets the current synchronization stage.
    /// </summary>
    public SynchronizationStage Stage { get; set; } = SynchronizationStage.Idle;

    /// <summary>
    /// Gets or sets the current status message.
    /// </summary>
    public string Message { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the total number of phrases scheduled for addition or update.
    /// </summary>
    public int TotalToAdd { get; set; }

    /// <summary>
    /// Gets or sets the total number of phrases scheduled for removal.
    /// </summary>
    public int TotalToRemove { get; set; }

    /// <summary>
    /// Gets or sets the number of translated phrases currently known.
    /// </summary>
    public int ProcessedToAdd { get; set; }

    /// <summary>
    /// Gets or sets the total number of translation files that will be stored.
    /// </summary>
    public int TotalStores { get; set; }

    /// <summary>
    /// Gets or sets the number of stored translation files currently known.
    /// </summary>
    public int ProcessedStores { get; set; }

    /// <summary>
    /// Gets or sets the cycle start time.
    /// </summary>
    public DateTimeOffset? StartedAt { get; set; }

    /// <summary>
    /// Gets or sets the cycle finish time.
    /// </summary>
    public DateTimeOffset? FinishedAt { get; set; }
}
