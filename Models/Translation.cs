using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JsonTranslator.Models;

/// <summary>
/// Represents one phrase that should be translated for a target language.
/// </summary>
public sealed record Translation
{
    /// <summary>
    /// Gets or sets the source that owns the phrase.
    /// </summary>
    public required Source Source { get; init; }

    /// <summary>
    /// Gets or sets the translation key.
    /// </summary>
    public required string Phrase { get; init; }

    /// <summary>
    /// Gets or sets the source text.
    /// </summary>
    public required string Text { get; init; }

    /// <summary>
    /// Gets or sets the target language code.
    /// </summary>
    public required string Language { get; init; }
}