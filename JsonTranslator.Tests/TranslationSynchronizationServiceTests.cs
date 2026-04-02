using JsonTranslator.Models;
using JsonTranslator.Services;
using Microsoft.Extensions.Logging;
using NSubstitute;

namespace JsonTranslator.Tests;

public sealed class TranslationSynchronizationServiceTests
{
    [Fact]
    public async Task RunCycleAsync_RefreshesOldSnapshotPerSource()
    {
        IApiService apiService = Substitute.For<IApiService>();
        ISourcesService sourcesService = Substitute.For<ISourcesService>();
        SynchronizationMonitor monitor = new();
        ServiceSettings settings = new()
        {
            DefaultLanguage = "en",
            PollInterval = TimeSpan.FromMinutes(1),
            Servers = [new Servers { Address = "https://server.example" }],
        };

        Source sourceA = new() { SourceType = Sources.Folder, File = "folder-a" };
        Source sourceB = new() { SourceType = Sources.Folder, File = "folder-b" };

        List<TranslationBulk> allTranslations =
        [
            new TranslationBulk { Source = sourceA, LanguageId = "en", Dictionary = new Dictionary<string, string> { ["hello"] = "Hello A" } },
            new TranslationBulk { Source = sourceA, LanguageId = "old", Dictionary = new Dictionary<string, string>() },
            new TranslationBulk { Source = sourceB, LanguageId = "en", Dictionary = new Dictionary<string, string> { ["hello"] = "Hello B" } },
            new TranslationBulk { Source = sourceB, LanguageId = "old", Dictionary = new Dictionary<string, string>() },
        ];

        apiService.TestServerAsync(Arg.Any<CancellationToken>()).Returns(Task.FromResult(true));
        sourcesService.GetAllTranslationsAsync(Arg.Any<CancellationToken>()).Returns(Task.FromResult<IReadOnlyList<TranslationBulk>>(allTranslations));
        sourcesService.GetWorkloadAsync(Arg.Any<CancellationToken>()).Returns(Task.FromResult(new TranslationWorkload()));
        apiService.TranslateAsync(Arg.Any<IReadOnlyCollection<Translation>>(), Arg.Any<CancellationToken>()).Returns(Task.FromResult<IReadOnlyList<TranslationBulk>>([]));

        TranslationSynchronizationService service = new(
            Substitute.For<ILogger<TranslationSynchronizationService>>(),
            apiService,
            sourcesService,
            new TestOptionsMonitor<ServiceSettings>(settings),
            monitor);

        await service.RunCycleAsync(CancellationToken.None);

        await sourcesService.Received(1).RefreshSourcesAsync(Arg.Any<CancellationToken>());
        await sourcesService.Received(1).StoreResultsAsync(Arg.Is<IReadOnlyCollection<TranslationBulk>>(items =>
            items.Single(item => item.Source == sourceA && item.LanguageId == "old").Dictionary["hello"] == "Hello A"
            && items.Single(item => item.Source == sourceB && item.LanguageId == "old").Dictionary["hello"] == "Hello B"),
            Arg.Any<CancellationToken>());
        Assert.Equal(SynchronizationStage.Completed, monitor.Current.Stage);
    }
}
