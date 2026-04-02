using System.Diagnostics;
using JsonTranslator.Models;
using Microsoft.Extensions.Options;

namespace JsonTranslator.Services;

/// <summary>
/// Executes a full translation synchronization cycle.
/// </summary>
public sealed class TranslationSynchronizationService : ITranslationSynchronizationService
{
    private readonly ILogger<TranslationSynchronizationService> _logger;
    private readonly IApiService _apiService;
    private readonly ISourcesService _sourcesService;
    private readonly IOptionsMonitor<ServiceSettings> _settingsMonitor;
    private readonly ISynchronizationMonitor _synchronizationMonitor;

    /// <summary>
    /// Initializes a new instance of the <see cref="TranslationSynchronizationService"/> class.
    /// </summary>
    /// <param name="logger">The logger.</param>
    /// <param name="apiService">The translation API service.</param>
    /// <param name="sourcesService">The source service.</param>
    /// <param name="settingsMonitor">The runtime settings monitor.</param>
    /// <param name="synchronizationMonitor">The synchronization monitor.</param>
    public TranslationSynchronizationService(
        ILogger<TranslationSynchronizationService> logger,
        IApiService apiService,
        ISourcesService sourcesService,
        IOptionsMonitor<ServiceSettings> settingsMonitor,
        ISynchronizationMonitor synchronizationMonitor)
    {
        _logger = logger;
        _apiService = apiService;
        _sourcesService = sourcesService;
        _settingsMonitor = settingsMonitor;
        _synchronizationMonitor = synchronizationMonitor;
    }

    /// <inheritdoc />
    public async Task RunCycleAsync(CancellationToken cancellationToken)
    {
        Stopwatch stopwatch = Stopwatch.StartNew();
        SynchronizationProgressSnapshot snapshot = new()
        {
            Stage = SynchronizationStage.WaitingForServer,
            Message = "Čekám na dostupný překladový server.",
            StartedAt = DateTimeOffset.Now,
        };
        _synchronizationMonitor.Update(snapshot);
        _logger.LogInformation("Starting translation synchronization cycle.");

        try
        {
            await WaitForAvailableServerAsync(cancellationToken);

            snapshot.Stage = SynchronizationStage.RefreshingSources;
            snapshot.Message = "Obnovuji zdroje.";
            _synchronizationMonitor.Update(snapshot);
            await _sourcesService.RefreshSourcesAsync(cancellationToken);

            snapshot.Stage = SynchronizationStage.LoadingTranslations;
            snapshot.Message = "Načítám existující překlady.";
            _synchronizationMonitor.Update(snapshot);
            IReadOnlyList<TranslationBulk> allTranslations = await _sourcesService.GetAllTranslationsAsync(cancellationToken);

            snapshot.Stage = SynchronizationStage.ComputingWorkload;
            snapshot.Message = "Počítám změny.";
            _synchronizationMonitor.Update(snapshot);
            TranslationWorkload workload = await _sourcesService.GetWorkloadAsync(cancellationToken);
            snapshot.TotalToAdd = workload.ToAdd.Count;
            snapshot.TotalToRemove = workload.ToRemove.Count;
            snapshot.TotalStores = allTranslations.Count;

            _logger.LogInformation(
                "Prepared workload with {ToAddCount} phrases to add/update and {ToRemoveCount} phrases to remove.",
                workload.ToAdd.Count,
                workload.ToRemove.Count);

            snapshot.Stage = SynchronizationStage.Translating;
            snapshot.Message = workload.ToAdd.Count == 0
                ? "Není co překládat."
                : $"Překládám {workload.ToAdd.Count} položek.";
            _synchronizationMonitor.Update(snapshot);
            IReadOnlyList<TranslationBulk> translated = workload.ToAdd.Count == 0
                ? []
                : await _apiService.TranslateAsync(workload.ToAdd, cancellationToken);
            snapshot.ProcessedToAdd = translated.Sum(item => item.Dictionary.Count);

            MergeTranslations(allTranslations, translated, workload, _settingsMonitor.CurrentValue.DefaultLanguage, _logger);

            snapshot.Stage = SynchronizationStage.StoringResults;
            snapshot.Message = $"Ukládám {allTranslations.Count} souborů s překlady.";
            snapshot.ProcessedStores = 0;
            _synchronizationMonitor.Update(snapshot);
            await _sourcesService.StoreResultsAsync(allTranslations, cancellationToken);
            snapshot.ProcessedStores = allTranslations.Count;

            stopwatch.Stop();
            snapshot.Stage = SynchronizationStage.Completed;
            snapshot.Message = $"Synchronizace dokončena za {stopwatch.Elapsed}.";
            snapshot.FinishedAt = DateTimeOffset.Now;
            _synchronizationMonitor.Update(snapshot);
            _logger.LogInformation("Synchronization cycle finished in {ElapsedMs} ms.", stopwatch.ElapsedMilliseconds);
        }
        catch (Exception exception)
        {
            stopwatch.Stop();
            snapshot.Stage = SynchronizationStage.Failed;
            snapshot.Message = exception.Message;
            snapshot.FinishedAt = DateTimeOffset.Now;
            _synchronizationMonitor.Update(snapshot);
            throw;
        }
    }

