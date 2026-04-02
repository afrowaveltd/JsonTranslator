using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using JsonTranslator.Models;
using JsonTranslator.Services;
using Microsoft.Extensions.Logging;
using NSubstitute;

namespace JsonTranslator.Tests;

public sealed class TranslationServerClientTests
{
    [Fact]
    public async Task GetLanguagesAsync_ReturnsLanguages_WithTargets_WhenServerRespondsSuccessfully()
    {
        IHttpClientFactory httpClientFactory = Substitute.For<IHttpClientFactory>();
        httpClientFactory.CreateClient(nameof(TranslationServerClient)).Returns(new HttpClient(new StubHttpMessageHandler(_ =>
            new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new[] { new Language { Code = "cs", Name = "Czech", Targets = ["en", "de"] } }),
            })));

        TranslationServerClient client = new(httpClientFactory, Substitute.For<ILogger<TranslationServerClient>>());

        IReadOnlyList<Language>? result = await client.GetLanguagesAsync(new Servers { Address = "https://server.example" });

        Language language = Assert.Single(result!);
        Assert.Equal("cs", language.Code);
        Assert.Equal(["en", "de"], language.Targets);
    }

    [Fact]
    public async Task TranslateAsync_NormalizesArrayBasedLibreTranslateResponse()
    {
        IHttpClientFactory httpClientFactory = Substitute.For<IHttpClientFactory>();
        httpClientFactory.CreateClient(nameof(TranslationServerClient)).Returns(new HttpClient(new StubHttpMessageHandler(_ =>
            new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new
                {
                    translatedText = new[] { "Ahoj" },
                    detectedLanguage = new[] { new { language = "en", confidence = 99.5 } },
                    alternatives = new[] { new[] { "Nazdar", "Dobrý den" } },
                }),
            })));

        TranslationServerClient client = new(httpClientFactory, Substitute.For<ILogger<TranslationServerClient>>());

        ApiTranslateResponse? result = await client.TranslateAsync(
            new Servers { Address = "https://server.example" },
            new TranslationRequestModel { Text = "Hello", Source = "en", Target = "cs", Alternatives = 2 });

        Assert.NotNull(result);
        Assert.Equal("Ahoj", result!.TranslatedText);
        Assert.Equal("en", result.DetectedLanguage!.Language);
        Assert.Equal(["Nazdar", "Dobrý den"], result.Alternatives);
    }

    private sealed class StubHttpMessageHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, HttpResponseMessage> _handler;

        public StubHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> handler)
        {
            _handler = handler;
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => Task.FromResult(_handler(request));
    }
}
