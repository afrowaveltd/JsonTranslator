using JsonTranslator.Models;
using Microsoft.Extensions.Options;

namespace JsonTranslator.Services;

/// <summary>
/// Discovers available translation sources, computes the synchronization workload, and stores results.
/// </summary>
public sealed class SourcesService : ISourcesService
{
    private readonly ILogger<SourcesService> _logger;
    private readonly IFileService _fileService;
    private readonly IFtpService _ftpService;
    private readonly IApiService _apiService;
    private readonly IOptionsMonitor<ServiceSettings> _settingsMonitor;
    private IReadOnlyList<Language> _allLanguages = [];
    private IReadOnlyList<Source> _availableSources = [];

    /// <summary>
    /// Initializes a new instance of the <see cref="SourcesService"/> class.
    /// </summary>
    /// <param name="logger">The logger.</param>
    /// <param name="fileService">The local file service.</param>
    /// <param name="ftpService">The FTP service.</param>
    /// <param name="apiService">The translation API service.</param>
    /// <param name="settingsMonitor">The runtime settings monitor.</param>
    public SourcesService(
        ILogger<SourcesService> logger,
        IFileService fileService,
        IFtpService ftpService,
        IApiService apiService,
        IOptionsMonitor<ServiceSettings> settingsMonitor)
    {
        _logger = logger;
        _fileService = fileService;
        _ftpService = ftpService;
        _apiService = apiService;
        _settingsMonitor = settingsMonitor;
    }

    /// <inheritdoc />
    public async Task RefreshSourcesAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _allLanguages = await _apiService.GetLanguagesAsync(cancellationToken);
        _availableSources = await LoadSourcesAsync();
        _logger.LogInformation("Loaded {SourceCount} translation sources.", _availableSources.Count);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<TranslationBulk>> GetAllTranslationsAsync(CancellationToken cancellationToken = default)
    {
        await EnsureInitializedAsync(cancellationToken);

        List<TranslationBulk> result = [];
        foreach (Source source in _availableSources)
        {
            cancellationToken.ThrowIfCancellationRequested();
            result.AddRange(await GetTranslationsForSourceAsync(source));
        }

        return result;
    }

    /// <inheritdoc />
    public async Task<TranslationWorkload> GetWorkloadAsync(CancellationToken cancellationToken = default)
    {
        await EnsureInitializedAsync(cancellationToken);
        ServiceSettings settings = _settingsMonitor.CurrentValue;

        List<Translation> toAdd = [];
        List<Translation> toRemove = [];

        foreach (Source source in _availableSources)
        {
            cancellationToken.ThrowIfCancellationRequested();
            List<TranslationBulk> translationsInSource = await GetTranslationsForSourceAsync(source);
            Dictionary<string, TranslationBulk> dictionaries = translationsInSource.ToDictionary(item => item.LanguageId, StringComparer.OrdinalIgnoreCase);

            if (!dictionaries.TryGetValue(settings.DefaultLanguage, out TranslationBulk? defaultTranslationBulk))
            {
                _logger.LogWarning("Default language file is missing for source {Source}.", DescribeSource(source));
                continue;
            }

            Dictionary<string, string> defaultTranslation = defaultTranslationBulk.Dictionary;
            dictionaries.TryGetValue("old", out TranslationBulk? oldTranslationBulk);
            Dictionary<string, string> oldTranslation = oldTranslationBulk?.Dictionary ?? [];

            Dictionary<string, string> changedEntries = defaultTranslation
                .Where(entry => !oldTranslation.TryGetValue(entry.Key, out string? oldValue) || !string.Equals(oldValue, entry.Value, StringComparison.Ordinal))
                .ToDictionary(entry => entry.Key, entry => entry.Value, StringComparer.Ordinal);

            foreach (Language language in GetTargetLanguages(settings))
            {
                Dictionary<string, string> actualDictionary = dictionaries.TryGetValue(language.Code, out TranslationBulk? actualTranslation)
                    ? actualTranslation.Dictionary
                    : [];

                foreach ((string key, string value) in defaultTranslation)
                {
                    if (!actualDictionary.ContainsKey(key))
                    {
                        toAdd.Add(CreateTranslation(source, language.Code, key, value));
                    }
                }

                foreach ((string key, string value) in changedEntries)
                {
                    toAdd.Add(CreateTranslation(source, language.Code, key, value));
                }

                foreach ((string key, string value) in actualDictionary)
                {
                    if (!defaultTranslation.ContainsKey(key))
                    {
                        toRemove.Add(CreateTranslation(source, language.Code, key, value));
                    }
                }
            }
        }

        return new TranslationWorkload
        {
            ToAdd = toAdd
                .DistinctBy(item => new { item.Source, item.Language, item.Phrase })
                .ToList(),
            ToRemove = toRemove
                .DistinctBy(item => new { item.Source, item.Language, item.Phrase })
                .ToList(),
        };
    }

