using System.Diagnostics;
using JsonTranslator.Models;
using JsonTranslator.Services;
using Microsoft.Extensions.Options;

namespace JsonTranslator;

/// <summary>
/// Periodically synchronizes source translation files with the configured translation servers.
/// </summary>
public sealed class Worker : BackgroundService
{
    private readonly ILogger<Worker> _logger;
    private readonly ITranslationSynchronizationService _synchronizationService;
    private readonly IOptionsMonitor<ServiceSettings> _settingsMonitor;

    /// <summary>
    /// Initializes a new instance of the <see cref="Worker"/> class.
    /// </summary>
    /// <param name="logger">The logger.</param>
    /// <param name="synchronizationService">The synchronization service.</param>
    /// <param name="settingsMonitor">The runtime settings monitor.</param>
    public Worker(
        ILogger<Worker> logger,
        ITranslationSynchronizationService synchronizationService,
        IOptionsMonitor<ServiceSettings> settingsMonitor)
    {
        _logger = logger;
        _synchronizationService = synchronizationService;
        _settingsMonitor = settingsMonitor;
    }

    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("JsonTranslator worker started.");

        while (!stoppingToken.IsCancellationRequested)
        {
            await RunCycleSafelyAsync(stoppingToken);
            TimeSpan delay = _settingsMonitor.CurrentValue.PollInterval;
            _logger.LogInformation("Next synchronization cycle will run in {PollInterval}.", delay);
            await Task.Delay(delay, stoppingToken);
        }
    }

    private async Task RunCycleSafelyAsync(CancellationToken cancellationToken)
    {
        try
        {
            await _synchronizationService.RunCycleAsync(cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            _logger.LogInformation("Synchronization cycle cancelled.");
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Synchronization cycle failed.");
        }
    }
}