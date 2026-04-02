using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JsonTranslator.Models;

/// <summary>
/// Represents a language exposed by a translation server.
/// </summary>
public sealed class Language
{
    /// <summary>
    /// Gets or sets the language code.
    /// </summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the human readable language name.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the supported target language codes.
    /// </summary>
    public string[] Targets { get; set; } = [];
}