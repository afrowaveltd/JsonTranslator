using JsonTranslator.Models;
using JsonTranslator.Services;
using Microsoft.Extensions.Logging;
using NSubstitute;

namespace JsonTranslator.Tests;

public sealed class SourcesServiceTests
{
    [Fact]
    public async Task GetWorkloadAsync_ReturnsExpectedAddsAndRemovals()
    {
        IFileService fileService = Substitute.For<IFileService>();
        IFtpService ftpService = Substitute.For<IFtpService>();
        IApiService apiService = Substitute.For<IApiService>();
        ServiceSettings settings = new()
        {
            DefaultLanguage = "en",
            Folders = ["translations"],
            Servers = [new Servers { Address = "https://server.example" }],
        };

        apiService.GetLanguagesAsync(Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<IReadOnlyList<Language>>([
                new Language { Code = "en", Name = "English" },
                new Language { Code = "cs", Name = "Czech" },
                new Language { Code = "de", Name = "German" },
            ]));

        fileService.CheckIfDefaultExistsAsync("translations", "en").Returns(Task.FromResult(true));
        fileService.GetLanguageAsync("translations", "en")
            .Returns(Task.FromResult(new Dictionary<string, string>
            {
                ["hello"] = "Hello",
                ["bye"] = "Bye",
            }));
        fileService.GetLanguageAsync("translations", "old")
            .Returns(Task.FromResult(new Dictionary<string, string>
            {
                ["hello"] = "Hello old",
            }));
        fileService.GetLanguageAsync("translations", "cs")
            .Returns(Task.FromResult(new Dictionary<string, string>
            {
                ["hello"] = "Ahoj",
                ["obsolete"] = "Zastaralé",
            }));
        fileService.GetLanguageAsync("translations", "de")
            .Returns(Task.FromResult(new Dictionary<string, string>()));

        SourcesService service = new(
            Substitute.For<ILogger<SourcesService>>(),
            fileService,
            ftpService,
            apiService,
            new TestOptionsMonitor<ServiceSettings>(settings));

        await service.RefreshSourcesAsync();
        TranslationWorkload workload = await service.GetWorkloadAsync();

        Assert.Contains(workload.ToAdd, item => item.Language == "cs" && item.Phrase == "hello" && item.Text == "Hello");
        Assert.Contains(workload.ToAdd, item => item.Language == "cs" && item.Phrase == "bye" && item.Text == "Bye");
        Assert.Contains(workload.ToAdd, item => item.Language == "de" && item.Phrase == "hello" && item.Text == "Hello");
        Assert.Contains(workload.ToAdd, item => item.Language == "de" && item.Phrase == "bye" && item.Text == "Bye");
        Assert.Contains(workload.ToRemove, item => item.Language == "cs" && item.Phrase == "obsolete");
    }
}
