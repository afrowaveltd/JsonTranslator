using JsonTranslator.Models;

namespace JsonTranslator.Services;

/// <summary>
/// Defines storage operations for FTP-hosted translation files.
/// </summary>
public interface IFtpService
{
    /// <summary>
    /// Checks whether the default language file exists on FTP.
    /// </summary>
    /// <param name="ftp">The FTP settings.</param>
    /// <param name="folder">The remote folder.</param>
    /// <param name="defaultLanguage">The default language code.</param>
    /// <returns><see langword="true"/> when the file exists; otherwise <see langword="false"/>.</returns>
    Task<bool> CheckIfDefaultExistsAsync(FTP ftp, string folder, string defaultLanguage);

    /// <summary>
    /// Checks whether a language file exists on FTP.
    /// </summary>
    /// <param name="ftp">The FTP settings.</param>
    /// <param name="folder">The remote folder.</param>
    /// <param name="languageId">The language code.</param>
    /// <returns><see langword="true"/> when the file exists; otherwise <see langword="false"/>.</returns>
    Task<bool> CheckIfFileExistsAsync(FTP ftp, string folder, string languageId);

    /// <summary>
    /// Checks whether the legacy <c>old.json</c> snapshot file exists on FTP.
    /// </summary>
    /// <param name="ftp">The FTP settings.</param>
    /// <param name="folder">The remote folder.</param>
    /// <returns><see langword="true"/> when the file exists; otherwise <see langword="false"/>.</returns>
    Task<bool> CheckIfOldExistsAsync(FTP ftp, string folder);

    /// <summary>
    /// Loads the translation dictionary for a language from FTP.
    /// </summary>
    /// <param name="ftp">The FTP settings.</param>
    /// <param name="folder">The remote folder.</param>
    /// <param name="languageCode">The language code.</param>
    /// <returns>The loaded dictionary or an empty dictionary when the file is missing.</returns>
    Task<Dictionary<string, string>> GetLanguageAsync(FTP ftp, string folder, string languageCode);

    /// <summary>
    /// Stores the translation dictionary for a language on FTP.
    /// </summary>
    /// <param name="ftp">The FTP settings.</param>
    /// <param name="folder">The remote folder.</param>
    /// <param name="languageCode">The language code.</param>
    /// <param name="data">The translated values to persist.</param>
    /// <returns>A task that completes when the upload finishes.</returns>
    Task StoreLanguageAsync(FTP ftp, string folder, string languageCode, Dictionary<string, string> data);
}