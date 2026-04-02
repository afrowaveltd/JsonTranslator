using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JsonTranslator.Models;

/// <summary>
/// Represents the translated dictionary for one source and one language.
/// </summary>
public sealed class TranslationBulk
{
    /// <summary>
    /// Gets or sets the target language identifier.
    /// </summary>
    public string LanguageId { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the source that owns the dictionary.
    /// </summary>
    public required Source Source { get; set; }

    /// <summary>
    /// Gets or sets the translated key/value pairs.
    /// </summary>
    public Dictionary<string, string> Dictionary { get; set; } = [];
}