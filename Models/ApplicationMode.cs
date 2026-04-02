namespace JsonTranslator.Models;

/// <summary>
/// Defines the supported startup modes of the application.
/// </summary>
public enum ApplicationMode
{
    /// <summary>
    /// Runs the interactive text menu.
    /// </summary>
    Text,

    /// <summary>
    /// Runs the dedicated configuration wizard.
    /// </summary>
    Configure,

    /// <summary>
    /// Runs the background worker directly.
    /// </summary>
    Worker,
}
