using System.Text.Json.Serialization;

namespace JsonTranslator.Models;

/// <summary>
/// Represents the translation server response payload.
/// </summary>
public sealed class ApiTranslateResponse
{
    /// <summary>
    /// Gets or sets the translated text returned by the API.
    /// </summary>
    [JsonPropertyName("translatedText")]
    public string TranslatedText { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the optional detected language metadata.
    /// </summary>
    public DetectedLanguage? DetectedLanguage { get; set; }

    /// <summary>
    /// Gets or sets alternative translations returned by LibreTranslate.
    /// </summary>
    public string[] Alternatives { get; set; } = [];

    /// <summary>
    /// Returns the best available translation text from the response.
    /// </summary>
    /// <returns>The primary translated text, or the first alternative when needed.</returns>
    public string GetBestTranslation()
        => !string.IsNullOrWhiteSpace(TranslatedText)
            ? TranslatedText
            : Alternatives.FirstOrDefault() ?? string.Empty;
}