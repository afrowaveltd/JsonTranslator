using JsonTranslator.Models;

namespace JsonTranslator.Services;

/// <summary>
/// Defines operations for discovering languages and translating phrases through external servers.
/// </summary>
public interface IApiService
{
    /// <summary>
    /// Gets the languages supported by the configured translation servers.
    /// </summary>
    /// <param name="cancellationToken">A token used to cancel the operation.</param>
    /// <returns>The supported languages.</returns>
    Task<IReadOnlyList<Language>> GetLanguagesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Translates the provided phrases.
    /// </summary>
    /// <param name="phrases">The phrases to translate.</param>
    /// <param name="cancellationToken">A token used to cancel the operation.</param>
    /// <returns>The translated dictionaries grouped by source and language.</returns>
    Task<IReadOnlyList<TranslationBulk>> TranslateAsync(IReadOnlyCollection<Translation> phrases, CancellationToken cancellationToken);

    /// <summary>
    /// Tests whether any configured translation server is available.
    /// </summary>
    /// <param name="cancellationToken">A token used to cancel the operation.</param>
    /// <returns><see langword="true"/> when a server is reachable; otherwise <see langword="false"/>.</returns>
    Task<bool> TestServerAsync(CancellationToken cancellationToken = default);
}