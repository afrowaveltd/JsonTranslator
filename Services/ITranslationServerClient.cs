using JsonTranslator.Models;

namespace JsonTranslator.Services;

/// <summary>
/// Defines low-level HTTP calls to translation servers.
/// </summary>
public interface ITranslationServerClient
{
    /// <summary>
    /// Gets the languages supported by a server.
    /// </summary>
    /// <param name="server">The server configuration.</param>
    /// <param name="cancellationToken">A token used to cancel the operation.</param>
    /// <returns>The supported languages, or <see langword="null"/> when the server does not respond with a valid payload.</returns>
    Task<IReadOnlyList<Language>?> GetLanguagesAsync(Servers server, CancellationToken cancellationToken = default);

    /// <summary>
    /// Sends one translation request to a server.
    /// </summary>
    /// <param name="server">The server configuration.</param>
    /// <param name="request">The request payload.</param>
    /// <param name="cancellationToken">A token used to cancel the operation.</param>
    /// <returns>The translated response, or <see langword="null"/> when the server call fails.</returns>
    Task<ApiTranslateResponse?> TranslateAsync(Servers server, TranslationRequestModel request, CancellationToken cancellationToken = default);
}
