using System;
using System.ComponentModel.DataAnnotations;

namespace JsonTranslator.Models;

/// <summary>
/// Represents the runtime configuration for the translation worker.
/// </summary>
public sealed class ServiceSettings : IValidatableObject
{
    /// <summary>
    /// Gets or sets the translation API servers.
    /// </summary>
    [Required]
    public Servers[] Servers { get; set; } = [];

    /// <summary>
    /// Gets or sets the local folders that contain translation files.
    /// </summary>
    public string[] Folders { get; set; } = [];

    /// <summary>
    /// Gets or sets the FTP sources that contain translation files.
    /// </summary>
    public FTP[] FTPs { get; set; } = [];

    /// <summary>
    /// Gets or sets the source language code used as the translation baseline.
    /// </summary>
    [Required]
    public string DefaultLanguage { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets language codes that should be skipped.
    /// </summary>
    public string[] IgnoreLanguages { get; set; } = [];

    /// <summary>
    /// Gets or sets the delay between synchronization cycles.
    /// </summary>
    public TimeSpan PollInterval { get; set; } = TimeSpan.FromMinutes(10);

    /// <summary>
    /// Gets or sets the preferred number of alternative translations requested from LibreTranslate.
    /// </summary>
    [Range(0, 10)]
    public int PreferredAlternatives { get; set; }

    /// <summary>
    /// Validates the current configuration values.
    /// </summary>
    /// <param name="validationContext">The current validation context.</param>
    /// <returns>A collection of validation errors.</returns>
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Servers.Length == 0)
        {
            yield return new ValidationResult("At least one translation server must be configured.", [nameof(Servers)]);
        }

        if (string.IsNullOrWhiteSpace(DefaultLanguage))
        {
            yield return new ValidationResult("DefaultLanguage must be configured.", [nameof(DefaultLanguage)]);
        }

        if (PollInterval <= TimeSpan.Zero)
        {
            yield return new ValidationResult("PollInterval must be greater than zero.", [nameof(PollInterval)]);
        }
    }
}