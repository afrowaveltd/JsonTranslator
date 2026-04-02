using System.Collections.Concurrent;
using System.Threading;
using JsonTranslator.Models;
using Microsoft.Extensions.Options;

namespace JsonTranslator.Services;

/// <summary>
/// Coordinates language discovery and phrase translation across configured servers.
/// </summary>
public sealed class ApiService : IApiService
{
    private readonly ITranslationServerClient _translationServerClient;
    private readonly ILogger<ApiService> _logger;
    private readonly IOptionsMonitor<ServiceSettings> _settingsMonitor;
    private int _serverCursor = -1;

    /// <summary>
    /// Initializes a new instance of the <see cref="ApiService"/> class.
    /// </summary>
    /// <param name="translationServerClient">The low-level translation server client.</param>
    /// <param name="settingsMonitor">The runtime settings monitor.</param>
    /// <param name="logger">The logger.</param>
    public ApiService(ITranslationServerClient translationServerClient, IOptionsMonitor<ServiceSettings> settingsMonitor, ILogger<ApiService> logger)
    {
        _translationServerClient = translationServerClient;
        _logger = logger;
        _settingsMonitor = settingsMonitor;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Language>> GetLanguagesAsync(CancellationToken cancellationToken = default)
    {
        foreach (Servers server in EnumerateServers())
        {
            IReadOnlyList<Language>? response = await _translationServerClient.GetLanguagesAsync(server, cancellationToken);
            if (response is { Count: > 0 })
            {
                return response;
            }
        }

        return [];
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<TranslationBulk>> TranslateAsync(IReadOnlyCollection<Translation> phrases, CancellationToken cancellationToken)
    {
        if (phrases.Count == 0)
        {
            return [];
        }

        ServiceSettings settings = _settingsMonitor.CurrentValue;
        ConcurrentBag<Translation> translatedPhrases = [];
        ParallelOptions parallelOptions = new()
        {
            CancellationToken = cancellationToken,
            MaxDegreeOfParallelism = Math.Max(1, settings.Servers.Length * 2),
        };

        await Parallel.ForEachAsync(phrases, parallelOptions, async (phrase, token) =>
        {
            Translation? translated = await TranslatePhraseAsync(phrase, token);
            if (translated is not null)
            {
                translatedPhrases.Add(translated);
            }
        });

        List<TranslationBulk> result = translatedPhrases
            .GroupBy(static item => new { item.Source, item.Language })
            .Select(group => new TranslationBulk
            {
                Source = group.Key.Source,
                LanguageId = group.Key.Language,
                Dictionary = group.ToDictionary(item => item.Phrase, item => item.Text, StringComparer.Ordinal),
            })
            .OrderBy(item => item.LanguageId, StringComparer.Ordinal)
            .ToList();

        _logger.LogInformation("Translated {TranslatedCount} of {RequestedCount} phrases.", result.Sum(item => item.Dictionary.Count), phrases.Count);
        return result;
    }

    /// <inheritdoc />
    public async Task<bool> TestServerAsync(CancellationToken cancellationToken = default)
    {
        foreach (Servers server in EnumerateServers())
        {
            IReadOnlyList<Language>? response = await _translationServerClient.GetLanguagesAsync(server, cancellationToken);
            if (response is { Count: > 0 })
            {
                return true;
            }
        }

        return false;
    }

    private async Task<Translation?> TranslatePhraseAsync(Translation phrase, CancellationToken cancellationToken)
    {
        foreach (Servers server in EnumerateServers())
        {
            TranslationRequestModel request = CreateRequest(phrase, server, phrase.Text);
            ApiTranslateResponse? response = await _translationServerClient.TranslateAsync(server, request, cancellationToken);
            string translatedText = response?.GetBestTranslation() ?? string.Empty;

            if (string.IsNullOrWhiteSpace(translatedText))
            {
                continue;
            }

            if (string.Equals(translatedText, phrase.Text, StringComparison.Ordinal) && !string.IsNullOrWhiteSpace(phrase.Text))
            {
                string lowered = phrase.Text.ToLowerInvariant();
                if (!string.Equals(lowered, phrase.Text, StringComparison.Ordinal))
                {
                    ApiTranslateResponse? fallback = await _translationServerClient.TranslateAsync(server, CreateRequest(phrase, server, lowered), cancellationToken);
                    string fallbackText = fallback?.GetBestTranslation() ?? string.Empty;
                    if (!string.IsNullOrWhiteSpace(fallbackText))
                    {
                        translatedText = fallbackText;
                    }
                }
            }

            return new Translation
            {
                Source = phrase.Source,
                Phrase = phrase.Phrase,
                Language = phrase.Language,
                Text = translatedText,
            };
        }

        _logger.LogWarning("Phrase {PhraseKey} for language {Language} could not be translated by any configured server.", phrase.Phrase, phrase.Language);
        return null;
    }

    private TranslationRequestModel CreateRequest(Translation phrase, Servers server, string text)
    {
        ServiceSettings settings = _settingsMonitor.CurrentValue;
        return new TranslationRequestModel
        {
            Text = text,
            Source = settings.DefaultLanguage,
            Target = phrase.Language,
            Alternatives = settings.PreferredAlternatives,
            ApiKey = server.UseKey ? server.Key : string.Empty,
        };
    }

    private IEnumerable<Servers> EnumerateServers()
    {
        ServiceSettings settings = _settingsMonitor.CurrentValue;
        if (settings.Servers.Length == 0)
        {
            yield break;
        }

        int startIndex = Math.Abs(Interlocked.Increment(ref _serverCursor));
        for (int index = 0; index < settings.Servers.Length; index++)
        {
            yield return settings.Servers[(startIndex + index) % settings.Servers.Length];
        }
    }
}