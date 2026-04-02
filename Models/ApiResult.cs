using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JsonTranslator.Models;

/// <summary>
/// Represents the result of one translation API call.
/// </summary>
public sealed class ApiResult
{
    /// <summary>
    /// Gets or sets the HTTP-like status code for the call.
    /// </summary>
    public int Status { get; set; } = 200;

    /// <summary>
    /// Gets or sets the translated text.
    /// </summary>
    public string Translation { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets a value indicating whether the call failed.
    /// </summary>
    public bool IsError { get; set; }
}