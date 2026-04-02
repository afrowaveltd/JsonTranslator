namespace JsonTranslator.Services;

/// <summary>
/// Defines storage operations for local translation files.
/// </summary>
public interface IFileService
{
    /// <summary>
    /// Checks whether the default language file exists.
    /// </summary>
    /// <param name="folder">The folder path.</param>
    /// <param name="defaultLanguage">The default language code.</param>
    /// <returns><see langword="true"/> when the file exists; otherwise <see langword="false"/>.</returns>
    Task<bool> CheckIfDefaultExistsAsync(string folder, string defaultLanguage);

    /// <summary>
    /// Checks whether a language file exists.
    /// </summary>
    /// <param name="folder">The folder path.</param>
    /// <param name="languageId">The language code.</param>
    /// <returns><see langword="true"/> when the file exists; otherwise <see langword="false"/>.</returns>
    Task<bool> CheckIfFileExistsAsync(string folder, string languageId);

    /// <summary>
    /// Checks whether the legacy <c>old.json</c> snapshot file exists.
    /// </summary>
    /// <param name="folder">The folder path.</param>
    /// <returns><see langword="true"/> when the file exists; otherwise <see langword="false"/>.</returns>
    Task<bool> CheckIfOldExistsAsync(string folder);

    /// <summary>
    /// Loads the translation dictionary for a language.
    /// </summary>
    /// <param name="folder">The folder path.</param>
    /// <param name="languageCode">The language code.</param>
    /// <returns>The loaded dictionary or an empty dictionary when the file is missing.</returns>
    Task<Dictionary<string, string>> GetLanguageAsync(string folder, string languageCode);

    /// <summary>
    /// Stores the translation dictionary for a language.
    /// </summary>
    /// <param name="folder">The folder path.</param>
    /// <param name="languageCode">The language code.</param>
    /// <param name="data">The translated values to persist.</param>
    /// <returns>A task that completes when the write finishes.</returns>
    Task StoreLanguageAsync(string folder, string languageCode, Dictionary<string, string> data);
}