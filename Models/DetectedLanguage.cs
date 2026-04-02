using System.Text.Json.Serialization;

namespace JsonTranslator.Models;

/// <summary>
/// Represents detected source language metadata returned by LibreTranslate.
/// </summary>
public sealed class DetectedLanguage
{
    /// <summary>
    /// Gets or sets the detected language code.
    /// </summary>
    [JsonPropertyName("language")]
    public string Language { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the confidence percentage.
    /// </summary>
    [JsonPropertyName("confidence")]
    public double Confidence { get; set; }
}
