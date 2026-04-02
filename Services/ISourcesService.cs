using JsonTranslator.Models;

namespace JsonTranslator.Services;

/// <summary>
/// Defines source discovery, workload computation, and persistence operations.
/// </summary>
public interface ISourcesService
{
    /// <summary>
    /// Refreshes the available source inventory.
    /// </summary>
    /// <param name="cancellationToken">A token used to cancel the operation.</param>
    /// <returns>A task that completes when the refresh finishes.</returns>
    Task RefreshSourcesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Loads every translation dictionary required by the current sources.
    /// </summary>
    /// <param name="cancellationToken">A token used to cancel the operation.</param>
    /// <returns>The loaded dictionaries.</returns>
    Task<IReadOnlyList<TranslationBulk>> GetAllTranslationsAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Computes the translation workload for the current sources.
    /// </summary>
    /// <param name="cancellationToken">A token used to cancel the operation.</param>
    /// <returns>The phrases to add and remove.</returns>
    Task<TranslationWorkload> GetWorkloadAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Stores the updated translation dictionaries.
    /// </summary>
    /// <param name="toStore">The dictionaries to persist.</param>
    /// <param name="cancellationToken">A token used to cancel the operation.</param>
    /// <returns>A task that completes when all stores finish.</returns>
    Task StoreResultsAsync(IReadOnlyCollection<TranslationBulk> toStore, CancellationToken cancellationToken = default);
}