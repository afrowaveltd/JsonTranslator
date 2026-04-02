using JsonTranslator;
using JsonTranslator.Models;
using JsonTranslator.Services;
using Microsoft.Extensions.Logging;
using NSubstitute;

namespace JsonTranslator.Tests;

public sealed class WorkerTests
{
    [Fact]
    public async Task StartAsync_TriggersSynchronizationService()
    {
        ITranslationSynchronizationService synchronizationService = Substitute.For<ITranslationSynchronizationService>();
        ServiceSettings settings = new()
        {
            DefaultLanguage = "en",
            PollInterval = TimeSpan.FromMinutes(1),
            Servers = [new Servers { Address = "https://server.example" }],
        };

        using Worker worker = new(
            Substitute.For<ILogger<Worker>>(),
            synchronizationService,
            new TestOptionsMonitor<ServiceSettings>(settings));

        await worker.StartAsync(CancellationToken.None);
        await Task.Delay(150);
        await worker.StopAsync(CancellationToken.None);

        await synchronizationService.Received(1).RunCycleAsync(Arg.Any<CancellationToken>());
    }
}
