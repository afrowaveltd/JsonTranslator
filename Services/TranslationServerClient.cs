using System.Net.Http.Json;
using System.Text.Json;
using JsonTranslator.Models;

namespace JsonTranslator.Services;

/// <summary>
/// Performs HTTP communication with translation servers.
/// </summary>
public sealed class TranslationServerClient : ITranslationServerClient
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<TranslationServerClient> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="TranslationServerClient"/> class.
    /// </summary>
    /// <param name="httpClientFactory">The HTTP client factory.</param>
    /// <param name="logger">The logger.</param>
    public TranslationServerClient(IHttpClientFactory httpClientFactory, ILogger<TranslationServerClient> logger)
    {
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Language>?> GetLanguagesAsync(Servers server, CancellationToken cancellationToken = default)
    {
        try
        {
            HttpClient client = CreateClient(server);
            return await client.GetFromJsonAsync<List<Language>>("/languages", cancellationToken);
        }
        catch (Exception exception)
        {
            _logger.LogWarning(exception, "Language discovery failed for server {ServerAddress}.", server.Address);
            return null;
        }
    }

    /// <inheritdoc />
    public async Task<ApiTranslateResponse?> TranslateAsync(Servers server, TranslationRequestModel request, CancellationToken cancellationToken = default)
    {
        try
        {
            HttpClient client = CreateClient(server);
            using HttpResponseMessage response = await client.PostAsJsonAsync("/translate", request, cancellationToken);
            string payload = await response.Content.ReadAsStringAsync(cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning(
                    "Translation request to {ServerAddress} failed with status code {StatusCode}. Response: {ResponseBody}",
                    server.Address,
                    response.StatusCode,
                    payload);
                return null;
            }

            if (string.IsNullOrWhiteSpace(payload))
            {
                return null;
            }

            using JsonDocument document = JsonDocument.Parse(payload);
            return ParseTranslateResponse(document.RootElement);
        }
        catch (Exception exception)
        {
            _logger.LogWarning(exception, "Translation request failed for server {ServerAddress}.", server.Address);
            return null;
        }
    }

    private HttpClient CreateClient(Servers server)
    {
        HttpClient client = _httpClientFactory.CreateClient(nameof(TranslationServerClient));
        client.BaseAddress = new Uri(server.Address, UriKind.Absolute);
        return client;
    }

    private static ApiTranslateResponse ParseTranslateResponse(JsonElement root)
        => new()
        {
            TranslatedText = ReadBestString(root, "translatedText"),
            Alternatives = ReadAlternatives(root),
            DetectedLanguage = ReadDetectedLanguage(root),
        };

    private static string ReadBestString(JsonElement root, string propertyName)
    {
        if (!root.TryGetProperty(propertyName, out JsonElement property))
        {
            return string.Empty;
        }

        return property.ValueKind switch
        {
            JsonValueKind.String => property.GetString() ?? string.Empty,
            JsonValueKind.Array => property.EnumerateArray()
                .Select(static item => item.ValueKind == JsonValueKind.String ? item.GetString() : null)
                .FirstOrDefault(static item => !string.IsNullOrWhiteSpace(item)) ?? string.Empty,
            _ => string.Empty,
        };
    }

    private static string[] ReadAlternatives(JsonElement root)
    {
        if (!root.TryGetProperty("alternatives", out JsonElement property))
        {
            return [];
        }

        if (property.ValueKind != JsonValueKind.Array)
        {
            return [];
        }

        JsonElement normalized = property;
        if (property.GetArrayLength() > 0 && property[0].ValueKind == JsonValueKind.Array)
        {
            normalized = property[0];
        }

        return normalized.EnumerateArray()
            .Select(static item => item.ValueKind == JsonValueKind.String ? item.GetString() : null)
            .Where(static item => !string.IsNullOrWhiteSpace(item))
            .Select(static item => item!)
            .ToArray();
    }

    private static DetectedLanguage? ReadDetectedLanguage(JsonElement root)
    {
        if (!root.TryGetProperty("detectedLanguage", out JsonElement property))
        {
            return null;
        }

        JsonElement normalized = property.ValueKind switch
        {
            JsonValueKind.Object => property,
            JsonValueKind.Array when property.GetArrayLength() > 0 && property[0].ValueKind == JsonValueKind.Object => property[0],
            _ => default,
        };

        return normalized.ValueKind == JsonValueKind.Object
            ? JsonSerializer.Deserialize<DetectedLanguage>(normalized.GetRawText())
            : null;
    }
}
