using System.Text.Json;
using JsonTranslator.Helpers;

namespace JsonTranslator.Services;

/// <summary>
/// Provides translation file storage operations for the local file system.
/// </summary>
public sealed class FileService : IFileService
{
    private readonly ILogger<FileService> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="FileService"/> class.
    /// </summary>
    /// <param name="logger">The logger.</param>
    public FileService(ILogger<FileService> logger)
    {
        _logger = logger;
    }

    /// <inheritdoc />
    public Task<bool> CheckIfDefaultExistsAsync(string folder, string defaultLanguage)
        => Task.FromResult(File.Exists(GetLanguagePath(folder, defaultLanguage)));

    /// <inheritdoc />
    public Task<bool> CheckIfOldExistsAsync(string folder)
        => Task.FromResult(File.Exists(GetLanguagePath(folder, "old")));

    /// <inheritdoc />
    public Task<bool> CheckIfFileExistsAsync(string folder, string languageId)
        => Task.FromResult(File.Exists(GetLanguagePath(folder, languageId)));

    /// <inheritdoc />
    public async Task<Dictionary<string, string>> GetLanguageAsync(string folder, string languageCode)
    {
        string path = GetLanguagePath(folder, languageCode);
        if (!File.Exists(path))
        {
            return [];
        }

        try
        {
            await using FileStream stream = File.OpenRead(path);
            Dictionary<string, string>? result = await JsonSerializer.DeserializeAsync<Dictionary<string, string>>(stream, TranslationJson.Default);
            return result ?? [];
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Unable to load translation file {FilePath}.", path);
            return [];
        }
    }

    /// <inheritdoc />
    public async Task StoreLanguageAsync(string folder, string languageCode, Dictionary<string, string> data)
    {
        string path = GetLanguagePath(folder, languageCode);

        try
        {
            Directory.CreateDirectory(folder);
            await using FileStream stream = File.Create(path);
            await JsonSerializer.SerializeAsync(stream, data, TranslationJson.Default);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Unable to store translation file {FilePath}.", path);
        }
    }

    private static string GetLanguagePath(string folder, string languageCode)
        => Path.Combine(folder, $"{languageCode}.json");
}