using System;

namespace JsonTranslator.Models;

/// <summary>
/// Represents a diagnostic result for a server availability check.
/// </summary>
public sealed class ServerTestResult
{
    /// <summary>
    /// Gets or sets a value indicating whether the check succeeded.
    /// </summary>
    public bool Success { get; set; }

    /// <summary>
    /// Gets or sets a diagnostic message.
    /// </summary>
    public string Message { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the measured response time in milliseconds.
    /// </summary>
    public int ResponseTime { get; set; }
}