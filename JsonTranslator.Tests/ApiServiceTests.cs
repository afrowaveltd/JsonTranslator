using JsonTranslator.Models;
using JsonTranslator.Services;
using Microsoft.Extensions.Logging;
using NSubstitute;

namespace JsonTranslator.Tests;

public sealed class ApiServiceTests
{
    [Fact]
    public async Task TestServerAsync_ReturnsTrue_WhenAnyServerResponds()
    {
        ITranslationServerClient client = Substitute.For<ITranslationServerClient>();
        ServiceSettings settings = CreateSettings();

        client.GetLanguagesAsync(settings.Servers[0], Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<IReadOnlyList<Language>?>(null));
        client.GetLanguagesAsync(settings.Servers[1], Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<IReadOnlyList<Language>?>([new Language { Code = "cs", Name = "Czech" }]));

        ApiService service = CreateService(client, settings);

        bool result = await service.TestServerAsync();

        Assert.True(result);
    }

    [Fact]
    public async Task TranslateAsync_UsesAlternatives_WhenPrimaryTextIsEmpty()
    {
        ITranslationServerClient client = Substitute.For<ITranslationServerClient>();
        ServiceSettings settings = CreateSettings();
        Source source = new() { SourceType = Sources.Folder, File = "translations" };
        Translation phrase = new()
        {
            Source = source,
            Language = "cs",
            Phrase = "hello",
            Text = "Hello",
        };

        client.TranslateAsync(settings.Servers[0], Arg.Any<TranslationRequestModel>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<ApiTranslateResponse?>(new ApiTranslateResponse { Alternatives = ["Ahoj"] }));

        ApiService service = CreateService(client, settings);

        IReadOnlyList<TranslationBulk> result = await service.TranslateAsync([phrase], CancellationToken.None);

        TranslationBulk bulk = Assert.Single(result);
        Assert.Equal("cs", bulk.LanguageId);
        Assert.Equal("Ahoj", bulk.Dictionary["hello"]);
    }

    private static ApiService CreateService(ITranslationServerClient client, ServiceSettings settings)
        => new(client, new TestOptionsMonitor<ServiceSettings>(settings), Substitute.For<ILogger<ApiService>>());

    private static ServiceSettings CreateSettings()
        => new()
        {
            DefaultLanguage = "en",
            Servers =
            [
                new Servers { Address = "https://server-1.example" },
                new Servers { Address = "https://server-2.example" },
            ],
        };
}
