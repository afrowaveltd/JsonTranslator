using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JsonTranslator.Models;

/// <summary>
/// Represents one translation API endpoint.
/// </summary>
public sealed class Servers
{
    /// <summary>
    /// Gets or sets the server base address.
    /// </summary>
    public string Address { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets a value indicating whether the server requires an API key.
    /// </summary>
    public bool UseKey { get; set; }

    /// <summary>
    /// Gets or sets the API key for the server.
    /// </summary>
    public string Key { get; set; } = string.Empty;
}