    private async Task WaitForAvailableServerAsync(CancellationToken cancellationToken)
    {
        while (!await _apiService.TestServerAsync(cancellationToken))
        {
            _logger.LogWarning("No translation server is currently available. Retrying in 5 seconds.");
            _synchronizationMonitor.Update(new SynchronizationProgressSnapshot
            {
                Stage = SynchronizationStage.WaitingForServer,
                Message = "Server není dostupný, opakuji pokus za 5 sekund.",
                StartedAt = _synchronizationMonitor.Current.StartedAt ?? DateTimeOffset.Now,
            });
            await Task.Delay(TimeSpan.FromSeconds(5), cancellationToken);
        }
    }

    private static void MergeTranslations(
        IReadOnlyList<TranslationBulk> allTranslations,
        IReadOnlyList<TranslationBulk> translated,
        TranslationWorkload workload,
        string defaultLanguage,
        ILogger logger)
    {
        foreach (TranslationBulk translation in translated)
        {
            TranslationBulk? target = allTranslations.FirstOrDefault(item => item.Source == translation.Source && string.Equals(item.LanguageId, translation.LanguageId, StringComparison.OrdinalIgnoreCase));
            if (target is null)
            {
                continue;
            }

            foreach ((string key, string value) in translation.Dictionary)
            {
                target.Dictionary[key] = value;
            }
        }

        foreach (TranslationBulk translation in allTranslations)
        {
            IEnumerable<Translation> toRemove = workload.ToRemove.Where(item => item.Source == translation.Source && string.Equals(item.Language, translation.LanguageId, StringComparison.OrdinalIgnoreCase));
            foreach (Translation item in toRemove)
            {
                if (!translation.Dictionary.Remove(item.Phrase))
                {
                    logger.LogDebug("Phrase {PhraseKey} was already missing in language {LanguageId}.", item.Phrase, translation.LanguageId);
                }
            }
        }

        foreach (Source source in allTranslations.Select(item => item.Source).Distinct())
        {
            TranslationBulk? oldSnapshot = allTranslations.FirstOrDefault(item => item.Source == source && string.Equals(item.LanguageId, "old", StringComparison.OrdinalIgnoreCase));
            TranslationBulk? defaultTranslation = allTranslations.FirstOrDefault(item => item.Source == source && string.Equals(item.LanguageId, defaultLanguage, StringComparison.OrdinalIgnoreCase));

            if (oldSnapshot is not null && defaultTranslation is not null)
            {
                oldSnapshot.Dictionary = new Dictionary<string, string>(defaultTranslation.Dictionary, StringComparer.Ordinal);
            }
        }
    }
}
