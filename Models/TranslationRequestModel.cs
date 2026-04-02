using System.Text.Json.Serialization;

namespace JsonTranslator.Models;

/// <summary>
/// Represents one translation request sent to a translation API.
/// </summary>
public sealed class TranslationRequestModel
{
    /// <summary>
    /// Gets or sets the text to translate.
    /// </summary>
    [JsonPropertyName("q")]
    public string Text { get; init; } = string.Empty;

    /// <summary>
    /// Gets or sets the source language code.
    /// </summary>
    [JsonPropertyName("source")]
    public string Source { get; init; } = string.Empty;

    /// <summary>
    /// Gets or sets the target language code.
    /// </summary>
    [JsonPropertyName("target")]
    public string Target { get; init; } = string.Empty;

    /// <summary>
    /// Gets or sets the payload format.
    /// </summary>
    [JsonPropertyName("format")]
    public string Format { get; init; } = "text";

    /// <summary>
    /// Gets or sets the preferred number of alternative translations.
    /// </summary>
    [JsonPropertyName("alternatives")]
    public int Alternatives { get; init; }

    /// <summary>
    /// Gets or sets the optional API key.
    /// </summary>
    [JsonPropertyName("api_key")]
    public string ApiKey { get; init; } = string.Empty;
}