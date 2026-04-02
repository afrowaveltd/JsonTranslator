using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JsonTranslator.Models;

/// <summary>
/// Represents the set of phrases that should be added or removed during a synchronization cycle.
/// </summary>
public sealed class TranslationWorkload
{
    /// <summary>
    /// Gets or sets phrases that should be removed from localized files.
    /// </summary>
    public List<Translation> ToRemove { get; set; } = [];

    /// <summary>
    /// Gets or sets phrases that should be added or refreshed in localized files.
    /// </summary>
    public List<Translation> ToAdd { get; set; } = [];
}