namespace JsonTranslator.Services;

/// <summary>
/// Defines the main translation synchronization workflow.
/// </summary>
public interface ITranslationSynchronizationService
{
    /// <summary>
    /// Runs one synchronization cycle.
    /// </summary>
    /// <param name="cancellationToken">A token used to cancel the operation.</param>
    /// <returns>A task that completes when the synchronization cycle finishes.</returns>
    Task RunCycleAsync(CancellationToken cancellationToken);
}