    /// <inheritdoc />
    public async Task StoreResultsAsync(IReadOnlyCollection<TranslationBulk> toStore, CancellationToken cancellationToken = default)
    {
        foreach (TranslationBulk item in toStore)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (item.Source.SourceType == Sources.Folder)
            {
                await _fileService.StoreLanguageAsync(item.Source.File, item.LanguageId, item.Dictionary);
                continue;
            }

            if (item.Source.FtpSettings is not null)
            {
                await _ftpService.StoreLanguageAsync(item.Source.FtpSettings, item.Source.FTPFolder, item.LanguageId, item.Dictionary);
            }
        }
    }

    private async Task EnsureInitializedAsync(CancellationToken cancellationToken)
    {
        if (_availableSources.Count == 0 || _allLanguages.Count == 0)
        {
            await RefreshSourcesAsync(cancellationToken);
        }
    }

    private async Task<IReadOnlyList<Source>> LoadSourcesAsync()
    {
        ServiceSettings settings = _settingsMonitor.CurrentValue;
        List<Source> result = [];

        foreach (string folder in settings.Folders.Where(folder => !string.IsNullOrWhiteSpace(folder)))
        {
            if (await _fileService.CheckIfDefaultExistsAsync(folder, settings.DefaultLanguage))
            {
                result.Add(new Source
                {
                    File = folder,
                    SourceType = Sources.Folder,
                });
            }
        }

        foreach (FTP ftp in settings.FTPs)
        {
            foreach (string folder in ftp.Folder.Where(folder => !string.IsNullOrWhiteSpace(folder)))
            {
                if (await _ftpService.CheckIfDefaultExistsAsync(ftp, folder, settings.DefaultLanguage))
                {
                    result.Add(new Source
                    {
                        FtpSettings = ftp,
                        FTPFolder = folder,
                        SourceType = Sources.Ftp,
                    });
                }
            }
        }

        return result;
    }

    private async Task<List<TranslationBulk>> GetTranslationsForSourceAsync(Source source)
    {
        List<TranslationBulk> translationBulks = [];
        foreach (string languageCode in BuildLanguageCodesToLoad())
        {
            Dictionary<string, string> dictionary = source.SourceType switch
            {
                Sources.Folder => await _fileService.GetLanguageAsync(source.File, languageCode),
                Sources.Ftp when source.FtpSettings is not null => await _ftpService.GetLanguageAsync(source.FtpSettings, source.FTPFolder, languageCode),
                _ => [],
            };

            translationBulks.Add(new TranslationBulk
            {
                Source = source,
                LanguageId = languageCode,
                Dictionary = dictionary,
            });
        }

        return translationBulks;
    }

    private IReadOnlyList<Language> GetTargetLanguages(ServiceSettings settings)
    {
        HashSet<string> ignoredLanguages = new(settings.IgnoreLanguages, StringComparer.OrdinalIgnoreCase)
        {
            settings.DefaultLanguage,
        };

        return _allLanguages
            .Where(language => !string.IsNullOrWhiteSpace(language.Code))
            .Where(language => !ignoredLanguages.Contains(language.Code))
            .ToList();
    }

    private IEnumerable<string> BuildLanguageCodesToLoad()
    {
        ServiceSettings settings = _settingsMonitor.CurrentValue;
        HashSet<string> codes = new(StringComparer.OrdinalIgnoreCase)
        {
            settings.DefaultLanguage,
            "old",
        };

        foreach (Language language in GetTargetLanguages(settings))
        {
            codes.Add(language.Code);
        }

        return codes;
    }

    private static Translation CreateTranslation(Source source, string languageCode, string key, string value)
        => new()
        {
            Source = source,
            Language = languageCode,
            Phrase = key,
            Text = value,
        };

    private static string DescribeSource(Source source)
        => source.SourceType == Sources.Ftp ? source.FTPFolder : source.File;
}